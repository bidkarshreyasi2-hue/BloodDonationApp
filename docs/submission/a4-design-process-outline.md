# A4 Design Process Outline: Donora Blood Donation Platform

> [!NOTE]
> **Outline Only**: Contextual inquiry tables (participants, methods, findings), personas, and user scenarios are intentionally left blank for you to populate with your primary research data. Design iteration evidence (`docs/accessibility-audit.md`, `images/`), role navigation (`Controllers/` and `Views/Shared/`), and interaction styles (`Views/`) are pre-mapped from the repository.

---

## 1. Contextual Inquiry

### 1.1. Participants
| Participant ID | Role / Stakeholder Group | Demographics / Age | Experience / Tech Comfort | Setting / Context | Session Duration |
|---|---|---|---|---|---|
| P1 | | | | | |
| P2 | | | | | |
| P3 | | | | | |
| P4 | | | | | |
| P5 | | | | | |
| P6 | | | | | |

### 1.2. Method
| Inquiry Stage | Method / Protocol | Target Participant Group | Artifacts / Environment Observed | Data Recording Method |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |
| 4 | | | | |

### 1.3. Findings
| Finding ID | Theme / Category | Observation / Breakdown Quote | Frequency / Severity | Design Implication |
|---|---|---|---|---|
| F1 | | | | |
| F2 | | | | |
| F3 | | | | |
| F4 | | | | |
| F5 | | | | |

---

## 2. Personas and Scenarios

### 2.1. Personas
| Persona ID | Name & Role | Background & Goals | Pain Points & Frustrations | Technical Environment | Key Donora Features Needed |
|---|---|---|---|---|---|
| Persona 1 | | | | | |
| Persona 2 | | | | | |
| Persona 3 | | | | | |
| Persona 4 | | | | | |

### 2.2. Scenarios
| Scenario ID | Linked Persona | Trigger / Context | Task Goal | Scenario Steps | Expected Outcome |
|---|---|---|---|---|---|
| S1 | | | | | |
| S2 | | | | | |
| S3 | | | | | |
| S4 | | | | | |

---

## 3. Design Iterations (Before and After Screenshots)

