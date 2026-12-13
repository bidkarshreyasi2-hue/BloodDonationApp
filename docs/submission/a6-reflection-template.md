# A6 Weekly Team Reflection Template

> [!NOTE]
> **Sources**: Repository commits (`dc767dd`, `f26c03c`, `d602f95`, `fd58545`, `1c02b9a`) on `main` record code, tests, benchmarks, and docs authored under `ni18ki03ta06` (Nikita Bansod). Engineering challenges and takeaways for Team Member 1 reflect verified technical findings observed while building and testing the system. Role tasks for Team Members 2–4 reflect their project contributions (UI review/testing, HCI/research notes, and report/video preparation), with individual reflection boxes ready for final personal sign-off.

---

## Team Member 1: Nikita Bansod (`ni18ki03ta06`)

### Period / Milestone 1: Repository Baseline & As-Built Architecture Audit
* **Tasks Done**:
  - Initialized repository baseline (`dc767dd`) with Clean Architecture folders (`Controllers/`, `Application/`, `Core/`, `Infrastructure/`, `Data/`, `Services/`, `Hubs/`, `Helpers/`) and walkthrough documentation (`README.md`, `PROJECT_UNDERSTANDING.md`, `images/`).
  - Read existing system implementation and produced [`docs/ARCHITECTURE_AS_BUILT.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/ARCHITECTURE_AS_BUILT.md) documenting layers, database providers per environment, auth mechanisms, SignalR, roles, request status strings, and `IMemoryCache` usage.
* **Concept Applied**: **Architecture** (Clean Architecture, EF Core persistence mapping, cross-cutting middleware/filter analysis)
* **Challenge**:
  - Reconciling documentation assumptions against what the code actually executed—discovering discrepancies such as `"User"` session roles vs `"Donor"` JWT claims, unimplemented `"Cancelled"` request transitions, `EnsureCreated()` bypassing `Migrations/`, and missing SignalR client loading on the public `_Layout.cshtml`.
* **What I Learned**:
  - Auditing the running composition root (`Program.cs`) and filters first prevents building upgrades on wrong assumptions and establishes an accurate baseline (`open-questions.md`) before refactoring.
* **Evidence Link**:
  - Commit: `dc767dd` (*baseline before system-design changes*)
  - File: [`docs/ARCHITECTURE_AS_BUILT.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/ARCHITECTURE_AS_BUILT.md)

---

### Period / Milestone 2: Authentication, Secrets & Hub Security Hardening
* **Tasks Done**:
  - Replaced unsalted SHA-256 hashing in `Data/PasswordHasher.cs` with salted BCrypt (`BCrypt.Net-Next`) plus transparent SHA-256 verification and rehash-on-login across `AccountController.cs`, `ApiAuthController.cs`, and `DonorService.cs`.
  - Removed hardcoded JWT and API secrets from `appsettings.json`, `Program.cs`, and `JwtService.cs`; moved secrets to `dotnet user-secrets` with startup validation requiring `Jwt:Secret` $\ge 32$ characters.
  - Added `[Authorize]` to `Hubs/NotificationHub.cs`, removed query-string `userId`/`role` reading, derived identity/role from authenticated claims/session, and restricted the `"Admins"` group to `Admin`/`SuperAdmin`.
  - Added `[Authorize]` and role attributes across `/api/*` controllers while keeping `X-API-Key` validation in `ApiKeyMiddleware.cs`.
* **Concept Applied**: **Security** (Salted adaptive password hashing, secret isolation, authenticated WebSockets/SignalR, RBAC)
* **Challenge**:
  - Securing `NotificationHub` with `[Authorize]` without breaking browser Razor views that authenticate via `HttpContext.Session` cookies rather than JWT bearer tokens, while also migrating legacy 64-character SHA-256 passwords seamlessly.
* **What I Learned**:
  - Bridging `HttpContext.Session` to `ClaimsPrincipal` in middleware lets SignalR and `[Authorize]` work consistently across cookie-session and JWT clients, and `Verify(..., out needsRehash)` enables zero-downtime hash upgrades.
