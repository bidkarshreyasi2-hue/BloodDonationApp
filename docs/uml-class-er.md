# UML Class and Entity-Relationship (ER) Specifications

## 1. Overview

This document provides formal data architecture models for the **BloodDonationApp** (Donora) generated directly from the domain entities in `Core/Entities/` and the Entity Framework Core configuration in `Data/ApplicationDbContext.cs`. It contains:
1. **UML Class Diagram**: Object-oriented structure, properties, data types, visibility, enums, and domain navigation associations.
2. **Entity-Relationship (ER) Diagram**: Relational database schema with primary keys, foreign keys, cardinality notations, and delete behaviors.

---

## 2. UML Class Diagram

```mermaid
classDiagram
    class RequestStatus {
        <<enumeration>>
        Open
        Matched
        Fulfilled
        Cancelled
    }

    class UrgencyLevel {
        <<enumeration>>
        Normal
        Urgent
        Critical
    }

    class Donor {
        +int Id
        +string Name
        +string BloodType
        +string Phone
        +string Email
        +int Age
        +string Gender
        +string Address
        +string City
        +string State
        +string PinCode
        +DateTime? LastDonationDate
        +bool IsAvailable
        +string? ProfilePhotoPath
        +int TotalDonations
        +bool IsVerified
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +double? Latitude
        +double? Longitude
        +string? RefreshToken
        +DateTime? RefreshTokenExpiryTime
        +string VerificationToken
        +int RewardPoints
        +int LifetimePoints
        +int Level
        +string LevelName
        +string Password
        +DateTime NextEligibilityDate
        +int DonationStreak
    }

    class BloodRequest {
        +int Id
        +string PatientName
        +string BloodType
        +int Units
        +string Hospital
        +int? HospitalId
        +string City
        +string ContactNumber
        +DateTime RequiredDate
        +RequestStatus Status
        +UrgencyLevel UrgencyLevel
        +string RequesterName
        +string? RequesterEmail
        +string? Diagnosis
        +bool IsAnonymous
        +int? FulfilledBy
        +DateTime? FulfilledAt
        +DateTime CreatedAt
        +double? Latitude
        +double? Longitude
    }

    class Hospital {
        +int Id
        +string Name
        +string Email
        +string Password
        +string Phone
        +string Address
        +string City
        +string State
        +string? LicenseNumber
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class BloodBank {
        +int Id
        +string Name
        +string Email
        +string Password
        +string Phone
        +string Address
        +string City
        +string State
        +string? LicenseNumber
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class BloodInventory {
        +int Id
        +string BloodType
        +int UnitsAvailable
        +int UnitsReserved
        +DateTime LastUpdated
    }

    class DonationRecord {
        +int Id
        +int DonorId
        +DateTime DonationDate
        +int Units
        +string BloodType
        +string Hospital
        +string City
        +string? Notes
        +string Status
    }

    class Appointment {
        +int Id
        +int DonorId
        +DateTime AppointmentDate
        +string TimeSlot
        +string Status
        +string? Notes
        +DateTime CreatedAt
    }

    class BloodCamp {
        +int Id
        +string CampName
        +string OrganizedBy
        +string Location
        +string City
        +string State
        +DateTime ScheduledDate
        +int MaxDonors
        +int RegisteredCount
        +bool IsActive
        +string ContactEmail
        +string ContactPhone
        +double? Latitude
        +double? Longitude
    }

    class CampRegistration {
        +int Id
        +int CampId
        +int DonorId
        +DateTime RegisteredAt
        +string Status
    }

    class Badge {
        +int Id
        +string Name
        +string Description
        +string Icon
        +string ColorHex
        +string Criteria
        +int PointsAwarded
    }

    class DonorBadge {
        +int Id
        +int DonorId
        +int BadgeId
        +DateTime UnlockedAt
    }

    class Reward {
        +int Id
        +string Name
        +string Description
        +int PointsCost
        +string Icon
        +int AvailableQuantity
    }

    class RedeemedReward {
        +int Id
        +int DonorId
        +int RewardId
        +DateTime RedeemedAt
        +string Status
    }

    class Admin {
        +int Id
        +string Name
        +string Email
        +string Password
        +string Role
        +DateTime CreatedAt
        +DateTime? LastLogin
        +string? RefreshToken
        +DateTime? RefreshTokenExpiryTime
    }

    class Feedback {
        +int Id
        +int? DonorId
        +string Name
        +string Email
        +string Subject
        +string Message
        +int Rating
        +DateTime SubmittedAt
        +bool IsRead
    }

    class Notification {
        +int Id
        +int DonorId
        +string Title
        +string Message
        +string Type
        +bool IsRead
        +DateTime CreatedAt
    }

    class QrScanLog {
        +int Id
        +int? DonorId
        +string ScannedBy
        +DateTime ScannedAt
        +bool IsValid
        +string Location
    }

    class PasswordResetToken {
        +int Id
        +int DonorId
        +string Token
        +DateTime ExpiresAt
        +bool IsUsed
    }

    class AuditLog {
        +int Id
        +string ActorType
        +int ActorId
        +string ActorName
        +string Action
        +string EntityType
        +int? EntityId
        +string Details
        +DateTime Timestamp
    }

    %% Associations
    Donor "1" --> "*" DonationRecord : has
    Donor "1" --> "*" Appointment : books
    Donor "1" --> "*" CampRegistration : registers
    Donor "1" --> "*" Notification : receives
    Donor "1" --> "*" DonorBadge : earns
    Badge "1" --> "*" DonorBadge : awarded_by
    Donor "1" --> "*" RedeemedReward : redeems
    Reward "1" --> "*" RedeemedReward : redeemed_in
    Donor "1" --> "*" PasswordResetToken : requests
    Donor "0..1" --> "*" Feedback : submits
    Donor "0..1" --> "*" QrScanLog : target_of
    Donor "0..1" --> "*" BloodRequest : fulfills
    Hospital "0..1" --> "*" BloodRequest : creates
    BloodCamp "1" --> "*" CampRegistration : holds
    BloodRequest ..> RequestStatus : uses
    BloodRequest ..> UrgencyLevel : uses
```