References baseline walkthrough screenshots (`images/`), the HCI evaluation report, and the WCAG 2.1 AA audit in [`docs/accessibility-audit.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/accessibility-audit.md).

| Iteration / Area | HCI / Audit Issue Found | Before Screenshot (Baseline / HCI Report) | After Screenshot (Captured Post-Fix) | Code / CSS / View Fix Applied |
|---|---|---|---|---|
| **1. Public Landing & Stock Cards** | Threshold mismatch across views (< 10 vs < 5), static "Updated" text, landing page missing stock heatmap | [`images/02-public-blood-stock-upper.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/02-public-blood-stock-upper.png)<br>[`images/03-public-blood-stock-lower.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/03-public-blood-stock-lower.png) | [`images/after-01-landing-stock.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-01-landing-stock.png) | Unified `BloodStockHelper.GetStockStatus()` (< 5 Critical, 5–15 Low, > 15 Good) & `GetRelativeTime()` in `_BloodInventoryHeatmap.cshtml`, `Inventory/Index.cshtml`, and `Home/Index.cshtml`. |
| **2. Color Contrast (Light & Dark Themes)** | Multiple tokens below 4.5:1 (`--success` 2.87:1, `--warning` 2.16:1, `--text-muted` 2.54:1; dark `--primary` 4.46:1) | [`images/01-landing-page.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/01-landing-page.png)<br>[`images/28-admin-dashboard-overview.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/28-admin-dashboard-overview.png) | [`images/after-01-landing-stock.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-01-landing-stock.png)<br>[`images/after-06-admin-dashboard-light.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-06-admin-dashboard-light.png) | Updated palette in `light-theme.css`, `dark-theme.css`, and `site.css` (all audited text/BG pairs $\ge 5.11:1$; see `docs/accessibility-audit.md`). |
| **3. Registration & Request Forms** | Red all-caps labels, missing `for`/`id` bindings, missing `autocomplete`, no live error focus | [`images/07-donor-registration-upper.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/07-donor-registration-upper.png)<br>[`images/17-donor-blood-request.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/17-donor-blood-request.png) | [`images/after-02-donor-register.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-02-donor-register.png)<br>[`images/after-04-request-create.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-04-request-create.png) | Sentence-case dark labels, explicit `for`/`id`, `aria-describedby`, semantic `autocomplete`, and live keystroke + focus-first-invalid validation (`site.js`). |
| **4. Login Portals & Password Toggles** | Red all-caps labels; icon-only eye buttons lacked accessible labels for screen readers | [`images/09-donor-login.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/09-donor-login.png)<br>[`images/10-admin-login.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/10-admin-login.png) | [`images/after-03-donor-login.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-03-donor-login.png)<br>[`images/after-04b-admin-login.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-04b-admin-login.png) | Updated `*Login.cshtml` views with dark sentence-case labels, `autocomplete="username"`/`current-password`, and `aria-label` on all 10 toggle buttons. |
| **5. Urgent Emergency Banner & Admin Sync** | Plain red bar (`#DC3545`) without action buttons; admin Emergency card included expired dates | [`images/11-donor-dashboard-upper.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/11-donor-dashboard-upper.png)<br>[`images/28-admin-dashboard-overview.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/28-admin-dashboard-overview.png) | [`images/after-05-donor-dashboard-emergency.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-05-donor-dashboard-emergency.png)<br>[`images/after-06-admin-dashboard-light.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-06-admin-dashboard-light.png) | Darkened banner to `#A81E27` (7.29:1), added **View Request** & **Respond** buttons with `:focus-visible`, and filtered active requests (`RequiredDate >= DateTime.Today`). |
| **6. Keyboard Navigation, ARIA & Zoom** | Missing skip links, non-keyboard toggles, unannounced badges, fixed-height clipping at 200% zoom | *(Insert HCI report screenshots if captured)* | [`images/after-05-donor-dashboard-emergency.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-05-donor-dashboard-emergency.png) | Added `.skip-link` and `<main id="main-content">` across all 5 layouts, keyboard handlers + `aria-live="polite"`, and 16px responsive typography. |

---

## 4. Navigation Map per Role

Built directly from the MVC controllers and the five shared layouts (`_Layout.cshtml`, `_UserLayout.cshtml`, `_HospitalLayout.cshtml`, `_BloodBankLayout.cshtml`, and `_AdminLayout.cshtml`).

```mermaid
flowchart TD
    subgraph Public ["Public / Guest (_Layout.cshtml)"]
        Home["Home/Index"]
        Stock["Inventory/Index"]
        About["Home/About"]
        Contact["Home/Contact"]
        DonorReg["Donor/Register"]
        LoginMenu["Portals Login Dropdown / Account/Login"]

        Home --> Stock
        Home --> About
        Home --> Contact
        Home --> DonorReg
        Home --> LoginMenu
    end

    subgraph Auth ["Authentication (AccountController)"]
        UserLogin["Account/UserLogin"]
        AdminLogin["Account/AdminLogin"]
        HospLogin["Account/HospitalLogin & HospitalRegister"]
        BankLogin["Account/BloodBankLogin & BloodBankRegister"]
        ForgotPwd["Account/ForgotPassword & ResetPassword"]

        LoginMenu --> UserLogin
        LoginMenu --> AdminLogin
        LoginMenu --> HospLogin
        LoginMenu --> BankLogin
        UserLogin --> ForgotPwd
    end

    subgraph DonorPortal ["Donor Role (_UserLayout.cshtml)"]
        DDash["Donor/Dashboard"]
        DNotif["Donor/Notifications"]
        DProf["Donor/Profile"]
        DDonate["Donor/Donate"]
        DAppt["Donor/Appointments & BookAppointment"]
        DReq["BloodRequest/Create & List"]
        DSearch["Donor/Search"]
        DMap["Map/Finder"]
        DCamp["Camp/Index"]
        DHist["Donor/History & Certificate"]
        DCard["Donor/DigitalCard"]
        DMyCard["Donor/MyCard"]
        DLead["Donor/Leaderboard"]
        DGam["Donor/Gamification"]

        UserLogin -->|AuthFilter: User| DDash
        DDash --> DNotif
        DDash --> DProf
        DDash --> DDonate
        DDash --> DAppt
        DDash --> DReq
        DDash --> DSearch
        DDash --> DMap
        DDash --> DCamp
        DDash --> DHist
        DDash --> DCard
        DDash --> DMyCard
        DDash --> DLead
        DDash --> DGam
    end

    subgraph HospitalPortal ["Hospital Role (_HospitalLayout.cshtml)"]
        HDash["Hospital/Dashboard"]
        HReqs["Hospital/Requests (Details, Edit, Cancel)"]
        HCreate["Hospital/Create -> Confirmation"]
        HInv["Inventory/Index"]

        HospLogin -->|AuthFilter: Hospital| HDash
        HDash --> HReqs
        HDash --> HCreate
        HDash --> HInv
    end

    subgraph BloodBankPortal ["BloodBank Role (_BloodBankLayout.cshtml)"]
        BDash["BloodBank/Dashboard"]
        BInv["BloodBank/Inventory"]
        BDon["BloodBank/Donations -> ConfirmDonation"]
        BRec["BloodBank/RecordDonation"]

        BankLogin -->|AuthFilter: BloodBank| BDash
        BDash --> BInv
        BDash --> BDon
        BDash --> BRec
    end

    subgraph AdminPortal ["Admin & SuperAdmin Role (_AdminLayout.cshtml)"]
        ADash["Admin/Index"]
        AReq["Admin/BloodRequests & MatchDonors"]
        AUsers["Admin/Users"]
        ARep["Admin/Reports"]
        AAnalyt["Admin/Analytics"]
        AInv["Admin/Inventory"]
        AAppt["Admin/Appointments"]
        AMap["Map/Finder"]
        AFeed["Admin/Feedback"]
        ADon["Admin/ManageDonors & VerifyDonor"]
        AAdm["Admin/ManageAdmins (SuperAdmin Only)"]
        AAudit["Admin/AuditLog"]
        AQr["Admin/ScanHistory"]
        ASet["Admin/Settings"]

        AdminLogin -->|AuthFilter: Admin / SuperAdmin| ADash
        ADash --> AReq
        ADash --> AUsers
        ADash --> ARep
        ADash --> AAnalyt
        ADash --> AInv
        ADash --> AAppt
        ADash --> AMap
        ADash --> AFeed
        ADash --> ADon
        ADash --> AAdm
        ADash --> AAudit
        ADash --> AQr
        ADash --> ASet
    end

    Logout["Account/Logout"]
    DDash -.-> Logout
    HDash -.-> Logout
    BDash -.-> Logout
    ADash -.-> Logout
    Logout --> Home
```

---

## 5. Interaction Styles Used

| Interaction Style | How It Is Used in Donora | Razor View / Asset Demonstrating It |
|---|---|---|
| **Form Fill-in** | Structured registration, blood request creation, login, walk-in donation recording, and feedback submission with inline keystroke validation, `autocomplete`, and error summaries. | [`Views/Donor/Register.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Donor/Register.cshtml)<br>[`Views/BloodRequest/Create.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/BloodRequest/Create.cshtml)<br>[`Views/Hospital/Create.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Hospital/Create.cshtml) |
| **Menu Selection** | Role-scoped vertical sidebar navigation, portal login dropdowns, status/blood-type dropdown filters, and topbar theme toggle menus. | [`Views/Shared/_AdminLayout.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_AdminLayout.cshtml)<br>[`Views/Shared/_UserLayout.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_UserLayout.cshtml)<br>[`Views/Shared/_HospitalLayout.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_HospitalLayout.cshtml)<br>[`Views/Shared/_BloodBankLayout.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_BloodBankLayout.cshtml) |
| **Direct Manipulation** | Interactive map panning/zooming, clicking donor/camp pins for proximity & contact details, availability toggle switch, and one-click stock unit adjustment controls. | [`Views/Map/Finder.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Map/Finder.cshtml)<br>[`Views/Donor/Profile.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Donor/Profile.cshtml)<br>[`Views/BloodBank/Inventory.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/BloodBank/Inventory.cshtml) |
| **Faceted Search / Querying** | Multi-attribute filtering (blood type, city, age range, status, urgency) paired with shared pagination (`_Pagination.cshtml`). | [`Views/Donor/Search.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Donor/Search.cshtml)<br>[`Views/Admin/BloodRequests.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Admin/BloodRequests.cshtml)<br>[`Views/Admin/AuditLog.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Admin/AuditLog.cshtml) |
| **System-Initiated Alerts & Confirmation Dialogs** | Real-time SignalR toast alerts, high-contrast urgent request banner (`_EmergencyAlert.cshtml`), post-create Request ID confirmation page, and cancellation confirmation screens. | [`Views/Shared/_EmergencyAlert.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_EmergencyAlert.cshtml)<br>[`Views/Hospital/Confirmation.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Hospital/Confirmation.cshtml)<br>[`Views/Hospital/Cancel.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Hospital/Cancel.cshtml) |
| **Visual Dashboard / Heatmap Overview** | Color + label stock heatmaps with relative freshness timestamps, gamification XP progress bars, QR ID card preview, and ML.NET shortage charts. | [`Views/Shared/_BloodInventoryHeatmap.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_BloodInventoryHeatmap.cshtml)<br>[`Views/Admin/Analytics.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Admin/Analytics.cshtml)<br>[`Views/Donor/Gamification.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Donor/Gamification.cshtml) |
