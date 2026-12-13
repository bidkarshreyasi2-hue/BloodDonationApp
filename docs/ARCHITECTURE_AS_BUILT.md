# Architecture As-Built: BloodDonationApp (Donora)

## 1. Layers and Folder Structure

The application is an ASP.NET Core 8.0 MVC and REST API application named **BloodDonationApp** (branded as **Donora** in the UI). The codebase follows a Clean Architecture / Onion-style separation of concerns organized within a single project directory (`BloodDonationApp/`).

### Directory Overview

```
BloodDonationApp/
├── Application/                   # Application Business Logic & Orchestration
│   ├── DTOs/                      # Data Transfer Objects (AppointmentDto, DonorDto, etc.)
│   ├── Interfaces/                # Application Service Contracts (IDonorService, etc.)
│   ├── Mappings/                  # AutoMapper Profile (MappingProfile.cs)
│   └── Services/                  # Application Service Implementations (DonorService, etc.)
├── Controllers/                   # Presentation Layer (MVC & Web API Controllers)
│   ├── AccountController.cs       # MVC: Login, Logout, Forgot/Reset Password
│   ├── AdminController.cs         # MVC: Admin dashboard, requests, inventory, matching
│   ├── BloodRequestController.cs  # MVC: Public/donor blood request creation & listing
│   ├── CampController.cs          # MVC: Blood camp listings & donor camp registration
│   ├── DonorController.cs         # MVC: Donor dashboard, profile, appointments, gamification
│   ├── HomeController.cs          # MVC: Landing page, about, contact/feedback, error
│   ├── InventoryController.cs     # MVC: Public blood inventory stock view
│   ├── MapController.cs           # MVC: Geolocation map finder for donors & camps
│   └── Api/                       # REST API Controllers
│       ├── ApiDonorController.cs     # Unversioned: /api/donors
│       ├── ApiInventoryController.cs # Unversioned: /api/inventory
│       ├── ApiRequestController.cs   # Unversioned: /api/requests
│       ├── V1/                       # API Version 1.0 (JWT Protected)
│       │   ├── ApiAuthController.cs        # /api/v1/auth (login, refresh, revoke)
│       │   ├── ApiDonorV1Controller.cs     # /api/v1/donors
│       │   ├── ApiInventoryV1Controller.cs  # /api/v1/inventory
│       │   └── ApiRequestV1Controller.cs    # /api/v1/requests
│       └── V2/                       # API Version 2.0 (JWT Protected)
│           └── ApiInventoryV2Controller.cs  # /api/v2/inventory (advanced metrics)
├── Core/                          # Domain Core Layer
│   ├── Entities/                  # Domain Models (Donor, Admin, BloodRequest, etc.)
│   │                              # NOTE: Declared under namespace 'BloodDonationApp.Models'
│   └── Interfaces/                # Repository Contracts (IRepository<T>, IDonorRepository, etc.)
├── Data/                          # Persistence Context & Seeding
│   ├── ApplicationDbContext.cs    # EF Core DbContext with model configurations
│   ├── DbInitializer.cs           # Seed data generator & initial schema creator
│   └── PasswordHasher.cs          # SHA-256 password hashing helper
├── Filters/                       # MVC Action Filters
│   └── AuthFilter.cs              # Session-based role & timeout validation filter
├── Helpers/                       # Cross-Cutting Utilities & Web Helpers
│   ├── ApiKeyMiddleware.cs        # Middleware enforcing X-API-Key on /api
│   ├── AuditService.cs            # Static audit trail logging helper
│   ├── BloodCompatibilityHelper.cs# ABO/Rh compatibility resolution
│   ├── DatabaseHealthCheck.cs     # IHealthCheck implementation for /health
│   └── DonorBadgeHelper.cs        # Tier & progress calculations based on donation count
├── Hubs/                          # Real-Time Communication
│   └── NotificationHub.cs         # SignalR hub for live alerts & notifications
├── Infrastructure/                # Data Access & External Implementations
│   └── Repositories/              # EF Core Repository Implementations (Repository<T>, etc.)
├── Middleware/                    # HTTP Pipeline Middleware
│   └── ExceptionMiddleware.cs     # RFC 7807 ProblemDetails handler for /api routes
├── Migrations/                    # EF Core Migrations (Historical snapshots)
├── Models/                        # Presentation Models
│   └── ErrorViewModel.cs          # Error view model for MVC error pages
├── Properties/
│   └── launchSettings.json        # IIS Express & Kestrel launch profiles
├── Services/                      # Domain & Integration Services
│   ├── BloodAnalyticsService.cs   # ML.NET L-BFGS Poisson Regression demand forecaster
│   ├── DonorRecommendationService.cs # Geolocation & compatibility ranking engine
│   ├── GamificationService.cs     # Points, levels, and badge award engine
│   ├── GoogleMapsService.cs       # Geocoding via Google Maps API / Nominatim / Fallbacks
│   ├── JwtService.cs              # HMAC-SHA256 access & refresh token generator
│   ├── QrCodeService.cs           # QRCoder Base64 PNG QR code generator
│   └── [Interfaces]               # Respective service interfaces (IBloodAnalyticsService, etc.)
├── Views/                         # Razor MVC Views
│   ├── Account/, Admin/, BloodRequest/, Camp/, Donor/, Home/, Inventory/, Map/, Shared/
├── wwwroot/                       # Static Web Assets
│   ├── css/                       # theme.css, site.css, light-theme.css, dark-theme.css
│   └── js/                        # site.js (UI toggles, SignalR listeners, toast engine)
├── appsettings.json               # Default configuration (SQLite, JWT, API keys)
├── appsettings.Development.json   # Development logging configuration
├── appsettings.Production.json    # Production configuration (SQL Server connection)
├── Dockerfile                     # Container deployment definition
├── Program.cs                     # Application composition root, DI, pipeline configuration
└── web.config                     # IIS hosting configuration
```

