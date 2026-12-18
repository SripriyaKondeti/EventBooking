# Test results

xUnit tests run on 18 Dec 2026; Postman, mobile builds and the manual run on 14 Dec 2026. Run with .NET SDK 10.0.4xx, SQL Server (localhost) and Windows 11.

## Summary

| Suite | Command | Result |
|---|---|---|
| Unit and integration tests (xUnit) | `dotnet test EventBooking.Tests` | **264 passed**, 0 failed, 0 skipped (about 40 s) |
| API contract tests (Postman / Newman) | `newman run docs/postman/EventBooking.postman_collection.json --env-var "adminPassword=…"` | **108 requests, 184 assertions passed**, 0 failed |
| Mobile build: Windows | `dotnet build EventBooking.Mobile -f net10.0-windows10.0.19041.0` | Succeeded |
| Mobile build: Android | `dotnet build EventBooking.Mobile -f net10.0-android` | Succeeded |
| Mobile build: iOS / Mac Catalyst | needs a Mac with Xcode | Not run (see KNOWN_ISSUES.md) |
| Manual run of the mobile app | Windows app against a local API | All screens exercised; see [screenshots](screenshots/README.md) |

## xUnit tests by area

| Area | Test classes | Tests | Covers |
|---|---|---|---|
| Business | BookingServiceTests, EventServiceTests, OrganizerServiceTests, AuthServiceLoggingTests | 53 | Seat availability, full events, duplicate bookings, seat limits, cancellation rules, event started or cancelled, organizer ownership, capacity not below booked seats, dashboard and category stats, sign-in and booking events logged without emails, passwords or tokens |
| API | AuthApiTests, EventApiTests, BookingApiTests, RoleAccessApiTests, NotificationApiTests, ProfileApiTests, BannerApiTests, AdminCatalogApiTests | 89 | Status codes, validation errors (400), missing/expired/invalid token (401), wrong role (403), not found (404), conflicts (409), an admin cancelling a single booking (owner notified, seats released), refresh-token rotation and reuse detection, notifications read/unread, profile and password change, banner upload rules, admin categories/venues/events/dashboard |
| Data | AppDbContextModelTests | 6 | Migrations match the model, seeded lookups, only documented cascades, one active booking per user and event |
| Integration (SQL Server) | BookingFlowIntegrationTests, RepositoryIntegrationTests | 9 | Simultaneous reservations never overbook, search filters, book/cancel/rebook, event cancellation cascading to bookings, edit concurrency check, UTC dates, on a real database |
| Mobile | ViewModel and service tests | 107 | Below |

Each data row of a theory counts as one test; the areas add up to 264.

### Mobile tests

| Class | What is checked |
|---|---|
| ApiClientTests | Errors from ProblemDetails, validation lists, a 401 becoming "sign in again", server errors and HTML bodies, offline message, enums as strings and UTC query dates |
| TokenRefreshTests | Refresh 30 s before expiry, one refresh shared by parallel requests, refresh after a 401 then retry, session ends when the refresh token is rejected, kept on network errors |
| MobileAuthServiceTests | Login saves the session, restoring at startup (expired refresh token, offline, role changed by an admin, deactivated account), logout works even if the API is down, password change stores new tokens |
| LoginViewModelTests, ChangePasswordViewModelTests, ProfileViewModelTests | Input validation messages, success and failure states |
| AccountMenuViewModelTests | Profile icon menu opens details or change password; sign out asks first |
| HomeViewModelTests | Booking summary, next booking, unread count, category shortcut opens Explore filtered |
| ExploreViewModelTests | "Any" filters, venue overrides city, local date ranges converted to UTC (today, weekend, custom), invalid custom range, sorting, paging |
| EventDetailsViewModelTests | Booking status text explains why booking is closed (sold out, started, cancelled), Book now disabled when already booked, only the owner or an admin can manage |
| BookingViewModelTests | Seat limits, review dialog, sold-out (409) reloads seats and keeps the message, other errors |
| EventEditorViewModelTests | Valid form, end after start, start in the future, capacity not below seats already booked, banner link must be http(s) |
| AttendeesViewModelTests | Only admins get Cancel booking; confirm and optional reason, list reloads; keeping the booking or a booking that can't be cancelled does nothing; errors stay visible |
| NotificationsViewModelTests | Opening marks as read and opens the booking, Mark all read only with unread items, load failure state |
| AdminViewModelTests | Admin can't change their own account, promoting a user, category validation, duplicate venue conflict |
| BaseViewModelRetryTests | Retry offered only for temporary failures (offline, 5xx) |
| DisplayHelperTests, AddressTextTests | Money (prices vs amounts), enum labels, status colours, chart text, address formatting |

## Scenarios required by the brief

| Scenario | Where it is tested |
|---|---|
| Invalid inputs | API validation tests (400 with field errors), mobile ViewModel validation tests, Postman "-> 400" requests |
| Full events | BookingServiceTests, RepositoryIntegrationTests (concurrent reservations never overbook), BookingFlowIntegrationTests (more seats than left), Postman "Book 11 seats -> 400" and the sold-out requests, BookingViewModelTests (409) |
| Cancellation | BookingServiceTests (allowed until start, not twice, not someone else's, an admin can cancel any booking), BookingApiTests (admin cancels one attendee's booking), Postman section 5, cancel flow in the screenshots |
| Expired tokens | AuthApiTests (expired or bad JWT -> 401, deactivated user can't refresh), refresh rotation and reuse detection, TokenRefreshTests and AuthService tests on the mobile side |
| Unauthorized access | RoleAccessApiTests (User -> organizer/admin endpoints 403, organizer can't edit or cancel another organizer's event), Postman "without token -> 401" and "as User -> 403" |
