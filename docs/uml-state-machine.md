# UML State Machine Specification: BloodRequest Lifecycle

## 1. Overview

This document specifies the formal state machine governing the lifecycle of a `BloodRequest` within the **BloodDonationApp** (Donora). The state model enforces rigorous clinical governance over blood request fulfillment, donor assignment, and cancellation, adhering strictly to the `RequestStatus` domain enum and the transition validation logic implemented in `Application/Services/BloodRequestService.cs`.

---

## 2. State Machine Diagram

```mermaid
stateDiagram-v2
    [*] --> Open : CreateRequestAsync() / [Initial State]

    state Open {
        [*] --> Unmatched
        note right of Open
            Initial active state upon submission.
            Queued for background donor matching.
            Can be elevated to Critical urgency.
        end note
    }

    state Matched {
        [*] --> DonorAssigned
        note right of Matched
            Compatible donor assigned (FulfilledBy).
            Donor contact details unlocked.
            Awaiting donation confirmation.
        end note
    }

    state Fulfilled {
        [*] --> Completed
        note right of Fulfilled
            Donation confirmed by Blood Bank.
            Inventory incremented.
            FulfilledAt timestamp recorded.
            Terminal state.
        end note
    }

    state Cancelled {
        [*] --> Terminated
        note right of Cancelled
            Request cancelled by Hospital
            or rejected by Administrator.
            Reason logged in AuditLog.
            Terminal state.
        end note
    }

    Open --> Matched : AssignDonorAsync(donorId) / [Valid Donor Linked]
    Open --> Cancelled : CancelRequestAsync(reason) / [Hospital/Admin Cancellation]

    Matched --> Fulfilled : ConfirmDonation() / [Blood Bank Donation Confirmed]
    Matched --> Cancelled : CancelRequestAsync(reason) / [Donor No-Show / Cancelled]

    Fulfilled --> [*]
    Cancelled --> [*]
```

---

## 3. State Definitions

| State Name | Domain Enum Value | Type | Description |
| :--- | :--- | :--- | :--- |
| **`Open`** | `RequestStatus.Open` | Initial / Active | The blood request has been successfully created and saved by a Hospital, Admin, or Patient requester. It is actively awaiting matching donors and can broadcast real-time emergency alerts. |
| **`Matched`** | `RequestStatus.Matched` | Intermediate / Engaged | A compatible, verified donor has been assigned to the request (`FulfilledBy = donor.Id`). The patient/hospital has an identified donor and is coordinating the donation. |
| **`Fulfilled`** | `RequestStatus.Fulfilled` | Terminal / Succeeded | The assigned donor completed the donation at an accredited blood bank center. The donation record is marked `Completed`, inventory is updated, and `FulfilledAt` is timestamped. |
| **`Cancelled`** | `RequestStatus.Cancelled` | Terminal / Terminated | The request has been retracted by the issuing hospital or rejected by an administrator. No further status changes or modifications are allowed. |

---

## 4. State Transition Matrix

The table below details every permutation of current state versus target state. Transition validity is enforced by `BloodRequestService.ValidateStatusTransition()`.

