# NearAid: Team Task Checklist

> **Working document, not the final README.** It lists what is done and what is left, in the order we should do it. Tick a box (`- [x]`) in the same PR that finishes the task. The final README (setup, run, contribute) replaces this at the end.

NearAid connects emergency bystanders with verified nearby medics. Android (.NET MAUI) client + ASP.NET Core API + PostgreSQL/PostGIS + SignalR + FCM + web admin panel.

**Owner tags:** `[A]` `[B]` `[C]` = team member. Tags follow the technical-track rotation in the module breakdown. `[All]` = everyone.
**Rule:** never commit secrets (`google-services.json`, FCM keys, DB connection strings, JWT keys). Use user-secrets or environment variables.

---

## Target structure

```
NearAid/                  <- repo root
├── NearAid.slnx
├── docker-compose.yml    (PostgreSQL + PostGIS)
├── docs/                 (api-contract, hci, report, research)
├── NearAid/              MAUI Android client: Models, Views, ViewModels, Services, Data, Platforms/Android
├── NearAid.Api/          Controllers + Hubs + Areas/Admin -> Services -> Data (EF Core)
├── NearAid.Shared/       DTOs, enums, SignalR event names
└── NearAid.Tests/
```

Dependencies point **downward only**: Views -> ViewModels -> Services -> Data (client), Controllers/Hubs -> Services -> Data (API). Add folders when their first file exists, not before.

---

## Step 0: Already done

- [x] Proposal submitted
- [x] GitHub repo created
- [x] MAUI Android project created (`NearAid/`)
- [x] `NearAid.Api` project created
- [x] `docker-compose.yml` exists
- [x] `HelpPage`, `MedicViewPage`, `SignUpPage`, `SignInPage`, `AuthenticationPage`, `ProfilePage` created
- [x] Research: availability models, Android background-execution limits
- [x] Personas, requirements, sketches (check-in, availability states, settings)
- [x] Hourly notification spike on a real device
- [x] `[C]` SignalR hello-world hub (`NearAid.Api/Hubs/AlertHub.cs` mapped at `/hubs/alert`)
- [x] `[C]` Status screen sketches & ViewModels (`RequesterStatusPage`, `MedicStatusPage`) + DI & navigation wiring
- [x] `[C]` Firebase/FCM Android setup (`Plugin.Firebase.CloudMessaging`, notification channel/permissions, FCM device token logging)

## Step 1: Repo setup

- [x] `[B]` Move `Views/` into the MAUI project: `git mv Views NearAid/Views`, fix namespace to `NearAid.Views`
- [ ] `[B]` Delete default `MainPage`, make `HelpPage` the first `TabBar` item in `AppShell.xaml`
- [x] `[B]` One root `.gitignore`, run `git status` and confirm no `bin/`, `obj/`, `.vs/`
- [ ] `[B]` Create `NearAid.Shared` and `NearAid.Tests`, add to `NearAid.slnx`, add project references
- [ ] `[B]` Add `README.md` (this file), PR template, and `docs/` folders
- [ ] `[B]` Protect `main` (PRs only), agree branch naming (`a/...`, `b/...`, `c/...`)
- [ ] `[B]` GitHub Issues/Project board: one issue per task below, labelled A/B/C
- [ ] `[All]` Everyone clones, builds, and runs the client on a real Android device

## Step 2: Agree contracts before coding

- [ ] `[All]` Write `docs/api-contract/availability.md` (endpoint, payload, auth, "available for current hour only")
- [ ] `[All]` Write `docs/api-contract/signalr-events.md` (event names, payloads)
- [ ] `[All]` Write `docs/api-contract/fcm-payloads.md`
- [ ] `[All]` Resolve the open question with the instructor: Android-only MAUI + web admin, or something else (the proposal says "web-based" in places)

## Step 3: Backend foundation

- [ ] `[C]` `docker compose up` gives a working PostgreSQL + PostGIS
- [x] `[C]` Add EF Core, Npgsql, NetTopologySuite packages to `NearAid.Api`
- [ ] `[C]` `AppDbContext` + entities (user, medic profile, document, device token, medic location)
- [x] `[C]` First migration applied on a clean database (`20261113165451_InitialCreate`)
- [ ] `[C]` ASP.NET Core Identity + roles: requester / medic / admin
- [ ] `[C]` Register and login endpoints, token sessions, hashed passwords
- [ ] `[C]` Secrets moved to user-secrets (connection string, JWT key)
- [ ] `[C]` Tell A and B the schema and auth are merged to `main`

