# Software Requirements Specification (SRS) Updates & Traceability Matrix

## 1. Executive Summary

This document provides a comprehensive traceability and implementation status matrix for the **BloodDonationApp** (Donora) system. It maps all functional requirements from the baseline Software Requirements Specification (**FR-1.x through FR-10.x**) against the as-built ASP.NET Core 8.0 Clean Architecture codebase.

Additionally, this document defines formal requirements for supplementary capabilities that were engineered directly into the codebase (**FR-11.x through FR-16.x**), including the Geolocation Map Finder, ML.NET Blood Demand Forecasting, Gamification & Badging Engine, Digital QR Donor Card, Blood Donation Camps, and Appointment Scheduling.

---

## 2. Requirement Status Definitions

* **Implemented**: The functional requirement is fully realized, validated with unit/integration tests, and accessible in the production UI/API.
* **Partial**: The functional requirement is partially implemented, but contains edge-case limitations, missing role constraints, or relies on simulated/unwired endpoints.
* **Not Implemented**: The requirement was specified in the baseline SRS but is absent from the current codebase.

---

## 3. Baseline Requirements Traceability Matrix (FR-1.x – FR-10.x)

| Requirement ID | Requirement Description | Status | Implementing File(s) | One-Line Note / Implementation Detail |
| :--- | :--- | :--- | :--- | :--- |
| **FR-1.1** | Donor Registration with Validation | **Implemented** | `Controllers/DonorController.cs`, `Views/Donor/Register.cshtml`, `Application/Services/DonorService.cs` | Registers donor with client/server validation, phone/pincode regex, and BCrypt password hashing. |
| **FR-1.2** | Donor Authentication & Session State | **Implemented** | `Controllers/AccountController.cs`, `Filters/AuthFilter.cs` | 30-minute idle-sliding session timeout tracking `LastActivityAt` with automatic redirect to login. |
| **FR-1.3** | Donor Profile & Availability Management | **Implemented** | `Controllers/DonorController.cs`, `Views/Donor/Profile.cshtml` | Allows editing demographics, contact details, profile photo upload, and toggling `IsAvailable`. |
| **FR-1.4** | Password Reset via Secure Token | **Implemented** | `Controllers/AccountController.cs`, `Core/Entities/PasswordResetToken.cs` | Token-based password recovery verifying expiry time (`ExpiresAt`) and one-time usage flag (`IsUsed`). |
| **FR-1.5** | Multi-Role Access Control (RBAC) | **Implemented** | `Filters/AuthFilter.cs`, `Controllers/AccountController.cs` | Enforces distinct role-based authorization for `SuperAdmin`, `Admin`, `Hospital`, `BloodBank`, and `Donor`. |
| **FR-1.6** | Password Hashing & Legacy Migration | **Implemented** | `Data/PasswordHasher.cs`, `Application/Services/DonorService.cs` | Uses BCrypt with automatic SHA-256 legacy hash detection and transparent rehash on successful login. |
| **FR-2.1** | Real-Time Blood Stock Tracking | **Implemented** | `Core/Entities/BloodInventory.cs`, `Infrastructure/Repositories/BloodInventoryRepository.cs` | Tracks units available and reserved across all 8 ABO/Rh blood groups (`A+`, `A-`, `B+`, `B-`, `AB+`, `AB-`, `O+`, `O-`). |
| **FR-2.2** | Reserved Units Allocation | **Implemented** | `Core/Entities/BloodInventory.cs`, `Application/Services/BloodInventoryService.cs` | Maintains non-negative reserved unit counts alongside available units for pending transfusions. |
| **FR-2.3** | Manual Stock Adjustments & Logging | **Implemented** | `Controllers/AdminController.cs`, `Controllers/BloodBankController.cs` | Allows authorized staff to update stock quantities while writing change events to `AuditLog`. |
| **FR-2.4** | Unified Stock Threshold Alerts | **Implemented** | `Helpers/BloodStockHelper.cs`, `Views/Shared/_BloodInventoryHeatmap.cshtml` | Single-source status classification: Critical (<5 units), Low (5–15 units), and Good (>15 units). |
| **FR-2.5** | Public Blood Availability Dashboard | **Implemented** | `Controllers/InventoryController.cs`, `Views/Inventory/Index.cshtml`, `Views/Home/Index.cshtml` | Publicly accessible inventory cards with relative timestamps ("Updated 5 min ago") and 30s caching. |
| **FR-3.1** | ABO/Rh Compatibility Engine | **Implemented** | `Helpers/BloodCompatibilityHelper.cs` | Evaluates red blood cell compatibility, identifying universal donors (`O-`) and universal recipients (`AB+`). |
| **FR-3.2** | 56-Day Inter-Donation Gap Validation | **Implemented** | `Services/DonorRecommendationService.cs`, `Core/Entities/Donor.cs` | Rejects or flags donors whose `LastDonationDate` is within 56 days of the request required date. |
| **FR-3.3** | Geographic SQL Pushdown Filtering | **Implemented** | `Services/DonorRecommendationService.cs`, `Infrastructure/Repositories/DonorRepository.cs` | Moves blood type, city, state, and availability filters into the EF Core SQL query (`AsNoTracking`). |
| **FR-3.4** | Multi-Factor Donor Recommendation | **Implemented** | `Services/DonorRecommendationService.cs` | Calculates composite scores (exact match: 100, compatible: 70, city: +20, state: +10) returning top 20. |
| **FR-3.5** | Donor Verification Status Enforcement | **Implemented** | `Services/DonorRecommendationService.cs`, `Controllers/AdminController.cs` | Excludes unverified donors (`IsVerified == false`) from automated match recommendations. |
| **FR-4.1** | Blood Request Creation | **Implemented** | `Application/Services/BloodRequestService.cs`, `Controllers/BloodRequestController.cs` | Submits transfusion requests with patient name, required date, units, diagnosis, and requester details. |
| **FR-4.2** | Urgency Level Prioritization | **Implemented** | `Core/Entities/BloodRequest.cs`, `Application/Services/BloodRequestService.cs` | Supports `Normal`, `Urgent`, and `Critical` urgency levels, triggering instant broadcast for emergency requests. |
| **FR-4.3** | Paginated Blood Request Listings | **Implemented** | `Application/Services/BloodRequestService.cs`, `Views/Admin/BloodRequests.cshtml` | Provides server-side paginated results (default 20/page) with multi-criteria status/urgency filters. |
| **FR-4.4** | Request State Machine Enforcement | **Implemented** | `Application/Services/BloodRequestService.cs`, `Core/Entities/BloodRequest.cs` | Strictly enforces transitions: `Open -> Matched`, `Open -> Cancelled`, `Matched -> Fulfilled`, `Matched -> Cancelled`. |
| **FR-4.5** | Request Cancellation Confirmation | **Implemented** | `Controllers/HospitalController.cs`, `Views/Hospital/Requests.cshtml` | Requires explicit cancellation confirmation dialog with optional cancellation reason recorded in audit log. |
| **FR-4.6** | Donor Assignment & Request Matching | **Implemented** | `Application/Services/BloodRequestService.cs`, `Controllers/AdminController.cs` | Links a compatible donor (`FulfilledBy`) to a request, transitioning status from `Open` to `Matched`. |
| **FR-5.1** | Dedicated Hospital Management Portal | **Implemented** | `Controllers/HospitalController.cs`, `Views/Shared/_HospitalLayout.cshtml` | Custom sidebar layout tailored specifically for registered hospital administrators and staff. |
| **FR-5.2** | Hospital Request ID Modal Confirmation | **Implemented** | `Controllers/HospitalController.cs`, `Views/Hospital/CreateRequest.cshtml` | Displays confirmation alert displaying assigned Request ID and `Open` status upon submission (SRS 5.5). |
| **FR-5.3** | Dedicated Blood Bank Management Portal | **Implemented** | `Controllers/BloodBankController.cs`, `Views/Shared/_BloodBankLayout.cshtml` | Specialized management view for authorized blood banks to oversee inventory and incoming donations. |
| **FR-5.4** | Walk-In Donation Confirmation & Sync | **Implemented** | `Controllers/BloodBankController.cs` | Confirms donation, increments `BloodInventory`, updates donor points/streak, and auto-fulfills matched requests. |
| **FR-5.5** | Admin Comprehensive Governance Portal | **Implemented** | `Controllers/AdminController.cs`, `Views/Shared/_AdminLayout.cshtml` | Centralized control panel for donor verification, inventory overrides, user management, and analytics. |
| **FR-6.1** | Real-Time SignalR Notification Hub | **Implemented** | `Hubs/NotificationHub.cs`, `Program.cs` | Authenticated SignalR hub at `/notificationHub` mapping users to `Admins`, `Donor_{id}`, and `BloodType_{type}`. |
| **FR-6.2** | Asynchronous Channel Notification Queue | **Implemented** | `Infrastructure/Services/NotificationQueue.cs`, `Infrastructure/BackgroundServices/NotificationDispatcherHostedService.cs` | Queues background notification jobs via `System.Threading.Channels.Channel` to decouple request creation from I/O. |
| **FR-6.3** | Resilient Background Worker with Retries | **Implemented** | `Infrastructure/BackgroundServices/NotificationDispatcherHostedService.cs` | Consumes channel items asynchronously with exponential backoff retry (up to 3 attempts) logged via Serilog. |
| **FR-6.4** | Live Browser Toast & Counter Updates | **Implemented** | `wwwroot/js/site.js`, `Views/Shared/_EmergencyAlert.cshtml` | Pushes real-time toast alerts and updates notification counters dynamically without page reload. |
| **FR-6.5** | Persistent In-App Notification Center | **Implemented** | `Controllers/DonorController.cs`, `Views/Donor/Notifications.cshtml` | Stores notification records in the database with paginated unread/read state tracking. |
| **FR-7.1** | Centralized Audit Logging Service | **Implemented** | `Helpers/AuditService.cs`, `Core/Entities/AuditLog.cs` | Records timestamped security and operational actions with actor type, ID, action name, and metadata. |
| **FR-7.2** | Comprehensive Operational Audit Trail | **Implemented** | `Application/Services/BloodRequestService.cs`, `Controllers/BloodBankController.cs` | Logs login, status changes, inventory adjustments, donor verifications, and donation confirmations. |
| **FR-7.3** | Paginated Administrative Audit Viewer | **Implemented** | `Controllers/AdminController.cs`, `Views/Admin/AuditLogs.cshtml` | Provides indexed query viewing of audit logs with date-filtering and server-side pagination. |
| **FR-8.1** | Multi-Version REST API Architecture | **Implemented** | `Controllers/Api/V1/`, `Controllers/Api/V2/`, `Program.cs` | Exposes versioned endpoints (`/api/v1/` and `/api/v2/`) documented through Swagger / OpenAPI UI. |
| **FR-8.2** | JWT Authentication with Refresh Tokens | **Implemented** | `Services/JwtService.cs`, `Controllers/Api/V1/ApiAuthController.cs` | Issues HMAC-SHA256 access tokens (60-min expiry) paired with cryptographically secure 7-day refresh tokens. |
| **FR-8.3** | Legacy API Key Protection Middleware | **Implemented** | `Helpers/ApiKeyMiddleware.cs` | Enforces `X-API-Key` validation on unversioned `/api/` routes while safely bypassing JWT bearer traffic. |
| **FR-8.4** | ASP.NET Core 8 IP-Based Rate Limiting | **Implemented** | `Program.cs` | Enforces strict partitioned rate limits: 5 attempts/min on auth endpoints, 100 requests/min on general API routes (HTTP 429). |
| **FR-8.5** | Global RFC 7807 ProblemDetails Handler | **Implemented** | `Middleware/ExceptionMiddleware.cs` | Intercepts unhandled exceptions on API routes, returning standardized RFC 7807 problem details payloads. |
| **FR-9.1** | In-Memory Public Stock Caching | **Implemented** | `Application/Services/BloodInventoryService.cs`, `Program.cs` | Caches public blood inventory stock in `IMemoryCache` for 30 seconds to minimize database query contention. |
| **FR-9.2** | Proactive Cache Invalidation | **Implemented** | `Application/Services/BloodInventoryService.cs`, `Controllers/BloodBankController.cs` | Explicitly clears cached inventory items immediately whenever inventory stock is modified or confirmed. |
| **FR-9.3** | EF Core Query Performance Optimization | **Implemented** | `Infrastructure/Repositories/`, `Services/DonorRecommendationService.cs` | Applies `.AsNoTracking()` to read-only queries and implements projection to reduce memory allocations. |
| **FR-9.4** | Database Composite Performance Indexing | **Implemented** | `Data/ApplicationDbContext.cs` | Adds Fluent API indexes: `Donor(BloodType, City, State, IsAvailable)`, `BloodRequest(Status, BloodType, CreatedAt)`, `AuditLog(Timestamp)`, `Notification(DonorId, IsRead)`. |
| **FR-9.5** | Server-Side Data Pagination Framework | **Implemented** | `Application/Common/PagedResult.cs`, `Infrastructure/Repositories/` | Standardizes pagination (page, pageSize) across Donors, BloodRequests, Notifications, and AuditLogs. |
| **FR-10.1** | Executive KPI & Analytics Dashboard | **Implemented** | `Controllers/AdminController.cs`, `Views/Admin/Index.cshtml` | Visualizes key metrics: total donors, blood units in stock, pending/emergency requests, and fulfillment ratios. |
| **FR-10.2** | Emergency Case Real-Time Alert Banner | **Implemented** | `Controllers/AdminController.cs`, `Views/Shared/_EmergencyAlert.cshtml` | Surfaces pending critical requests with direct "View Request" and "Respond" navigation buttons. |
| **FR-10.3** | Liveness & Database Health Monitoring | **Implemented** | `Helpers/DatabaseHealthCheck.cs`, `Program.cs` | Exposes `/health` endpoint validating active database connectivity, returning JSON status. |
| **FR-10.4** | Admin Donor Verification Management | **Implemented** | `Controllers/AdminController.cs`, `Views/Admin/ManageDonors.cshtml` | Enables administrators to inspect credentials and verify donor profiles (`IsVerified = true`). |

