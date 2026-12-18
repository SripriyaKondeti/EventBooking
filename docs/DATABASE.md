# EventBooking — Database Design (ERD)

SQL Server database, built with EF Core code-first migrations. All dates are stored in **UTC** as `datetime2`.

## 1. Entity Relationship Diagram

```mermaid
erDiagram
    Roles ||--o{ Users : "assigned to"
    Users ||--o{ RefreshTokens : "has"
    Users ||--o{ Events : "organizes"
    Users ||--o{ Bookings : "makes"
    Users ||--o{ Notifications : "receives"
    Users ||--o{ PasswordResetRequests : "asks for"
    Users |o--o{ PasswordResetRequests : "resolves"
    Categories ||--o{ Events : "classifies"
    Locations ||--o{ Events : "hosts"
    Events ||--o{ Bookings : "receives"
    Bookings ||--|| BookingDetails : "has"
    Events |o--o{ Notifications : "about"
    Bookings |o--o{ Notifications : "about"

    Roles {
        int RoleId PK
        nvarchar Name UK
        nvarchar Description
    }
    Users {
        int UserId PK
        nvarchar FullName
        nvarchar Email UK
        nvarchar PasswordHash
        nvarchar PhoneNumber
        int RoleId FK
        bit IsActive
        datetime2 LastLoginAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    RefreshTokens {
        int RefreshTokenId PK
        int UserId FK
        nvarchar TokenHash UK
        datetime2 ExpiresAt
        datetime2 CreatedAt
        datetime2 RevokedAt
        nvarchar ReplacedByTokenHash
    }
    Categories {
        int CategoryId PK
        nvarchar Name UK
        nvarchar Description
        nvarchar IconName
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Locations {
        int LocationId PK
        nvarchar City "UK with VenueName"
        nvarchar VenueName "UK with City"
        nvarchar Address
        nvarchar State
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Events {
        int EventId PK
        nvarchar Title
        nvarchar Description
        nvarchar BannerImageUrl
        int CategoryId FK
        int LocationId FK
        int OrganizerId FK "Users.UserId"
        datetime2 StartDateTime
        datetime2 EndDateTime
        int Capacity
        int BookedSeats "kept in sync in the booking transaction"
        decimal Fee
        tinyint Status "EventStatus"
        bit IsFeatured
        nvarchar CancellationReason
        datetime2 CancelledAt
        rowversion RowVersion
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Bookings {
        int BookingId PK
        nvarchar BookingReference UK
        int UserId FK
        int EventId FK
        tinyint Status "BookingStatus"
        datetime2 BookedAt
        datetime2 CancelledAt
        int CancelledByUserId FK "Users.UserId"
        nvarchar CancellationReason
        rowversion RowVersion
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    BookingDetails {
        int BookingDetailId PK
        int BookingId FK, UK
        int SeatCount
        decimal UnitPrice
        decimal TotalAmount "computed"
        datetime2 CreatedAt
    }
    Notifications {
        int NotificationId PK
        int UserId FK
        tinyint Type "NotificationType"
        nvarchar Title
        nvarchar Message
        int EventId FK "nullable"
        int BookingId FK "nullable"
        bit IsRead
        datetime2 ReadAt
        datetime2 CreatedAt
    }
    PasswordResetRequests {
        int PasswordResetRequestId PK
        int UserId FK
        tinyint Status "PasswordResetStatus"
        datetime2 RequestedAt
        datetime2 ResolvedAt "nullable"
        int ResolvedByUserId FK "nullable"
        rowversion RowVersion
    }
```

## 2. Relationships

| Parent | Child | Cardinality | FK column | On delete | Why |
|---|---|---|---|---|---|
| Roles | Users | 1 : N | `Users.RoleId` | NO ACTION | A role that is in use cannot be removed |
| Users | RefreshTokens | 1 : N | `RefreshTokens.UserId` | CASCADE | Tokens have no meaning without their user |
| Users | Events | 1 : N | `Events.OrganizerId` | NO ACTION | Events keep their organizer for history |
| Users | Bookings | 1 : N | `Bookings.UserId` | NO ACTION | Booking history is never lost |
| Users | Bookings (cancelled by) | 1 : N | `Bookings.CancelledByUserId` | NO ACTION | Audit trail |
| Users | Notifications | 1 : N | `Notifications.UserId` | CASCADE | Notifications belong to one user |
| Categories | Events | 1 : N | `Events.CategoryId` | NO ACTION | Deactivate the category instead of deleting it |
| Locations | Events | 1 : N | `Events.LocationId` | NO ACTION | Deactivate the location instead of deleting it |
| Events | Bookings | 1 : N | `Bookings.EventId` | NO ACTION | Events are cancelled, never deleted, once booked |
| Bookings | BookingDetails | 1 : 1 | `BookingDetails.BookingId` (unique) | CASCADE | The detail is part of the booking |
| Events | Notifications | 0..1 : N | `Notifications.EventId` | NO ACTION | Optional link |
| Bookings | Notifications | 0..1 : N | `Notifications.BookingId` | NO ACTION | Optional link |
| Users | PasswordResetRequests | 1 : N | `PasswordResetRequests.UserId` | NO ACTION | The user who forgot their password |
| Users | PasswordResetRequests | 0..1 : N | `PasswordResetRequests.ResolvedByUserId` | NO ACTION | The admin who completed or rejected it |