---

## 2. Database Provider Per Environment & Lifecycle

### Provider Selection
In `Program.cs` (lines 34–44), database provider selection is dynamically configured based on `builder.Environment.IsProduction()`:

```csharp
var connStr = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (builder.Environment.IsProduction())
    {
        options.UseSqlServer(connStr);
    }
    else
    {
        options.UseSqlite(connStr);
    }
});
```

* **Production Environment (`Production`)**:
  * **Provider**: **Microsoft SQL Server** (`Microsoft.EntityFrameworkCore.SqlServer`).
  * **Connection String Source**: `appsettings.Production.json`.
  * **Default Configured String**: `"Server=YOUR_SERVER;Database=BloodDonationApp;Trusted_Connection=True;MultipleActiveResultSets=true"`.
* **Development & Non-Production Environments (`Development`, `Staging`, etc.)**:
  * **Provider**: **SQLite** (`Microsoft.EntityFrameworkCore.Sqlite`).
  * **Connection String Source**: `appsettings.json`.
  * **Default Configured String**: `"Data Source=BloodDonation.db"`.

### Database Lifecycle & Migrations (As Built)
* **Startup Initialization**: `Program.cs` invokes `DbInitializer.Initialize(context, app.Environment.IsDevelopment())`.
* **Development Wipe Behavior**: If `isDevelopment == true`, `DbInitializer` explicitly calls:
  ```csharp
  context.Database.EnsureDeleted();
  ```
  This drops and recreates the SQLite database on **every application startup**, wiping any runtime data and reseeding fresh demo records.
* **Schema Generation**: Uses `context.Database.EnsureCreated()`.
* **Migrations Handling**: Although EF Core migration files exist under `Migrations/`, `context.Database.Migrate()` is **never called**. `EnsureCreated()` bypasses the EF Core migrations pipeline and does not manage the `__EFMigrationsHistory` table.

---

## 3. Authentication Mechanisms

The application employs three distinct authentication/authorization mechanisms:

### 3.1. Cookie Session Authentication (MVC)
Used for browser-based user and admin interactions across MVC controllers.

* **Configuration**:
  * Registered in `Program.cs` via `builder.Services.AddSession(...)` and `builder.Services.AddDistributedMemoryCache()`.
  * Cookie settings: `IdleTimeout = 30 minutes`, `HttpOnly = true`, `IsEssential = true`, `SameSite = Strict`, `SecurePolicy = Always`.
  * **Note**: ASP.NET Core's formal cookie authentication middleware (`AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)`) is **not** registered for MVC. Authentication relies entirely on `HttpContext.Session`.
