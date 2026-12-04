# EventBooking — Architecture

Two applications that talk only over HTTPS:

- **EventBooking.Mobile**: a .NET MAUI app built with MVVM.
- **EventBooking.API**: an ASP.NET Core Web API split into layers (API → Business → Data → SQL Server).

The mobile app never touches the database. All data and all rules come through the API.

---

## 1. Mobile app: MVVM

```mermaid
flowchart TB
    V["Views (XAML pages and controls)"]
    CV["Converters and Behaviors"]
    VM["ViewModels (state, commands, validation)"]
    M["Models (DTOs and UI models)"]

    subgraph S["Services"]
        API["ApiClient (typed HttpClient)"]
        AUTH["AuthService"]
        TOK["TokenStore (SecureStorage)"]
        NAV["NavigationService (Shell)"]
        DLG["DialogService"]
        H["AuthHeaderHandler (attach JWT, refresh on 401)"]
    end

    CACHE[("SQLite cache (optional)")]
    BE[["EventBooking.API (HTTPS / JSON)"]]

    V -- "binding and commands" --> VM
    VM -- "PropertyChanged" --> V
    V --- CV
    VM --> M
    VM --> API
    VM --> AUTH
    VM --> NAV
    VM --> DLG
    AUTH --> TOK
    API --> H
    H --> TOK
    H --> BE
    VM -.-> CACHE
```

### Mobile folders

| Folder | Contents |
|---|---|
| `Views/` | `LoginPage`, `RegisterPage`, `HomePage`, `ExplorePage`, `EventDetailsPage`, `BookingPage`, `BookingConfirmationPage`, `MyBookingsPage`, `BookingDetailsPage`, `OrganizerDashboardPage`, `EventEditorPage`, `AttendeesPage`, `ProfilePage`, `NotificationsPage` |
| `ViewModels/` | One ViewModel per page, plus `BaseViewModel` (`IsBusy`, `ErrorMessage`, `IsEmpty`) |
| `Models/` | Request and response DTOs that match the API contract, plus UI-only models |
| `Services/` | `IApiClient`, `IAuthService`, `ITokenStore`, `INavigationService`, `IDialogService`, `IEventService`, `IBookingService`, `INotificationService`, `AuthHeaderHandler` |
| `Converters/` | `BoolToVisibility`, `StatusToColor`, `DateToDisplay`, `InverseBool` |
| `Data/` | Optional SQLite cache |
| `Resources/` | Styles, colors, fonts, images |

---

## 2. Backend: layers

```mermaid
flowchart TB
    CL["MAUI app / Swagger / Postman"]

    subgraph APIL["EventBooking.API"]
        MW["Middleware: exception handling, JWT authentication, authorization"]
        CT["Controllers: Auth, Events, Bookings, Organizer, Admin, Notifications, Lookups"]
    end

    subgraph BL["EventBooking.Business"]
        IF["Interfaces: IAuthService, IEventService, IBookingService"]
        SV["Services: business rules, transactions, mapping"]
    end

    subgraph DL["EventBooking.Data"]
        RP["Repositories and Unit of Work"]
        CX["AppDbContext, configurations, migrations, seed"]
    end

    DB[("SQL Server")]
    MD["EventBooking.Models: Entities, DTOs, Enums"]

    CL -- "HTTPS + Bearer JWT" --> MW
    MW --> CT
    CT --> IF
    IF --> SV
    SV --> RP
    RP --> CX
    CX --> DB
    MD -.-> CT
    MD -.-> SV
    MD -.-> RP
```

### Project references (allowed dependencies)

| Project | May reference |
|---|---|
| EventBooking.API | Business, Models. It also references Data, but only in `Program.cs` to register services with DI. |
| EventBooking.Business | Data, Models |
| EventBooking.Data | Models |
| EventBooking.Models | Nothing |
| EventBooking.Mobile | No backend project. It talks to the API over HTTP only. |
| EventBooking.Tests | Business, Data, Models, and the mobile ViewModels and Services |

---

## 3. Responsibilities

### Mobile