Users, categories and locations are deactivated with `IsActive = 0`, never hard-deleted. Only two paths cascade. SQL Server rejects tables that can be reached by more than one cascade path (for example `Users → Bookings → Notifications` together with `Users → Notifications`), so every other relationship uses NO ACTION.

## 3. Table definitions

**Audit block** used by Users, Categories, Locations, Events and Bookings:
`CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()`, `CreatedBy int NULL`, `UpdatedAt datetime2 NULL`, `UpdatedBy int NULL`.
An EF Core `SaveChanges` interceptor fills these from the signed-in user's claims. The other tables have `CreatedAt` only.

### Roles
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| RoleId | int | No | **PK** (not identity) | Seeded: 1 Admin, 2 Organizer, 3 User |
| Name | nvarchar(50) | No | **UK** `UX_Roles_Name` | |
| Description | nvarchar(200) | Yes | | |

### Users
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| UserId | int | No | **PK**, identity | |
| FullName | nvarchar(100) | No | | |
| Email | nvarchar(256) | No | **UK** `UX_Users_Email` | Stored lower-case |
| PasswordHash | nvarchar(500) | No | | PBKDF2 hash with salt (ASP.NET `PasswordHasher`), never plain text |
| PhoneNumber | nvarchar(20) | Yes | | |
| RoleId | int | No | **FK** → Roles, default 3 | New sign-ups get the User role |
| IsActive | bit | No | default 1 | Login is blocked when 0 |
| LastLoginAt | datetime2 | Yes | | |
| *audit block* | | | | |

Check: `CK_Users_Email` `Email LIKE '%_@_%._%'`.

### RefreshTokens
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| RefreshTokenId | int | No | **PK**, identity | |
| UserId | int | No | **FK** → Users, IX | |
| TokenHash | nvarchar(128) | No | **UK** | SHA-256 of the token. The raw token is never stored |
| ExpiresAt | datetime2 | No | | For example 7 days |
| CreatedAt | datetime2 | No | default now | |
| RevokedAt | datetime2 | Yes | | Set on logout or rotation |
| ReplacedByTokenHash | nvarchar(128) | Yes | | Rotation chain, used to detect token reuse |

Check: `CK_RefreshTokens_Expiry` `ExpiresAt > CreatedAt`.

### Categories
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| CategoryId | int | No | **PK**, identity | |
| Name | nvarchar(100) | No | **UK** `UX_Categories_Name` | |
| Description | nvarchar(300) | Yes | | |
| IconName | nvarchar(50) | Yes | | Used by the category shortcut on the Home screen |
| IsActive | bit | No | default 1 | |
| *audit block* | | | | |

### Locations
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| LocationId | int | No | **PK**, identity | |
| City | nvarchar(100) | No | **UK** with VenueName, IX | Used by the city filter |
| VenueName | nvarchar(150) | No | **UK** `UX_Locations_City_Venue` | |
| Address | nvarchar(300) | No | | |
| State | nvarchar(100) | Yes | | |
| IsActive | bit | No | default 1 | |
| *audit block* | | | | |

### Events
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| EventId | int | No | **PK**, identity | |
| Title | nvarchar(200) | No | IX | Keyword search |
| Description | nvarchar(4000) | No | | |
| BannerImageUrl | nvarchar(500) | Yes | | |
| CategoryId | int | No | **FK** → Categories | |
| LocationId | int | No | **FK** → Locations | |
| OrganizerId | int | No | **FK** → Users | Owner of the event |
| StartDateTime | datetime2 | No | | UTC |
| EndDateTime | datetime2 | No | | UTC |
| Capacity | int | No | | |
| BookedSeats | int | No | default 0 | Seats held by confirmed bookings. Updated only inside the booking and cancel transactions |
| Fee | decimal(10,2) | No | default 0 | 0 means a free event |
| Status | tinyint | No | default 0 | `EventStatus` |
| IsFeatured | bit | No | default 0 | |
| CancellationReason | nvarchar(500) | Yes | | |
| CancelledAt | datetime2 | Yes | | |
| RowVersion | rowversion | No | concurrency token | Detects two people editing the same event at once |
| *audit block* | | | | |

