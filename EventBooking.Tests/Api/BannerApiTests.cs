using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Events;
using Microsoft.AspNetCore.Mvc;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// POST /organizer/events/{id}/banner and serving the uploaded file.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class BannerApiTests(ApiFactory api)
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];
    private static readonly byte[] WebP = [.."RIFF"u8, 0, 0, 0, 0, .."WEBP"u8, 1, 2];

    [Fact]
    public async Task Upload_sets_the_banner_and_the_image_is_served()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);

        var response = await UploadAsync(api.As(organizer), ev.EventId, Png, "banner.png");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!;
        Assert.NotNull(updated.BannerImageUrl);
        Assert.Matches(@"^http://localhost/uploads/events/[0-9a-f]{32}\.png$", updated.BannerImageUrl);
        Assert.NotEqual(ev.RowVersion, updated.RowVersion);

        // Anyone can load it, as the right type, and the public event shows it.
        var image = await api.Anonymous().GetAsync(updated.BannerImageUrl);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", image.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(Png, await image.Content.ReadAsByteArrayAsync());

        var details = await api.Anonymous().GetFromJsonAsync<EventDetailsDto>($"/api/v1/events/{ev.EventId}", Json);
        Assert.Equal(updated.BannerImageUrl, details!.BannerImageUrl);
    }

    [Fact]
    public async Task Replacing_or_removing_the_banner_deletes_the_old_file()
    {
        var organizer = await api.CreateOrganizerAsync();
        var client = api.As(organizer);
        var ev = await api.CreateEventAsync(organizer);

        var first = await ReadAsync(await UploadAsync(client, ev.EventId, Png, "a.png"));
        var second = await ReadAsync(await UploadAsync(client, ev.EventId, Jpeg, "b.jpg"));
        Assert.EndsWith(".jpg", second.BannerImageUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync(first.BannerImageUrl)).StatusCode);

        // Clearing it with a normal update also removes the file.
        var cleared = await client.PutAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}", UpdateFrom(second, banner: null), Json);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Null((await cleared.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!.BannerImageUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync(second.BannerImageUrl)).StatusCode);
    }

    [Fact]
    public async Task WebP_is_accepted()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        Assert.EndsWith(".webp", (await ReadAsync(await UploadAsync(api.As(organizer), ev.EventId, WebP, "x.webp"))).BannerImageUrl);
    }

    [Fact]
    public async Task A_file_that_is_not_an_image_returns_400_even_with_an_image_name()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);

        var response = await UploadAsync(api.As(organizer), ev.EventId, "<script>alert(1)</script>"u8.ToArray(), "evil.png");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Only JPEG, PNG or WebP images can be uploaded.",
            (await response.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);
    }

    [Fact]
    public async Task An_image_over_2_MB_is_rejected()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        var big = new byte[2 * 1024 * 1024 + 1];
        Png.CopyTo(big, 0);

        var response = await UploadAsync(api.As(organizer), ev.EventId, big, "big.png");

        // 413 from the server's size limit, or 400 from the service's own check.
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.RequestEntityTooLarge });
    }

    [Fact]
    public async Task Missing_file_returns_400()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        var response = await api.As(organizer).PostAsync($"/api/v1/organizer/events/{ev.EventId}/banner", new MultipartFormDataContent());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_organizer_or_an_admin_can_upload()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync());

        var otherOrganizer = api.As(await api.CreateOrganizerAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(otherOrganizer, ev.EventId, Png, "a.png")).StatusCode);

        var user = api.As(await api.RegisterAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(user, ev.EventId, Png, "a.png")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await UploadAsync(api.Anonymous(), ev.EventId, Png, "a.png")).StatusCode);

        var admin = api.As(await api.LoginAdminAsync());
        Assert.Equal(HttpStatusCode.OK, (await UploadAsync(admin, ev.EventId, Png, "a.png")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await UploadAsync(admin, 999_999, Png, "a.png")).StatusCode);
    }

    [Fact]
    public async Task A_cancelled_event_cant_get_a_banner()
    {
        var organizer = await api.CreateOrganizerAsync();
        var client = api.As(organizer);
        var ev = await api.CreateEventAsync(organizer);
        (await client.PostAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}/cancel", new { reason = "Not happening" }, Json))
            .EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await UploadAsync(client, ev.EventId, Png, "a.png")).StatusCode);
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, int eventId, byte[] bytes, string fileName)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png"); // the claimed type is not trusted
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        return client.PostAsync($"/api/v1/organizer/events/{eventId}/banner", form);
    }

    private static async Task<EventDetailsDto> ReadAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!;
    }

    private static UpdateEventRequest UpdateFrom(EventDetailsDto e, string? banner) => new()
    {
        Title = e.Title,
        Description = e.Description,
        BannerImageUrl = banner,
        CategoryId = e.Category.CategoryId,
        LocationId = e.Location.LocationId,
        StartDateTime = e.StartDateTime,
        EndDateTime = e.EndDateTime,
        Capacity = e.Capacity,
        Fee = e.Fee,
        Publish = true,
        RowVersion = e.RowVersion,
    };
}
