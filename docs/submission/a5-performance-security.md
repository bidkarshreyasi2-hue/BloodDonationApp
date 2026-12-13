# A5 Presentation Outline: System Performance & Security Architecture

**Topic**: Donora Blood Donation Platform – Performance Optimization, Scalability Engineering, and Security Design  
**Target Video Duration**: 5 to 7 Minutes (~8 Slides)  
**Deliverable**: Slide-by-Slide Outline, Speaker Script, Benchmark Reference & Measurement Slots, and Threat Model

---

## Slide 1: Title & Architectural Overview
* **Estimated Duration**: 0:00 – 0:45 (45s)
* **Slide Title**: Donora Platform – Scalability, Performance & Security Engineering
* **Visual Elements**:
  - System architecture badge: ASP.NET Core 8 MVC + Web API (Clean Architecture).
  - High-level block diagram: Presentation $\rightarrow$ Application $\rightarrow$ Domain $\rightarrow$ Infrastructure with `IMemoryCache` and `System.Threading.Channels` background queue.
  - Bullet points:
    - Enterprise blood donation and transfusion orchestration system.
    - Scalability engineering: moving from synchronous in-memory filtering and blocking notifications to SQL pushdown, caching, and async queuing.
    - Defense-in-depth security model: BCrypt, JWT Bearer, API key middleware, session timeout, RBAC, authenticated SignalR, and audit logging.
* **Speaker Script**:
  > "Welcome. Today I am presenting the performance and security engineering implemented in Donora, an ASP.NET Core 8 blood donation management platform. In healthcare coordination systems, low latency under emergency spikes and strict data protection are both critical. In this presentation, I will cover the five performance bottlenecks we identified in the codebase, the optimizations implemented for each, our caching, rate-limiting, and background queue architecture, our k6 load-testing setup and benchmarks, and our defense-in-depth security design."

---

## Slide 2: Identified Bottlenecks & Targeted Optimizations
* **Estimated Duration**: 0:45 – 1:45 (60s)
* **Slide Title**: Root-Cause Analysis: 5 Critical Bottlenecks & Fixes
* **Visual Elements**:
  - Comparison table mapping file location to optimization and bottleneck removed:

| # | Bottleneck Location & Root Cause | Optimization Implemented | Bottleneck Removed |
|---|---|---|---|
| **1** | `Services/DonorRecommendationService.cs`<br>Loaded all compatible verified donors into RAM via `ToListAsync()` and filtered by state in C# memory. | **SQL Query Pushdown & Top-20 Cap**<br>Pushed blood compatibility, city, state, verification, and availability predicates into EF Core SQL query (`AsNoTracking()`), returning top 20. | Removes unnecessary full-table loads, excessive server memory allocation, and slow in-process filtering. |
| **2** | `Application/Services/BloodInventoryService.cs`<br>(backing `Controllers/InventoryController.cs`, `HomeController.cs`, and `AdminController.cs`)<br>Queried raw database on every public blood stock load. | **30-Second In-Memory Caching (`IMemoryCache`)**<br>Cached public stock (`"PublicBloodInventoryStock"`) for 30s and evicted cache (`ClearInventoryCache()`) on inventory edits or confirmed donations. | Eliminates repetitive database round-trips on high-traffic public pages. |
| **3** | `Data/ApplicationDbContext.cs`<br>Lacked composite indexes on primary query predicates (`Donor`, `BloodRequest`, `AuditLog`, `Notification`). | **Composite Fluent API Indexes**<br>Added `IX_Donors_BloodType_City_State_IsAvailable`, `IX_BloodRequests_Status_BloodType_CreatedAt`, `IX_AuditLogs_Timestamp`, `IX_Notifications_DonorId_IsRead`. | Eliminates full-table scans on search, recommendation, dashboard, and unread notification queries. |
| **4** | `Application/Services/BloodRequestService.cs`<br>Synchronously computed donor matches, saved notifications, and pushed SignalR alerts during `POST` request creation. | **Asynchronous Channel Worker**<br>Offloaded dispatch to `Channel<BloodRequestNotificationJob>` (`NotificationQueue.cs`) processed by `NotificationDispatcherHostedService` with up to 3 retries. | Prevents HTTP request stalls and thread pool starvation during emergency alert bursts. |
| **5** | `Infrastructure/Repositories/` & List Views<br>Default EF Core tracking on read-only queries and unpaginated list rendering. | **`AsNoTracking()` & Server Pagination**<br>Disabled change tracking on read queries and added `PagedResult<T>` (`pageSize = 20`) across donors, requests, notifications, and audit logs. | Cuts EF Core change-tracker memory overhead and prevents unbounded result-set payloads. |