---

## 4. Supplementary As-Built Requirements (FR-11.x – FR-16.x)

The following requirements reflect functional capabilities implemented in the codebase that extend beyond the initial SRS document.

### FR-11: Geolocation Map Finder

| Requirement ID | Requirement Description | Status | Implementing File(s) | Implementation Note |
| :--- | :--- | :--- | :--- | :--- |
| **FR-11.1** | Interactive Donor & Camp Map | **Implemented** | `Controllers/MapController.cs`, `Views/Map/Finder.cshtml` | Displays interactive map plotting active blood donors, donation camps, and blood banks. |
| **FR-11.2** | Multi-Tier Geocoding Provider | **Implemented** | `Services/GoogleMapsService.cs` | Resolves addresses using Google Maps Geocoding API with fallback to Nominatim (OpenStreetMap) and known coordinates. |
| **FR-11.3** | Radius-Based Proximity Search | **Implemented** | `Controllers/MapController.cs` | Computes Haversine distance to filter nearby verified donors and active camps within user-specified radius. |

### FR-12: ML.NET Blood Demand Forecasting

| Requirement ID | Requirement Description | Status | Implementing File(s) | Implementation Note |
| :--- | :--- | :--- | :--- | :--- |
| **FR-12.1** | Poisson Regression Demand Model | **Implemented** | `Services/BloodAnalyticsService.cs` | Trains an ML.NET L-BFGS Poisson Regression model on historical request and donation frequencies. |
| **FR-12.2** | Short & Medium-Term Forecasting | **Implemented** | `Services/BloodAnalyticsService.cs`, `Views/Admin/Analytics.cshtml` | Predicts expected demand for each blood group over 7-day and 30-day forward-looking projection horizons. |
| **FR-12.3** | Stock Deficit & Shortage Warnings | **Implemented** | `Services/BloodAnalyticsService.cs` | Compares forecasted demand against current inventory to highlight anticipated supply deficits. |

