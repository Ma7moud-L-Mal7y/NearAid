<div align="center">

<!-- Crimson Hero Banner via Shields / Clean Typography -->
# 🚑 NearAid

### **Every Second Counts. Verified Help, Minutes Closer.**

**NearAid** is a real-time emergency response platform that bridges the critical gap before an ambulance arrives—connecting bystanders in medical emergencies with **verified, nearby medics** through spatial dispatch, instant push alerts, and live turn-by-turn routing.

<p align="center">
  <img src="https://img.shields.io/badge/.NET_MAUI-10.0_Android-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET MAUI 10" />
  <img src="https://img.shields.io/badge/ASP.NET_Core-11.0_Web_API-0F172A?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core 11" />
  <img src="https://img.shields.io/badge/PostgreSQL_+_PostGIS-16--3.4-336791?style=for-the-badge&logo=postgresql&logoColor=white" alt="PostgreSQL + PostGIS" />
  <img src="https://img.shields.io/badge/SignalR_+_FCM-Real--Time_Alerts-C81E32?style=for-the-badge&logo=firebase&logoColor=white" alt="SignalR and FCM" />
  <img src="https://img.shields.io/badge/Localization-EN_%7C_AR_(RTL)-15803D?style=for-the-badge" alt="English and Arabic RTL" />
</p>

<p align="center">
  <a href="#-how-it-works">How It Works</a> •
  <a href="#-key-features">Key Features</a> •
  <a href="#-architecture">Architecture</a> •
  <a href="#-quick-start">Quick Start</a> •
  <a href="#-api-overview">API Overview</a> •
  <a href="#-contributors">Contributors</a>
</p>

> **Medical Disclaimer:** NearAid is designed to **assist** bystanders while official emergency services are on the way—it is **not** a replacement for an ambulance or hospital care. Always call your local emergency number first.

</div>

---

## 💡 Why NearAid?

In cardiac arrest, severe bleeding, choking, or acute trauma, the minutes between a call and an ambulance's arrival decide outcomes. Meanwhile, trained doctors, nurses, and EMTs are often **just blocks away**—completely unaware someone nearby needs help.

| For Bystanders & Patients | For Verified Medics | For Platform Administrators |
| :--- | :--- | :--- |
| **Call-first, panic-free UX** with one-tap official emergency dialing before requesting nearby aid | **Hourly opt-in availability** so you're only alerted when you choose to be on standby | **Credential verification portal** with document review, tier assignment, and audit trail |
| **Expanding-radius search** automatically widens until a responder is reached | **Glanceable incoming alerts** with distance, audio/haptic feedback, and quick accept/decline | **Immutable audit log** tracking every approval, rejection, and medic level change |
| **Privacy by design** — alert locations are wiped once an incident closes or is cancelled | **Embedded in-app routing** with distinct walking & driving paths—even offline | **Role-based security** separating public API JWTs from cookie-authenticated Admin access |

---

## ⚡ How It Works

```mermaid
flowchart LR
    A["Call Official\nEmergency Services"] --> B["Create Alert\n(GPS Captured)"]
    B --> C{"PostGIS Expanding\nSpatial Search"}
    C -->|"Step 1 (0s)"| R1["300 m Radius"]
    C -->|"Step 2 (+15s)"| R2["600 m Radius"]
    C -->|"Step 3 (+30s)"| R3["1,000 m Radius"]
    R1 & R2 & R3 --> D["Dual-Channel Dispatch\n(SignalR + FCM)"]
    D --> E["First-Accept-Wins\nAtomic Lock"]
    E --> F["Live Map & OSRM\nFoot / Car Routing"]
    F --> G["Arrived → Closed\nLocation Deleted"]
```

---

## 🚀 Key Features

### 📱 Mobile Client (`NearAid` — .NET MAUI Android)
- **Call-First Emergency Flow** — Guides requesters through contacting official emergency services (configurable per country; default `123`) and consent before broadcasting an alert.
- **Embedded Live Map & Smart Routing** — Powered by **Mapsui + OpenStreetMap** with distinct **foot and car OSRM routes**, one-way street snap-loop protection, and an automatic straight-line Haversine fallback when offline.
- **Glanceable Medic Alert Screen** — High-contrast emergency UI engineered for stress, complete with **sound & vibration feedback**, countdown cues, and one-tap **Accept / Decline / En Route / Arrived / Complete** transitions.
- **Hourly Background Check-Ins** — Persistent Android notification (**Update location / Dismiss**) backed by `AlarmManager` and `BootReceiver` keeps medic availability accurate to the current hour.
- **Bilingual EN / AR (Full RTL)** — Complete English and Arabic resource localization with right-to-left layout support.
- **Light & Dark Themes** — Emergency-grade crimson design system (`#C81E32`) tuned for both daylight legibility and low-light night shifts.
- **Flexible Server Configuration** — Runtime **Server URL** override in Settings supports local LAN testing, cloud deployments, or temporary HTTPS tunnels without rebuilding.
- **In-App Mock Mode** — Single toggle (`ApiConfig.UseMockAlerts`) enables full UI demos and UX testing without a running backend.

