# EventBooking API

Base URL (local): `http://localhost:5087/api/v1` (or `https://localhost:7086/api/v1`).
Swagger UI (Development only): `http://localhost:5087/swagger`.

## Running locally

```bash
# One-time: secrets are kept outside the repository (user secrets)
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>" --project EventBooking.API
dotnet user-secrets set "AdminAccount:Password" "<at least 12 characters>" --project EventBooking.API

dotnet run --project EventBooking.API --launch-profile http
```

On startup the API creates the admin account (`AdminAccount:Email` in appsettings.json) if no admin exists yet.
In production, set the same keys as environment variables (`Jwt__SigningKey`, `AdminAccount__Password`).

## Authentication

| Token | Lifetime | Stored by the server | Used for |
|---|---|---|---|
| Access token (JWT, HS256) | 15 minutes (`Jwt:AccessTokenMinutes`) | No | `Authorization: Bearer <token>` on every request |
| Refresh token (64 random bytes) | 7 days (`Jwt:RefreshTokenDays`) | SHA-256 hash only | `POST /auth/refresh` to get new tokens |

- The JWT carries `sub` (user id), `email`, `name` and `role`.
- **Rotation**: every refresh returns a new refresh token and revokes the old one.
- **Reuse detection**: presenting an already rotated refresh token revokes all of that user's refresh tokens.
- **Expiry**: an expired access token returns `401` with `WWW-Authenticate: Bearer error="invalid_token"`. The mobile app then calls `/auth/refresh` once and retries; if that fails, it sends the user to login.
- Changing a user's role or deactivating them revokes their refresh tokens, so their next login carries the new role.
- Passwords are hashed with PBKDF2 (ASP.NET Core `PasswordHasher`).

## Roles

Every endpoint requires a valid token unless it is listed as public.

| Endpoint group | Anonymous | User | Organizer | Admin |
|---|---|---|---|---|
| `POST /auth/register, /login, /refresh, /logout, /forgot-password` | ✅ | ✅ | ✅ | ✅ |
| `/auth/me`, `POST /auth/change-password` | ❌ 401 | ✅ | ✅ | ✅ |
| `/notifications/*` | ❌ 401 | ✅ own | ✅ own | ✅ own |
| `GET /lookups/*`, `GET /events`, `GET /events/{id}` | ✅ | ✅ | ✅ | ✅ |
| `POST /bookings` (book seats) | ❌ 401 | ✅ | ❌ 403 | ❌ 403 |
| `GET /bookings/*`, `POST /bookings/{id}/cancel` | ❌ 401 | ✅ own bookings | view bookings for own events | ✅ view and cancel any booking |
| `/organizer/*` | ❌ 401 | ❌ 403 | ✅ own events only (403 otherwise) | ✅ all events |
| `/admin/*` (users, password resets, categories, locations, events, dashboard) | ❌ 401 | ❌ 403 | ❌ 403 | ✅ |

Only **User** (attendee) accounts book seats. Organizers and admins run events, so `POST /bookings` returns 403 for them.

New accounts always get the **User** role. An admin promotes organizers with `PUT /admin/users/{id}/role`.

## Endpoints

