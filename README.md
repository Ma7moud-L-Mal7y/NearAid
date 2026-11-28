# NearAid

NearAid connects emergency bystanders with verified nearby medics. It consists of a **.NET MAUI Android** client, an **ASP.NET Core** backend API with **PostgreSQL + PostGIS**, **SignalR** + **Firebase Cloud Messaging (FCM)** for real-time alerts, and an **ASP.NET Core MVC Admin Panel** for medic verification.

> **Security rule:** Never commit secrets (`Platforms/Android/google-services.json`, FCM keys, database connection strings, or JWT signing keys). Use `dotnet user-secrets` or environment variables.

---

## Solution Structure

```text
NearAid/
├── NearAid.slnx            # Solution file (Api, Shared, Tests, MAUI client)
├── docker-compose.yml      # PostgreSQL 16 + PostGIS 3.4 container
├── NearAid/                # .NET MAUI Android client (net10.0-android)
│   ├── Views/              # XAML pages (Help, MedicView, SignIn, SignUp, Authentication, Profile, Status)
│   ├── ViewModels/         # MVVM CommunityToolkit ViewModels
│   ├── Services/           # Auth, Session (SecureStorage), Location, CheckIn, Navigation
│   ├── Platforms/Android/  # MainActivity, CheckInNotificationHelper, CheckInAlarmHelper, CheckInReceiver
│   └── Resources/Strings/  # EN/AR localization (AppResources.resx / AppResources.ar.resx)
├── NearAid.Api/            # ASP.NET Core Web API + MVC Admin Panel + SignalR Hub
│   ├── Controllers/        # AuthController, MedicController, LocationTestController
│   ├── Areas/Admin/        # Cookie-authenticated Admin panel (Medics queue, Document viewer, AuditLog)
│   ├── Hubs/               # AlertHub (/hubs/alert)
│   ├── Data/               # AppDbContext (Identity + PostGIS) & EF Core entities
│   ├── Services/           # JwtTokenService, DocumentStorageService, DbSeeder
│   └── Migrations/         # EF Core migrations (InitialCreate, AddIdentityAndFullSchema)
├── NearAid.Shared/         # Shared DTOs, role constants (AppRoles), enums (MedicLevel, VerificationStatus)
└── NearAid.Tests/          # xUnit tests (AuthControllerTests, VerificationWorkflowTests)
```

---

## Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/) with the `maui-android` workload (`dotnet workload install maui-android`)
* [Docker & Docker Compose](https://docs.docker.com/compose/) (for PostgreSQL + PostGIS)
* Android SDK / physical Android device (for running the MAUI client)
* Local `NearAid/Platforms/Android/google-services.json` (gitignored; required for FCM on Android)

---

## Getting Started

### 1. Start PostgreSQL + PostGIS

```bash
docker compose up -d
```

This starts `postgis/postgis:16-3.4` on port `5432` with database `nearaid`, user `nearaid`, password `nearaid_dev`.

### 2. Configure API Secrets (optional in Development)

In `Development`, `NearAid.Api` automatically applies EF Core migrations, seeds the `Requester`, `Medic`, and `Admin` roles, and creates a default admin account (`admin@nearaid.local` / `Admin123!`). To override defaults or configure production secrets:

```bash
cd NearAid.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=nearaid;Username=nearaid;Password=nearaid_dev"
dotnet user-secrets set "Jwt:Key" "your-32+-char-secret-signing-key"
```

### 3. Run the API & Admin Panel

```bash
dotnet run --project NearAid.Api/NearAid.Api.csproj
```

* **OpenAPI (Development):** `/openapi/v1.json`
* **Admin Panel:** `/Admin` (cookie login via `/Admin/Account/Login`)
* **SignalR Hub:** `/hubs/alert`

### 4. Build / Run the Android Client

```bash
dotnet build NearAid/NearAid.csproj -f net10.0-android
```

### 5. Run Unit Tests

```bash
dotnet test NearAid.Tests/NearAid.Tests.csproj
```

---

## Current Implementation Status

### Implemented
* **Backend Foundation & Admin Panel (`NearAid.Api`, `NearAid.Shared`, `NearAid.Tests`):**
  * ASP.NET Core Identity + JWT Bearer (`/api/*`) + Cookie auth (`/Admin/*`) + Rate limiting (`auth` & `upload` policies).
  * `AppDbContext` with PostGIS (`geography (point)` + GIST spatial index) and entities (`ApplicationUser`, `MedicProfile`, `MedicDocument`, `MedicLocation`, `DeviceToken`, `AdminAuditLog`).
  * `AuthController` (`/api/auth/register`, `/api/auth/login`, `/api/auth/me`) and `MedicController` (`/api/medic/documents`, `/api/medic/status`).
  * Admin Area (`MedicsController`, `AccountController`) for reviewing pending medics, viewing uploaded documents, approving with `MedicLevel`, rejecting with reason, and recording `AdminAuditLog`.
  * `NearAid.Tests` covering auth registration/login/roles and medic document upload/admin verification workflows.
* **Native Android Client (`NearAid`):**
  * MAUI Android project, EN/AR localization + RTL foundation, and all 8 core pages + ViewModels.
  * FCM initialization & `POST_NOTIFICATIONS` permission handling (`MainActivity`, `App.xaml.cs`).
  * `SessionService` (`SecureStorage`), `AuthService` (local validation + stubs), `LocationService` (`Permissions.LocationWhenInUse` + `Geolocation`), and `CheckInService` + Android `CheckInNotificationHelper` / `CheckInAlarmHelper` / `CheckInReceiver` (persistent **Update location** / **Dismiss** notification + hourly `AlarmManager`).
* **Real-time Spike:** `AlertHub` (`/hubs/alert`) with `Ping`, `JoinAlert`, `LeaveAlert`, and `UpdateAlertStatus`.

### Remaining / Next Steps
* Wire `AuthService` (`NearAid/Services/AuthService.cs`) to `POST /api/auth/register` and `POST /api/auth/login` using `NearAid.Shared.DTOs` (and align `SignUpPage` fields such as `Role` / `Phone` / `DateOfBirth`).
* Implement the availability endpoint (`POST /api/availability`, "available for current hour only") and connect `CheckInReceiver.HandleUpdate` to it.
* Implement device-token registration endpoint + `FcmSender` service + authenticated SignalR hub/client.
* Implement alert creation, expanding-radius PostGIS matching (`300 m` → `600 m` → `1 km`), first-accept-wins atomic update, cancel/false-alarm endpoints, and `Mapsui` map integration.
