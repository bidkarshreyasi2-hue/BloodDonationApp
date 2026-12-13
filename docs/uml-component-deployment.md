# UML Component and Deployment Architecture Specifications

## 1. Overview

This document provides formal architectural models of the **BloodDonationApp** (Donora) using the real runtime technology stack: **ASP.NET Core 8.0**, **Entity Framework Core 8.0**, **Microsoft SQL Server / SQLite**, **In-Memory Caching (`IMemoryCache`)**, **ASP.NET Core SignalR**, and **Hosted Background Services (`BackgroundService`)**.

---

## 2. Component Diagram

The component architecture follows a Clean Architecture / Onion Architecture pattern with decoupled layers, dependency inversion via repository and service interfaces, an asynchronous Channel-based producer-consumer background subsystem, and real-time push integration.

```mermaid
flowchart TD
    subgraph Presentation_Layer ["Presentation Layer (ASP.NET Core 8 MVC & Web API)"]
        direction TB
        subgraph MVC_Controllers ["MVC Controllers"]
            AC["AccountController"]
            AdmC["AdminController"]
            BRC["BloodRequestController"]
            HC["HospitalController"]
            BBC["BloodBankController"]
            DC["DonorController"]
            CC["CampController"]
            IC["InventoryController"]
            MC["MapController"]
        end
        subgraph API_Controllers ["REST API Controllers (v1 / v2)"]
            AuthAPI["ApiAuthController (v1)"]
            DonorAPI["ApiDonorV1Controller"]
            ReqAPI["ApiRequestV1Controller"]
            InvAPI1["ApiInventoryV1Controller"]
            InvAPI2["ApiInventoryV2Controller (v2)"]
        end
        subgraph RealTime_Hub ["Real-Time Communication"]
            Hub["NotificationHub (SignalR)"]
        end
        subgraph Client_Assets ["Client-Side UI Engine"]
            Razor["Razor Views (.cshtml)"]
            SiteJS["site.js (SignalR Client, Toasts)"]
        end
    end

    subgraph Application_Layer ["Application & Domain Services Layer"]
        direction TB
        BRS["BloodRequestService"]
        DS["DonorService"]
        BIS["BloodInventoryService"]
        AS["AppointmentService"]
        DRS["DonorRecommendationService"]
        BAS["BloodAnalyticsService (ML.NET)"]
        GS["GamificationService"]
        GMS["GoogleMapsService"]
        JS["JwtService"]
        QS["QrCodeService"]
        MapProfile["AutoMapper (MappingProfile)"]
    end

    subgraph Core_Layer ["Core Domain Layer"]
        direction TB
        Entities["Core Entities<br/>(Donor, BloodRequest, BloodInventory, etc.)"]
        Enums["Enums<br/>(RequestStatus, UrgencyLevel)"]
        RepoInterfaces["Repository Interfaces<br/>(IDonorRepository, IBloodRequestRepository, etc.)"]
    end

    subgraph Infrastructure_Layer ["Infrastructure Layer"]
        direction TB
        subgraph Repositories ["EF Core Repositories"]
            RepoBase["Repository&lt;T&gt;"]
            DonorRepo["DonorRepository"]
            ReqRepo["BloodRequestRepository"]
            InvRepo["BloodInventoryRepository"]
            ApptRepo["AppointmentRepository"]
        end
        subgraph Background_Queue ["Background Dispatch Subsystem"]
            Queue["NotificationQueue<br/>(System.Threading.Channels)"]
            Worker["NotificationDispatcherHostedService<br/>(IHostedService / BackgroundService)"]
        end
    end

    subgraph Persistence_And_CrossCutting ["Data Access, Caching & Cross-Cutting"]
        direction TB
        DbContext["ApplicationDbContext (EF Core)"]
        MemCache["IMemoryCache<br/>(30s Public Stock & Rate Limits)"]
        RateLimiter["ASP.NET Core RateLimiter<br/>(IP-Based Partitioning)"]
        AuditSvc["AuditService (Immutable Audit Logs)"]
        Logger["Serilog (Console & File Rolling Sink)"]
        DB[(Database: SQLite / SQL Server)]
    end

    %% Wiring: Presentation to Application
    MVC_Controllers --> Application_Layer
    API_Controllers --> Application_Layer
    RealTime_Hub -.-> Worker

    %% Wiring: Application to Core & Infrastructure
    Application_Layer --> Core_Layer
    Application_Layer --> Repositories
    BRS --> Queue
    Worker --> Queue
    Worker --> DRS
    Worker --> RealTime_Hub

    %% Wiring: Infrastructure to Persistence
    Repositories --> DbContext
    DbContext --> DB
    Application_Layer --> MemCache
    MVC_Controllers --> RateLimiter
    API_Controllers --> RateLimiter
    Application_Layer --> AuditSvc
    AuditSvc --> DbContext
    Worker --> Logger
```

---

## 3. Deployment Diagram

The system supports cross-platform containerized or virtual machine deployment. The development environment uses an embedded **SQLite** store (`BloodDonation.db`), while the production tier operates on an enterprise **Microsoft SQL Server** cluster.