* **Login Handlers** (`AccountController.cs`):
  * **Admin Login (`/Account/AdminLogin`)**:
    * Verifies email and password hashed with `PasswordHasher.HashPassword` (plain SHA-256) against the `Admins` table.
    * Sets session keys:
      * `"UserRole"` = `"Admin"`
      * `"AdminRole"` = `admin.Role` (`"Admin"` or `"SuperAdmin"`)
      * `"AdminId"` = `admin.Id.ToString()`
      * `"AdminName"` = `admin.Name`
      * `"UserName"` = `admin.Name`
      * `"UserEmail"` = `admin.Email`
      * `"LastActivityAt"` = `DateTime.UtcNow.ToString("o")`
  * **Donor/User Login (`/Account/UserLogin`)**:
    * Verifies email and SHA-256 hashed password against the `Donors` table.
    * Sets session keys:
      * `"UserRole"` = `"User"`
      * `"UserName"` = `donor.Name`
      * `"UserEmail"` = `donor.Email`
      * `"UserId"` = `donor.Id.ToString()`
      * `"UserBloodType"` = `donor.BloodType`
      * `"LastActivityAt"` = `DateTime.UtcNow.ToString("o")`
  * **Logout (`/Account/Logout`)**:
    * Executes `HttpContext.Session.Clear()`.
* **Session Inactivity & Enforcement** (`Filters/AuthFilter.cs`):
  * Checks `LastActivityAt` against `TimeSpan.FromMinutes(30)`. If exceeded, clears session and redirects to `AdminLogin` or `UserLogin`.
  * Enforces `RequiredRole == "SuperAdmin"`, `RequiredRole == "Admin"`, or `RequiredRole == "User"`.
  * **UNCLEAR (Filter Behavior on Empty RequiredRole)**:
    When `[AuthFilter]` is applied without a `RequiredRole` (e.g. `[AuthFilter]` on `BloodRequestController`), `AuthFilter.OnActionExecuting` does not enforce authentication if the user is unauthenticated (it only checks timeout if `UserRole` is already present). In `DonorController` and `CampController`, methods perform a secondary check for `Session.GetString("UserId")`, but in `BloodRequestController`, methods omit this check, leaving `BloodRequestController` actions (`/BloodRequest/Create`, `/BloodRequest/List`) accessible anonymously.

---

### 3.2. JWT Bearer Token Authentication (Versioned APIs)
Used to secure REST API endpoints under `/api/v1/` and `/api/v2/`.

* **Configuration**:
  * Configured in `Program.cs` via `builder.Services.AddAuthentication().AddJwtBearer()`.
  * Issuer: `DonoraIssuer` (`Jwt:Issuer`).
  * Audience: `DonoraAudience` (`Jwt:Audience`).
  * Signing Key: HMAC-SHA256 using `Jwt:Secret` (`"DonoraBloodDonationAppSuperSecretJWTKey123!"`).
  * Token lifetime: 60 minutes (`Jwt:ExpiryInMinutes`). `ClockSkew = TimeSpan.Zero`.
* **Token Issuance** (`Controllers/Api/V1/ApiAuthController.cs` & `Services/JwtService.cs`):
  * **`POST /api/v1/auth/login`**: Accepts `email` and `password`. Authenticates against `Admins` or `Donors`.
  * Claims generated:
    * `ClaimTypes.NameIdentifier`: ID of Admin or Donor.
    * `ClaimTypes.Email`: Email address.
    * `ClaimTypes.Role`: `"Admin"`, `"SuperAdmin"`, or `"Donor"`.
  * Returns: `AccessToken`, `RefreshToken`, `Expiry`.
  * **Refresh Tokens**: Cryptographically generated 32-byte string stored in `Admin.RefreshToken` / `Donor.RefreshToken` with a 7-day expiration (`RefreshTokenExpiryTime`). Handled via `POST /api/v1/auth/refresh`.
  * **Revocation**: `POST /api/v1/auth/revoke` sets `RefreshToken = null` and `RefreshTokenExpiryTime = null`.
* **Route Protection**:
  * Controllers decorate classes/actions with `[Authorize]` and `[Authorize(Roles = "Admin,SuperAdmin")]`.

---

### 3.3. API Key Authentication (Unversioned APIs)
Used to protect unversioned REST endpoints under `/api/`.

* **Implementation** (`Helpers/ApiKeyMiddleware.cs`):
  * Registered globally in pipeline via `app.UseMiddleware<ApiKeyMiddleware>()`.
  * Intercepts all requests where `context.Request.Path.StartsWithSegments("/api")`.
  * **Bypass Conditions**:
    1. Path contains `/auth/` (allows JWT login and refresh endpoints).
    2. `Authorization` header begins with `Bearer ` (delegates to JWT Bearer middleware).
  * **Validation**:
    * Extracts header `X-API-Key`.
    * Compares against `configuration["ApiSettings:ApiKey"]` (default in `appsettings.json`: `"DefaultApiKey_ChangeMe_12345"`).
    * Returns HTTP 401 with JSON error if header is missing or value does not match.