| Method | Route | Success | Notes |
|---|---|---|---|
| POST | `/auth/register` | 201 `AuthResponse` | 409 if the email is taken |
| POST | `/auth/login` | 200 `AuthResponse` | 401 wrong email/password, 403 deactivated |
| POST | `/auth/refresh` | 200 `AuthResponse` | 401 invalid, expired or revoked |
| POST | `/auth/logout` | 204 | Revokes the refresh token |
| GET | `/auth/me` | 200 `UserDto` | |
| PUT | `/auth/me` | 200 `UserDto` | `{ "fullName", "phoneNumber" }`. Email can't be changed |
| POST | `/auth/forgot-password` | 202 | Public. `{ "email" }`. Sends a reset request to the admins. Same 202 for unknown emails, so it doesn't reveal which accounts exist; a second request while one is pending is ignored |
| POST | `/auth/change-password` | 200 `AuthResponse` | `{ "currentPassword", "newPassword" }`. 400 if the current password is wrong. Signs out every other device; use the returned tokens |
| GET | `/notifications?unreadOnly=&page=&pageSize=` | 200 `NotificationPage` | Newest first, plus `unreadCount` for the badge |
| POST | `/notifications/{id}/read` | 200 `NotificationDto` | 404 if not yours. Safe to repeat |
| POST | `/notifications/read-all` | 204 | |
| GET | `/lookups/categories` | 200 `CategoryDto[]` | |
| GET | `/lookups/locations` | 200 `LocationDto[]` | |
| GET | `/events?keyword=&categoryId=&city=&locationId=&from=&to=&isFeatured=&freeOnly=&sortBy=&descending=&page=&pageSize=` | 200 `PagedResult<EventSummaryDto>` | Published, not ended. `pageSize` 1–50 |
| GET | `/events/{id}` | 200 `EventDetailsDto` | Drafts: 404 unless you are the organizer or an admin |
| POST | `/bookings` | 201 `BookingDetailsDto` + `Location` | User accounts only (403 for organizers and admins). 409 sold out / not enough seats / already booked / started / cancelled |
| GET | `/bookings` | 200 `BookingSummaryDto[]` | The caller's bookings |
| GET | `/bookings/{id}` | 200 `BookingDetailsDto` | Owner, event organizer or admin |
| POST | `/bookings/{id}/cancel` | 200 `BookingDetailsDto` | Body optional. Owner or admin, before the event starts. When an admin cancels, the owner gets a `BookingCancelled` notification. 403 for anyone else (including the event's organizer). 409 if already cancelled |
| GET | `/organizer/dashboard` | 200 `OrganizerDashboardDto` | Totals, `totalAvailableSeats` (upcoming published events) and `categoryStats` (events, confirmed bookings, seats, revenue per category) |
| GET | `/organizer/events` | 200 `EventSummaryDto[]` | |
| POST | `/organizer/events` | 201 `EventDetailsDto` + `Location` | `publish: false` saves a draft |
| PUT | `/organizer/events/{id}` | 200 `EventDetailsDto` | Send `rowVersion` from the details; 409 if someone saved first |
| POST | `/organizer/events/{id}/banner` | 200 `EventDetailsDto` | `multipart/form-data`, field `file`: JPEG, PNG or WebP, max 2 MB (type checked from the file's bytes). Replaces the old upload |
| POST | `/organizer/events/{id}/cancel` | 204 | Cancels all bookings and notifies attendees |
| GET | `/organizer/events/{id}/stats` | 200 `EventStatsDto` | |
| GET | `/organizer/events/{id}/attendees` | 200 `AttendeeDto[]` | `canCancel` is true while the booking is confirmed and the event has not started. Admins cancel a single booking with `POST /bookings/{id}/cancel` |
| GET | `/admin/users` | 200 `AdminUserDto[]` | |
| PUT | `/admin/users/{id}/role` | 200 `AdminUserDto` | `{ "role": "Organizer" }`. Not your own account |
| PUT | `/admin/users/{id}/status` | 200 `AdminUserDto` | `{ "isActive": false }`. Not your own account |
| GET | `/admin/password-resets?status=` | 200 `PasswordResetRequestDto[]` | Forgot-password requests, pending first. `status` = Pending, Completed or Rejected; omit for all |
| POST | `/admin/password-resets/{id}/complete` | 200 `PasswordResetCompletedDto` | Sets a generated temporary password (e.g. `Kq7m-Xp4r-Tz9w`), returned only in this response, and signs the user out everywhere. The admin gives it to the user. 409 if already handled or the account is deactivated; 400 for your own request |
| POST | `/admin/password-resets/{id}/reject` | 200 `PasswordResetRequestDto` | The password stays the same. 409 if already handled |
| GET | `/admin/dashboard` | 200 `AdminDashboardDto` | System totals (users, events, confirmed bookings, seats, revenue) and `categoryStats` |
| GET | `/admin/categories` | 200 `AdminCategoryDto[]` | Inactive ones too, with `eventCount` |
| POST | `/admin/categories` | 201 `AdminCategoryDto` | `{ "name", "description", "iconName" }`. 409 if the name exists |
| PUT | `/admin/categories/{id}` | 200 `AdminCategoryDto` | Same body. 404 unknown, 409 duplicate name |
| PUT | `/admin/categories/{id}/status` | 200 `AdminCategoryDto` | `{ "isActive": false }` hides it from `/lookups` and new events; existing events keep it |
| GET | `/admin/locations` | 200 `AdminLocationDto[]` | Inactive ones too, with `eventCount` |
| POST | `/admin/locations` | 201 `AdminLocationDto` | `{ "city", "venueName", "address", "state" }`. 409 if the venue exists in that city |
| PUT | `/admin/locations/{id}` | 200 `AdminLocationDto` | Same body. 404 unknown, 409 duplicate |
| PUT | `/admin/locations/{id}/status` | 200 `AdminLocationDto` | Same rules as categories |
| GET | `/admin/events?keyword=&status=&page=&pageSize=` | 200 `PagedResult<EventSummaryDto>` | Every event (drafts, cancelled, past), newest start first. `pageSize` 1–50. Edit or cancel them through `/organizer/events/*` |
| PUT | `/admin/events/{id}/featured` | 200 `EventDetailsDto` | `{ "isFeatured": true }`. Only published events that haven't ended (409 otherwise); un-featuring always works |

## Notifications

Created automatically; there is no endpoint to create one.

| Type | Sent to | When |
|---|---|---|
| `BookingConfirmed` | The user | They book |
| `BookingCancelled` | The user | They (or an admin) cancel the booking |
| `EventUpdated` | Everyone with a confirmed booking | The organizer changes the date, time or venue |
| `EventCancelled` | Everyone with a confirmed booking | The organizer cancels the event |
| `PasswordResetRequested` | Every active admin | A user asks for a password reset |
| `PasswordReset` | The user | An admin sets a temporary password |

## Event banners

Uploaded files are saved in the folder `Uploads:Path` (default: `EventBooking.API/uploads`, ignored by git) and served publicly at `/uploads/events/<random>.jpg|png|webp`. `BannerImageUrl` holds the full URL, built from the address the uploader used. Replacing the banner, or clearing it with `PUT /organizer/events/{id}`, deletes the old file. Organizers can still set `bannerImageUrl` to any https link instead.

## Errors

Every error is `application/problem+json` with a `traceId` that matches the server log:

| Status | When |
|---|---|
| 400 | Invalid body or query (`errors` lists each field), or a business rule (`detail`) |
| 401 | Missing, invalid or expired token; wrong login; bad refresh token |
| 403 | Wrong role, or not the owner |
| 404 | Not found (also drafts you may not see) |
| 409 | Sold out, duplicate booking, already cancelled, changed by someone else, email taken |
| 500 | Unexpected; the message is generic and the details are only in the log |

JSON uses camelCase, enums are strings (`"Confirmed"`), and dates are UTC ISO 8601 ending in `Z`.

## Testing

- **Automated**: `dotnet test` runs the API tests in `EventBooking.Tests/Api` against a temporary SQL Server database (contracts, status codes, validation, roles, token refresh and expiry, full capacity, cancellation). Skip the database tests with `--filter "Category!=Integration"`.
- **Postman**: import `docs/postman/EventBooking.postman_collection.json`, set the `adminPassword` collection variable, create the `EventBookingDb_Postman` database and start the API with `--launch-profile postman` (port 5097, see [README](../README.md#tests)), then run the collection in order (62 requests with assertions). Each run creates new users and events with unique emails, in that separate database only.
- **Swagger**: open `/swagger`, call `POST /auth/login`, click **Authorize** and paste the `accessToken`.