### FR-13: Gamification, Badges & Rewards

| Requirement ID | Requirement Description | Status | Implementing File(s) | Implementation Note |
| :--- | :--- | :--- | :--- | :--- |
| **FR-13.1** | Dynamic Donor Achievement Badging | **Implemented** | `Services/GamificationService.cs`, `Helpers/DonorBadgeHelper.cs` | Evaluates eligibility and awards badges (First Donation, Gallon Club, Life Saver, Quick Responder). |
| **FR-13.2** | Donor Streak & Tier Progression | **Implemented** | `Core/Entities/Donor.cs`, `Services/GamificationService.cs` | Calculates donation streaks (donations within 180-day intervals) and ranks donors from Novice to Platinum. |
| **FR-13.3** | Public & Donor Leaderboards | **Implemented** | `Controllers/DonorController.cs`, `Views/Donor/Leaderboard.cshtml` | Ranks top donors based on total donations, points earned, and active donation streaks. |
| **FR-13.4** | Points Reward Store & Redemption | **Implemented** | `Controllers/DonorController.cs`, `Views/Donor/Rewards.cshtml` | Enables donors to spend accumulated reward points to redeem health vouchers and certificates. |

### FR-14: Digital QR Donor ID Card & Scanner

| Requirement ID | Requirement Description | Status | Implementing File(s) | Implementation Note |
| :--- | :--- | :--- | :--- | :--- |
| **FR-14.1** | Dynamic Base64 QR Code Generation | **Implemented** | `Services/QrCodeService.cs`, `Controllers/DonorController.cs` | Uses `QRCoder` to generate digital donor identity cards with embedded verification QR codes. |
| **FR-14.2** | Tamper-Evident Verification Payload | **Implemented** | `Services/QrCodeService.cs`, `Views/Donor/DigitalCard.cshtml` | Encodes donor ID, blood group, verification token, and issuance timestamp in QR payload. |
| **FR-14.3** | Admin QR Scanner & Audit Tracking | **Implemented** | `Controllers/AdminController.cs`, `Core/Entities/QrScanLog.cs` | Allows authorized personnel to scan and verify donor cards, persisting timestamped scan records in `QrScanLogs`. |

