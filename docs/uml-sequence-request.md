# UML Sequence Diagram: End-to-End Blood Request & Fulfillment Flow

## 1. Overview

This document presents the complete architectural sequence flow for the blood request lifecycle in the **BloodDonationApp** (Donora). It illustrates the multi-actor choreography spanning:
1. **Hospital Request Submission**: Synchronous request validation, geocoding, database persistence, and audit logging.
2. **Non-Blocking Background Dispatch**: Queuing into `System.Threading.Channels.Channel` and asynchronous processing via `NotificationDispatcherHostedService` with exponential backoff retries.
3. **Multi-Channel Real-Time Broadcasting**: Targeted SignalR push alerts to connected donors and administrators.
4. **Donor Response & Matching**: Donor notification acknowledgment and status transition from `Open` to `Matched`.
5. **Blood Bank Donation Confirmation**: Walk-in donation confirmation, inventory incrementation, public cache invalidation, donor rewards crediting, and automated transition from `Matched` to `Fulfilled`.

---

## 2. Mermaid Sequence Diagram

```mermaid
sequenceDiagram
    autonumber
    actor Hospital as Hospital Staff
    participant HC as HospitalController
    participant BRS as BloodRequestService
    participant DB as ApplicationDbContext
    participant Q as Channel<NotificationJob>
    participant BG as NotificationDispatcherHostedService
    participant DRS as DonorRecommendationService
    participant Hub as NotificationHub (SignalR)
    actor Donor as Matched Donor
    actor BloodBank as Blood Bank Staff
    participant BBC as BloodBankController
    participant BIS as BloodInventoryService

    %% -----------------------------------------------------------
    %% Phase 1: Request Creation & Enqueue
    %% -----------------------------------------------------------
    Note over Hospital, Q: Phase 1: Request Creation & Asynchronous Queueing
    Hospital ->> HC: POST /Hospital/CreateRequest (Patient, BloodType, Units, Urgency)
    activate HC
    HC ->> BRS: CreateRequestAsync(dto)
    activate BRS
    BRS ->> BRS: GeocodeAddressAsync(Hospital, City)
    BRS ->> DB: AddAsync(BloodRequest[Status=Open])
    BRS ->> DB: SaveChangesAsync()
    BRS ->> DB: LogAction("CreateRequest", AuditLog)
    BRS ->> Q: QueueNotificationAsync(Job[RequestId])
    BRS -->> HC: BloodRequestDto (Id, Status=Open)
    deactivate BRS
    HC -->> Hospital: 200 OK (Render Confirmation Modal with Request ID & Status)
    deactivate HC

    %% -----------------------------------------------------------
    %% Phase 2: Background Notification & Matching
    %% -----------------------------------------------------------
    Note over Q, Hub: Phase 2: Asynchronous Background Dispatch & SignalR Push
    BG ->> Q: ReadAllAsync() [Dequeue Job]
    activate BG
    loop Up to 3 Retries on Failure
        BG ->> DB: GetByIdAsync(job.BloodRequestId)
        BG ->> DRS: NotifyTopDonorsAsync(bloodRequest)
        activate DRS
        DRS ->> DB: Query Compatible, Verified Donors (SQL Pushdown, Top 20)
        DRS ->> DB: Save In-App Notifications
        DRS ->> Hub: SendAsync("ReceiveNotification", donorPayload) -> Group: Donor_{id}
        DRS ->> Hub: SendAsync("ReceiveAdminAlert", alertPayload) -> Group: Admins
        deactivate DRS
        BG ->> Hub: SendAsync("ReceiveMatchAlert", matchPayload) -> Group: BloodType_{type}
    end
    deactivate BG

    %% -----------------------------------------------------------
    %% Phase 3: Donor Alert & Matching
    %% -----------------------------------------------------------
    Note over Hub, Donor: Phase 3: Donor Reception & Assignment
    Hub -->> Donor: Push SignalR Event ("ReceiveMatchAlert" / "ReceiveNotification")
    Donor ->> Donor: View Match Toast in Browser / Open Details
    Hospital ->> BRS: AssignDonorAsync(requestId, donorId)
    activate BRS
    BRS ->> BRS: ValidateStatusTransition(Open, Matched)
    BRS ->> DB: Update(BloodRequest[Status=Matched, FulfilledBy=DonorId])
    BRS ->> DB: SaveChangesAsync()
    BRS ->> DB: LogAction("AssignDonor", AuditLog)
    deactivate BRS

    %% -----------------------------------------------------------
    %% Phase 4: Blood Bank Donation Confirmation & Fulfillment
    %% -----------------------------------------------------------
    Note over Donor, BIS: Phase 4: Blood Bank Confirmation & Stock Sync
    Donor ->> BloodBank: Presents at Blood Bank / Completes Donation
    BloodBank ->> BBC: POST /BloodBank/ConfirmDonation(DonationId)
    activate BBC
    BBC ->> DB: Update(DonationRecord[Status="Completed"])
    BBC ->> DB: Update(BloodInventory[UnitsAvailable += units])
    BBC ->> DB: SaveChangesAsync()
    BBC ->> BIS: ClearInventoryCache() [Invalidate 30s Stock Cache]
    BBC ->> DB: Update(Donor[TotalDonations++, Points += units*50])
    BBC ->> BRS: UpdateStatusAsync(RequestId, Status=Fulfilled, reason)
    activate BRS
    BRS ->> BRS: ValidateStatusTransition(Matched, Fulfilled)
    BRS ->> DB: Update(BloodRequest[Status=Fulfilled, FulfilledAt=UtcNow])
    BRS ->> DB: SaveChangesAsync()
    BRS ->> DB: LogAction("StatusChange", AuditLog)
    deactivate BRS
    BBC ->> DB: LogAction("ConfirmDonation", AuditLog)
    BBC -->> BloodBank: 302 Redirect (Success Banner: Stock & Request Fulfilled)
    deactivate BBC
```

