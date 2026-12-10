# NearAid Milestone 3 Plan (Native Android / MAUI Android track)

**Date:** 2026-12-10  
**Branch:** `fix/m1-m2-audit` (build verified: `dotnet build NearAid/NearAid.csproj -f net10.0-android` succeeds; 0 errors, warnings only)  
**Scope:** Plan only. No feature code written in this pass. Only this file was created.

## 0. Constraints / decisions

- Work from `/mnt/Data/Projects/NearAid` (not `~/Data` symlink). XAML inflator remains `XamlC` (`NearAid/NearAid.csproj`) — do **not** switch to SourceGen.
- Favor a working end-to-end demo over polish (8 days to final presentation).
- Do not duplicate existing M3 groundwork. Reuse/extend: `AlertsController`, `AlertLifecycleService`, `MedicMatchingService`, `AlertSearchBackgroundService`, `AlertHub`, `NearAid.Shared/DTOs/AlertDtos.cs`, `NearAid.Shared/Enums/AlertStatus.cs`, `RequesterStatusPage/VM`, `MedicStatusPage/VM`, `SignalRService`, `ApiConfig`, `ApiHttpClientFactory`, `SessionService`, `AuthService`, `AvailabilityApi`, `DeviceTokenService`.
- Do not touch backend code; contract gaps are documented for teammates below.

## 1. Existing backend/client contract (from code)

### 1.1 HTTP routes (existing)

| Method | Route | Auth | Request | Response | Notes (actual code) |
|---|---|---|---|---|---|
| POST | `/api/alerts` | `[Authorize(Roles=Requester)]` | `CreateAlertRequest { latitude: number, longitude: number, notes?: string }` | `AlertResponse` (200 OK) | Creates alert (`AlertLifecycleService.CreateAlertAsync`). Sets status `Searching`, `SearchStep=1`, radius 300m, `NextExpandAt = UtcNow + 15s`. Calculates nearby medic count but **does not notify medics / does not store matches / no FCM / no SignalR**. |
| GET | `/api/alerts/{id}` | `[Authorize]` | - | `AlertResponse` | Allowed only for requester owner, accepted medic, or Admin. Others 403. Returns 404 if not found. |
| POST | `/api/alerts/{id}/expand` | `[Authorize(Roles=Admin,Medic)]` | none | `AlertResponse` | Advances radius step up to 1000m (300/600/1000). No notification side effects. |
| POST | `/api/alerts/{id}/accept` | `[Authorize(Roles=Medic)]` | none | `AlertResponse`; `409 { message }` if already taken; `400` if not acceptable | Atomic first-accept-wins (`ExecuteUpdateAsync` WHERE Status==Searching/Notified && AcceptedMedicUserId==null). Sets status `Accepted`, records `AcceptedAt`, clears `NextExpandAt`, sets `ResponderLat/Lon = null`. **Does not validate medic is approved/verified, has current location, or was matched. Does not notify requester by FCM/SignalR.** |
| POST | `/api/alerts/{id}/complete` | `[Authorize(Roles=Requester)]` | `CancelAlertRequest { reason?: string }` | `AlertResponse` | Requester only. Requires status Accepted/EnRoute/Arrived. Sets `Closed`, deletes lat/lon (privacy). |
| POST | `/api/alerts/{id}/cancel` | `[Authorize(Roles=Requester)]` | `CancelAlertRequest { reason?: string }` | `AlertResponse` | Requester only. Allowed when Searching/Notified/Accepted. Sets `Cancelled`, deletes lat/lon. |
| POST | `/api/alerts/{id}/false-alarm` | `[Authorize(Roles=Medic)]` | `CancelAlertRequest { reason?: string }` | `AlertResponse` | Only assigned accepted medic. Sets `FalseAlarm`, deletes lat/lon. |

### 1.2 DTOs / enums (existing)