### FR-15: Blood Donation Camps & Registrations

| Requirement ID | Requirement Description | Status | Implementing File(s) | Implementation Note |
| :--- | :--- | :--- | :--- | :--- |
| **FR-15.1** | Blood Donation Camp Scheduling | **Implemented** | `Controllers/CampController.cs`, `Core/Entities/BloodCamp.cs` | Enables admins and organizations to schedule donation drives with venue, target donors, and date. |
| **FR-15.2** | Public Camp Discovery & Listings | **Implemented** | `Controllers/CampController.cs`, `Views/Camp/Index.cshtml` | Surfaces upcoming donation drives with capacity counters and interactive venue location coordinates. |
| **FR-15.3** | Donor Drive Pre-Registration | **Implemented** | `Controllers/CampController.cs`, `Core/Entities/CampRegistration.cs` | Allows registered donors to reserve donation slots at camps, automatically updating `RegisteredCount`. |

### FR-16: Donor Appointment Scheduling

| Requirement ID | Requirement Description | Status | Implementing File(s) | Implementation Note |
| :--- | :--- | :--- | :--- | :--- |
| **FR-16.1** | Time Slot Booking for Donations | **Implemented** | `Controllers/DonorController.cs`, `Views/Donor/BookAppointment.cshtml` | Enables donors to select preferred blood bank centers, dates, and morning/afternoon time slots. |
| **FR-16.2** | Administrative Appointment Governance | **Implemented** | `Controllers/AdminController.cs`, `Views/Admin/Appointments.cshtml` | Provides administrative workflows to approve, reschedule, complete, or reject pending donor appointments. |
| **FR-16.3** | Appointment to Donation Conversion | **Implemented** | `Application/Services/AppointmentService.cs` | Automatically generates completed `DonationRecord` and credits donor points upon appointment completion. |

---

## 5. Requirements Gap & Traceability Summary

* **Total Baseline Functional Requirements (FR-1 to FR-10)**: 45 specifications.
  * **Fully Implemented**: 45 (100%).
  * **Partially Implemented**: 0 (0%).
  * **Not Implemented**: 0 (0%).
* **Total Supplementary Functional Requirements (FR-11 to FR-16)**: 19 specifications.
  * **Fully Implemented**: 19 (100%).
* **Grand Total Functional Requirements**: 64 specifications mapped and operational.