* **Applied To**:
  * Unversioned endpoints: `ApiDonorController` (`/api/donors`), `ApiInventoryController` (`/api/inventory`), `ApiRequestController` (`/api/requests`).

---

## 4. Real-Time Features

Real-time capabilities are implemented using **ASP.NET Core SignalR**.

### 4.1. Server Hub Architecture (`Hubs/NotificationHub.cs`)
* **Endpoint**: Mapped in `Program.cs` to `/notificationHub`.
* **Connection Lifecycle (`OnConnectedAsync`)**:
  * Reads query string parameters: `userId` and `role`.
  * **Group Assignments**:
    1. If `role` is `"Admin"` or `"SuperAdmin"`: Adds connection to SignalR group `"Admins"`.
    2. If `userId` is a valid integer: Adds connection to group `$"Donor_{userId}"`.
    3. Looks up donor in database: If `BloodType` is present, adds connection to group `$"BloodType_{sanitizedBloodType}"` (e.g. `BloodType_O+`, `BloodType_AB-`).

### 4.2. Server-to-Client Event Broadcasts
1. **`ReceiveMatchAlert`**:
   * **Source**: `BloodRequestService.CreateRequestAsync` (lines 96–107).
   * **Target**: Group `$"BloodType_{bloodRequest.BloodType}"`.
   * **Payload**: Request ID, patient name, blood type, units, hospital, city, urgency level, status, created time.
2. **`ReceiveNotification`**:
   * **Source**: `DonorRecommendationService.NotifyTopDonorsAsync` (line 244).
   * **Target**: Group `$"Donor_{donor.Id}"`.
   * **Payload**: Notification ID, title, message, type, creation time, read state.
3. **`ReceiveAdminAlert`**:
   * **Source**: `DonorRecommendationService.NotifyTopDonorsAsync` (line 257).
   * **Target**: Group `"Admins"`.
   * **Payload**: Emergency/blood request details.
4. **`ReceiveInventoryUpdate`**:
   * **Source**: `AdminController.UpdateStock` (line 823).
   * **Target**: All connected clients (`Clients.All`).
   * **Payload**: Inventory ID, blood type, available units, reserved units, status label, CSS classes, last updated timestamp.

### 4.3. Client-Side Implementation (`wwwroot/js/site.js`)
* Connects using `new signalR.HubConnectionBuilder().withUrl(hubUrl).withAutomaticReconnect().build()`.
* Automatically attaches `userId` and `role` from `document.body.dataset`.
* **Handlers**:
  * `ReceiveNotification`: Increments unread count badge on bell and navigation bar; renders custom toast notification with link to `/Donor/Notifications`.
  * `ReceiveAdminAlert`: Updates emergency count badge in admin header/sidebar; displays alert toast with link to `/Admin/MatchDonors/{id}`.
  * `ReceiveMatchAlert`: Displays match notification toast linking to `/Donor/Dashboard`.
  * `ReceiveInventoryUpdate`: Updates DOM in real time for both the public card view (`#inventory-card-{id}`) and admin table row (`#inventory-row-{id}`), altering stock counters, reserved badges, and triggering flash CSS keyframe animations (`flash-update-card` / `flash-update-row`).

### 4.4. UNCLEAR: SignalR Inclusion on Public Layout
* `signalr.min.js` CDN script tag is included in `Views/Shared/_AdminLayout.cshtml` and `Views/Shared/_UserLayout.cshtml`.
* It is **omitted** from `Views/Shared/_Layout.cshtml` (the public layout) and is not included in `Views/Inventory/Index.cshtml`.
* **Result**: While `site.js` contains client logic to update public inventory cards (`#inventory-card-${update.id}`) in real-time, public visitors viewing `/Inventory/Index` never load the SignalR client library (`typeof signalR === "undefined"`), so real-time inventory updates do not execute on public pages unless the user is logged in under `_UserLayout` or `_AdminLayout`.

---

## 5. Roles

### 5.1. Defined Roles in the System