- `NearAid.Shared/DTOs/AlertDtos.cs`
  - `CreateAlertRequest { double Latitude, double Longitude, string? Notes }`
  - `CancelAlertRequest { string? Reason }`
  - `AlertResponse { int Id, string RequesterUserId, string? AcceptedMedicUserId, AlertStatus Status, int SearchStep, int CurrentRadiusMeters, double? Latitude, double? Longitude, bool LocationVisible, string? Notes, DateTime CreatedAt, DateTime? AcceptedAt, DateTime? ClosedAt, DateTime? NextExpandAt, int NearbyMedicsCount }`
  - `MatchedMedicDto { string UserId, double DistanceMeters, DateTime LocationRecordedAt }`
  - `UpdateAvailabilityRequest { Latitude, Longitude, IsAvailable }` / `AvailabilityResponse` (used by M2 check-in, already wired).
- `NearAid.Shared/Enums/AlertStatus.cs`: `Searching, Notified, Accepted, EnRoute, Arrived, Closed, Cancelled, FalseAlarm`.

### 1.3 SignalR hub (existing)

- Hub: `NearAid.Api/Hubs/AlertHub.cs`, mapped at `/hubs/alert` (`Program.cs`). `[Authorize]` on hub. JWT passed via query `access_token` for hub paths (already configured).
- Server methods callable by client:
  - `Ping(clientName)` -> replies `Pong("Pong from {UserIdentifier} at {UtcNow:O} (you sent: {clientName})")` to caller.
  - `JoinAlert(alertId)` -> adds connection to group `alert-{alertId}`.
  - `LeaveAlert(alertId)` -> removes connection from group.
  - `UpdateAlertStatus(alertId, status, medicName?)` -> broadcasts `AlertStatusChanged` to group `alert-{alertId}` **without DB update, without verifying caller is requester/assigned medic, without validating status**.
- Server events currently sent:
  - `Pong` (string)
  - `VerificationStatusChanged` (sent by `VerificationNotifier`, not Alerts): payload `{ Status, Level?, Reason?, Message, Timestamp }`.
  - `AlertStatusChanged` (only sent by hub method echo/broadcast): payload `{ AlertId, Status, MedicName, UpdatedBy, Timestamp }`.
- Client (`NearAid/Services/SignalRService.cs`) already handles `Pong`, `VerificationStatusChanged`, `AlertStatusChanged`; has `JoinAlertAsync/LeaveAlertAsync/UpdateAlertStatusAsync/PingAsync`; auto-reconnect enabled.

### 1.4 FCM (existing)

- `FcmNotificationService.SendToUserAsync(userId,title,body,data)` exists; dev logs when `Firebase:ServerKey` missing; production uses legacy FCM HTTP endpoint.
- `VerificationNotifier` sends verification push + SignalR. **No alert-related FCM sending exists.**
- Android client (`App.xaml.cs`) initializes Plugin.Firebase, logs token, registers token when signed in, handles token refresh. No notification action handling / no alert payload routing.

### 1.5 Existing MAUI screens (partial M3 groundwork)

- `Views/RequesterStatusPage` + `RequesterStatusViewModel`: listens to `SignalRService.OnAlertStatusChanged` for matching `AlertId`; handles Accepted/EnRoute/Arrived/Closed/Cancelled/FalseAlarm; has Cancel/False-alarm commands but they only navigate back (TODO). No API call, no map, no call-ambulance action.
- `Views/MedicStatusPage` + `MedicStatusViewModel`: local "Mark en route"/"Mark arrived"/"Close" buttons call `SignalRService.UpdateAlertStatusAsync` (hub broadcast only, no DB). No API, no map.
- `Views/MedicViewPage` + `MedicViewViewModel`: hardcoded alert panel state (`HasAlert` can be toggled in code); Accept navigates to `MedicStatus`; Decline hides local panel only. No real alert data.

## 2. Contract gaps / behavior mismatches (must be explicit)