* **Evidence Link**:
  - [`BloodDonationApp/Data/PasswordHasher.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Data/PasswordHasher.cs)
  - [`BloodDonationApp/Services/JwtService.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Services/JwtService.cs)
  - [`BloodDonationApp/Hubs/NotificationHub.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Hubs/NotificationHub.cs)
  - [`BloodDonationApp/Program.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Program.cs)

---

### Period / Milestone 3: Request State Machine & Hospital / BloodBank Roles
* **Tasks Done**:
  - Replaced free-text `BloodRequest.Status` with `RequestStatus { Open, Matched, Fulfilled, Cancelled }` enum and created EF Core data migration `20261119082109_RequestStatusEnumAndRoles.cs`.
  - Added `ValidateStatusTransition()` in `BloodRequestService.cs` enforcing `Open -> Matched/Cancelled` and `Matched -> Fulfilled/Cancelled`, plus `AuditService.LogAction()` entries on status changes.
  - Added `Hospital` and `BloodBank` entities, registration/login flows (`AccountController.cs`), `AuthFilter.cs` checks, dedicated controllers (`HospitalController.cs`, `BloodBankController.cs`), sidebar layouts (`_HospitalLayout.cshtml`, `_BloodBankLayout.cshtml`), request confirmation with Request ID/status, and cancellation confirmation prompts.
* **Concept Applied**: **Architecture & Security** (Finite state machine invariants, role separation, transactional inventory/request synchronization, audit trails)
* **Challenge**:
  - Migrating legacy status strings (`Pending`, `Approved`, `Emergency`, `Rejected`, `Fulfilled`, `Cancelled`) cleanly in SQL without losing existing rows, and keeping `BloodInventory`, `DonationRecord`, and `BloodRequest` synchronized when a blood bank confirms a donation.
* **What I Learned**:
  - Centralizing state transitions in one domain guard (`ValidateStatusTransition`) eliminates illegal cross-role shortcuts and pairs naturally with mandatory `AuditLog` entries for traceability.
* **Evidence Link**:
  - [`BloodDonationApp/Core/Entities/BloodRequest.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Core/Entities/BloodRequest.cs)
  - [`BloodDonationApp/Application/Services/BloodRequestService.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Application/Services/BloodRequestService.cs)
  - [`BloodDonationApp/Controllers/HospitalController.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Controllers/HospitalController.cs)
  - [`BloodDonationApp/Controllers/BloodBankController.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Controllers/BloodBankController.cs)
  - [`BloodDonationApp/Migrations/20261119082109_RequestStatusEnumAndRoles.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Migrations/20261119082109_RequestStatusEnumAndRoles.cs)

---

### Period / Milestone 4: Scalability, Caching, Indexing, Rate Limiting & Background Queue
* **Tasks Done**:
  - Refactored `DonorRecommendationService.cs` to push blood compatibility, city, and state filters into SQL (`AsNoTracking()`) and limit results to top 20 donors.
  - Implemented `PagedResult<T>` pagination (`pageSize = 20`) across donor list, request list, audit log, and notifications (`_Pagination.cshtml`).
  - Added composite Fluent API indexes in `ApplicationDbContext.cs` (`20261119192719_AddPerformanceIndexes.cs`).
  - Added 30-second `IMemoryCache` caching for public blood stock in `BloodInventoryService.cs` with `ClearInventoryCache()` invalidation on stock changes.
  - Configured ASP.NET Core 8 `AddRateLimiter` (`"LoginPolicy"`: 5/min/IP; `"ApiPolicy"`: 100/min/IP returning HTTP 429).
  - Built `NotificationQueue.cs` (`System.Threading.Channels`) and `NotificationDispatcherHostedService.cs` (`BackgroundService` with 3 retries and Serilog logging).
* **Concept Applied**: **Performance** (SQL pushdown, in-memory caching + invalidation, composite indexing, IP rate limiting, asynchronous background dispatch)
* **Challenge**:
  - Preventing stale stock caches after donations or admin edits while keeping `Home/Index` and `Inventory/Index` fast, and ensuring background notification jobs create fresh DI scopes (`CreateScope()`) instead of capturing disposed scoped `DbContext` instances.
* **What I Learned**:
  - Decoupling heavy matching and SignalR pushes via `Channel<T>` removes I/O stalls from HTTP request latency, and explicit cache eviction on writes preserves data freshness without sacrificing read throughput.
* **Evidence Link**:
  - [`BloodDonationApp/Services/DonorRecommendationService.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Services/DonorRecommendationService.cs)
  - [`BloodDonationApp/Application/Services/BloodInventoryService.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Application/Services/BloodInventoryService.cs)
  - [`BloodDonationApp/Infrastructure/Services/NotificationQueue.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Infrastructure/Services/NotificationQueue.cs)
  - [`BloodDonationApp/Infrastructure/BackgroundServices/NotificationDispatcherHostedService.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Infrastructure/BackgroundServices/NotificationDispatcherHostedService.cs)
  - [`BloodDonationApp/Migrations/20261119192719_AddPerformanceIndexes.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Migrations/20261119192719_AddPerformanceIndexes.cs)

