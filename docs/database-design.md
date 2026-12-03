# LogisticsAI — Database Design
## Final Revised Version

## 1. Introduction

The LogisticsAI database is designed to manage shipment operations, customers, drivers, vehicles, assignments, shipment status history, and AI-generated delivery-delay predictions.

The design prioritizes:

- Data integrity and consistency.
- Reliable driver and vehicle allocation.
- Complete assignment and shipment history.
- Secure public shipment tracking.
- Support for AI prediction records.
- Concurrency-safe operations.
- Maintainability and future scalability.

**Database:** Microsoft SQL Server  
**Backend:** C# / ASP.NET Core  
**ORM:** Entity Framework Core

---

## 2. Database Entities

### 2.1 Users

Stores accounts for system personnel.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| FullName | NVARCHAR(150) | NOT NULL |
| Email | NVARCHAR(255) | NOT NULL, UNIQUE |
| PasswordHash | NVARCHAR(500) | NOT NULL |
| Role | NVARCHAR(30) | NOT NULL, CHECK |
| IsActive | BIT | NOT NULL |
| CreatedAt | DATETIME2 | NOT NULL |

**Allowed roles:**
- Admin
- Manager
- Driver

Customers do not need system accounts in the initial MVP.

### 2.2 Customers

Stores shipment customer information.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| FullName | NVARCHAR(150) | NOT NULL |
| Email | NVARCHAR(255) | NULL |
| PhoneNumber | NVARCHAR(30) | NOT NULL |
| Address | NVARCHAR(500) | NOT NULL |
| UserId | INT | NULL, UNIQUE, FK |
| CreatedAt | DATETIME2 | NOT NULL |

`UserId` is optional because customers can use public tracking without creating accounts.

### 2.3 Drivers

Stores driver information and links each driver to a system account.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| UserId | INT | NOT NULL, UNIQUE, FK |
| LicenseNumber | NVARCHAR(50) | NOT NULL, UNIQUE |
| PhoneNumber | NVARCHAR(30) | NOT NULL |
| IsActive | BIT | NOT NULL |
| CreatedAt | DATETIME2 | NOT NULL |

### 2.4 Vehicles

Stores delivery vehicle information.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| PlateNumber | NVARCHAR(30) | NOT NULL, UNIQUE |
| VehicleType | NVARCHAR(50) | NOT NULL |
| Model | NVARCHAR(100) | NULL |
| CapacityKg | DECIMAL(10,2) | NOT NULL, CHECK > 0 |
| IsActive | BIT | NOT NULL |
| CreatedAt | DATETIME2 | NOT NULL |

### 2.5 Shipments

Stores the main shipment information.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| TrackingNumber | NVARCHAR(50) | NOT NULL, UNIQUE |
| CustomerId | INT | NOT NULL, FK |
| CreatedByUserId | INT | NOT NULL, FK |
| OriginAddress | NVARCHAR(500) | NOT NULL |
| OriginCity | NVARCHAR(100) | NOT NULL |
| DestinationAddress | NVARCHAR(500) | NOT NULL |
| DestinationCity | NVARCHAR(100) | NOT NULL |
| DistanceKm | DECIMAL(10,2) | NOT NULL, CHECK > 0 |
| ShippingMethod | NVARCHAR(30) | NOT NULL, CHECK |
| WeightKg | DECIMAL(10,2) | NOT NULL, CHECK > 0 |
| Status | NVARCHAR(30) | NOT NULL, CHECK |
| CreatedAt | DATETIME2 | NOT NULL |
| EstimatedDeliveryDate | DATETIME2 | NOT NULL |
| ActualPickupDate | DATETIME2 | NULL |
| ActualDeliveryDate | DATETIME2 | NULL |
| RowVersion | ROWVERSION | NOT NULL |

**Important design decisions:**

- `TrackingNumber` is a unique alternate key, not the primary key.
- Tracking numbers should be generated using a cryptographically secure random value, rather than predictable sequential numbers.
- `EstimatedDeliveryDate` stores both the expected delivery date and time, allowing customers and managers to see an estimated delivery time.
- `RowVersion` supports optimistic concurrency control.
- Driver and vehicle assignments are not stored directly in this table. `ShipmentAssignments` is the single source of truth for current and historical assignments.