---

## 3. Detailed Step-by-Step Flow Description

### Phase 1: Request Creation & Enqueue (Steps 1–8)
1. **Submission**: An authorized hospital staff member submits the blood request form via `POST /Hospital/CreateRequest`.
2. **Hospital Association**: `HospitalController` binds the authenticated user's session `HospitalId` to the request payload.
3. **Geocoding**: `BloodRequestService.CreateRequestAsync` geocodes the hospital city and facility address using `GoogleMapsService` to obtain latitude and longitude coordinates.
4. **State Initialization**: The service initializes the request with `Status = RequestStatus.Open` and `CreatedAt = DateTime.UtcNow`.
5. **Persistence & Audit**: The new request is saved to the database via EF Core. An immutable entry is appended to `AuditLogs` (`Action = "CreateRequest"`).
6. **Non-Blocking Hand-off**: The service calls `_notificationQueue.QueueNotificationAsync(new BloodRequestNotificationJob(bloodRequest.Id))`. This writes the job to an unbounded in-memory channel in sub-millisecond time.
7. **Immediate User Response**: The HTTP response returns immediately without waiting for donor search or notification I/O. The user sees a confirmation dialog displaying the unique Request ID and active status.

### Phase 2: Asynchronous Background Dispatch (Steps 9–16)
8. **Hosted Worker Dequeue**: `NotificationDispatcherHostedService` continuously reads from `_notificationQueue.ReadAllAsync()`.
9. **Retry Policy**: Processing is wrapped in a 3-attempt retry loop with exponential delay (`Task.Delay(2^attempt)`), supervised by Serilog error logging.
10. **Targeted Donor Search**: `DonorRecommendationService` executes an optimized SQL query (`AsNoTracking`) filtering for compatible blood types, location, verified status, and enforcing the 56-day inter-donation gap.
11. **In-App Notification Storage**: Matched donors have persistent `Notification` records written to the database.
12. **SignalR Targeted Push**:
    - Calls `Clients.Group($"Donor_{donor.Id}").SendAsync("ReceiveNotification", ...)` for top scored donors.
    - Calls `Clients.Group("Admins").SendAsync("ReceiveAdminAlert", ...)` to alert system administrators.
    - Calls `Clients.Group($"BloodType_{type}").SendAsync("ReceiveMatchAlert", ...)` for all donors matching the required blood group.

### Phase 3: Donor Reception & Assignment (Steps 17–23)
13. **Client-Side Notification**: The donor's browser intercepts the SignalR event via `site.js`, increments the unread notification badge, and renders an interactive toast alert.
14. **Donor Engagement**: The donor clicks the alert to review patient details and confirms their intent to donate.
15. **Transition to Matched**: When hospital or admin coordinates with the donor, `BloodRequestService.AssignDonorAsync` is invoked:
    - Validates transition `Open -> Matched`.
    - Binds `FulfilledBy = donor.Id`.
    - Persists changes and logs `AssignDonor` in `AuditLogs`.

### Phase 4: Blood Bank Confirmation & Stock Synchronization (Steps 24–37)
16. **Physical Donation**: The donor presents at the designated blood bank center. The donation is collected.
17. **Donation Confirmation**: The blood bank administrator submits `POST /BloodBank/ConfirmDonation`.
18. **Record & Stock Update**:
    - `DonationRecord.Status` is marked `"Completed"`.
    - `BloodInventory.UnitsAvailable` is incremented by the donated units.
19. **Cache Invalidation**: `BloodInventoryService.ClearInventoryCache()` clears the 30-second `IMemoryCache` entry to guarantee that public visitors immediately see refreshed stock numbers.
20. **Gamification Credit**: Donor rewards points (`units * 50`), total donations count, and streaks are updated.
21. **Automated Request Fulfillment**: The controller queries for active requests where `FulfilledBy == donor.Id` and `Status == RequestStatus.Matched`:
    - Invokes `BloodRequestService.UpdateStatusAsync(matchedReq.Id, RequestStatus.Fulfilled, reason)`.
    - Validates transition `Matched -> Fulfilled`.
    - Stamps `FulfilledAt = DateTime.UtcNow`.
    - Logs `StatusChange` in `AuditLogs`.
22. **Completion**: Both the request and donation records are finalized with zero manual synchronization delay.