```mermaid
flowchart LR
    subgraph Client_Tier ["Client Tier (User Devices)"]
        direction TB
        Browser["Desktop & Mobile Web Browsers<br/>(HTML5, CSS3, ES6 JavaScript, WebSockets)"]
        MobileApp["External API Clients / Partners<br/>(REST API / JWT Consumers)"]
    end

    subgraph Web_Application_Server ["Application Server (Kestrel / IIS / Docker)"]
        direction TB
        subgraph Pipeline ["ASP.NET Core 8 Middleware Pipeline"]
            H_Err["ExceptionMiddleware (ProblemDetails)"]
            H_Sec["Security Headers (X-Frame, Nosniff)"]
            H_Auth["Authentication & Session Mapper"]
            H_Rate["Rate Limiter (5 auth/min, 100 api/min)"]
            H_Hub["SignalR WebSocket Endpoint (/notificationHub)"]
        end

        subgraph Process_Memory ["In-Process Runtime Memory"]
            Kestrel["Kestrel HTTP Engine (.NET 8.0)"]
            AppCache["IMemoryCache (Stock 30s TTL, Session Store)"]
            ChanQueue["System.Threading.Channels (Unbounded Queue)"]
            HostedWorker["NotificationDispatcherHostedService (Background Worker)"]
        end
    end

    subgraph Database_Tier ["Database Persistence Tier"]
        direction TB
        DevDB[("Development Database<br/>SQLite (BloodDonation.db)")]
        ProdDB[("Production Database<br/>Microsoft SQL Server 2022<br/>(Encrypted, Indexed, Multi-Subnet)")]
    end

    subgraph External_Services ["External Cloud Services"]
        direction TB
        GoogleAPI["Google Maps Geocoding API /<br/>OpenStreetMap Nominatim"]
        FileLogs["Local Rolling File Sink<br/>(logs/app-YYYYMMDD.log)"]
    end

    %% Tier Connections
    Browser -->|HTTPS / Port 443<br/>WSS (SignalR)| Pipeline
    MobileApp -->|HTTPS / Port 443<br/>Bearer JWT| Pipeline

    Pipeline --> Process_Memory
    Process_Memory -->|EF Core SQLite Provider| DevDB
    Process_Memory -->|EF Core SqlClient Provider| ProdDB

    Process_Memory -->|REST / HTTPS| GoogleAPI
    Process_Memory -->|File I/O Stream| FileLogs
```

---

## 4. Component Interface & Responsibility Matrix

| Component | Layer | Primary Interfaces | Key Responsibilities & Implementation Details |
| :--- | :--- | :--- | :--- |
| **`BloodRequestController` / `HospitalController`** | Presentation | `Controller` | Receives HTTP requests for blood request creation, hospital portal management, request cancellation, and status inspection. |
| **`NotificationHub`** | Presentation | `Hub` | Manages real-time bidirectional WebSocket/SSE connections; maps clients into target groups (`Admins`, `Donor_{id}`, `BloodType_{type}`). |
| **`BloodRequestService`** | Application | `IBloodRequestService` | Enforces state machine transitions, triggers address geocoding, generates audit trails, and enqueues background notification jobs. |
| **`DonorRecommendationService`** | Application | `IDonorRecommendationService` | Executes SQL-pushdown matching queries on blood compatibility, location, verification status, and 56-day gap; calculates rankings. |
| **`BloodAnalyticsService`** | Application | `IBloodAnalyticsService` | Trains and runs ML.NET Poisson regression algorithms to forecast blood type demand over 7-day and 30-day projection windows. |
| **`NotificationQueue`** | Infrastructure | `INotificationQueue` | Wraps `System.Threading.Channels.Channel<BloodRequestNotificationJob>` providing thread-safe, lock-free asynchronous hand-off. |
| **`NotificationDispatcherHostedService`** | Infrastructure | `IHostedService` | Background worker consuming queued notification jobs with exponential backoff retry logic (up to 3 attempts) and Serilog logging. |
| **`BloodInventoryService`** | Application | `IBloodInventoryService` | Manages blood stock availability; manages 30-second `IMemoryCache` public stock caching and immediate cache purging on stock updates. |
| **`ApplicationDbContext`** | Persistence | `DbContext` | Entity Framework Core data context managing entity mappings, relationships, cascaded deletes, and Fluent API composite indexes. |

---

## 5. Deployment Environment Specifications

### Development & Testing
* **Host Operating System**: Windows 10/11, macOS, Linux, or WSL2.
* **Web Server**: Kestrel reverse-proxied or direct standalone.
* **Database**: Local SQLite database engine (`Data Source=BloodDonation.db`) with automatic developer schema re-creation.
* **Logging**: Colored Console Sink + Daily Rolling Local File (`logs/app-.log`).

### Production
* **Host Operating System**: Linux (Ubuntu 22.04 LTS / Alpine Docker Container) or Windows Server (IIS 10.0).
* **Database**: Microsoft SQL Server 2019/2022 High Availability AlwaysOn Cluster (`appsettings.Production.json`).
* **Connection Resilience**: `EnableRetryOnFailure()` enabled with connection pooling and MultipleActiveResultSets (MARS).
* **Cache Architecture**: In-Memory L1 Cache via `IMemoryCache` (30-second TTL), readily extensible to distributed Redis for multi-instance web farms.