| Layer | Responsible for | Must not |
|---|---|---|
| **View** (XAML) | Layout, styling, data bindings, page states (loading, empty, error, content), passing user actions to commands | Hold business logic in code-behind, call the API, or format and validate data by hand |
| **ViewModel** | Screen state (`ObservableProperty`), `RelayCommand` actions, input validation, loading/empty/error flags, calling services, starting navigation | Reference XAML controls, use `HttpClient` directly, or decide seat availability (the backend owns that) |
| **Model** | DTOs that match the API contract, and UI-only models | Contain logic or database entities |
| **Service** | HTTP calls, JSON mapping, turning API errors into readable messages, JWT storage in SecureStorage, token refresh on 401, logout on refresh failure, navigation, dialogs | Hold screen state or hard-code URLs and secrets (the base URL comes from configuration) |
| **Data** (optional) | Offline cache of events in SQLite | Act as the source of truth for bookings or seats |

### Backend

| Layer | Responsible for | Must not |
|---|---|---|
| **API** (Controllers and middleware) | Routing, `[Authorize(Roles=…)]`, model-binding validation, reading user ID and role from claims, calling one business service per action, HTTP status codes, `ProblemDetails` errors, Swagger, global exception handling and logging | Contain business rules, use `DbContext` directly, or return entities |
| **Business** (Services) | All business rules: seat availability, start-time checks, duplicate prevention, cancellation policy, organizer ownership, booking reference generation, transactions, notification creation, entity ↔ DTO mapping | Know about HTTP or depend on controllers |
| **Data** (EF Core) | `AppDbContext`, Fluent configurations, constraints, indexes, unique keys, concurrency tokens, migrations, seed data, repository queries (filter, sort, paging) | Contain business decisions |
| **Models** | Entities, request/response DTOs, enums (`BookingStatus`, `EventStatus`, `UserRole`) | Depend on any other project |
| **Database** (SQL Server) | Primary keys, foreign keys, unique constraints (booking reference, email), check constraints (capacity > 0, seats > 0), indexes for searching and filtering | — |

---

## 4. End-to-end flow: booking seats

```mermaid
sequenceDiagram
    actor U as User
    participant V as BookingPage
    participant VM as BookingViewModel
    participant S as BookingService (mobile)
    participant C as BookingsController
    participant B as BookingService (business)
    participant R as Data layer
    participant DB as SQL Server

    U->>V: Tap "Confirm booking"
    V->>VM: ConfirmBookingCommand
    VM->>VM: Validate seat count, set IsBusy
    VM->>S: CreateBookingAsync(eventId, seats)
    S->>C: POST /api/v1/bookings with Bearer JWT
    C->>B: CreateAsync(userId from claims, request)
    B->>R: Begin transaction
    R->>DB: Conditional UPDATE of BookedSeats (locks the event row)
    alt Seats available, event not started, no duplicate
        B->>R: Insert Booking, BookingDetail, Notification
        R->>DB: Commit
        C-->>S: 201 Created with booking reference
        S-->>VM: BookingDto
        VM->>V: Navigate to confirmation page
    else A rule fails
        R->>DB: Roll back
        C-->>S: 400 or 409 ProblemDetails
        S-->>VM: Readable error message
        VM->>V: Show error state
    end
```

## 5. What happens on every request

1. **Authentication**: login returns a short-lived access token (about 15 minutes) and a refresh token that is stored in the database, rotated on each use and can be revoked. The mobile `AuthHeaderHandler` attaches the access token. On a 401 it calls `/auth/refresh` once and retries the request. If the refresh fails, it clears SecureStorage and sends the user to the login page.
2. **Authorization**: the controller attribute checks the role. The business service checks ownership (booking owner, or organizer of the event). Admin passes both checks.
3. **Validation**: the server always validates, using DataAnnotations or FluentValidation plus the business rules. Mobile-side validation only improves the user experience.
4. **Errors**: one middleware catches every exception, logs it with a trace ID and returns `ProblemDetails` with a safe message. The mobile app shows that message.
5. **Configuration**: the connection string and JWT key come from user secrets or environment variables, never from source control. The mobile app reads the API base URL from `appsettings` per platform (the Android emulator uses `10.0.2.2`).
