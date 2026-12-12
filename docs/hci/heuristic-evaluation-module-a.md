# Heuristic Evaluation of Module A Screens (Trust & Accounts)

**Evaluator:** Student C (Cross-review to avoid bias, Milestone 3)  
**Target Screens Evaluated:**
- Mobile Client: `SignUpPage.xaml`, `SignInPage.xaml`, `AuthenticationPage.xaml`, `MedicStatusPage.xaml`
- Admin Web Panel: `Areas/Admin/Views/Account/Login.cshtml`, `Areas/Admin/Views/Medics/Index.cshtml`, `Details.cshtml`, `AuditLog.cshtml`

**Scale (Nielsen Severity):**
- **0** = Not a usability problem
- **1** = Cosmetic problem only
- **2** = Minor usability problem (low priority)
- **3** = Major usability problem (high priority)
- **4** = Usability catastrophe (must fix before release)

---

## Findings

| # | Heuristic | Screen / Location | Observation | Severity | Recommendation |
|---|---|---|---|---|---|
| H1 | **Visibility of system status** | `AuthenticationPage.xaml` / `AuthenticationViewModel` | Medic verification rows (Scan ID, Add Certifications, Skill Test) look interactive but do not yet upload real files to `/api/medic/documents` or display live `Pending / Approved / Rejected` status badges from `/api/medic/status`. | **3 (Major)** | Wire `FilePicker` multipart upload to `POST /api/medic/documents` and display current verification status + rejection reason from `GET /api/medic/status`. |
| H2 | **Error prevention & user control** | `SignUpPage.xaml` | Password requirements (8+ chars, digit, upper, lower enforced by ASP.NET Identity) are not shown as helper text under the password field before submission. | **2 (Minor)** | Add concise password hint text below the Password entry and inline validation feedback before network submit. |
| H3 | **Consistency and standards** | `SignUpPage.xaml` (lines 46, 57–60) | Most labels use `AppResources.*` for EN/AR localization, but `"Full name"`, `"I am a:"`, `"Requester"`, and `"Medic"` are hardcoded in English. | **2 (Minor)** | Move remaining hardcoded strings in `SignUpPage.xaml` to `AppResources.resx` and `AppResources.ar.resx`. |
| H4 | **Recognition rather than recall** | `Areas/Admin/Views/Medics/Details.cshtml` | When rejecting a medic, the admin must type a free-text rejection reason without quick-select templates (e.g., "Blurry ID", "Expired license"). | **1 (Cosmetic)** | Provide optional quick-reason chips/presets alongside the custom reason input. |
| H5 | **Accessibility & screen-reader support** | `SignUpPage.xaml` / `AuthenticationPage.xaml` | Close buttons (`✕`) properly set `SemanticProperties.Description`, and `AuthenticationPage` uses full-row `RowTapArea` buttons (`72dp` height) for TalkBack. However, `RadioButton` labels on `SignUpPage` lack explicit `SemanticProperties.Hint` explaining the role difference. | **1 (Cosmetic)** | Add a brief `SemanticProperties.Hint` describing Requester vs. Medic capabilities. |
| H6 | **Help and documentation** | `Areas/Admin/Views/Medics/AuditLog.cshtml` | Decision audit log clearly records admin, timestamp, action, and reason, supporting accountability and trust. | **0 (Good practice)** | Keep as-is. |

---

## Summary
Module A's mobile onboarding (`SignUpPage`, `SignInPage`) and Admin verification panel (`Index`, `Details`, `AuditLog`) have strong visual hierarchy, `48dp+` touch targets, and clear auditability. The primary gap to resolve before full production rollout is wiring `AuthenticationPage` to the existing `/api/medic/documents` and `/api/medic/status` endpoints (H1) and localizing the remaining role labels on `SignUpPage` (H3).