---

## 3. Entity-Relationship (ER) Diagram

```mermaid
erDiagram
    DONOR {
        int Id PK
        string Name
        string BloodType
        string Phone
        string Email
        int Age
        string Gender
        string Address
        string City
        string State
        string PinCode
        datetime LastDonationDate
        boolean IsAvailable
        string ProfilePhotoPath
        int TotalDonations
        boolean IsVerified
        datetime CreatedAt
        datetime UpdatedAt
        float Latitude
        float Longitude
        string RefreshToken
        datetime RefreshTokenExpiryTime
        string VerificationToken
        int RewardPoints
        int LifetimePoints
        int Level
        string LevelName
        string Password
    }

    BLOOD_REQUEST {
        int Id PK
        string PatientName
        string BloodType
        int Units
        string Hospital
        int HospitalId FK
        string City
        string ContactNumber
        datetime RequiredDate
        string Status
        string UrgencyLevel
        string RequesterName
        string RequesterEmail
        string Diagnosis
        boolean IsAnonymous
        int FulfilledBy FK
        datetime FulfilledAt
        datetime CreatedAt
        float Latitude
        float Longitude
    }

    HOSPITAL {
        int Id PK
        string Name
        string Email
        string Password
        string Phone
        string Address
        string City
        string State
        string LicenseNumber
        datetime CreatedAt
        datetime UpdatedAt
    }

    BLOOD_BANK {
        int Id PK
        string Name
        string Email
        string Password
        string Phone
        string Address
        string City
        string State
        string LicenseNumber
        datetime CreatedAt
        datetime UpdatedAt
    }

    BLOOD_INVENTORY {
        int Id PK
        string BloodType
        int UnitsAvailable
        int UnitsReserved
        datetime LastUpdated
    }

    DONATION_RECORD {
        int Id PK
        int DonorId FK
        datetime DonationDate
        int Units
        string BloodType
        string Hospital
        string City
        string Notes
        string Status
    }

    APPOINTMENT {
        int Id PK
        int DonorId FK
        datetime AppointmentDate
        string TimeSlot
        string Status
        string Notes
        datetime CreatedAt
    }

    BLOOD_CAMP {
        int Id PK
        string CampName
        string OrganizedBy
        string Location
        string City
        string State
        datetime ScheduledDate
        int MaxDonors
        int RegisteredCount
        boolean IsActive
        string ContactEmail
        string ContactPhone
        float Latitude
        float Longitude
    }

    CAMP_REGISTRATION {
        int Id PK
        int CampId FK
        int DonorId FK
        datetime RegisteredAt
        string Status
    }

    BADGE {
        int Id PK
        string Name
        string Description
        string Icon
        string ColorHex
        string Criteria
        int PointsAwarded
    }

    DONOR_BADGE {
        int Id PK
        int DonorId FK
        int BadgeId FK
        datetime UnlockedAt
    }

    REWARD {
        int Id PK
        string Name
        string Description
        int PointsCost
        string Icon
        int AvailableQuantity
    }

    REDEEMED_REWARD {
        int Id PK
        int DonorId FK
        int RewardId FK
        datetime RedeemedAt
        string Status
    }

    ADMIN {
        int Id PK
        string Name
        string Email
        string Password
        string Role
        datetime CreatedAt
        datetime LastLogin
        string RefreshToken
        datetime RefreshTokenExpiryTime
    }

    FEEDBACK {
        int Id PK
        int DonorId FK
        string Name
        string Email
        string Subject
        string Message
        int Rating
        datetime SubmittedAt
        boolean IsRead
    }

    NOTIFICATION {
        int Id PK
        int DonorId FK
        string Title
        string Message
        string Type
        boolean IsRead
        datetime CreatedAt
    }

    QR_SCAN_LOG {
        int Id PK
        int DonorId FK
        string ScannedBy
        datetime ScannedAt
        boolean IsValid
        string Location
    }

    PASSWORD_RESET_TOKEN {
        int Id PK
        int DonorId FK
        string Token
        datetime ExpiresAt
        boolean IsUsed
    }

    AUDIT_LOG {
        int Id PK
        string ActorType
        int ActorId
        string ActorName
        string Action
        string EntityType
        int EntityId
        string Details
        datetime Timestamp
    }

    %% Relationships and Cardinalities
    DONOR ||--o{ DONATION_RECORD : "records (Cascade)"
    DONOR ||--o{ APPOINTMENT : "books (Cascade)"
    DONOR ||--o{ CAMP_REGISTRATION : "attends (Cascade)"
    BLOOD_CAMP ||--o{ CAMP_REGISTRATION : "hosts (Cascade)"
    DONOR ||--o{ NOTIFICATION : "receives (Cascade)"
    DONOR ||--o{ DONOR_BADGE : "earns (Cascade)"
    BADGE ||--o{ DONOR_BADGE : "awards (Cascade)"
    DONOR ||--o{ REDEEMED_REWARD : "claims (Cascade)"
    REWARD ||--o{ REDEEMED_REWARD : "item_for (Cascade)"
    DONOR ||--o{ PASSWORD_RESET_TOKEN : "issues (Cascade)"
    DONOR ||--o{ FEEDBACK : "submits (SetNull)"
    DONOR ||--o{ QR_SCAN_LOG : "subject_of (Cascade)"
    DONOR ||--o{ BLOOD_REQUEST : "fulfills (SetNull)"
    HOSPITAL ||--o{ BLOOD_REQUEST : "places (SetNull)"
```