| # | Gap | Why it matters | Current behavior |
|---|---|---|---|
| G1 | **No medic "incoming alert" delivery contract** | Medic can't receive alert details (who/where/how far/alertId) | `CreateAlertAsync` computes nearby medics count only; no match records, no SignalR event, no FCM. `MedicMatchingService` is not used for notification fanout. |
| G2 | **No decline endpoint** | Assignment requires accept/decline; decline must not accept alert | No `/api/alerts/{id}/decline` (or equivalent). Client has local decline only. |
| G3 | **No API endpoint for status progression (EnRoute/Arrived)** | DB status never becomes EnRoute/Arrived; requester/medic state diverges | Only hub `UpdateAlertStatus` exists; it broadcasts but does not persist. Controllers only support accept/complete/cancel/false-alarm. |
| G4 | **Hub status update is not trusted/persisted** | Any authenticated user can broadcast arbitrary status to any alert group | `AlertHub.UpdateAlertStatus` has no DB update and no participant/role validation. |
| G5 | **No FCM alert payload contract** | M3 requires high-priority FCM with Accept/Decline actions that work app-closed | No alert push. Existing FCM data is verification-only (`type=verification_decision`). |
| G6 | **Accept does not enforce "verified medic + has recent available location + was targeted"** | Unverified/not-available medics could accept if they know ID | `AcceptAlertAsync` checks role via controller only; no medic profile verification/availability/location staleness check. |
| G7 | **Location privacy rule not fully enforced** | Requirement: exact location reaches only the accepting medic | `MapToResponse` always includes `Latitude/Longitude` and sets `LocationVisible=true` for non-searching or accepted alerts (including requester). Also requester can always GET. No field-level rule for "only accepting medic sees coordinates"; no distinction for "notified but not accepted" medic. |
| G8 | **No "notified medics" persistence / no alert assignment record** | Can't target only matched medics, can't avoid re-notifying, can't measure notified->accept | DB has only `EmergencyAlert`; no `AlertRecipient`/`AlertMatch` table. |
| G9 | **No endpoint to fetch active alert for medic / pending incoming alert** | App-closed notification action needs authoritative alert details | Medic has no "my pending alerts" endpoint. |
| G10 | **Expand endpoint is medics+admin and has no notification side effect** | Background expansion updates DB but nobody is notified | `AlertSearchBackgroundService` increments step/radius only; no fanout. Expand endpoint also not used by client. |
| G11 | **No server-side decline/timeout state** | Can't move to next medic / mark "notified" properly | `AlertStatus.Notified` exists in enum but is never set by backend. |
| G12 | **Cancel/complete/false-alarm do not emit SignalR/FCM** | Other party's UI won't update in real time | Lifecycle methods only save DB. |
| G13 | **AlertResponse has no distance/ETA/medic display name** | Medic alert screen needs distance/ETA; requester needs medic identity | Response has coordinates/counts only. |
| G14 | **No telemetry/timing fields** | M3 requires time-to-alert and accept/decline instrumentation exportable as CSV | No client metric model/storage/export; server has timestamps only (`CreatedAt/AcceptedAt`) but no client-side receipt/decision timestamps. |

## 3. Proposed contract for teammates (do not implement in backend here)

All proposals follow existing style: `/api/alerts...`, JWT bearer auth, ASP.NET controllers, `AlertStatus` enum, SignalR group `alert-{id}`, JSON payloads with PascalCase or existing serializer policy.

### 3.1 Medic receives alert (fanout) — **required**

**Trigger:** on alert create and on each expansion step (including background service).

**Server behavior:** find available approved medics with fresh location inside current radius (`MedicMatchingService`), excluding medics who already declined/timed out for this alert. For each new recipient:
- persist recipient row (`AlertRecipient`: AlertId, MedicUserId, RadiusStep, NotifiedAt, RespondedAt?, Response=Pending/Declined/Accepted/Expired).
- send FCM high-priority data message (see 3.5).
- send SignalR user-targeted event `IncomingAlert` to `Clients.User(medicUserId)`.

**New endpoint (for app resume / missed push):**
- `GET /api/alerts/incoming` (Role=Medic) -> `200 OK` array of `IncomingAlertDto`
```json
[
  {
    "alertId": 123,
    "status": "Notified",
    "distanceMeters": 240.5,
    "radiusMeters": 300,
    "createdAt": "2026-12-10T12:00:00Z",
    "expiresAt": "2026-12-10T12:00:20Z",
    "notes": "Chest pain",
    "requesterDisplayName": "Requester" 
  }
]
```
Notes: do **not** include requester exact lat/lon before accept. Include coarse distance/ETA only.

