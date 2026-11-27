# NearAid: Team Task Checklist

> **Working document, not the final README.** It lists what is done and what is left, in the order we should do it. Tick a box (`- [x]`) in the same PR that finishes the task. The final README (setup, run, contribute) replaces this at the end.

NearAid connects emergency bystanders with verified nearby medics. Android (.NET MAUI) client + ASP.NET Core API + PostgreSQL/PostGIS + SignalR + FCM + web admin panel.

**Owner tags:** `[A]` `[B]` `[C]` = team member. Each person keeps one technical track for the whole project (see the module breakdown): `[A]` backend/DB and admin panel, `[B]` native Android client, `[C]` real-time/push (SignalR, FCM, concurrency). `[All]` = everyone.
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
- [x] `HelpPage` created
- [x] Research: availability models, Android background-execution limits
- [x] Personas, requirements, sketches (check-in, availability states, settings)
- [x] Hourly notification spike on a real device

## Step 1: Repo setup

- [ ] `[B]` Move `Views/` into the MAUI project: `git mv Views NearAid/Views`, fix namespace to `NearAid.Views`
- [ ] `[B]` Delete default `MainPage`, make `HelpPage` the first `TabBar` item in `AppShell.xaml`
- [ ] `[A]` One root `.gitignore`, run `git status` and confirm no `bin/`, `obj/`, `.vs/`
- [ ] `[A]` Create `NearAid.Shared` and `NearAid.Tests`, add to `NearAid.slnx`, add project references
- [ ] `[A]` Add `README.md` (this file), PR template, and `docs/` folders
- [ ] `[A]` Protect `main` (PRs only), agree branch naming (`a/...`, `b/...`, `c/...`)
- [ ] `[A]` GitHub Issues/Project board: one issue per task below, labelled A/B/C by track
- [ ] `[All]` Everyone clones, builds, and runs the client on a real Android device

## Step 2: Agree contracts before coding

- [ ] `[All]` Write `docs/api-contract/availability.md` (endpoint, payload, auth, "available for current hour only")
- [ ] `[All]` Write `docs/api-contract/signalr-events.md` (event names, payloads)
- [ ] `[All]` Write `docs/api-contract/fcm-payloads.md`
- [ ] `[All]` Resolve the open question with the instructor: Android-only MAUI + web admin, or something else (the proposal says "web-based" in places)

## Step 3: Backend foundation

- [ ] `[A]` `docker compose up` gives a working PostgreSQL + PostGIS
- [ ] `[A]` Add EF Core, Npgsql, NetTopologySuite packages to `NearAid.Api`
- [ ] `[A]` `AppDbContext` + entities (user, medic profile, document, device token, medic location)
- [ ] `[A]` First migration applied on a clean database
- [ ] `[A]` ASP.NET Core Identity + roles: requester / medic / admin
- [ ] `[A]` Register and login endpoints, token sessions, hashed passwords
- [ ] `[A]` Secrets moved to user-secrets (connection string, JWT key)
- [ ] `[A]` Tell B and C the schema and auth are merged to `main`

## Step 4: Medic registration and verification

- [ ] `[A]` Document upload API (stored outside the repo, never committed)
- [ ] `[A]` Admin panel (inside `NearAid.Api`, `Areas/Admin`): list pending medics, view documents
- [ ] `[A]` Admin approve / reject + level assignment
- [ ] `[A]` Audit log of admin decisions
- [ ] `[B]` Client: registration screen
- [ ] `[B]` Client: document upload screen
- [ ] `[B]` Client: status screen showing pending / approved / rejected

## Step 5: Real-time and push

- [ ] `[C]` Firebase project created, `google-services.json` kept **local only** (gitignored)
- [ ] `[C]` Client service: get FCM token and call the device-token endpoint (`[B]` wires it into the screens)
- [ ] `[C]` API: device-token endpoint + table
- [ ] `[C]` API: authenticated SignalR hub (`NearAidHub`)
- [ ] `[C]` Client service: authenticated SignalR connection (`[B]` consumes it in the view models)
- [ ] `[C]` API: `FcmSender` service
- [ ] `[C]` Push + SignalR event when admin approves or rejects a medic
- [ ] `[C]` Test delivery with the app **open** and **closed** on a real device, record results and failures for the report