---

### Period / Milestone 5: Unit Testing, Load Testing & UML/SRS Documentation
* **Tasks Done**:
  - Created `BloodDonationApp.Tests` xUnit suite covering `BloodCompatibilityHelper`, `DonorRecommendationService`, request state transitions, `AuthFilter`, `PasswordHasher`, and `BloodStockHelper` (`63/63` tests passing).
  - Authored `load-test/load-test.js` (`50 VUs`, `1m`), installed Grafana `k6 v2.4.0`, and recorded live Before (`f74fb51`: avg `1.53s`, p95 `3.60s`, `26.16 req/s`) vs After (`main`: avg `322.27 ms`, p95 `944.96 ms`, `75.34 req/s`) benchmarks in `load-test/README.md`.
  - Produced SRS traceability and UML specifications (`srs-updates.md`, `uml-state-machine.md`, `uml-sequence-request.md`, `uml-component-deployment.md`, `uml-class-er.md`, `open-questions.md`).
* **Concept Applied**: **Performance & Architecture** (Unit verification with EF Core InMemory, empirical k6 load benchmarking, SRS/UML traceability)
* **Challenge**:
  - Interpreting `k6` results accurately under active rate limiting: `2,976` out of `4,615` requests returned `HTTP 429` (`ApiPolicy` 100/min/IP) which `k6` counts under `http_req_failed` even though `100%` (`6,153/6,153`) of functional checks passed with `0` `5xx` errors; also ensuring `dotnet test` ran cleanly outside restricted local sockets.
* **What I Learned**:
  - Separating rate-limiter rejections (`429`) from actual server errors (`5xx`) and comparing `expected_response:true` latencies against the original baseline (`f74fb51`) gives an honest, measurable view of system behavior under load.
* **Evidence Link**:
  - [`BloodDonationApp.Tests/`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp.Tests/)
  - [`load-test/load-test.js`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/load-test/load-test.js)
  - [`load-test/README.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/load-test/README.md)
  - [`docs/srs-updates.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/srs-updates.md)

---

### Period / Milestone 6: WCAG 2.1 AA Accessibility & Usability Improvements
* **Tasks Done**:
  - Audited and fixed color contrast ratios across `light-theme.css`, `dark-theme.css`, `site.css`, and `_EmergencyAlert.cshtml`, recording before/after ratios in `docs/accessibility-audit.md`.
  - Updated registration, request creation, and login forms with dark sentence-case labels, explicit `for`/`id`, `aria-describedby`, semantic `autocomplete`, and focus-first-invalid JS validation.
  - Added **View Request** and **Respond** buttons to `_EmergencyAlert.cshtml`, synchronized stock thresholds and relative timestamps via `BloodStockHelper.cs`, synced Admin Emergency card dates (`RequiredDate >= DateTime.Today`), added skip-to-content links across all 5 layouts, added `aria-label` / `aria-live="polite"` attributes, and captured verified post-fix screenshots (`images/after-01..06.png`).
* **Concept Applied**: **Usability** (WCAG 2.1 Level AA contrast, accessible form semantics, keyboard navigation, screen reader ARIA live regions, UI state consistency)
* **Challenge**:
  - Fixing divergent stock-level thresholds and stale emergency counts between the public landing page, donor alert banner, and admin dashboard, while bringing light and dark theme muted/status tokens above `4.5:1`.
