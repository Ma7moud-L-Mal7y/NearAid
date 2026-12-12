# Module C: Emergency Alert Lifecycle — HCI & Technical Analysis Report

**Owner:** Student C (Real-time / Push Track & Module C HCI)  
**Scope:** Requester flow, radius matching, first-accept-wins, live status, cancel & false-alarm, SignalR/FCM delivery, concurrency & timing analysis, accessibility check.

---

## 1. Milestone 1 — Research, Persona, Problem Brief & Success Criteria

### 1.1 Existing-System Research (Dispatch & Stress-UI Studies)
- **PulsePoint Respond:** Uses location-triggered push alerts for CPR-trained bystanders in public spaces. Key HCI takeaway: under acute stress, users cannot parse dense text or multi-step menus; alerts must surface distance, incident type, and a primary Accept/Decline choice immediately.
- **GoodSAM:** Integrates verified responder credentials with rapid dispatch and live responder-to-patient coordination. Key HCI takeaway: bystanders must still be instructed to call official emergency services (EMS / `123`) first so community first-aid augments rather than delays ambulance dispatch.
- **Bystander Stress-UI Principles:**
  - Single primary CTA above the fold (`>= 48dp`, `96dp` on medic Accept/Decline).
  - High-contrast typography and explicit text labels (never rely on color or sound alone).
  - Minimal decision latency: <= 2 taps to send an alert; <= 2 taps to accept or decline.

### 1.2 Requester Persona
- **Name:** Karim, 34, office worker / commuter in Cairo.
- **Context:** Witnesses a colleague collapse with chest pain or breathing difficulty; hands are shaking, ambient noise is high, and time is critical.
- **Goals:** Request nearby verified medical help in seconds without filling out long forms; know whether someone is actually on the way; call `123` ambulance immediately.
- **Pain Points:** Panic makes small buttons or multi-field forms unusable; uncertainty ("did anyone see my alert?") increases anxiety.

### 1.3 Joint Problem Brief & Measurable Success Criteria
- **Problem Brief:** In urban emergencies, ambulance arrival can be delayed by traffic. Verified nearby medics (doctors, nurses, certified first-aiders) are often within 300 m–1 km, but bystanders have no reliable, privacy-safe way to alert them immediately.
- **Measurable Success Criteria:**
  1. **Time-to-Alert:** Alert creation to medic notification dispatch in **under 30 seconds**.
  2. **Medic Decision Time:** Incoming alert display to Accept/Decline tap in **under 10 seconds**.
  3. **Usability (SUS):** System Usability Scale score of **>= 70** across requester and medic flows.
  4. **Concurrency Safety:** Under simultaneous accepts, **exactly one** medic wins and all other notified medics are released.
  5. **Privacy:** Requester coordinates are withheld until acceptance and deleted on `Closed`, `Cancelled`, or `FalseAlarm`.

### 1.4 Sketches & Milestone 2 Interactive Prototype
- **Sketches (M1):** Requester one-tap alert screen (`RequestHelpPage`), Call-Ambulance-First (`123`) notice + consent, glanceable medic incoming alert overlay (`MedicViewPage`), live requester/medic status screens (`RequesterStatusPage`, `MedicStatusPage`).
- **Interactive Prototype (M2):** Built in [module-c-alert-prototype.html](file:///d:/FIfth%20Semester/HCI/Project/docs/hci/module-c-alert-prototype.html), demonstrating the full requester and medic state transitions.

---

## 2. Milestone 3 — Concurrency & Time-to-Alert Analysis

### 2.1 First-Accept-Wins & Release of Other Medics
- **Backend Implementation:**
  - `AlertLifecycleService.AcceptAlertAsync` performs a database-level atomic `ExecuteUpdateAsync` (`WHERE Id = @id AND Status IN (Searching, Notified) AND AcceptedMedicId IS NULL`) on relational PostgreSQL, and a `SemaphoreSlim`-synchronized atomic transition in the InMemory test provider.
  - `AlertRecipient` tracks every medic notified at each radius step (300 m -> 600 m -> 1 km) so medics are never double-notified on expansion and declined medics are excluded.
  - Upon acceptance, `AlertNotifier.ReleaseOtherMedicsAsync` sends SignalR `AlertReleased` and high-priority FCM `type=alert_released` to all other pending `AlertRecipient` medics, and `AlertActionReceiver` / `AlertNotificationHelper` cancels their Android notification.
- **Verification (`NearAid.Tests/ConcurrencyAndTimingTests.cs`):**
  - `SimultaneousAccepts_ExactlyOneWinner_AndAllOthersRejected`: 10 concurrent `AcceptAlertAsync` tasks behind a `TaskCompletionSource` barrier -> **1 winner, 9 rejections**.
  - `CreateAlert_NotifiesNearbyMedics_AndAcceptReleasesOtherMedics`: 3 nearby medics notified via `IncomingAlert`; when Medic 1 accepts, Medics 2 & 3 receive `AlertReleased` and their `AlertRecipient` state transitions to `Released`.

### 2.2 Time-to-Alert (< 30 s Target) & Client Instrumentation
- `AlertTimingService` (`NearAid/Services/AlertTimingService.cs`) records UTC timestamps and elapsed milliseconds (`incoming_alert_displayed`, `accept_tap`, `accept_response`, `decline_tap`, `decline_response`, `status_enroute`, `status_arrived`, `status_closed`) to `alert_timings.csv` with share/export support.
- Automated test `CreateAlert_NotifiesNearbyMedics_AndAcceptReleasesOtherMedics` verifies `CreateAlertAsync` -> SignalR/FCM dispatch completes well under the 30-second target.

---

## 3. Milestone 3 — Accessibility Check (Module C)

| Check | Implementation Evidence | Status |
|---|---|---|
| **Screen-reader (TalkBack) live status & timer** | `RequesterStatusPage.xaml`, `MedicStatusPage.xaml`, and `MedicViewPage.xaml` set `SemanticProperties.HeadingLevel` and `SemanticProperties.Description` on status text, distance, and elapsed timer (`AlertElapsed`), while hiding decorative icons (`AutomationProperties.IsInAccessibleTree="False"`). | Pass |
| **Not dependent on color or sound alone** | Every alert state renders explicit text (`StatusText`, `StatusDetail`), an icon, and `AlertElapsed` (`mm:ss`) timer; Accept (`#1B7F3A`) and Decline (`#D6D1D1`) buttons have `96dp` height and bold text labels. | Pass |
| **Touch target size (`>= 48dp`)** | Primary emergency CTAs use `MinimumHeightRequest="56"` to `"96"`; close/cancel buttons use `>= 48dp`. | Pass |
| **Bilingual & RTL readiness** | Strings are externalized in `AppResources.resx` and `AppResources.ar.resx`. | Partial (runtime culture switcher not yet exposed in UI) |