## Step 6: Availability and hourly check-in

- [ ] `[A]` API: timestamped PostGIS medic-location table
- [ ] `[A]` API: availability endpoint ("available for current hour only")
- [ ] `[A]` Unit tests for the availability-window logic (start of hour, end of hour, expired)
- [ ] `[B]` Android: hourly check-in notification with **Update location** and **Dismiss**
- [ ] `[B]` Android: hourly alarm, runtime location permissions, foreground service as needed
- [ ] `[B]` Connect the notification to the availability endpoint
- [ ] `[B]` Confirmation feedback for the check-in (every action gets immediate feedback)
- [ ] `[All]` Test on real devices incl. battery-optimization behaviour, record limits for the report

## Step 7: Localization and accessibility basics

- [ ] `[B]` English + Arabic resource files and RTL foundation
- [ ] `[All]` New screens use resource strings only (no hard-coded text)
- [ ] `[B]` Touch targets, contrast, font scaling checked per client screen (WCAG 2.2)
- [ ] `[A]` Admin panel WCAG 2.2 check, clear and localized API error messages
- [ ] `[C]` Live-status and notification text readable by screen readers, no reliance on color or sound alone

## Step 8: Alert flow

- [ ] `[B]` Client: requester screen, large Help button, "call emergency services first" prompt (number configurable, 123 in Egypt)
- [ ] `[B]` Client: alert creation, one-tap cancel, false-alarm option
- [ ] `[A]` API: Haversine distance + PostGIS radius query with spatial index
- [ ] `[A]` API: expanding search with timed steps (300 m, 600 m, 1 km)
- [ ] `[A]` API: staleness handling for positions up to 1 hour old
- [ ] `[C]` SignalR/FCM: send alert to matched medics
- [ ] `[C]` First-accept-wins as one atomic DB update, release the other medics
- [ ] `[C]` Live status events for both sides (`[B]` shows them in the UI)
- [ ] `[B]` Client: medic alert screen, accept/decline in under 10 s
- [ ] `[A]` API: share requester location only after acceptance
- [ ] `[A]` API: delete incident location data when the event ends
- [ ] `[B]` Maps with Mapsui + OpenStreetMap
- [ ] `[A]` Cancel and false-alarm endpoints

## Step 9: Testing and evaluation

- [ ] `[A]` Staleness report: effect of up-to-1-hour-old positions on matching
- [ ] `[C]` Concurrency test (simultaneous accepts, exactly one winner) and time-to-alert measurement (< 30 s)
- [ ] `[B]` Accept/decline time measurement on the client (< 10 s)
- [ ] `[A]` Heuristic evaluation of Module B screens (check-in)
- [ ] `[B]` Heuristic evaluation of Module C screens (alert flow)
- [ ] `[C]` Heuristic evaluation of Module A screens (registration, onboarding)
- [ ] `[All]` Fix issues found in the evaluation
- [ ] `[B]` TalkBack / screen-reader and font-scaling check on a real device
- [ ] `[All]` Staged-scenario usability tests, 3 to 5 participants per role, each student tests **their own** flow
- [ ] `[All]` SUS scoring (target >= 70), alert raised in < 30 s unassisted, accept/decline in < 10 s

## Step 10: Final delivery

- [ ] `[All]` Report sections (one per module, plus each person's track), limitations included (Android background reliability, staleness)
- [ ] `[All]` Presentation
- [ ] `[A]` Final README with setup: Docker, running the API, running on a real device, contributing
- [ ] `[A]` Tag the delivery (`final`) and check a fresh clone builds
- [ ] `[All]` Deliver presentation, report, code, usability results, final design

---

## Out of scope

iOS, SMS/call fallback, continuous tracking, payments, ambulance dispatch integration, AI triage, automated document verification, chat/video.