### 3.2 Decline alert — **required**

- `POST /api/alerts/{id}/decline` (Role=Medic)
- Request: `{} ` (empty body) or `CancelAlertRequest`-style reason optional.
- Response: `200 OK { "alertId": 123, "status": "Notified" }` (or 204). 
- Behavior: mark recipient as Declined for this medic; do not alter alert if already accepted by someone else; do not reveal location.

### 3.3 Accept alert (clarify/strengthen existing) — **required**

Keep `POST /api/alerts/{id}/accept` (Role=Medic), but server should additionally:
- reject if medic not approved/verified (`403`).
- reject if medic has no non-stale available location (`400/409`).
- optionally reject if medic was not targeted (team decision) (`403`).
- return `AlertResponse` including requester lat/lon **only to requester and accepted medic** after acceptance.
- emit SignalR `AlertStatusChanged` to `alert-{id}` group and/or user-targeted event.

Suggested response after accept:
```json
{
  "id": 123,
  "status": "Accepted",
  "acceptedMedicUserId": "medic-id",
  "latitude": 30.0444,
  "longitude": 31.2357,
  "locationVisible": true,
  "currentRadiusMeters": 300,
  "createdAt": "2026-12-10T12:00:00Z",
  "acceptedAt": "2026-12-10T12:00:07Z"
}
```

### 3.4 Status progression (EnRoute/Arrived) — **required**

Do **not** rely on hub-only broadcast for state.

- `POST /api/alerts/{id}/en-route` (Role=Medic, must be accepted medic)
- `POST /api/alerts/{id}/arrived` (Role=Medic, must be accepted medic)
- Request: empty body
- Response: `AlertResponse`
- Behavior: persist status transition (`Accepted -> EnRoute -> Arrived`), set timestamps (`EnRouteAt`, `ArrivedAt`), emit SignalR `AlertStatusChanged` to `alert-{id}`.

(Alternative acceptable: `POST /api/alerts/{id}/status` with `{ "status": "EnRoute" }` validated server-side. Separate endpoints are simpler.)

### 3.5 FCM alert payload (high-priority) — **required**

Send via `FcmNotificationService` to targeted medic tokens. Use data payload so Android can show full-screen/high-priority notification with actions even when app is backgrounded.

```json
{
  "to": "<fcm-token>",
  "priority": "high",
  "data": {
    "type": "emergency_alert",
    "alertId": "123",
    "distanceMeters": "240",
    "radiusMeters": "300",
    "createdAt": "2026-12-10T12:00:00Z",
    "expiresAt": "2026-12-10T12:00:20Z",
    "notes": "Chest pain",
    "actionAcceptUrl": "/api/alerts/123/accept",
    "actionDeclineUrl": "/api/alerts/123/decline"
  }
}
```
Client note: include `alertId` as string; Android intent extras/FCM data are strings. For app-closed Accept/Decline actions, Android code will call API directly with stored JWT (not by opening activity first).

### 3.6 Real-time events — **required**

Keep existing hub group `alert-{id}` and event name `AlertStatusChanged` for compatibility with current `SignalRService`. Add:

1. `IncomingAlert` (server -> `Clients.User(medicId)`)
```json
{ "alertId": 123, "distanceMeters": 240.5, "radiusMeters": 300, "createdAt": "2026-12-10T12:00:00Z", "notes": "Chest pain" }
```
2. `AlertStatusChanged` (server -> `Clients.Group(alert-{id})`) on accept/en-route/arrived/closed/cancelled/false-alarm/expanded
```json
{ "alertId": "123", "status": "Accepted", "medicName": "Dr. X", "updatedBy": "user-id", "timestamp": "2026-12-10T12:00:07Z", "latitude": 30.0444, "longitude": 31.2357 }
```
(Include lat/lon only when status is accepted/enroute/arrived and recipient is authorized; safest is to send location only in accept response + GET, and keep SignalR payload minimal.)

3. Optional: `AlertExpired` / remove pending alert.

**Hub method change:** `UpdateAlertStatus` should be removed or server-validated + DB-updating (medic participant only). Current broadcast-only method is unsafe.

