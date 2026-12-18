# Known issues and future enhancements

## Known issues and limitations

| # | Area | Issue | Impact / workaround |
|---|---|---|---|
| 1 | Auth | An access token stays valid until it expires (up to 15 min) after a password change or account deactivation. The refresh token is then rejected, so the session cannot be renewed. | Short window of access. Fix: a token-version claim checked per request, or a deny-list. |
| 2 | Auth | The JWT signing key and admin password come from user secrets or environment variables. | A new machine needs `dotnet user-secrets set ...` before the API starts (see README). |
| 2a | Auth | Forgot password goes through an admin, who gives the user a temporary password outside the app (for example by phone). The user is asked, but not forced, to change it. | Add email delivery and a "must change password" flag. |
| 2b | Auth | An admin can't complete their own reset request. If the only admin forgets their password, another admin is needed. | Keep a second admin account, or set a new `AdminAccount:Password` and recreate the admin. |
| 3 | Uploads | Banners are saved on the API server's local disk (`Uploads:Path`). | This does not work with several API instances. Fix: blob storage. |
| 4 | Uploads | The stored banner URL contains the host name the uploader used. | The mobile app rewrites `/uploads/...` URLs to its own API host, so this works for the app; other clients may see a host they can't reach. |
| 5 | Mobile networking | Cleartext HTTP is allowed only for `localhost`, `127.0.0.1` and `10.0.2.2`. | A physical device needs an HTTPS API URL in `appsettings.json`. |
| 6 | Mobile | The API URL is embedded in the app at build time. | Changing it needs a rebuild. On desktop only, `EVENTBOOKING_API_BASEURL` overrides it. |
| 7 | Mobile | iOS and Mac Catalyst builds were not verified, because they need a Mac with Xcode. Android and Windows build. | Build on a Mac before an iOS demo. |
| 8 | Notifications | In-app only. The unread count refreshes when a screen opens; there is no push or live update. | Pull down to refresh the list, or reopen the screen. |
| 9 | Booking | Fees are shown and totalled, but there is no payment step. Cancelling does not trigger a refund. | Out of scope for this phase. |
| 10 | Booking | Cancellation is allowed until the event starts. There is no configurable cut-off (for example 24 hours before). | Add a policy setting if the business needs one. |
| 11 | Catalog | Deactivating a category or venue hides it from pickers and filters, but existing events keep it. | By design, so that history stays intact. |
| 12 | Data | Records are never hard-deleted: events are cancelled and users deactivated. | By design; the database will grow over time. |
| 13 | Time zones | The API stores and compares times in UTC. The app shows local device time, and the date filters use the device's local days. | A user in another time zone from the venue sees times in their own zone. |
| 14 | Tests | Integration and API tests need a local SQL Server. | Use `--filter "Category!=Integration"` to run without one. |

## Future enhancements

These are the optional features listed in the requirements that are not built:

- **Push notifications** (Firebase / APNs) for booking, cancellation and event changes.
- **Reviews and ratings** after an event is completed.
- **Favorites / wishlist** of events.
- **Add to calendar** from Event Details and Booking Confirmation.
- **QR code ticket** on Booking Confirmation, with organizer check-in scanning.
- **PDF ticket / receipt** download.
- **Offline caching** of events and bookings (SQLite) with sync on reconnect.
- **Advanced analytics:** trends over time, revenue charts and exports.

Other improvements:

- Payment gateway and refunds.
- Waitlist when an event is full.
- Email verification, and forgot password by email link instead of through an admin.
- Rate limiting on login and register.
- Cloud image storage and a CDN.
- CI pipeline (build, test, Newman) and containerised deployment.