### ⚙️ Real-Time Backend (`NearAid.Api` — ASP.NET Core 11)
- **PostGIS Spatial Matching** — `geography(point)` storage with GIST spatial indexing filters only approved, available medics whose location is fresh within the last hour.
- **Timed Radius Expansion Service** — `AlertSearchBackgroundService` automatically widens active alerts from **300 m → 600 m → 1,000 m**.
- **Atomic First-Accept-Wins** — Prevents double-dispatch when multiple medics tap Accept simultaneously.
- **Dual-Channel Notifications** — Instant delivery over **SignalR (`/hubs/alert`)** with **Firebase Cloud Messaging (FCM)** fallback for backgrounded/locked devices.
- **Interactive API Docs** — Built-in OpenAPI specification paired with **Scalar** API explorer in Development.

### 🛡️ Verification & Admin Portal (`Areas/Admin`)
- Dedicated **cookie-authenticated MVC dashboard** at `/Admin` for reviewing pending medic applications.
- Inspect uploaded credentials, approve medics with a verified **`MedicLevel`**, reject with written feedback, and review every action inside the **`AdminAuditLog`**.

### 🔐 Security & Privacy
- **ASP.NET Core Identity** with **JWT Bearer** authentication for `/api/*` and isolated **Cookie authentication** for `/Admin/*`.
- **Rate Limiting** policies protecting authentication and document upload endpoints.
- **Secure Client Storage** — Auth tokens are stored in platform `SecureStorage`.
- **Automatic Location Deletion** — Incident coordinates are scrubbed upon completion, cancellation, or false-alarm reporting.
- **No Committed Secrets** — Firebase configs (`google-services.json`), signing keys, and production connection strings stay out of source control via `dotnet user-secrets` and environment variables.

---

## 🏗️ Architecture

```text
NearAid/
├── NearAid.slnx                  # Solution (Client, API, Shared, Tests)
├── docker-compose.yml            # PostgreSQL 16 + PostGIS 3.4 container
├── NearAid/                      # .NET MAUI Android client (net10.0-android)
│   ├── Views/                    # Emergency, Medic, Auth, Profile, Settings & Schedule screens
│   ├── ViewModels/               # CommunityToolkit.Mvvm state & commands
│   ├── Services/                 # API client, SignalR, OSRM routing, MapHelper, Session, Theme, i18n
│   ├── Platforms/Android/        # FCM, Check-In & Alert notification helpers, AlarmManager, BootReceiver
│   └── Resources/                # Strings (EN/AR), Styles (Light/Dark), Fonts, Icons
├── NearAid.Api/                  # ASP.NET Core Web API + MVC Admin + SignalR (net11.0)
│   ├── Controllers/              # Auth, Alerts, Availability, DeviceToken, Medic
│   ├── Areas/Admin/              # Medic verification queue, document viewer & AuditLog
│   ├── Hubs/                     # SignalR AlertHub (/hubs/alert)
│   ├── Data/                     # AppDbContext (Identity + PostGIS) & domain entities
│   ├── Services/                 # Matching, AlertLifecycle, Background expander, FCM, JWT, Seeder
│   └── Migrations/               # EF Core PostgreSQL/PostGIS migrations
├── NearAid.Shared/               # Shared DTOs, role constants, enums & alert contracts (net8.0)
├── NearAid.Tests/                # xUnit test suite (8 test classes covering core workflows)
└── docs/                         # Audit logs, milestone plans & HCI evaluation artifacts
```

---

## 🚦 Quick Start