### 2.6 ShipmentStatusHistory

Stores every shipment status transition.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| ShipmentId | INT | NOT NULL, FK |
| PreviousStatus | NVARCHAR(30) | NULL |
| NewStatus | NVARCHAR(30) | NOT NULL |
| ChangedByUserId | INT | NOT NULL, FK |
| Note | NVARCHAR(1000) | NULL |
| ChangedAt | DATETIME2 | NOT NULL |

The `Note` field stores internal information such as delay reasons or cancellation explanations.

These notes must never be exposed through the public tracking API.

### 2.7 ShipmentAssignments

Stores the current and historical driver/vehicle assignments.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| ShipmentId | INT | NOT NULL, FK |
| DriverId | INT | NOT NULL, FK |
| VehicleId | INT | NOT NULL, FK |
| AssignedByUserId | INT | NOT NULL, FK |
| ReplacesAssignmentId | INT | NULL, Self-FK |
| AssignedAt | DATETIME2 | NOT NULL |
| ReleasedAt | DATETIME2 | NULL |
| Note | NVARCHAR(1000) | NULL |

**Active assignment definition:**

An assignment is considered active when:

`ReleasedAt IS NULL`

When an assignment ends, `ReleasedAt` must be populated with the UTC release timestamp.

This table preserves assignment history instead of overwriting previous driver and vehicle information.

### 2.8 DelayPredictions

Stores machine learning delivery-delay predictions.

| Column | Data Type | Constraints |
|---|---|---|
| Id | INT | PK, Identity |
| ShipmentId | INT | NOT NULL, FK |
| DelayProbability | DECIMAL(5,4) | NOT NULL, CHECK 0–1 |
| RiskLevel | NVARCHAR(20) | NOT NULL, CHECK |
| PredictedAt | DATETIME2 | NOT NULL |
| EstimatedDelayMinutes | INT | NULL |
| ModelVersion | NVARCHAR(50) | NOT NULL |

Multiple predictions can exist for the same shipment because predictions may be generated at different stages of delivery.

AI predictions do not automatically change the actual shipment status.

---

## 3. Entity Relationships

| Relationship | Cardinality |
|---|---|
| Customer → Shipments | One-to-Many |
| User → Customer | One-to-Zero-or-One |
| User → Driver | One-to-Zero-or-One |
| User → Shipments (CreatedBy) | One-to-Many |
| Shipment → ShipmentStatusHistory | One-to-Many |
| User → ShipmentStatusHistory | One-to-Many |
| Shipment → ShipmentAssignments | One-to-Many |
| Driver → ShipmentAssignments | One-to-Many |
| Vehicle → ShipmentAssignments | One-to-Many |
| User → ShipmentAssignments | One-to-Many |
| Shipment → DelayPredictions | One-to-Many |
| ShipmentAssignment → Replacement Assignment | Self-Referencing |

A shipment may have many historical assignments but only one active assignment at a time.

---

## 4. Database Constraints and Indexes

### 4.1 Primary Keys and Foreign Keys

Every entity has a primary key.

Foreign keys enforce valid relationships between:

- Customers and Shipments.
- Users and Drivers.
- Users and Shipments.
- Shipments and ShipmentStatusHistory.
- Shipments and ShipmentAssignments.
- Drivers and ShipmentAssignments.
- Vehicles and ShipmentAssignments.
- Shipments and DelayPredictions.

### 4.2 CHECK Constraints

The database must reject invalid values.

**Users.Role**

```sql
CHECK (Role IN ('Admin', 'Manager', 'Driver'))
```

**Shipments.Status**

```sql
CHECK (Status IN (
    'Pending',
    'Assigned',
    'PickedUp',
    'InTransit',
    'Delayed',
    'Delivered',
    'Cancelled'
))
```

**Shipments.ShippingMethod**

```sql
CHECK (ShippingMethod IN (
    'Standard',
    'Express',
    'SameDay'
))
```

The allowed shipping methods should match the application's final enum values.

**DelayPredictions.RiskLevel**

```sql
CHECK (RiskLevel IN (
    'Low',
    'Medium',
    'High'
))
```

**DelayPredictions.DelayProbability**

```sql
CHECK (
    DelayProbability >= 0
    AND DelayProbability <= 1
)
```