### 3.7 Location privacy (confirm with team)

- Before accept: medics receive only distance/radius/notes, no requester lat/lon.
- After accept: only accepting medic (and requester) can fetch exact lat/lon via `GET /api/alerts/{id}` and accept response.
- On closed/cancelled/false-alarm: server clears lat/lon (already done) and responses must not expose them.

## 4. Proposed client architecture (M3)

### 4.1 API client + 401 handling

Add a small typed HTTP layer used by all MAUI services:
- `IApiClient` (or typed clients) wrapping `HttpClient` created by `IHttpClientFactory`/named client.
- `AuthDelegatingHandler`: attaches `Authorization: Bearer <token>` from `ISessionService` per request; on 401, clears session, disconnects SignalR, publishes "signed out" event, navigates to `Routes.SignIn` (main-thread safe). Prevent infinite loops.
- `ApiConfig` remains single source of base URL.
- **Migration (low-risk only):** migrate `AvailabilityApi` and `DeviceTokenService` first (simple). Migrate `AuthService` last (login/register must not attach stale bearer / must handle 401 differently). If migration risks regressions during demo crunch, keep existing services but make new `AlertService` use the new handler.

### 4.2 IAlertService (real + mock, one config flag)

```csharp
public interface IAlertService
{
    Task<AlertResponse> CreateAlertAsync(double lat, double lon, string? notes, CancellationToken ct = default);
    Task<AlertResponse> GetAlertAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> AcceptAlertAsync(int id, CancellationToken ct = default);
    Task DeclineAlertAsync(int id, CancellationToken ct = default); // calls real endpoint when available; mock no-op
    Task<AlertResponse> MarkEnRouteAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> MarkArrivedAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> CompleteAsync(int id, string? reason = null, CancellationToken ct = default);
    Task<AlertResponse> CancelAsync(int id, string? reason = null, CancellationToken ct = default);
    Task<AlertResponse> ReportFalseAlarmAsync(int id, string? reason = null, CancellationToken ct = default);
    Task<IReadOnlyList<IncomingAlertDto>> GetIncomingAlertsAsync(CancellationToken ct = default); // empty until backend adds
}
```

- **RealAlertService:** HTTP calls to existing/proposed endpoints; joins/leaves SignalR alert group as needed.
- **MockAlertService:** in-memory state machine with timers. Simulates: create -> Searching/Notified; emits incoming alert after configurable delay; accept -> Accepted; auto/manual progression EnRoute -> Arrived -> Closed; supports cancel/false alarm. Uses same DTOs/status enum.
- **Switch:** one config flag in `ApiConfig` or `#if DEBUG` + `AppSettings` (e.g. `UseMockAlerts = true`). DI registers one implementation.

### 4.3 Alert state / UI flow

- Requester: Help/request screen -> consent/call-ambulance notice -> create alert -> `RequesterStatusPage` (poll GET + SignalR updates). Show call 123 button always.
- Medic: `MedicViewPage` receives incoming alert (SignalR `IncomingAlert` or FCM tap/action) -> glanceable Accept/Decline panel (huge 48dp+ targets, <=10s decision). Accept calls API, then opens `MedicStatusPage` with map. Decline calls decline API/no-op.
- `MedicStatusPage`: show requester location on Mapsui map after accept; buttons call real status endpoints (not hub-only broadcast).
- Both: subscribe/unsubscribe SignalR events in VM lifecycle; join alert group when alert active.

### 4.4 FCM alert actions (Android)

- Handle FCM data `type=emergency_alert` in `FirebaseMessagingService` (Plugin.Firebase callback/service) to show high-priority local notification with Accept/Decline actions.
- Accept/Decline actions: `BroadcastReceiver`/`PendingIntent` that runs background work (no trampoline). Receiver uses stored JWT + `IAlertService`/small HTTP client to call accept/decline endpoint; then updates/cancels notification.
- If token expired/401: show "Open app to sign in" notification.
- Tap action opens app to relevant alert screen (deep link / Shell route with alertId query).

### 4.5 Timing instrumentation (CSV)