* **What I Learned**:
  - Extracting shared display rules into a single helper (`BloodStockHelper`) eliminates UI drift between roles, and semantic `autocomplete` + `:focus-visible` + `aria-live` materially improve both assistive technology and keyboard-only usability.
* **Evidence Link**:
  - [`docs/accessibility-audit.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/accessibility-audit.md)
  - [`BloodDonationApp/Helpers/BloodStockHelper.cs`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Helpers/BloodStockHelper.cs)
  - [`BloodDonationApp/Views/Shared/_EmergencyAlert.cshtml`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Shared/_EmergencyAlert.cshtml)
  - [`images/after-05-donor-dashboard-emergency.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-05-donor-dashboard-emergency.png)

---

## Team Member 2: Snehal Chavan

| Week / Milestone | Tasks Done | Concept Applied | Challenge *(Personal Note)* | What I Learned *(Personal Note)* | Evidence Link |
|---|---|---|---|---|---|
| Week 1–2 | Reviewed portal user flows (Public & Donor login/registration) and documented usability observations for UI/HCI review. | Usability | *(To be completed by Snehal Chavan)* | *(To be completed by Snehal Chavan)* | [`docs/submission/a4-design-process-outline.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/submission/a4-design-process-outline.md) |
| Week 3–4 | Tested Hospital and BloodBank UI workflows and compiled contextual inquiry / persona structure notes. | Usability & Architecture | *(To be completed by Snehal Chavan)* | *(To be completed by Snehal Chavan)* | [`BloodDonationApp/Views/Hospital/`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/BloodDonationApp/Views/Hospital/) |
| Week 5–6 | Reviewed post-fix WCAG 2.1 AA UI changes (`after-01..06.png`) and assisted with report & presentation preparation. | Usability | *(To be completed by Snehal Chavan)* | *(To be completed by Snehal Chavan)* | [`docs/accessibility-audit.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/accessibility-audit.md) |

---

## Team Member 3: Shravni Kharale

| Week / Milestone | Tasks Done | Concept Applied | Challenge *(Personal Note)* | What I Learned *(Personal Note)* | Evidence Link |
|---|---|---|---|---|---|
| Week 1–2 | Reviewed system features against SRS goals and assisted with gathering HCI evaluation / research inputs. | Architecture & Usability | *(To be completed by Shravni Kharale)* | *(To be completed by Shravni Kharale)* | [`docs/srs-updates.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/srs-updates.md) |
| Week 3–4 | Tested donor blood request, stock card thresholds, and emergency alert responsiveness across screens. | Usability | *(To be completed by Shravni Kharale)* | *(To be completed by Shravni Kharale)* | [`images/after-05-donor-dashboard-emergency.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-05-donor-dashboard-emergency.png) |
| Week 5–6 | Assisted with organizing submission report artifacts, slides outline, and presentation review. | Performance & Usability | *(To be completed by Shravni Kharale)* | *(To be completed by Shravni Kharale)* | [`docs/submission/a5-performance-security.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/submission/a5-performance-security.md) |

---

## Team Member 4: Shreyshi Bidkar

| Week / Milestone | Tasks Done | Concept Applied | Challenge *(Personal Note)* | What I Learned *(Personal Note)* | Evidence Link |
|---|---|---|---|---|---|
| Week 1–2 | Reviewed registration/login form labels, contrast readability, and keyboard navigation behavior. | Usability | *(To be completed by Shreyshi Bidkar)* | *(To be completed by Shreyshi Bidkar)* | [`images/after-02-donor-register.png`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/images/after-02-donor-register.png) |
| Week 3–4 | Verified role navigation consistency across Donor, Hospital, BloodBank, and Admin portals for HCI notes. | Usability & Architecture | *(To be completed by Shreyshi Bidkar)* | *(To be completed by Shreyshi Bidkar)* | [`docs/submission/a4-design-process-outline.md`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/submission/a4-design-process-outline.md) |
| Week 5–6 | Assisted with reviewing the A5 performance/security slide outline, video script timing, and final report assembly. | Security & Performance | *(To be completed by Shreyshi Bidkar)* | *(To be completed by Shreyshi Bidkar)* | [`docs/submission/Donora_Required_Changes_and_Action_Plan.pdf`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/docs/submission/Donora_Required_Changes_and_Action_Plan.pdf) |