* **Speaker Script**:
  > "Profiling our baseline code revealed five clear bottlenecks. First, `DonorRecommendationService.cs` was fetching all verified donors with `ToListAsync()` and filtering states in C# memory; we pushed blood type, city, and state filters into SQL and capped results to the top 20. Second, `BloodInventoryService.cs` hit the database on every landing page and stock card request; we introduced a 30-second `IMemoryCache` entry cleared automatically on stock updates. Third, we added four composite indexes in `ApplicationDbContext.cs` to avoid full table scans. Fourth, `BloodRequestService.cs` previously waited for donor matching and SignalR pushes before responding; we moved dispatch to a `System.Threading.Channels` queue consumed by a background `IHostedService`. Finally, we added `AsNoTracking()` and 20-item server-side pagination across repositories and views."

---

## Slide 3: Load Testing Setup & Benchmarks (`load-test/`)
* **Estimated Duration**: 1:45 – 2:45 (60s)
* **Slide Title**: Load Testing: 50-VU k6 Scenario & Benchmark Comparison
* **Visual Elements**:
  - Test script: [`load-test/load-test.js`](file:///c:/Users/tbans/Downloads/BloodDonationApp-main/BloodDonationApp-main/load-test/load-test.js) — **50 Virtual Users (VUs)** for **1 minute** (`p(95) < 500ms`, `rate < 0.05` thresholds).
  - Endpoints tested:
    1. `GET /Home/Index` (public cached blood stock page)
    2. `GET /api/v1/requests` (JWT-protected API endpoint, accepts 200 or 429)
    3. `GET /api/v1/requests/1/recommendations` (SQL pushdown recommendation endpoint, accepts 200, 404, or 429)
  - Benchmark Table *(Measured live with Grafana `k6 v2.4.0`, `50 VUs` for `1m` against local `Development` Debug builds on SQLite)*:

| Metric (`k6` Output) | Measured Before (`f74fb51` Baseline) | Measured After (`main` `d602f95`) | Measured Difference / Notes |
|---|:---:|:---:|:---|
| **Average Latency (`http_req_duration avg`)** | 1,530 ms (`1.53s`) | **322.27 ms** | **$4.75\times$ faster** overall (`1,960 ms` $\rightarrow$ `650.72 ms` on `200 OK` responses) |
| **95th Percentile Latency (`p(95)`)** | 3,600 ms (`3.60s`) | **944.96 ms** | **$3.81\times$ faster** tail latency (`iteration_duration avg`: `5.60s` $\rightarrow$ `1.96s`) |
| **Throughput (`http_reqs/sec`)** | 26.16 req/s (`1,651` reqs) | **75.34 req/s** (`4,615` reqs) | **$2.88\times$ higher throughput** (`550` $\rightarrow$ `1,538` iterations in 1 min) |
| **Checks & Errors (`checks` / `http_req_failed`)** | 100% checks passed (`33.31%` non-2xx due to `404` on absent `/recommendations`) | **100% checks passed** (`64.48%` non-2xx = `2,976` intentional `HTTP 429`s) | **0 server `5xx` errors**; `ApiPolicy` throttled traffic above `100` API req/min/IP |

* **Speaker Script**:
  > "To verify these improvements under concurrent load, we ran Grafana k6 (`load-test/load-test.js`) with 50 virtual users over 1 minute against both our original baseline commit and our optimized `main` build. Under the exact same 50-VU load, average request latency dropped from 1.53 seconds to 322 milliseconds—nearly five times faster—while p95 latency fell from 3.6 seconds to 945 milliseconds and throughput nearly tripled from 26.2 to 75.3 requests per second. Just as importantly, 100% of our k6 checks passed with zero 5xx errors, and all 2,976 non-200 API responses were intentional HTTP 429 blocks from our new 100-requests-per-minute IP rate limiter."

---

## Slide 4: Scalability Architecture: Caching, Rate Limiting & Background Queue
* **Estimated Duration**: 2:45 – 3:45 (60s)
* **Slide Title**: Caching, Rate Limiting & Asynchronous Channel Dispatch
* **Visual Elements**:
  - Request & Background Pipeline flow:
    1. **IP-Partitioned Rate Limiting (`Program.cs`)**: `AddRateLimiter` returning **HTTP 429**:
       - `"LoginPolicy"` (`AccountController`, `ApiAuthController`): **5 requests / minute / IP** (`QueueLimit = 0`).
       - `"ApiPolicy"` (`ApiDonor*`, `ApiRequest*`, `ApiInventory*`): **100 requests / minute / IP** (`QueueLimit = 0`).
    2. **Stock Caching (`BloodInventoryService.cs`)**:
       - Read path checks `_cache.TryGetValue("PublicBloodInventoryStock", ...)` with 30-second TTL (`TimeSpan.FromSeconds(30)`).
       - Write path (`UpdateInventoryStockAsync` and `BloodBankController.ConfirmDonation`) calls `ClearInventoryCache()` immediately.
    3. **Channel Queue & Worker (`NotificationQueue.cs`, `NotificationDispatcherHostedService.cs`)**:
       - Unbounded `Channel<BloodRequestNotificationJob>` (`SingleReader = true`, `SingleWriter = false`).
       - `BackgroundService` retries failed dispatches up to **3 times** with exponential delay ($2^{\text{attempt}}$ seconds) and logs failures via **Serilog**.
* **Speaker Script**:
  > "Three runtime mechanisms keep the system stable under spikes. First, public blood stock is served from `IMemoryCache` for 30 seconds and explicitly invalidated whenever inventory is updated or a donation is confirmed. Second, ASP.NET Core 8's built-in rate limiter protects login endpoints at 5 attempts per minute per IP and API routes at 100 requests per minute per IP, returning HTTP 429 on excess traffic. Third, blood request creation writes a lightweight job into a `System.Threading.Channels` channel, allowing `NotificationDispatcherHostedService` to perform donor matching and SignalR pushes asynchronously with 3-attempt retry logic and Serilog logging."

---

## Slide 5: Security Design & Access Controls
* **Estimated Duration**: 3:45 – 4:45 (60s)
* **Slide Title**: Defense-in-Depth: Auth, Secrets, RBAC & Audit Trail
* **Visual Elements**:
  - Diagram / Checklist of implemented controls:
    1. **BCrypt Password Hashing (`Data/PasswordHasher.cs`)**: Replaced unsalted SHA-256 with salted `BCrypt.Net.BCrypt.HashPassword()`. Legacy 64-character SHA-256 hashes are verified once on login and automatically rehashed to BCrypt (`needsRehash = true`) and saved.
    2. **JWT Bearer Authentication (`Program.cs`, `Services/JwtService.cs`)**: HMAC-SHA256 tokens validated with `ValidateIssuer = true` (`Jwt:Issuer`), `ValidateAudience = true` (`Jwt:Audience`), `ValidateLifetime = true` (`ExpiryInMinutes` defaulting to 60 min, `ClockSkew = TimeSpan.Zero`), plus 32-byte random refresh tokens (7-day expiry) and startup guard requiring `Jwt:Secret` $\ge 32$ chars (stored via `dotnet user-secrets`, empty placeholders in `appsettings.json`).
    3. **API Key Protection (`Helpers/ApiKeyMiddleware.cs`)**: Enforces `X-API-Key` against `ApiSettings:ApiKey` on `/api` routes unless bypassing for `/auth/` or `Authorization: Bearer `.
    4. **Session Timeout (`Program.cs`, `Filters/AuthFilter.cs`)**: HttpOnly, `SameSite = Strict`, `SecurePolicy = Always` cookies with a **30-minute** sliding idle timeout checked via `"LastActivityAt"`, clearing session and redirecting on expiry.
    5. **RBAC (`Filters/AuthFilter.cs`, Controllers)**: Role checks for `SuperAdmin`, `Admin`, `Hospital`, `BloodBank`, and `User`/`Donor` across MVC actions, layouts, and `[Authorize(Roles = ...)]` API controllers.
    6. **Authenticated SignalR (`Hubs/NotificationHub.cs`, `Program.cs`)**: Decorated with `[Authorize]`; removed insecure query-string `userId`/`role`. Reads identity/role from authenticated `ClaimsPrincipal` (populated via JWT or session-to-claims middleware) or session fallback, restricting `"Admins"` group membership strictly to `Admin`/`SuperAdmin`.
    7. **Audit Log (`Helpers/AuditService.cs`, `Core/Entities/AuditLog.cs`)**: Records `ActorType`, `ActorId`, `ActorName`, `Action`, `EntityType`, `EntityId`, `Details`, and UTC `Timestamp` on logins, request creation/status changes, inventory updates, and donation confirmations.
* **Speaker Script**:
  > "On the security side, we hardened seven core areas. We replaced unsalted SHA-256 with salted BCrypt and added transparent upgrade-on-login for legacy hashes. We removed hardcoded JWT and API secrets from `appsettings.json`, validating issuer, audience, 60-minute lifetime, and a minimum 32-character secret at startup. Unversioned APIs enforce `X-API-Key` via middleware, while versioned APIs require JWT Bearer tokens. Web routes enforce a 30-minute sliding session timeout and five-role RBAC inside `AuthFilter`. We also locked down `NotificationHub` with `[Authorize]` so SignalR groups come from authenticated server identity rather than URL query parameters, and wired `AuditService` to log sensitive operations to `AuditLogs`."

---

## Slide 6: Threat Model & Risk Mitigation Matrix
* **Estimated Duration**: 4:45 – 5:45 (60s)
* **Slide Title**: Threat Table: Assets, Controls & Residual Risk
* **Visual Elements**:

| # | Threat | Targeted Asset | Implemented Control | Residual Risk |
|---|---|---|---|---|
| **1** | **Offline Password Cracking (Rainbow Tables)** | `Donor`, `Admin`, `Hospital`, `BloodBank` password hashes | Salted `BCrypt` hashing (`PasswordHasher.cs`) with automatic SHA-256 upgrade on login. | **Low**: Unmigrated dormant legacy SHA-256 accounts remain weaker until their next login triggers rehash. |
| **2** | **Brute-Force / Credential Stuffing** | Web logins (`AccountController`) & `/api/v1/auth/login` | `"LoginPolicy"` fixed-window rate limiter (**5 req/min per IP**, HTTP 429). | **Low–Medium**: Distributed multi-IP attacks or reverse-proxy spoofing if `ForwardedHeaders` is misconfigured. |
| **3** | **Secret Key Leakage in Source Control** | `Jwt:Secret`, `ApiSettings:ApiKey` | Removed real keys from `appsettings.json`; moved to `dotnet user-secrets` with $\ge 32$-char startup validation (`Program.cs`). | **Low**: Depends on secure secret injection in production environment variables/vaults. |
| **4** | **JWT Forgery / Stolen Token Replay** | Versioned APIs (`/api/v1/*`, `/api/v2/*`) | `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ClockSkew = Zero`, 60-min expiry, refresh token revocation (`/api/v1/auth/revoke`). | **Low**: Compromised access tokens remain valid up to 60 minutes until expiry. |
| **5** | **SignalR Group Spoofing / Alert Eavesdropping** | Real-time emergency & donor alerts (`/notificationHub`) | `[Authorize]` on `NotificationHub`; dropped query-string `userId`/`role`; `"Admins"` restricted to `Admin`/`SuperAdmin`. | **Very Low**: Only authenticated identities enter user/role SignalR groups. |
| **6** | **Broken Access Control / Cross-Tenant IDOR** | Hospital blood requests & Admin actions | `AuthFilter` role checks + ownership checks in `HospitalController` (`r.HospitalId == hospitalId`) + state machine rules in `BloodRequestService`. | **Low**: Must keep ownership checks consistent on every future endpoint (e.g., `BloodRequestController` legacy routes). |
| **7** | **Session Hijacking / Unattended Terminal Reuse** | Authenticated browser sessions (`HttpContext.Session`) | `HttpOnly`, `SameSite = Strict`, `SecurePolicy = Always` cookies + 30-minute idle timeout in `AuthFilter.cs`. | **Low**: XSS or physical access within the active 30-minute window remains the primary boundary. |
| **8** | **API Abuse / Application DoS via Alert Flooding** | API availability & Kestrel worker threads | `"ApiPolicy"` (**100 req/min per IP**), `IMemoryCache` (30s stock read shield), async `Channel` queue decoupling request creation. | **Low–Medium**: `NotificationQueue` uses an unbounded channel; sustained DB flood could still build queue backlog. |
| **9** | **Unauthorized State Manipulation / Non-Repudiation Gaps** | `BloodRequest.Status`, `BloodInventory`, `DonationRecord` | `BloodRequestService.ValidateStatusTransition` state machine + `AuditService.LogAction` persistent audit trail. | **Low**: Audit logs record session identity/actions cleanly, though client IP is not stored on `AuditLog` rows. |

* **Speaker Script**:
  > "This threat table summarizes nine concrete threats against our clinical and user assets. Each row pairs the asset with the control we built in code and honestly states the residual risk—for instance, legacy hashes not yet logged in, distributed multi-IP brute force beyond our 5-per-minute IP limiter, or the 60-minute access token window."

---

## Slide 7: Future Work: Adding OAuth 2.0 / OpenID Connect Login
* **Estimated Duration**: 5:45 – 6:30 (45s)
* **Slide Title**: Future Security Step: Federated OAuth 2.0 / OIDC Login
* **Visual Elements**:
  - Architectural shift diagram: Local Password Verification (`PasswordHasher` + Session) $\rightarrow$ Federated Identity Provider (Google / Microsoft Entra ID via OIDC Authorization Code + PKCE flow).
  - Concrete benefits OAuth 2.0 would add over our current design:
    1. **Eliminates Password Management Liability for Donors**: Fewer local credentials stored, reducing credential-stuffing impact and eliminating legacy SHA-256 migration exposure.
    2. **Built-in Multi-Factor Authentication (MFA)**: Inherits Phishing-Resistant MFA (passkeys, authenticator apps) for high-privilege `Admin`, `Hospital`, and `BloodBank` accounts without building custom TOTP/SMS infrastructure.
    3. **Hospital / Blood Bank Enterprise SSO**: Partner institutions can authenticate staff using their existing hospital Microsoft Entra ID / Google Workspace tenants, automatically disabling access when an employee leaves the hospital.
    4. **Standardized Scopes & Token Lifecycle**: Replaces custom session-to-claims bridging with standard OIDC ID tokens, standardized claims (`sub`, `email`, `role`), and short-lived OAuth tokens.
* **Speaker Script**:
  > "As a next architectural step, integrating OAuth 2.0 with OpenID Connect would strengthen authentication across every role. First, donors could sign in via trusted providers like Google, removing password reuse and credential-stuffing risks. Second, administrators, hospitals, and blood banks would gain enterprise Single Sign-On and enforced MFA through providers like Microsoft Entra ID—so when staff leave a hospital, their Donora access stops automatically. Finally, it replaces our custom session-to-claims bridge with standard OIDC authorization code flow with PKCE."

---

## Slide 8: Conclusion & Verification Summary
* **Estimated Duration**: 6:30 – 7:00 (30s)
* **Slide Title**: Key Takeaways & Verification Summary
* **Visual Elements**:
  - 3-pillar summary:
    - **Scalability**: SQL query pushdown + top-20 cap, 4 composite indexes, `AsNoTracking()`, 30s `IMemoryCache`, `Channel` background worker with 3 retries.
    - **Protection**: IP rate limiting (5/min auth, 100/min API), BCrypt, hardened JWT + API key auth, 30-min session timeout, `[Authorize]` SignalR, 5-role RBAC, audit logs.
    - **Verification**: Unit test suite (`BloodDonationApp.Tests/`) covering compatibility, recommendation, state machine, auth filter, and password hashing, plus `load-test/load-test.js`.
* **Speaker Script**:
  > "To wrap up: we systematically eliminated the main SQL, memory, and synchronous I/O bottlenecks in Donora, protected our endpoints with layered authentication, rate limiting, and audit trails, and mapped out OAuth 2.0 SSO as our next security milestone. Thank you."