Checks:
- `CK_Events_Dates`: `EndDateTime > StartDateTime`
- `CK_Events_Capacity`: `Capacity > 0`
- `CK_Events_BookedSeats`: `BookedSeats >= 0 AND BookedSeats <= Capacity`. **This is the last line of defence against overbooking.** It also stops an organizer from lowering capacity below the seats already booked.
- `CK_Events_Fee`: `Fee >= 0`
- `CK_Events_Status`: `Status IN (0,1,2)`

Indexes:
- `IX_Events_Status_Start (Status, StartDateTime)` for upcoming events
- `IX_Events_Category_Start (CategoryId, StartDateTime)`
- `IX_Events_Location_Start (LocationId, StartDateTime)`
- `IX_Events_Organizer (OrganizerId)`
- `IX_Events_Featured (StartDateTime) WHERE IsFeatured = 1`, a filtered index
- `IX_Events_Title (Title)`

**Available seats** = `Capacity - BookedSeats`. **Popularity** = `BookedSeats`.

### Bookings
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| BookingId | int | No | **PK**, identity | |
| BookingReference | nvarchar(20) | No | **UK** `UX_Bookings_Reference` | Format `EB-yyMMdd-XXXXXX` (6 random characters). Regenerated and retried if a collision occurs |
| UserId | int | No | **FK** → Users | Owner of the booking |
| EventId | int | No | **FK** → Events | |
| Status | tinyint | No | default 1 | `BookingStatus` |
| BookedAt | datetime2 | No | default now | |
| CancelledAt | datetime2 | Yes | | |
| CancelledByUserId | int | Yes | **FK** → Users | The owner or an admin |
| CancellationReason | nvarchar(500) | Yes | | |
| RowVersion | rowversion | No | concurrency token | Prevents two cancellations of the same booking |
| *audit block* | | | | |

Checks:
- `CK_Bookings_Status`: `Status IN (1,2)`
- `CK_Bookings_Cancel`: `(Status = 1 AND CancelledAt IS NULL) OR (Status = 2 AND CancelledAt IS NOT NULL)`

Indexes:
- `UX_Bookings_User_Event_Active (UserId, EventId) WHERE Status = 1`, a **filtered unique index** that allows only one active booking per user per event. The user can book the event again after cancelling.
- `IX_Bookings_User_Status (UserId, Status)` for My Bookings
- `IX_Bookings_Event_Status (EventId, Status)` for attendee lists and statistics

"Upcoming" and "Completed" are not stored. They come from the event dates: a confirmed booking is Upcoming while `EndDateTime > now` and Completed after that.

### BookingDetails
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| BookingDetailId | int | No | **PK**, identity | |
| BookingId | int | No | **FK** → Bookings, **UK** | Unique, so each booking has exactly one detail row (1 : 1) |
| SeatCount | int | No | | |
| UnitPrice | decimal(10,2) | No | | Copy of `Events.Fee` at booking time, so later fee changes don't alter past bookings |
| TotalAmount | decimal(12,2) | No | computed, `SeatCount * UnitPrice` PERSISTED | |
| CreatedAt | datetime2 | No | default now | |

Checks: `CK_BookingDetails_Seats` `SeatCount BETWEEN 1 AND 10`, `CK_BookingDetails_Price` `UnitPrice >= 0`.

> If ticket types (for example VIP and General) are added later, remove the unique index on `BookingId` so a booking can have several detail rows (1 : N).

### Notifications
| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| NotificationId | int | No | **PK**, identity | |
| UserId | int | No | **FK** → Users | The recipient |
| Type | tinyint | No | | `NotificationType` |
| Title | nvarchar(150) | No | | |
| Message | nvarchar(1000) | No | | |
| EventId | int | Yes | **FK** → Events | |
| BookingId | int | Yes | **FK** → Bookings | |
| IsRead | bit | No | default 0 | |
| ReadAt | datetime2 | Yes | | |
| CreatedAt | datetime2 | No | default now | |

Check: `CK_Notifications_Read` `(IsRead = 0 AND ReadAt IS NULL) OR (IsRead = 1 AND ReadAt IS NOT NULL)`.
Index: `IX_Notifications_User_Read (UserId, IsRead, CreatedAt DESC)` for the notification list and unread badge.

### PasswordResetRequests
Forgot-password requests. There is no email service, so an admin sets a temporary password and gives it to the user. The password itself is never stored here; only the user's `PasswordHash` changes.