**Positive numeric values**

```sql
CHECK (WeightKg > 0)
CHECK (DistanceKm > 0)
CHECK (CapacityKg > 0)
```

The application should use the same allowed values as the database constraints.

### 4.3 Filtered Unique Indexes

These indexes prevent multiple active assignments.

An assignment is active when `ReleasedAt IS NULL`.

**One active assignment per driver:**

```sql
CREATE UNIQUE INDEX UX_Assignments_Active_Driver
ON ShipmentAssignments(DriverId)
WHERE ReleasedAt IS NULL;
```

**One active assignment per vehicle:**

```sql
CREATE UNIQUE INDEX UX_Assignments_Active_Vehicle
ON ShipmentAssignments(VehicleId)
WHERE ReleasedAt IS NULL;
```

**One active assignment per shipment:**

```sql
CREATE UNIQUE INDEX UX_Assignments_Active_Shipment
ON ShipmentAssignments(ShipmentId)
WHERE ReleasedAt IS NULL;
```

These indexes guarantee that:

- A driver cannot be assigned to multiple active shipments.
- A vehicle cannot be assigned to multiple active shipments.
- A shipment cannot have multiple active assignments.

**Important limitation:** These indexes do not automatically guarantee that a Delivered or Cancelled shipment has no active assignment. That consistency requirement must also be enforced by backend service logic and automated tests.

### 4.4 Additional Indexes

Additional indexes support common search and historical queries.

| Table | Indexed Column(s) | Purpose |
|---|---|---|
| Shipments | Status | Filter shipments by status |
| Shipments | CustomerId | Retrieve customer shipments |
| ShipmentStatusHistory | ShipmentId | Retrieve shipment status history |
| DelayPredictions | ShipmentId, PredictedAt | Retrieve prediction history |
| ShipmentAssignments | DriverId | Retrieve a driver's assignment history |
| ShipmentAssignments | VehicleId | Retrieve a vehicle's assignment history |

The ordinary indexes on `DriverId` and `VehicleId` are important because the filtered unique indexes only cover active assignment rows.

SQL Server does not automatically create indexes for foreign keys. Entity Framework Core normally creates FK indexes by convention, but these indexes should still be explicitly documented and verified in the generated database.

---

## 5. Delete Behavior

Historical records must be preserved.

For customers, drivers, vehicles, shipments, and users referenced by historical records:

- Avoid physical deletion when it would break historical relationships.
- Use `IsActive = 0` where applicable.
- Configure restrictive foreign-key behavior.

In Entity Framework Core:

```csharp
.OnDelete(DeleteBehavior.Restrict)
```

This prevents accidental deletion of records that are still referenced by historical data.

---

## 6. Nullability Rules

Nullable columns are intentional and limited to fields that are optional or unavailable at certain stages.

Examples:

- `Customers.Email`: optional customer email.
- `Customers.UserId`: optional customer account association.
- `Vehicles.Model`: optional vehicle model.
- `Shipments.ActualPickupDate`: unavailable before pickup.
- `Shipments.ActualDeliveryDate`: unavailable before delivery.
- `ShipmentStatusHistory.PreviousStatus`: null for the initial status record.
- `ShipmentStatusHistory.Note`: optional internal note.
- `ShipmentAssignments.ReleasedAt`: null while an assignment is active.
- `ShipmentAssignments.ReplacesAssignmentId`: null for an initial assignment.
- `ShipmentAssignments.Note`: optional assignment note.
- `DelayPredictions.EstimatedDelayMinutes`: optional if the model does not estimate a duration.

All Users columns are required.

---

## 7. Date and Time Handling

All timestamps stored in `DATETIME2` columns must use UTC.

This includes:

- CreatedAt
- AssignedAt
- ReleasedAt
- ChangedAt
- PredictedAt
- EstimatedDeliveryDate
- ActualPickupDate
- ActualDeliveryDate

The backend should consistently write and interpret timestamps as UTC.

The frontend converts timestamps into the user's local time zone for display.

`EstimatedDeliveryDate` includes both date and time because customers need an estimated delivery time, not only an estimated calendar date.

---

## 8. Shipment Status Rules

The system supports the following statuses:

| Status | Description |
|---|---|
| Pending | Shipment created but not yet assigned |
| Assigned | Driver and vehicle assigned |
| PickedUp | Shipment collected |
| InTransit | Shipment currently being transported |
| Delayed | An actual delivery delay has been identified |
| Delivered | Shipment successfully delivered |
| Cancelled | Shipment cancelled |

### Important distinctions

- `Delayed` represents an actual operational event.
- An AI prediction represents a probability of a possible future delay.
- A shipment can receive a high AI delay-risk prediction without changing its status to Delayed.
- Delivered and Cancelled are terminal statuses.
- Delayed shipments retain their active assignments until reassignment or a terminal transition.

---

## 9. Backend Service Logic

The backend is responsible for enforcing business rules that cannot be guaranteed by ordinary database constraints alone.

### 9.1 Initial Assignment: Pending → Assigned

A Pending shipment has no active assignment.

When assigning a shipment:

1. Verify that the shipment exists and is Pending.
2. Verify that the selected driver is active.
3. Verify that the selected vehicle is active.
4. Verify that the driver has no active assignment.
5. Verify that the vehicle has no active assignment.
6. Verify that `Shipment.WeightKg <= Vehicle.CapacityKg`.
7. Insert a new `ShipmentAssignments` record.
8. Update the shipment status to Assigned.
9. Insert a `ShipmentStatusHistory` record.
10. Commit all operations in one database transaction.

The initial assignment must create a new assignment row. A Pending shipment must never become Assigned without an associated active assignment.

### 9.2 Reassignment of a Delayed Shipment

Reassignment allows a delayed shipment to receive a replacement driver and vehicle.

The workflow is:

1. Verify that the shipment is currently Delayed.
2. Verify that the new driver is active.
3. Verify that the new vehicle is active.
4. Verify that the new driver has no other active assignment.
5. Verify that the new vehicle has no other active assignment.
6. Verify that `Shipment.WeightKg <= NewVehicle.CapacityKg`.
7. Close the previous assignment by setting `ReleasedAt` to the current UTC timestamp.
8. Insert a new assignment record.
9. Set `ReplacesAssignmentId` to the previous assignment's ID.
10. Record the reassignment reason in the new assignment's `Note`.
11. Commit the operations in one database transaction.

The shipment status remains Delayed during reassignment. Reassignment itself is not a shipment status transition.

**Concurrency handling:**

Two managers may attempt to assign the same driver or vehicle simultaneously.

The backend must:

- Use a database transaction for assignment operations.
- Treat filtered unique indexes as the final protection against duplicate active assignments.
- Catch SQL Server unique-constraint violations.
- Return a friendly conflict response instead of an HTTP 500 error.

Example response:

```json
{
  "success": false,
  "message": "Assignment failed: The selected driver or vehicle is no longer available. Please refresh and try again."
}
```

`RowVersion` on Shipments should also be used for optimistic concurrency checks when updating shipment records. A concurrency conflict should be handled gracefully rather than silently overwriting another manager's changes.

### 9.3 Delivered and Cancelled Transitions

When a shipment becomes Delivered or Cancelled:

1. Validate the requested status transition.
2. Update the shipment status.
3. If Delivered, set `ActualDeliveryDate` to the current UTC timestamp.
4. Find the shipment's active assignment.
5. Set its `ReleasedAt` to the current UTC timestamp.
6. Insert a `ShipmentStatusHistory` record.
7. Commit all changes in one database transaction.

**Critical service-level invariant:**

A shipment with status Delivered or Cancelled must have zero active assignments.

In other words:

```text
Shipment.Status IN ('Delivered', 'Cancelled')
                    =>
No ShipmentAssignments row exists
where ReleasedAt IS NULL.
```

This invariant must be enforced in the same transaction as the terminal status update.

The database filtered indexes protect resource uniqueness, but they cannot independently enforce this cross-table status rule.

**Required automated test:**

For every Delivered or Cancelled shipment, verify that the count of active assignments is zero.

Example SQL verification:

```sql
SELECT s.Id, s.Status, COUNT(sa.Id) AS ActiveAssignments
FROM Shipments s
LEFT JOIN ShipmentAssignments sa
    ON sa.ShipmentId = s.Id
    AND sa.ReleasedAt IS NULL
WHERE s.Status IN ('Delivered', 'Cancelled')
GROUP BY s.Id, s.Status
HAVING COUNT(sa.Id) > 0;
```