| Current State | Target State | Permitted? | Triggering Service Method / Action | Guards & Invariants | Side Effects & Audit Actions |
| :--- | :--- | :---: | :--- | :--- | :--- |
| **`[*] (None)`** | `Open` | **Yes** | `CreateRequestAsync(dto)` | Model validation passes; units > 0; valid blood type. | Sets `Status = RequestStatus.Open`, `CreatedAt = DateTime.UtcNow`, geocodes coordinates, writes `CreateRequest` audit log, enqueues background notification job. |
| **`Open`** | `Matched` | **Yes** | `AssignDonorAsync(requestId, donorId)` | Donor exists in database; donor is verified; compatibility matches. | Sets `Status = RequestStatus.Matched`, sets `FulfilledBy = donor.Id`, writes `AssignDonor` audit log. |
| **`Open`** | `Cancelled` | **Yes** | `CancelRequestAsync(id, reason)` or `RejectRequestAsync(id)` | User is authorized Hospital owner or Admin. | Sets `Status = RequestStatus.Cancelled`, writes `StatusChange` audit log with cancellation reason. |
| **`Open`** | `Fulfilled` | **No** | *N/A (Disallowed Transition)* | Throws `InvalidOperationException`. Requests cannot skip the `Matched` assignment stage. | None (Transaction aborted). |
| **`Matched`** | `Fulfilled` | **Yes** | `BloodBankController.ConfirmDonation(id)` / `UpdateStatusAsync(id, Fulfilled)` | Donation record status becomes `Completed`. | Sets `Status = RequestStatus.Fulfilled`, sets `FulfilledAt = DateTime.UtcNow`, updates `BloodInventory`, adds donor reward points, writes audit logs. |
| **`Matched`** | `Cancelled` | **Yes** | `CancelRequestAsync(id, reason)` | Hospital or Admin revokes prior to physical transfusion. | Sets `Status = RequestStatus.Cancelled`, clears active match, writes `StatusChange` audit log. |
| **`Matched`** | `Open` | **No** | *N/A (Disallowed Transition)* | Throws `InvalidOperationException`. Regressing from `Matched` to `Open` is forbidden. | None (Transaction aborted). |
| **`Fulfilled`** | *Any State* | **No** | *N/A (Terminal State)* | `Fulfilled` is an immutable terminal state. `UpdateRequestAsync` explicitly rejects changes. | Throws `InvalidOperationException`: "Cannot modify a request that is already Fulfilled." |
| **`Cancelled`** | *Any State* | **No** | *N/A (Terminal State)* | `Cancelled` is an immutable terminal state. `UpdateRequestAsync` explicitly rejects changes. | Throws `InvalidOperationException`: "Cannot modify a request that is already Cancelled." |

---

## 5. Implementation Code Reference

### Transition Guard Enforcement (`Application/Services/BloodRequestService.cs`)

```csharp
public void ValidateStatusTransition(RequestStatus currentStatus, RequestStatus newStatus)
{
    bool isValid = (currentStatus == RequestStatus.Open && (newStatus == RequestStatus.Matched || newStatus == RequestStatus.Cancelled))
                || (currentStatus == RequestStatus.Matched && (newStatus == RequestStatus.Fulfilled || newStatus == RequestStatus.Cancelled));

    if (!isValid)
    {
        throw new InvalidOperationException(
            $"Invalid status transition from {currentStatus} to {newStatus}. Allowed transitions are Open -> Matched, Open -> Cancelled, Matched -> Fulfilled, Matched -> Cancelled.");
    }
}
```

### Terminal State Modification Guard (`Application/Services/BloodRequestService.cs`)

```csharp
if (existing.Status == RequestStatus.Fulfilled || existing.Status == RequestStatus.Cancelled)
{
    throw new InvalidOperationException($"Cannot modify a request that is already {existing.Status}.");
}
```

---

## 6. Audit Trail Logging per Transition

Every status alteration produces an immutable audit record in the `AuditLogs` database table via `Helpers/AuditService.cs`:

* **Creation**: `AuditAction = "CreateRequest"`, `Details = "Created blood request #42 for patient Jane Doe (O+, 2 units) with status Open."`
* **Matching**: `AuditAction = "AssignDonor"`, `Details = "Assigned Donor #10 (John Smith) to request #42. Status changed from Open to Matched."`
* **Fulfillment**: `AuditAction = "StatusChange"`, `Details = "Changed status of request #42 from Matched to Fulfilled. Reason: Donation #88 confirmed by blood bank."`
* **Cancellation**: `AuditAction = "StatusChange"`, `Details = "Changed status of request #42 from Open to Cancelled. Reason: Patient transferred to alternate facility."`