### Prerequisites
- **[.NET 10 SDK](https://dotnet.microsoft.com/)** with `maui-android` workload (`dotnet workload install maui-android`) & **.NET 11 SDK** for `NearAid.Api` / `NearAid.Tests`
- **[Docker & Docker Compose](https://docs.docker.com/compose/)**
- **Android SDK** or a physical Android device
- Optional: local `NearAid/Platforms/Android/google-services.json` (gitignored) for FCM push notifications

### 1. Start PostgreSQL + PostGIS
```bash
docker compose up -d
```
Launches `postgis/postgis:16-3.4` on port `5432` with database `nearaid` (local dev credentials defined in `docker-compose.yml`).

### 2. Configure Secrets *(recommended for anything beyond local dev)*
```bash
cd NearAid.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=nearaid;Username=nearaid;Password=nearaid_dev"
dotnet user-secrets set "Jwt:Key" "replace-with-a-secure-32-plus-character-signing-key"
```
> In `Development`, `NearAid.Api` automatically runs EF Core migrations, seeds the `Requester`, `Medic`, and `Admin` roles, and creates a default local dev admin account (`admin@nearaid.local` / `Admin123!`).

### 3. Run the Backend & Admin Portal
```bash
dotnet run --project NearAid.Api/NearAid.Api.csproj
```
- **API Base (HTTP):** `http://localhost:5187`
- **OpenAPI Spec (Dev):** `/openapi/v1.json`
- **Admin Portal:** `/Admin`
- **SignalR Hub:** `/hubs/alert`

### 4. Build & Deploy the Android App
```bash
dotnet build NearAid/NearAid.csproj -f net10.0-android
```
> Configure `ApiConfig.PublicBaseUrl` in `NearAid/Services/ApiConfig.cs` or set a custom URL directly inside the app under **Settings → Server URL**.

### 5. Run the Automated Test Suite
```bash
dotnet test NearAid.Tests/NearAid.Tests.csproj
```
Covers authentication, medic verification workflows, Haversine & PostGIS matching logic, alert lifecycle transitions, concurrency & first-accept-wins timing, device tokens, SignalR delivery, and the in-app mock service.

---

## 📡 API Overview

| Group | Endpoint | Role | Purpose |
| :--- | :--- | :--- | :--- |
| **Auth** | `POST /api/auth/register` • `POST /api/auth/login` • `GET /api/auth/me` | Public / Auth | Registration, JWT login, current profile |
| **Medic** | `POST /api/medic/documents` • `GET /api/medic/status` | Medic | Upload verification docs & check approval status |
| **Availability** | `POST /api/availability` | Medic | Toggle hourly availability & refresh GPS point |
| **Devices** | `POST /api/device-token` • `DELETE /api/device-token` | Auth | Register or remove FCM push token |
| **Alerts** | `POST /api/alerts` | Requester | Trigger emergency alert (starts at 300 m) |
| **Alerts** | `GET /api/alerts/{id}` • `POST /api/alerts/{id}/expand` | Auth | Inspect alert or manually widen search radius |
| **Alerts** | `GET /api/alerts/incoming` • `POST /api/alerts/{id}/accept` • `decline` | Medic | View nearby alerts & atomically accept or decline |
| **Alerts** | `POST /api/alerts/{id}/en-route` • `arrived` • `complete` | Medic / Auth | Progress response status & wipe location on close |
| **Alerts** | `POST /api/alerts/{id}/cancel` • `false-alarm` | Requester | Cancel incident & delete stored coordinates |
| **Realtime** | `WS /hubs/alert` | Auth | Live alert broadcasts & status updates |
| **Admin** | `GET /Admin` | Admin | Verification queue, document viewer & audit log |

---

## 📄 License & Legal

Copyright © 2026 **NearAid Contributors**. All rights reserved.

This repository is published for **portfolio review, academic evaluation, and community reference**. Copying, redistribution, sublicensing, or commercial/non-commercial use requires prior written permission from the copyright holders. See [LICENSE](LICENSE) for full terms, emergency disclaimers, and liability limitations.

---

## 👥 Contributors

<div align="center">

<table>
  <tr>
    <td align="center" width="200">
      <a href="https://github.com/Ma7moud-L-Mal7y">
        <img src="https://github.com/Ma7moud-L-Mal7y.png?size=120" width="96" height="96" alt="Mahmoud Elmalhy" style="border-radius: 50%;" /><br />
        <sub><b>Mahmoud Elmalhy</b></sub>
      </a><br />
      <sub>Software & Engineering</sub><br />
      <a href="https://github.com/Ma7moud-L-Mal7y">
        <img src="https://img.shields.io/badge/GitHub-Ma7moud--L--Mal7y-181717?style=flat-square&logo=github" alt="Mahmoud GitHub" />
      </a>
    </td>
    <td align="center" width="200">
      <a href="https://github.com/abdelrahman881">
        <img src="https://github.com/abdelrahman881.png?size=120" width="96" height="96" alt="Abdelrahman Ahmed" style="border-radius: 50%;" /><br />
        <sub><b>Abdelrahman Ahmed</b></sub>
      </a><br />
      <sub>Software & Engineering</sub><br />
      <a href="https://github.com/abdelrahman881">
        <img src="https://img.shields.io/badge/GitHub-abdelrahman881-181717?style=flat-square&logo=github" alt="Abdelrahman GitHub" />
      </a>
    </td>
    <td align="center" width="200">
      <img src="https://ui-avatars.com/api/?name=Amr+Alnahrawy&size=120&background=C81E32&color=fff&rounded=true&bold=true" width="96" height="96" alt="Amr Sherif Alnahrawy" /><br />
      <sub><b>Amr Sherif Alnahrawy</b></sub><br />
      <sub>Software & Engineering</sub><br />
      <img src="https://img.shields.io/badge/GitHub-AmrElnahrawy-64748B?style=flat-square&logo=github" alt="Amr GitHub" />
    </td>
    <td align="center" width="200">
      <img src="https://ui-avatars.com/api/?name=Mostafa+Elmalhy&size=120&background=1E293B&color=fff&rounded=true&bold=true" width="96" height="96" alt="Mostafa Mohamed Elmalhy" /><br />
      <sub><b>Mostafa Elmalhy</b></sub><br />
      <sub>Graphic Design & Concept</sub><br />
      <img src="https://img.shields.io/badge/GitHub-elmalhymostafa-glitch-64748B?style=flat-square&logo=github" alt="Mostafa GitHub" />
    </td>
  </tr>
</table>

<sub>Made with purpose to help save lives when minutes matter most.</sub>

</div>