The query must return zero rows.

### 9.4 Retrieving the Current Assignment

To retrieve a shipment with its current driver and vehicle, use a LEFT JOIN to the active assignment.

Conceptually:

```sql
SELECT
    s.Id,
    s.TrackingNumber,
    s.Status,
    sa.DriverId,
    sa.VehicleId
FROM Shipments s
LEFT JOIN ShipmentAssignments sa
    ON s.Id = sa.ShipmentId
    AND sa.ReleasedAt IS NULL;
```

A LEFT JOIN is necessary because Pending shipments have no active assignment.

### 9.5 Public Shipment Tracking

Customers can track shipments using their unique tracking number without logging in.

The public tracking API may expose:

- TrackingNumber
- Status
- OriginCity
- DestinationCity
- EstimatedDeliveryDate
- Public status history
- Status change timestamps

**Decision: The public tracking page will explicitly display the `Delayed` status.**

However, it will not expose:

- Delay reasons.
- Internal status notes.
- Reassignment notes.
- Driver personal information.
- Private customer contact information.
- Internal assignment details.
- Internal AI model information.

For public history, only the status and its timestamp are exposed.

The tracking endpoint must use a dedicated response DTO rather than returning database entities directly.

---

## 10. AI Prediction Data Handling

The AI service generates delivery-delay predictions.

Each prediction is stored in `DelayPredictions`.

The system supports:

- Multiple predictions per shipment.
- Probability values between 0 and 1.
- Risk classification.
- Prediction timestamps.
- Model version tracking.
- Optional estimated delay duration.

Predictions are historical records and should not overwrite earlier predictions.

A prediction does not automatically change the shipment status.

---

## 11. Implementation Milestones

| Milestone | Description |
|---|---|
| 1 | Create database and entities |
| 2 | Implement authentication and user management |
| 3 | Implement shipment management and RowVersion concurrency |
| 4 | Implement driver and vehicle management |
| 5 | Implement assignment and reassignment workflows |
| 6 | Implement shipment status management |
| 7 | Implement public shipment tracking |
| 8 | Integrate AI delay prediction |
| 9 | Implement dashboard and reporting |
| 10 | Integration testing and data integrity verification |

### Milestone 10 — Required Integration Tests

The following tests must pass before considering the core database workflows complete:

1. A driver cannot have multiple active shipment assignments.
2. A vehicle cannot have multiple active shipment assignments.
3. A shipment cannot have multiple active assignments.
4. A Pending shipment has no active assignment.
5. Pending → Assigned creates an initial assignment record.
6. Reassignment closes the previous assignment.
7. Reassignment creates a new assignment record.
8. Reassignment stores the previous assignment reference.
9. Reassignment records its reason.
10. Shipment weight cannot exceed vehicle capacity during initial assignment.
11. Shipment weight cannot exceed the replacement vehicle's capacity during reassignment.
12. A Delayed shipment continues occupying its resources until reassignment or a terminal transition.
13. Delivered shipments release their active assignments.
14. Cancelled shipments release their active assignments.
15. **Delivered and Cancelled shipments have zero active assignments.**
16. Concurrent assignment attempts cannot create duplicate active assignments.
17. Unique-constraint conflicts return a friendly application error rather than HTTP 500.
18. Invalid shipment status transitions are rejected.
19. Public tracking does not expose internal notes or private personal information.
20. All stored timestamps follow the UTC convention.

---

## 12. Final Design Principles

The LogisticsAI database follows these core principles:

- **Single source of truth:** Shipment assignments are managed through `ShipmentAssignments`.
- **Historical preservation:** Previous assignments and shipment status changes are never overwritten.
- **Data integrity:** Primary keys, foreign keys, unique constraints, CHECK constraints, and indexes protect stored data.
- **Business-rule enforcement:** The backend validates assignment availability, vehicle capacity, shipment transitions, and terminal-state consistency.
- **Concurrency protection:** Filtered unique indexes and optimistic concurrency checks protect simultaneous operations.
- **Privacy:** Public tracking exposes only information intended for customers.
- **Time consistency:** All timestamps are stored in UTC.
- **AI separation:** Predictions are stored independently from actual shipment status.