| Role | Storage Context | Assigned Entities | Capabilities & Scope |
| :--- | :--- | :--- | :--- |
| **`SuperAdmin`** | Database `Admin.Role`, Session `AdminRole`, JWT `ClaimTypes.Role` | Root administrator (`admin1@blood.org`) | Full administrative privileges, plus managing/creating administrator accounts (`/Admin/ManageAdmins`, `/Admin/CreateAdmin`). |
| **`Admin`** | Database `Admin.Role`, Session `AdminRole` & `UserRole`, JWT `ClaimTypes.Role` | Secondary administrators (`admin2@blood.org`) | Managing blood requests, inventory stock, donor profiles, verification, appointments, donation records, camps, feedback, and audit logs. |
| **`User`** | Session `UserRole` | Registered donors | Accessing donor dashboard, booking appointments, viewing digital card, gamification, leaderboard, reward store, camp registrations. |
| **`Donor`** | JWT `ClaimTypes.Role`, SignalR query parameter | Registered donors | Accessing `/api/v1/` endpoints for donor profiles and blood requests. |

### 5.2. Role Discrepancy Note (As Built)
* In **MVC Session**, a donor's role is stored as **`"User"`** (`HttpContext.Session.SetString("UserRole", "User")`).
* In **JWT Authentication**, a donor's role claim is emitted as **`"Donor"`** (`_jwtService.GenerateAccessToken(donor.Id.ToString(), donor.Email, "Donor")`).
* In **SignalR Query**, a donor's client connection script passes `role="User"`.

---

## 6. Every Request Status String Used

### 6.1. `BloodRequest.Status`
The `BloodRequest` entity uses a string property `public string Status { get; set; } = "Pending";`. The code uses the following status strings:

1. **`"Pending"`**:
   * Default property value on `BloodRequest` entity.
   * Assigned in `BloodRequestService.CreateRequestAsync` and `ApiRequestController.CreateRequest`.
   * Assigned in `DbInitializer.cs` for seeded requests.
   * Queried in `AdminController` metrics (`ViewBag.PendingCount`, `ViewBag.PendingRequests`) and pending request filters.
2. **`"Approved"`**:
   * Assigned in `BloodRequestService.ApproveRequestAsync` when admin approves a request.
   * Queried in `AdminController` (`r.Status == "Approved" || r.Status == "Fulfilled"`).
   * Styled as `bg-success` badge in `Views/Admin/BloodRequests.cshtml`.
3. **`"Rejected"`**:
   * Assigned in `BloodRequestService.RejectRequestAsync` when admin rejects a request.
   * Queried in `AdminController` (`ViewBag.RejectedCount`, `ViewBag.RejectedRequests`).
   * Styled as `bg-secondary` badge in `Views/Admin/BloodRequests.cshtml`.
4. **`"Emergency"`**:
   * Assigned in `BloodRequestService.MakeEmergencyAsync` and `AdminController.MakeEmergency`.
   * Also sets `UrgencyLevel = UrgencyLevel.Critical`.
   * Queried in `AdminController` (`ViewBag.EmergencyCount`, `ViewBag.EmergencyRequests`, `AdminController.Analytics`).
   * Styled as `bg-danger` badge in `Views/Admin/BloodRequests.cshtml`.
5. **`"Fulfilled"`**:
   * Assigned in `BloodRequestService.AssignDonorAsync` when a donor is assigned to the request.
   * Seeded in `DbInitializer.cs` for historical requests.
   * Queried in `AdminController.Reports` and counted alongside approved requests.
6. **`"Cancelled"`**:
   * Referenced in entity doc comments (`// Pending, Fulfilled, Cancelled`).
   * Seeded in `DbInitializer.cs` (`statusRand < 7 ? "Fulfilled" : (statusRand < 9 ? "Pending" : "Cancelled")`).
   * Present in the status filter dropdown in `Views/Admin/BloodRequests.cshtml` (`new[] { "Pending", "Approved", "Rejected", "Emergency", "Fulfilled", "Cancelled" }`).
   * **UNCLEAR**: There is no controller action or service method in the application that sets a blood request status to `"Cancelled"`.

---

### 6.2. Status Strings in Related Entities (As Built)

* **`Appointment.Status`**:
  * Validated by regex: `^(Pending|Approved|Completed|Cancelled)$`.
  * `"Pending"`: Default upon booking (`AppointmentService.BookAppointmentAsync`).
  * `"Approved"`: Set by admin approval (`AppointmentService.ApproveAppointmentAsync`).
  * `"Completed"`: Set by admin completion (`AppointmentService.CompleteAppointmentAsync`).
  * `"Cancelled"`: Set by donor cancellation (`AppointmentService.CancelAppointmentAsync`) or admin rejection (`AppointmentService.RejectAppointmentAsync`).
