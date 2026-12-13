# Open Questions, Architectural Discrepancies & Codebase Observations

## 1. Overview

This document records architectural nuances, discrepancies between traditional SRS expectations and the as-built code, and open engineering questions identified during the architectural and UML analysis of the **BloodDonationApp** (Donora) codebase.

---

## 2. Identified Discrepancies & Engineering Questions

### 2.1. Database Migration Strategy (`EnsureCreated` vs. `Database.Migrate`)
* **Code Implementation**:
  - In `Program.cs` and `Data/DbInitializer.cs`, database creation is performed using `context.Database.EnsureCreated()`.
  - When running in `Development`, `context.Database.EnsureDeleted()` is executed on every startup, completely wiping and reseeding the SQLite database.
  - The repository contains migration files under `BloodDonationApp/Migrations/`, but `context.Database.Migrate()` is never invoked.
* **SRS / Document Implication**:
  - SRS FR-9 and production deployment manuals standardly specify incremental schema migration pipelines via EF Core migrations (`__EFMigrationsHistory`).
* **Open Question**:
  - Should the startup pipeline in `Program.cs` be updated to invoke `context.Database.Migrate()` in production environments instead of `EnsureCreated()`, and should development data persistence be preserved rather than wiped on restart?

---

### 2.2. Global vs. Multi-Tenant Blood Bank Inventory
* **Code Implementation**:
  - In `Core/Entities/`, `BloodBank` and `Hospital` exist as independent relational entities with registration and login.
  - However, the `BloodInventory` table has no `BloodBankId` or `LocationId` foreign key. It stores exactly 8 global rows—one for each ABO/Rh group (`A+`, `A-`, `B+`, `B-`, `AB+`, `AB-`, `O+`, `O-`).
  - When any blood bank updates stock via `BloodBankController.UpdateStock` or confirms a donation, it modifies the central pool.
* **SRS / Document Implication**:
  - SRS specifications may anticipate each blood bank tracking its own localized stock inventory.
* **Open Question**:
  - Is Donora designed as a **centralized regional blood clearinghouse** (where inventory represents the aggregated municipal blood stock), or should `BloodInventory` be partitioned by blood bank organization (`BloodBankId`)?

---

### 2.3. Role Terminology Inconsistency: `User` vs. `Donor`
* **Code Implementation**:
  - In MVC session cookies (`AccountController.UserLogin`), a registered donor is given `UserRole = "User"`.
  - In JWT tokens issued by `ApiAuthController` (`POST /api/v1/auth/login`), the role claim is emitted as `ClaimTypes.Role = "Donor"`.
  - In `Filters/AuthFilter.cs`, the filter validates `RequiredRole == "User"`.
  - In `Program.cs` session mapper middleware, it maps `UserRole == "User"` to `ClaimTypes.Role = "Donor"`.
* **SRS / Document Implication**:
  - Standard SRS documentation references the actor as `Donor`.
* **Open Question**:
  - Should `UserRole` in session state and `AuthFilter` be refactored to use `"Donor"` consistently across both MVC and REST API layers to prevent confusion?

---

### 2.4. SignalR Client Script Inclusion on Public Layout
* **Code Implementation**:
  - `wwwroot/js/site.js` contains client-side event handlers for real-time inventory updates (`ReceiveInventoryUpdate`) that dynamically mutate `#inventory-card-{id}` DOM elements.
  - However, the SignalR client library (`<script src=".../signalr.min.js">`) is only loaded in `_AdminLayout.cshtml`, `_UserLayout.cshtml`, `_HospitalLayout.cshtml`, and `_BloodBankLayout.cshtml`.
  - It is omitted from `Views/Shared/_Layout.cshtml` (the public layout).
* **SRS / Document Implication**:
  - SRS FR-2.5 and FR-6.4 state that public visitors viewing the public inventory page (`/Inventory/Index` or `/Home/Index`) see real-time updates.
* **Open Question**:
  - Should `signalr.min.js` and `/notificationHub` connection bootstrapping be included in `_Layout.cshtml` so that unauthenticated public visitors also receive live stock updates without page refreshing?

---

### 2.5. Anonymous Blood Request Requester Privacy vs. Emergency Visibility
* **Code Implementation**:
  - `BloodRequest.cs` defines `public bool IsAnonymous { get; set; } = false;`.
  - However, `Views/BloodRequest/List.cshtml` and `Views/Shared/_EmergencyAlert.cshtml` render `PatientName`, `Hospital`, `City`, and `ContactNumber` directly without conditional masking based on `IsAnonymous`.
* **SRS / Document Implication**:
  - Anonymity requirements typically mandate that patient names or private contact numbers are masked or routed through an intermediary when `IsAnonymous == true`.
* **Open Question**:
  - When `IsAnonymous` is true, should the patient name be displayed as "Confidential Patient" and contact inquiries routed exclusively through the facility coordinator?

---

### 2.6. Camp Registration Attendance Lifecycle (`Attended` Status)
* **Code Implementation**:
  - `Core/Entities/CampRegistration.cs` includes a model comment: `// Registered, Cancelled, Attended`.
  - `CampController.cs` provides actions for `Register` (`Status = "Registered"`) and `CancelRegistration` (`Status = "Cancelled"`).
  - No controller action or admin workflow exists to transition a registration to `"Attended"`.
* **SRS / Document Implication**:
  - Donation drive management usually tracks actual donor attendance to calculate turnout ratios and award camp-specific badges.
* **Open Question**:
  - Should an admin action or QR scanner workflow be added to `CampController` / `AdminController` to check-in attendees and set `Status = "Attended"`?

---

### 2.7. Web Authentication Architecture (Session vs. CookieAuthenticationHandler)
* **Code Implementation**:
  - Front-end authentication is handled via `HttpContext.Session` with a sliding 30-minute expiration tracked through `LastActivityAt`.
  - Standard ASP.NET Core cookie authentication (`builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)`) is not used for the web frontend; instead, custom middleware copies session values into `ClaimsPrincipal`.
* **SRS / Document Implication**:
  - Enterprise ASP.NET Core architectures commonly use standard cookie authentication middleware with built-in antiforgery protection, sliding expiration, and principal serialization.
* **Open Question**:
  - Should the application be migrated to the native `CookieAuthenticationDefaults.AuthenticationScheme` in a future release to eliminate reliance on session-to-claims principal synchronization middleware?
