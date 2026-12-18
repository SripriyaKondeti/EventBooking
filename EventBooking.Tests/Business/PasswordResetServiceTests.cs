using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Services;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace EventBooking.Tests.Business;

public class PasswordResetServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordResetRepository _resets = Substitute.For<IPasswordResetRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly IPasswordHasher<User> _hasher = Substitute.For<IPasswordHasher<User>>();
    private readonly FakeUnitOfWork _uow = new();
    private readonly ListLogger<PasswordResetService> _log = new();

    private static readonly Actor Admin = new(Build.AdminId, UserRole.Admin);
    private static readonly Actor Organizer = new(Build.OrganizerId, UserRole.Organizer);

    private readonly User _user = new() { UserId = Build.UserId, FullName = "Ana Lee", Email = "ana@example.com", PasswordHash = "old" };
    private readonly User _admin = new() { UserId = Build.AdminId, FullName = "Administrator", Email = "admin@example.com" };

    public PasswordResetServiceTests()
    {
        _users.GetByEmailAsync("ana@example.com").Returns(_user);
        _users.GetByIdAsync(Build.AdminId).Returns(_admin);
        _users.GetActiveAdminIdsAsync().Returns([Build.AdminId, 9]);
        _hasher.HashPassword(_user, Arg.Any<string>()).Returns(ci => "hash:" + ci.ArgAt<string>(1));
    }

    private PasswordResetService CreateSut() => new(_users, _resets, _refreshTokens, _notifications, _uow, _hasher,
        new FixedTimeProvider(Build.Now), _log);

    private PasswordResetRequest Pending(int userId = Build.UserId) => new()
    {
        PasswordResetRequestId = 5,
        UserId = userId,
        User = userId == Build.UserId ? _user : _admin,
        RequestedAt = Build.Now.AddHours(-1),
    };

    // ---------- Request ----------

    [Fact]
    public async Task A_request_is_recorded_and_every_active_admin_is_notified()
    {
        PasswordResetRequest? added = null;
        _resets.Add(Arg.Do<PasswordResetRequest>(r => added = r));
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        await CreateSut().RequestAsync(new ForgotPasswordRequest { Email = "  ANA@example.com " });

        Assert.Equal(Build.UserId, added!.UserId);
        Assert.Equal(PasswordResetStatus.Pending, added.Status);
        Assert.Equal([Build.AdminId, 9], sent!.Select(n => n.UserId));
        Assert.All(sent!, n => Assert.Equal(NotificationType.PasswordResetRequested, n.Type));
        Assert.Equal(1, _uow.SaveCount);
    }

    [Theory]
    [InlineData("nobody@example.com", true, false)] // unknown email
    [InlineData("ana@example.com", false, false)]   // deactivated account
    [InlineData("ana@example.com", true, true)]     // already waiting for an admin
    public async Task Unknown_deactivated_or_already_pending_accounts_are_silently_ignored(string email, bool active, bool pending)
    {
        _user.IsActive = active;
        _resets.HasPendingAsync(Build.UserId).Returns(pending);

        await CreateSut().RequestAsync(new ForgotPasswordRequest { Email = email });

        _resets.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Two_identical_requests_at_the_same_moment_are_not_an_error()
    {
        _uow.ThrowOnSave = new DuplicateKeyException("UX_PasswordResetRequests_User_Pending", new Exception());

        await CreateSut().RequestAsync(new ForgotPasswordRequest { Email = "ana@example.com" });
    }

    [Fact]
    public async Task Requests_are_logged_without_the_email()
    {
        await CreateSut().RequestAsync(new ForgotPasswordRequest { Email = "ana@example.com" });

        Assert.DoesNotContain(_log.Entries, e => e.Message.Contains("ana@"));
    }

    // ---------- Complete ----------

    [Fact]
    public async Task Completing_sets_a_temporary_password_signs_the_user_out_and_returns_it_once()
    {
        var request = Pending();
        _resets.GetForUpdateAsync(5).Returns(request);
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        var result = await CreateSut().CompleteAsync(5, Admin);

        Assert.Matches("^[A-Za-z2-9]{4}-[A-Za-z2-9]{4}-[A-Za-z2-9]{4}$", result.TemporaryPassword);
        Assert.Equal("hash:" + result.TemporaryPassword, _user.PasswordHash);
        Assert.Equal(PasswordResetStatus.Completed, result.Request.Status);
        Assert.Equal(Build.Now, request.ResolvedAt);
        Assert.Equal(Build.AdminId, request.ResolvedByUserId);
        Assert.Equal("Administrator", result.Request.ResolvedByName);
        await _refreshTokens.Received(1).RevokeAllForUserAsync(Build.UserId, Build.Now, Arg.Any<CancellationToken>());
        Assert.Equal(NotificationType.PasswordReset, Assert.Single(sent!).Type);
        Assert.DoesNotContain(_log.Entries, e => e.Message.Contains(result.TemporaryPassword));
    }

    [Fact]
    public async Task Temporary_passwords_differ_each_time()
    {
        var passwords = new HashSet<string>();
        for (var i = 0; i < 20; i++)
        {
            _resets.GetForUpdateAsync(5).Returns(Pending());
            passwords.Add((await CreateSut().CompleteAsync(5, Admin)).TemporaryPassword);
        }

        Assert.Equal(20, passwords.Count);
    }

    [Theory]
    [InlineData(PasswordResetStatus.Completed)]
    [InlineData(PasswordResetStatus.Rejected)]
    public async Task A_request_can_be_handled_only_once(PasswordResetStatus status)
    {
        var request = Pending();
        request.Status = status;
        _resets.GetForUpdateAsync(5).Returns(request);

        await Assert.ThrowsAsync<ConflictException>(() => CreateSut().CompleteAsync(5, Admin));
        await Assert.ThrowsAsync<ConflictException>(() => CreateSut().RejectAsync(5, Admin));
    }

    [Fact]
    public async Task A_deactivated_account_is_not_reset()
    {
        _user.IsActive = false;
        _resets.GetForUpdateAsync(5).Returns(Pending());

        await Assert.ThrowsAsync<ConflictException>(() => CreateSut().CompleteAsync(5, Admin));
        Assert.Equal("old", _user.PasswordHash);
    }

    [Fact]
    public async Task An_admin_cannot_handle_their_own_request()
    {
        _resets.GetForUpdateAsync(5).Returns(Pending(Build.AdminId));

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateSut().CompleteAsync(5, Admin));
    }

    [Fact]
    public async Task Two_admins_at_once_get_a_conflict_instead_of_two_passwords()
    {
        _resets.GetForUpdateAsync(5).Returns(Pending());
        _uow.ThrowOnSave = new ConcurrencyConflictException(new Exception());

        await Assert.ThrowsAsync<ConflictException>(() => CreateSut().CompleteAsync(5, Admin));
        await _refreshTokens.DidNotReceiveWithAnyArgs().RevokeAllForUserAsync(default, default, default);
    }

    [Fact]
    public async Task Missing_requests_are_404()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateSut().CompleteAsync(404, Admin));
    }

    // ---------- Reject and list ----------

    [Fact]
    public async Task Rejecting_keeps_the_password_and_records_who_rejected()
    {
        var request = Pending();
        _resets.GetForUpdateAsync(5).Returns(request);

        var result = await CreateSut().RejectAsync(5, Admin);

        Assert.Equal(PasswordResetStatus.Rejected, result.Status);
        Assert.Equal("old", _user.PasswordHash);
        Assert.Equal(Build.AdminId, request.ResolvedByUserId);
        await _refreshTokens.DidNotReceiveWithAnyArgs().RevokeAllForUserAsync(default, default, default);
    }

    [Fact]
    public async Task Only_admins_can_see_or_handle_requests()
    {
        var sut = CreateSut();

        await Assert.ThrowsAsync<ForbiddenException>(() => sut.GetRequestsAsync(Organizer, new PasswordResetQueryParameters()));
        await Assert.ThrowsAsync<ForbiddenException>(() => sut.CompleteAsync(5, Organizer));
        await Assert.ThrowsAsync<ForbiddenException>(() => sut.RejectAsync(5, Organizer));
    }

    [Fact]
    public async Task The_list_passes_the_status_filter_through()
    {
        _resets.GetListAsync(PasswordResetStatus.Pending, Arg.Any<int>()).Returns([Pending()]);

        var list = await CreateSut().GetRequestsAsync(Admin, new PasswordResetQueryParameters { Status = PasswordResetStatus.Pending });

        var row = Assert.Single(list);
        Assert.Equal("ana@example.com", row.Email);
        Assert.Null(row.ResolvedByName);
    }
}