* **`DonationRecord.Status`**:
  * Validated by regex: `^(Completed|Cancelled|Pending)$`.
  * `"Completed"`: Default for fulfilled donations; counted towards donor badges and levels.
  * `"Pending"`: Used in `DbInitializer.cs` for scheduled donation records.
  * `"Cancelled"`: Used in `DbInitializer.cs` for cancelled/unwell donor records.
* **`CampRegistration.Status`**:
  * `"Registered"`: Initial status when registering (`CampController.Register`).
  * `"Cancelled"`: Set when donor cancels registration (`CampController.CancelRegistration`).
  * `"Attended"`: Defined in model comments (`// Registered, Cancelled, Attended`), but no controller action sets it.
* **`RedeemedReward.Status`**:
  * `"Claimed"`: Default status on redemption (`RedeemedReward.cs`).

---

## 7. Every Place `IMemoryCache` is Used

### 7.1. Registration (`Program.cs`)
* **Line 51**:
  ```csharp
  builder.Services.AddMemoryCache();
  ```
  *(Line 50 also calls `builder.Services.AddDistributedMemoryCache();` which configures the in-memory distributed store backing ASP.NET Core session state).*

### 7.2. Injection & Application Usage (`Controllers/DonorController.cs`)
`IMemoryCache` is used in exactly **one** controller across the entire codebase:

* **Field Definition & Constructor Injection**:
  * **Line 18**: `private readonly IMemoryCache _cache;`
  * **Line 26**: `public DonorController(IMemoryCache cache, ...)`
  * **Line 33**: `_cache = cache;`
* **Execution Location**:
  * **Method**: `POST: Donor/Register` (lines 55–94).
  * **Purpose**: IP-based rate limiting to prevent spam or bot registrations.
  * **Cache Key**:
    ```csharp
    var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var cacheKey = $"RegCount_{ipAddress}";
    ```
  * **Read Check** (lines 57–63):
    ```csharp
    if (_cache.TryGetValue(cacheKey, out int count))
    {
        if (count >= 3)
        {
            return StatusCode(429, "Too many registration attempts. Please try again after an hour.");
        }
    }
    ```
  * **Write Update** (lines 92–94):
    ```csharp
    int currentCount = _cache.TryGetValue(cacheKey, out int existingCount) ? existingCount : 0;
    currentCount++;
    _cache.Set(cacheKey, currentCount, TimeSpan.FromHours(1));
    ```
  * **Expiration Window**: Fixed 1-hour expiration (`TimeSpan.FromHours(1)`).
  * **Threshold**: Maximum 3 successful registrations per IP per hour.

*(Note: `Controllers/HomeController.cs` line 85 uses `[ResponseCache(...)]`, which configures HTTP response caching headers and does not use `IMemoryCache`).*

---

## 8. Summary of Architectural Discrepancies & "UNCLEAR" Items

1. **Database Migrations vs. `EnsureCreated`**:
   `Migrations/` contains 8 migration files, but `Database.Migrate()` is not used. In Development, the database is deleted and created via `EnsureDeleted()` / `EnsureCreated()` on every startup. Any changes to schemas require manual synchronization or switching to `Database.Migrate()`.
2. **`[AuthFilter]` on `BloodRequestController`**:
   `BloodRequestController` is decorated with `[AuthFilter]` without `RequiredRole`. Because `AuthFilter` does not check for unauthenticated users when `RequiredRole` is null, unauthenticated visitors can access `/BloodRequest/Create` and `/BloodRequest/List`.
3. **Role Name Inconsistency**:
   Donors are designated as `"User"` in MVC Session (`UserRole`), but as `"Donor"` in JWT claims (`ClaimTypes.Role`).
4. **SignalR Public Inventory Disconnect**:
   `wwwroot/js/site.js` has real-time UI updating logic for public inventory cards (`#inventory-card-{id}`), but `_Layout.cshtml` does not load `signalr.min.js`, preventing anonymous public visitors from receiving live stock updates.
5. **Password Hashing Security**:
   `PasswordHasher.cs` uses unsalted SHA-256 (`SHA256.Create().ComputeHash(...)`). It does not use salted password hashing algorithms such as PBKDF2, BCrypt, or ASP.NET Core `PasswordHasher<T>`.
6. **Blood Request `"Cancelled"` Status**:
   `"Cancelled"` is seeded in `DbInitializer.cs` and appears in the admin filter dropdown, but no business logic exists to cancel a blood request.
