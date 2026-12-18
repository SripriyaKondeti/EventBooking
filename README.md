# EventBooking

An event booking system with three parts:
- An ASP.NET Core REST API backed by SQL Server.
- A .NET MAUI mobile app for Android, iOS, Windows and Mac Catalyst.
- Three roles: User, Organizer and Admin.

| Folder | What it is |
|---|---|
| `EventBooking.API` | REST API: controllers, JWT auth, Swagger, error handling |
| `EventBooking.Business` | Business rules: booking, cancellation, organizer ownership, notifications |
| `EventBooking.Data` | EF Core `AppDbContext`, configurations, migrations, repositories |
| `EventBooking.Models` | Entities, DTOs, enums |
| `EventBooking.Mobile` | MAUI app (MVVM, CommunityToolkit.Mvvm) |
| `EventBooking.Tests` | xUnit tests: business, API integration and mobile ViewModels and services |
| `docs/` | Architecture, database/ERD, API reference, SQL script, Postman collection |

## Prerequisites

- .NET SDK 10.0.400 or later. `global.json` pins the version and rolls forward to the latest feature band.
- SQL Server: LocalDB, Express or Developer. The default connection string uses `localhost`; for a named instance such as `localhost\SQLEXPRESS`, see [Using a different SQL Server instance](#using-a-different-sql-server-instance).
- `sqlcmd`, if you create the database from the SQL script on the command line. It comes with SQL Server and SSMS.
- MAUI workloads, needed for the mobile app only:
  ```
  dotnet workload install maui
  ```
- Platform tooling for each mobile target:
  - **Android:** the Android SDK and an emulator.
  - **Windows:** the Windows 10/11 SDK.
  - **iOS and Mac Catalyst:** a Mac with Xcode.
- Optional: Postman, or Newman (`npm i -g newman`) to run the API collection from the command line.

## Configuration

### API

No secrets are stored in the repository. Set them once with user secrets:

```bash
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>" --project EventBooking.API
dotnet user-secrets set "AdminAccount:Password" "<at least 12 characters>" --project EventBooking.API
```

| Setting | Where | Default |
|---|---|---|
| `ConnectionStrings:EventBookingDb` | `appsettings.json` | `Server=localhost;Database=EventBookingDb;Trusted_Connection=True;...` |
| `Jwt:SigningKey` | user secrets / env `Jwt__SigningKey` | none (required) |
| `Jwt:AccessTokenMinutes` and refresh token lifetime | `appsettings.json` | 15 min access, 7 days refresh |
| `AdminAccount:Email` / `AdminAccount:Password` | `appsettings.json` / user secrets | `admin@eventbooking.local` / none |
| `Uploads:Path` | `appsettings.json` / env `Uploads__Path` | `uploads` (git-ignored) |

Create the database first (see Setup step 1); the migrations also seed the categories and locations. On start, the API creates the admin account if none exists yet.

#### Using a different SQL Server instance

The default connection string only works when SQL Server is the default instance. To check which instance you have, run this in PowerShell:

```powershell
Get-Service *SQL*
```

| Service name | Server name to use |
|---|---|
| `MSSQLSERVER` | `localhost` (the default works, nothing to change) |
| `MSSQL$SQLEXPRESS` | `localhost\SQLEXPRESS` |
| `MSSQL$<NAME>` | `localhost\<NAME>` |
| LocalDB | `(localdb)\MSSQLLocalDB` |

For anything other than `localhost`, override the connection string in user secrets instead of editing `appsettings.json`:

```bash
dotnet user-secrets set "ConnectionStrings:EventBookingDb" "Server=localhost\SQLEXPRESS;Database=EventBookingDb;Trusted_Connection=True;TrustServerCertificate=True" --project EventBooking.API
```

If you sign in to SQL Server with a SQL login instead of Windows authentication, replace `Trusted_Connection=True` with `User Id=<login>;Password=<password>`.

### Mobile app

The API address is read from [EventBooking.Mobile/appsettings.json](EventBooking.Mobile/appsettings.json), which is embedded in the app:

```json
{ "Api": { "BaseUrl": "http://localhost:5087/api/v1/",
           "AndroidBaseUrl": "http://10.0.2.2:5087/api/v1/",
           "TimeoutSeconds": 30 } }
```

- The Android emulator reaches your PC through `10.0.2.2`, so Android uses `AndroidBaseUrl`.
- Cleartext HTTP is allowed only for `10.0.2.2`, `localhost` and `127.0.0.1`. On Android this is set in `network_security_config.xml`; on iOS and Mac Catalyst it is `NSAllowsLocalNetworking`.
- Real devices and production need an HTTPS URL.
- On desktop (Windows and Mac Catalyst), the environment variable `EVENTBOOKING_API_BASEURL` overrides both URLs without a rebuild.
- Tokens are kept in the platform SecureStorage, never in plain preferences.

## Setup and run

```bash
# 1. Database (once, and again after pulling new migrations). Use either:
dotnet tool install --global dotnet-ef   # if not installed
dotnet ef database update --project EventBooking.Data --startup-project EventBooking.API
# or run docs/database/EventBookingDb.sql in SSMS (idempotent script)
# or with sqlcmd (replace localhost\SQLEXPRESS with your server name):
sqlcmd -S "localhost\SQLEXPRESS" -E -Q "CREATE DATABASE EventBookingDb"
sqlcmd -S "localhost\SQLEXPRESS" -E -I -b -d EventBookingDb -i docs/database/EventBookingDb.sql
#   -I is required: the script needs QUOTED_IDENTIFIER on (without it you get error 1934)

# 2. API
dotnet run --project EventBooking.API --launch-profile http
#   API:     http://localhost:5087/api/v1
#   Swagger: http://localhost:5087/swagger

# 3. Mobile app (with the API running)
# Windows: build first (-t:Run alone would start the previous build), then start the exe
dotnet build EventBooking.Mobile -f net10.0-windows10.0.19041.0
EventBooking.Mobile/bin/Debug/net10.0-windows10.0.19041.0/win-x64/EventBooking.Mobile.exe

dotnet build EventBooking.Mobile -t:Run -f net10.0-android               # Android emulator
```

You can also open `EventBookingApp.slnx` in Visual Studio, set **EventBooking.API** and **EventBooking.Mobile** as startup projects, and press F5.

### Accounts

| Role | How to get one |
|---|---|
| Admin | `admin@eventbooking.local` with the password from user secrets |
| User | Register in the app or with `POST /auth/register` |
| Organizer | Register, then an admin changes the role (Admin tab, Users, Make Organizer) |

Each role has its own Home after signing in: users see events and their bookings, organizers their event dashboard, admins the admin dashboard. Only User accounts book seats.

Forgot password: **Forgot password?** on the login page sends a request to the admins. An admin opens **Admin > Password resets**, chooses **Reset** and gives the temporary password it shows to the user.

### Setting up on another PC

Nothing machine-specific is in the repository, so each PC needs its own setup:

1. Clone the repository and install the [prerequisites](#prerequisites).
2. Find your SQL Server instance and, if it is not `localhost`, set the connection string ([Using a different SQL Server instance](#using-a-different-sql-server-instance)).
3. Set `Jwt:SigningKey` and `AdminAccount:Password` in user secrets ([Configuration](#api)).
4. Create the database (Setup step 1).
5. Start the API, then the app (Setup steps 2 and 3).

User secrets and the database stay on the PC where you created them. On a new PC:
- The admin password is whatever you set in that PC's user secrets.
- Registered users, organizers, events and bookings from another PC are not there; register them again or copy the database.

## Tests

```bash
dotnet test EventBooking.Tests                                              # everything
dotnet test EventBooking.Tests --filter "FullyQualifiedName~Tests.Mobile"   # mobile only
```

The integration and API tests need SQL Server: each run creates a throwaway `EventBookingTests_<guid>` database on `localhost` and drops it afterwards. To use another server, set `EVENTBOOKING_TEST_SQL` to a connection string without a database name. To skip those tests, run `dotnet test --filter "Category!=Integration"`.

The Postman collection creates users, events, categories and venues, so it runs against its own database, `EventBookingDb_Postman`. The `postman` launch profile starts the API on port 5097 with that database, and the collection points to that port by default. Your `EventBookingDb` data is not touched.

```bash
# Once (and again after pulling new migrations): create the Postman database
sqlcmd -S "localhost" -E -Q "CREATE DATABASE EventBookingDb_Postman"   # first time only
sqlcmd -S "localhost" -E -I -b -d EventBookingDb_Postman -i docs/database/EventBookingDb.sql

# Start the API for Postman (it can run next to the normal API on port 5087)
dotnet run --project EventBooking.API --launch-profile postman
```

If SQL Server is not on `localhost`, change the server name in these commands and in the `postman` profile in `EventBooking.API/Properties/launchSettings.json` (the profile overrides user secrets). If the normal API is already running and the build reports locked files, add `--no-build`.

Set the collection variable `adminPassword` to `AdminAccount:Password` from user secrets (it is empty in the repository), or pass it to Newman:

```bash
newman run docs/postman/EventBooking.postman_collection.json --env-var "adminPassword=<password>"
```

Results are recorded in [docs/TEST_RESULTS.md](docs/TEST_RESULTS.md).

## Documentation

- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): layers, MVVM structure and flow diagrams
- [docs/DATABASE.md](docs/DATABASE.md): ERD, tables and constraints
- [docs/API.md](docs/API.md): every endpoint, its roles, status codes and examples (Swagger has the live version)
- [docs/database/EventBookingDb.sql](docs/database/EventBookingDb.sql): SQL script generated from the migrations
- [docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md): known issues and future enhancements
- [docs/screenshots/](docs/screenshots/): mobile screens