| Column | Type | Null | Key / Default | Notes |
|---|---|---|---|---|
| PasswordResetRequestId | int | No | **PK**, identity | |
| UserId | int | No | **FK** → Users | Who forgot their password |
| Status | tinyint | No | | `PasswordResetStatus` |
| RequestedAt | datetime2 | No | default now | |
| ResolvedAt | datetime2 | Yes | | When an admin completed or rejected it |
| ResolvedByUserId | int | Yes | **FK** → Users | The admin |
| RowVersion | rowversion | No | | Two admins can't handle the same request at once |

Checks: `CK_PasswordResetRequests_Status` `Status IN (1, 2, 3)`; `CK_PasswordResetRequests_Resolved` pending rows have no `ResolvedAt`/`ResolvedByUserId`, completed and rejected rows have both.
Indexes: `UX_PasswordResetRequests_User_Pending (UserId) WHERE Status = 1`, one open request per user; `IX_PasswordResetRequests_Status_Requested (Status, RequestedAt DESC)` for the admin list.

## 4. Enums (stored as tinyint)

| Enum | Values |
|---|---|
| `EventStatus` | 0 Draft, 1 Published, 2 Cancelled. "Completed" is derived when `EndDateTime < now` |
| `BookingStatus` | 1 Confirmed, 2 Cancelled |
| `NotificationType` | 1 BookingConfirmed, 2 BookingCancelled, 3 EventUpdated, 4 EventCancelled, 5 PasswordResetRequested, 6 PasswordReset |
| `PasswordResetStatus` | 1 Pending, 2 Completed, 3 Rejected |
| `UserRole` | 1 Admin, 2 Organizer, 3 User (matches the seeded `Roles.RoleId`) |

## 5. How the constraints enforce the business rules

| Business rule | Enforced by |
|---|---|
| A booking can't exceed the remaining seats | Conditional `UPDATE … WHERE BookedSeats + @seats <= Capacity` inside the transaction, with `CK_Events_BookedSeats` as a backstop |
| Two people booking at the same moment can't overbook | The single conditional `UPDATE` locks the event row, so the second request sees the new count |
| Events that have started can't take bookings | `AND StartDateTime > SYSUTCDATETIME() AND Status = 1` in the same `UPDATE` |
| Booking references are unique | `UX_Bookings_Reference` |
| No duplicate active booking | `UX_Bookings_User_Event_Active` (filtered unique index) |
| A cancellation releases seats | One transaction sets the booking to Cancelled and runs `BookedSeats -= SeatCount` |
| Valid seat count | `CK_BookingDetails_Seats`, plus server-side validation |
| Organizer edits only their own events | `Events.OrganizerId` is checked in the business layer (admins bypass the check) |
| Owner or admin cancels | `Bookings.UserId` is checked in the business layer |

### Booking transaction (what the business layer runs)

```sql
BEGIN TRAN;
  UPDATE Events
     SET BookedSeats = BookedSeats + @Seats, UpdatedAt = SYSUTCDATETIME()
   WHERE EventId = @EventId
     AND Status = 1                          -- Published
     AND StartDateTime > SYSUTCDATETIME()    -- not started
     AND BookedSeats + @Seats <= Capacity;   -- enough seats
  -- 0 rows affected → ROLLBACK and return 409 "Not enough seats or event closed"

  INSERT Bookings (...);         -- UX_Bookings_User_Event_Active violation → ROLLBACK, 409 duplicate
  INSERT BookingDetails (...);
  INSERT Notifications (...);    -- Type = BookingConfirmed
COMMIT;
```

In EF Core this is `ExecuteUpdateAsync` followed by `SaveChangesAsync`, both inside `BeginTransactionAsync`.

## 6. Seed data

| Table | Rows |
|---|---|
| Roles | Admin, Organizer, User |
| Categories | Technology, Music, Sports, College Festival, Business Conference, Training |
| Locations | Hyderabad (HITEX Exhibition Centre, Shilpakala Vedika), Bengaluru (Bangalore International Exhibition Centre, Palace Grounds), Chennai (Chennai Trade Centre), Mumbai (NESCO Centre), Pune (Auto Cluster Exhibition Centre) |
| Users | One admin account, created at startup from configuration or user secrets. No password is hard-coded in the migration |
| Events | Optional demo events for development |

## 7. Optional table (not in scope yet)

**EventReviews**: `ReviewId PK`, `EventId FK`, `UserId FK`, `Rating tinyint CHECK 1–5`, `Comment nvarchar(1000)`, `CreatedAt`, unique `(EventId, UserId)`. A user can review an event only if they have a Completed booking for it.