## Step 4: Medic registration and verification

- [ ] `[C]` Document upload API (stored outside the repo, never committed)
- [ ] `[C]` Admin panel (inside `NearAid.Api`, `Areas/Admin`): list pending medics, view documents
- [ ] `[C]` Admin approve / reject + level assignment
- [ ] `[C]` Audit log of admin decisions
- [ ] `[A]` Client: registration screen
- [ ] `[A]` Client: document upload screen
- [ ] `[A]` Client: status screen showing pending / approved / rejected

## Step 5: Real-time and push

- [x] `[B]` Firebase project created, `google-services.json` kept **local only** (gitignored)
- [ ] `[B]` Client: get FCM token and call the device-token endpoint
- [ ] `[B]` API: device-token endpoint + table
- [ ] `[B]` API: authenticated SignalR hub (`NearAidHub`)
- [ ] `[B]` Client: authenticated SignalR connection service
- [ ] `[B]` API: `FcmSender` service
- [ ] `[B]` Push + SignalR event when admin approves or rejects a medic
- [ ] `[B]` Test delivery with the app **open** and **closed** on a real device, record results and failures for the report

## Step 6: Availability and hourly check-in

- [ ] `[B]` API: timestamped PostGIS medic-location table
- [ ] `[B]` API: availability endpoint ("available for current hour only")
- [ ] `[B]` Unit tests for the availability-window logic (start of hour, end of hour, expired)
- [ ] `[A]` Android: hourly check-in notification with **Update location** and **Dismiss**
- [ ] `[A]` Android: hourly alarm, runtime location permissions, foreground service as needed
- [ ] `[A]` Connect the notification to the availability endpoint
- [ ] `[B]` Confirmation feedback for the check-in (every action gets immediate feedback)
- [ ] `[All]` Test on real devices incl. battery-optimization behaviour, record limits for the report

## Step 7: Localization and accessibility basics

- [x] `[B]` English + Arabic resource files (`AppResources.resx` / `AppResources.ar.resx`) and RTL foundation
- [x] `[All]` New screens use resource strings only (no hard-coded text)
- [ ] `[All]` Touch targets, contrast, font scaling checked per screen (WCAG 2.2)

## Step 8: Alert flow

- [ ] `[C]` Client: requester screen, large Help button, "call emergency services first" prompt (number configurable, 123 in Egypt)
- [ ] `[C]` Client: alert creation, one-tap cancel, false-alarm option
- [ ] `[B]` API: Haversine distance + PostGIS radius query with spatial index
- [ ] `[B]` API: expanding search with timed steps (300 m, 600 m, 1 km)
- [ ] `[B]` API: staleness handling for positions up to 1 hour old
- [ ] `[A]` SignalR/FCM: send alert to matched medics
- [ ] `[A]` First-accept-wins as one atomic DB update, release the other medics
- [ ] `[A]` Live status for both sides
- [ ] `[C]` Client: medic alert screen, accept/decline in under 10 s
- [ ] `[B]` API: share requester location only after acceptance
- [ ] `[B]` API: delete incident location data when the event ends
- [ ] `[All]` Maps with Mapsui + OpenStreetMap
- [ ] `[B]` Cancel and false-alarm endpoints

## Step 9: Testing and evaluation

- [ ] `[B]` Staleness report: effect of up-to-1-hour-old positions on matching
- [ ] `[B]` Heuristic evaluation of Module C screens (cross-review pairing for A and C to be agreed)
- [ ] `[All]` Fix issues found in the evaluation
- [ ] `[All]` TalkBack / screen-reader and font-scaling check
- [ ] `[All]` Staged-scenario usability tests, 3 to 5 participants per role, each student tests **their own** flow
- [ ] `[All]` SUS scoring (target >= 70), alert raised in < 30 s unassisted, accept/decline in < 10 s

## Step 10: Final delivery

- [ ] `[All]` Report sections (A, B, C), limitations included (Android background reliability, staleness)
- [ ] `[All]` Presentation
- [ ] `[B]` Final README with setup: Docker, running the API, running on a real device, contributing
- [ ] `[B]` Tag the delivery (`final`) and check a fresh clone builds
- [ ] `[All]` Deliver presentation, report, code, usability results, final design

---

## Out of scope

iOS, SMS/call fallback, continuous tracking, payments, ambulance dispatch integration, AI triage, automated document verification, chat/video.