- `AlertTimingMetric` record: alertId, role, eventName, utcTimestamp, elapsedMsFromCreate, deviceInfo, notes.
- Store append-only JSON lines or SQLite/Preferences-backed CSV in app data; export/share CSV via `Share.Default`.
- Events: `alert_create_tap`, `alert_created_response`, `incoming_alert_received_fcm`, `incoming_alert_received_signalr`, `incoming_alert_displayed`, `accept_tap`, `accept_response`, `decline_tap`, `decline_response`, `status_enroute`, `status_arrived`, `status_closed`.
- Targets: time-to-alert <= 30s, accept/decline decision <= 10s (measure displayed->tap).

## 5. Ordered task list (demo-first, small/testable)

| # | Task | Depends on | Acceptance criteria | Real device? |
|---|---|---|---|---|
| T1 | **Create M3 plan doc** (this) | - | `docs/M3_PLAN.md` exists with contract, gaps, tasks, risks. | No |
| T2 | **Add alert DTO/client models + IAlertService + MockAlertService** | T1 | Compiles; one config flag switches mock/real; mock can simulate full status progression; no backend change. | No |
| T3 | **Requester one-tap alert screen (mock)** | T2 | Help flow shows big "Request medic" CTA, call-ambulance 123 notice, consent/disclaimer checkbox/text; creates alert via service; navigates to RequesterStatusPage with alertId. | No (UI) |
| T4 | **RequesterStatusPage real state wiring (mock)** | T2,T3 | Status transitions Searching->Notified->Accepted->EnRoute->Arrived->Closed visible; cancel/false-alarm buttons call service; call-ambulance opens dialer (`tel:123`, configurable). | Emulator ok; dialer on device |
| T5 | **Medic incoming alert glanceable UI + debug simulate** | T2 | MedicView shows large Accept/Decline panel (>=48dp touch targets, high contrast) with distance/notes/timer; debug-only "Simulate alert" button in DEBUG builds; decision path <=2 taps. | No (UI) |
| T6 | **Medic accept/decline flow (mock) + MedicStatusPage progression** | T5,T2 | Accept opens MedicStatus; Decline dismisses; EnRoute/Arrived/Closed/False-alarm buttons update state via service; requester screen reflects changes. | No |
| T7 | **Typed API client + 401 delegating handler** | T1 | New `IAlertService` uses handler; 401 clears session and navigates to SignIn. Existing services migrated only if low-risk (AvailabilityApi/DeviceTokenService first). | No (unit/manual) |
| T8 | **RealAlertService wired to existing endpoints** | T7, backend | Create/Get/Accept/Cancel/Complete/FalseAlarm call real `/api/alerts`; requester/medic screens work against live API; mock flag can disable. | Yes (API+device/emulator) |
| T9 | **SignalR alert wiring** | T8 | Client joins alert group after create/accept; receives `AlertStatusChanged`; reconnect rejoins; hub-only status broadcast used only as fallback until backend persists status. | Yes |
| T10 | **Android FCM high-priority alert notification + actions** | T8,T5 | FCM data `type=emergency_alert` shows notification with Accept/Decline actions; actions work while app is backgrounded/closed; Accept calls API with stored JWT; Decline calls decline endpoint or local dismiss if unavailable. | **Yes, real device** |
| T11 | **Mapsui + OpenStreetMap live status map** | T6/T8 | Requester/Medic status pages show map with pins (medic/requester) and status banner; graceful fallback if no location. Verify Mapsui version compatible with net10.0-android. | Yes (performance/GPS) |
| T12 | **Timing instrumentation + CSV export** | T3-T10 | Events recorded with timestamps; export/share CSV works; can compute time-to-alert and decision time. | Yes for realistic timings |
| T13 | **Accessibility/RTL/runtime language switching + bilingual strings** | T3-T11 | 48dp targets, contrast pass, TalkBack labels, font scaling, Arabic strings, runtime language switch (culture + FlowDirection) without restart where possible. | **Yes (TalkBack/device)** |
| T14 | **Heuristic evaluation write-up (Module A screens)** | T13 | Short doc/report with Nielsen heuristics findings and severity; references actual screens. | No |
| T15 | **Real-device demo rehearsal / bug bash** | all | End-to-end: requester creates alert, medic receives/accepts, status progresses, cancel/false alarm, CSV exported. | **Yes** |