---

## 4. Database Indexing & Relational Schema Rules

In `Data/ApplicationDbContext.cs`, the following composite performance indexes and relational constraints are established:

### Database Indexes
* **`IX_Donors_BloodType_City_State_IsAvailable`**:
  * Fields: `(BloodType, City, State, IsAvailable)`
  * Purpose: Optimizes spatial and compatibility queries in `DonorRecommendationService`.
* **`IX_BloodRequests_Status_BloodType_CreatedAt`**:
  * Fields: `(Status, BloodType, CreatedAt)`
  * Purpose: Accelerates background matching queries and admin filtered dashboards.
* **`IX_AuditLogs_Timestamp`**:
  * Fields: `(Timestamp DESC)`
  * Purpose: Optimizes historical compliance inspections and security reviews.
* **`IX_Notifications_DonorId_IsRead`**:
  * Fields: `(DonorId, IsRead)`
  * Purpose: Speeds up unread badge queries and notification center loads.

### Foreign Key Referential Constraints
1. **Cascade Delete**:
   - `DonationRecord -> Donor`
   - `PasswordResetToken -> Donor`
   - `CampRegistration -> Donor` and `CampRegistration -> BloodCamp`
   - `Notification -> Donor`
   - `Appointment -> Donor`
   - `DonorBadge -> Donor` and `DonorBadge -> Badge`
   - `RedeemedReward -> Donor` and `RedeemedReward -> Reward`
   - `QrScanLog -> Donor`
2. **SetNull Delete**:
   - `BloodRequest -> FulfilledByDonor` (`SetNull`): Deleting a donor preserves the historical blood request record.
   - `BloodRequest -> HospitalEntity` (`SetNull`): Deleting a hospital preserves transfusion requests.
   - `Feedback -> Donor` (`SetNull`): Deleting a donor retains the feedback submission.
