# Mobile app screenshots

- Captured from the Windows build of the MAUI app, sized like a phone, running against a local API.
- The same XAML runs on Android and iOS.
- Data comes from a demo user, the admin account and a few demo events.
- Events named "Postman …" were created by the Postman test run.

## User

| Screen | File | What it shows |
|---|---|---|
| Login | [01-login.png](01-login.png) | Sign-in form |
| Login: loading | [02-login-loading.png](02-login-loading.png) | Spinner, Sign in disabled while busy |
| Login: failure | [02b-login-error.png](02b-login-error.png) | Wrong password message from the API |
| Register | [02c-register-validation.png](02c-register-validation.png) | Client-side validation before calling the API |
| Home | [03-home.png](03-home.png) | Greeting, booking summary (upcoming / completed / cancelled), next booking, unread alerts |
| Home: featured | [03b-home-featured.png](03b-home-featured.png) | Category shortcuts, featured carousel, upcoming events |
| Explore | [04-explore.png](04-explore.png) | Event list: date, venue, category, fee, seats left, Featured chip |
| Explore: empty | [04b-explore-empty.png](04b-explore-empty.png) | No results, with a Clear filters action |
| Explore: filters | [05-explore-filters.png](05-explore-filters.png) | Category, date range, city, venue, sort (date / popularity / price), free only |
| Event details | [06-event-details.png](06-event-details.png) | Banner, category, status, organizer, times, venue, fee, capacity, seats left, Book now |
| Booking | [07-booking.png](07-booking.png) | Seat count (limited by seats left and the per-booking maximum), price review |
| Booking: review | [08-booking-review-dialog.png](08-booking-review-dialog.png) | Final confirmation before booking |
| Booking confirmation | [09-booking-confirmation.png](09-booking-confirmation.png) | Unique booking reference, details, status |
| My bookings | [10-my-bookings.png](10-my-bookings.png) | Upcoming / Completed / Cancelled tabs with counts |
| My bookings: cancelled | [10b-my-bookings-cancelled.png](10b-my-bookings-cancelled.png) | Cancelled tab |
| Booking details | [11-booking-details.png](11-booking-details.png) | Reference, status, event, seats, totals, cancellation rule |
| Cancel: confirm | [11b-cancel-confirm.png](11b-cancel-confirm.png) | Confirmation dialog |
| Cancel: reason | [11c-cancel-reason.png](11c-cancel-reason.png) | Optional reason |
| Cancel: done | [11d-booking-cancelled.png](11d-booking-cancelled.png) | Success message, cancelled status, reason, Cancel button gone |
| Notifications | [12-notifications.png](12-notifications.png) | History with unread markers, Unread only filter |
| Notifications: read | [12b-notifications-read.png](12b-notifications-read.png) | After Mark all read |
| Profile | [13-profile.png](13-profile.png) | Profile, role, notifications, change password, sign out |
| Profile: validation | [13b-profile-validation.png](13b-profile-validation.png) | Edit with validation error |
| Change password | [14-change-password.png](14-change-password.png) | Current / new / confirm |

## Organizer

The admin account is used here; admins can do everything an organizer can.

| Screen | File | What it shows |
|---|---|---|
| Organizer dashboard | [15-organizer-dashboard.png](15-organizer-dashboard.png) | Events, bookings, seats left, revenue, seats booked per category (bar chart) |
| Edit event | [16-event-editor.png](16-event-editor.png) | Title, description, banner upload or link, category |
| Edit event (bottom) | [16a-event-editor-bottom.png](16a-event-editor-bottom.png) | Venue, start and end, capacity (can't go below seats booked), fee, publish/draft, Save, Cancel event |
| Attendees | [17-attendees.png](17-attendees.png) | Booked / remaining / capacity, confirmed and cancelled counts, revenue, attendee list. Admins also get a Cancel booking button on each booking that can still be cancelled |

## Admin

| Screen | File | What it shows |
|---|---|---|
| Admin dashboard | [18-admin-dashboard.png](18-admin-dashboard.png) | System totals and seats per category |
| Users and roles | [19-admin-users.png](19-admin-users.png) | Search users; tap to change role or activate / deactivate |
| Categories | [20-admin-categories.png](20-admin-categories.png) | Add, edit, activate / deactivate |
| Venues | [21-admin-venues.png](21-admin-venues.png) | Add, edit, activate / deactivate |
| All events | [22-admin-events.png](22-admin-events.png) | Every event in any status, status filter, search |
| Event actions | [22b-admin-event-actions.png](22b-admin-event-actions.png) | View, edit/cancel, attendees, feature on Home |
| Featured | [22c-admin-event-featured.png](22c-admin-event-featured.png) | Success message and Featured chip |