## 6. Risks and handling

| Risk | Impact | Handling |
|---|---|---|
| **Backend contract gaps (G1-G6,G8-G13)** | Real end-to-end blocked | Build mock-first; publish "Proposed contract for teammates" (section 3); integrate real endpoints incrementally as they land; keep mock flag. |
| **Android 12+ notification trampoline restrictions** | Accept/Decline notification actions crash or fail when launching activity from background | Notification actions must use `PendingIntent.GetBroadcast`/`BroadcastReceiver` (or `PendingIntent.GetService`) — never start activity directly from background action. Open UI only from user tap on notification body where allowed. |
| **Android 14+ full-screen intent / notification permission** | Incoming alert may not pop over lock screen | Request `POST_NOTIFICATIONS` (already). For FSI, declare/use only if justified; otherwise use high-priority notification channel + heads-up. Test on Android 14 device; provide fallback to normal high-priority notification. |
| **Manufacturer battery killers (Xiaomi/Samsung/etc.)** | Alarms/FCM/background work delayed | Keep check-in inexact (done); battery optimization prompt (done); use FCM high-priority for alerts; document OEM settings in demo checklist. |
| **Missing `google-services.json` / Firebase not configured** | FCM unavailable | Keep mock alert simulation and debug "Simulate alert" button; app must run without Firebase; guard all Firebase calls (already mostly done). |
| **Notification action while process is dead** | Accept/Decline fails with no DI/services | Receiver must be self-contained: read token from SecureStorage/Preferences, create minimal `HttpClient` via `ApiConfig`, call accept/decline endpoint directly, show result notification. Avoid relying on MAUI DI. |
| **Mapsui compatibility with .NET 10 / MAUI** | Build/runtime break | Before T11, verify package (`Mapsui.Maui` latest stable supporting net10.0-android); pin version in csproj; keep map behind feature flag/fallback to text+coordinates. Do not start T11 until package restores/builds. |
| **SignalR hub UpdateAlertStatus is DB-less/unsafe** | Status shown but not persisted | For demo, prefer real API status endpoints; use hub event only for UI refresh. Ask teammates to add status endpoints (3.4). |
| **401/token expiry during background action** | Accept/decline silently fails | Receiver shows "sign in required" notification; main app global 401 handler returns to sign-in. |
| **No backend alert fanout yet** | Medic never gets real incoming alert | Use mock service + debug simulate button + manual "poll incoming" button until backend implements 3.1/3.5. |

## 7. Not verified on a real device yet (test before building on top)

These were implemented/fixed but **not proven on physical hardware**:

- Real sign-up/sign-in against a live API (emulator/real device networking, HTTP cleartext in debug, LAN IP config).
- Session persistence/restore after app restart.
- FCM token retrieval/registration against real Firebase + backend.
- SignalR authenticated connection against live API (hub auth/query token path).
- Check-in notification appearance, Update action posting to `/api/availability`, Dismiss action, visible failure notifications.
- Boot receiver reschedule after reboot (check-in active state restore).
- Hourly inexact alarm timing behavior on real OEM build.
- Battery-optimization exemption prompt flow on real Android version/OEM.
- POST_NOTIFICATIONS runtime prompt on Android 13+ and denial behavior.
- Location permission prompt / GPS-off handling on device.
- Any Mapsui rendering/performance (not integrated yet).

**Pre-M3 device smoke test checklist (do first):** configure `ApiConfig` LAN IP, run API on `0.0.0.0:5187`, sign up medic, sign in, toggle availability, tap Update location, confirm DB row updated, test dismiss, reboot, confirm reschedule, confirm FCM token log/registration if Firebase configured.

## 8. Demo-first cut line (if time slips)

Must-have demo: T2-T6, T8 (if backend ready) or mock fallback, T10 basic notification (or simulate), T12 minimal CSV, T13 basic accessibility/strings.
Can slip: full map polish, runtime language switch animation, advanced OEM battery handling, false-alarm edge cases, heuristic report depth.
