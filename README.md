# LogisticsAI 🚚
### Intelligent Logistics & Shipment Management System

[Run locally](#-getting-started) · [API and workflows](docs/requirements.md) · [Database design](docs/database-design.md) · [Operator guide](docs/operations.md) · [Verification and branches](docs/verification.md)

**Local MVP.** The included model was trained on simulated shipments. Its scores demonstrate the prediction workflow. Validate a model on representative historical deliveries before using it for planning.

**LogisticsAI** is a smart logistics management platform designed to simplify shipment operations, optimize resource allocation, and improve delivery visibility through AI-powered delay prediction.

The system provides logistics managers with tools to manage shipments, drivers, and vehicles, while allowing customers to track their latest recorded shipment status using a unique tracking number. It also integrates a machine learning component to estimate the probability of delivery delays and support better operational decisions.

---

## 📌 Table of Contents

- [Overview](#-overview)
- [Problem Statement](#-problem-statement)
- [Key Features](#-key-features)
- [User Roles](#-user-roles)
- [Shipment Lifecycle](#-shipment-lifecycle)
- [System Architecture](#-system-architecture)
- [Technology Stack](#-technology-stack)
- [Database Design](#-database-design)
- [AI Integration](#-ai-integration)
- [Business Rules](#-business-rules)
- [Getting Started](#-getting-started)
- [Project Structure](#-project-structure)
- [Testing](#-testing)
- [Future Improvements](#-future-improvements)
- [Contributing](#-contributing)
- [License](#-license)

---

## 🚀 Overview

LogisticsAI aims to provide a centralized solution for managing the shipment delivery process.

Instead of relying on disconnected manual operations, the platform brings shipment management, driver and vehicle allocation, delivery-status monitoring, and predictive analytics into one system.

The platform focuses on three main objectives:

1. **Operational Efficiency:** Simplify shipment assignment and resource management.
2. **Delivery Transparency:** Provide customers with accessible shipment tracking.
3. **Predictive Intelligence:** Use machine learning to identify shipments that may experience delays.

---

## ❗ Problem Statement

Traditional logistics operations often face challenges such as:

- Difficulty tracking shipments across different delivery stages.
- Inefficient driver and vehicle allocation.
- Resource conflicts caused by assigning the same driver or vehicle to multiple active shipments.
- Limited visibility into potential delivery delays.
- Lack of centralized shipment history and operational information.
- Reactive decision-making instead of proactive delay management.

LogisticsAI addresses these challenges through a centralized management system supported by intelligent delay prediction.

---

## ✨ Key Features

### 📦 Shipment Management
- Create and manage shipment records.
- Generate unique shipment tracking numbers.
- Store origin and destination information.
- Manage shipment weight, distance, and shipping method.
- Monitor estimated and actual delivery dates.
- Maintain shipment status history.

### 🚛 Driver Management
- Register and manage drivers.
- Associate drivers with system accounts.
- Monitor driver availability and active assignments.
- Prevent multiple active shipment assignments to the same driver.

### 🚗 Vehicle Management
- Register and manage delivery vehicles.
- Store vehicle specifications and carrying capacity.
- Monitor vehicle availability.
- Prevent assignment conflicts.
- Validate shipment weight against vehicle capacity.

### 🔄 Shipment Assignment & Reassignment
- Assign available drivers and vehicles to shipments.
- Support initial shipment assignment.
- Reassign delayed shipments when necessary.
- Maintain assignment history.
- Record reassignment reasons.
- Ensure assignment operations are consistent and protected against concurrent conflicts.

### 📍 Customer Shipment Tracking
- Allow customers to track shipments using a tracking number.
- Display shipment status and delivery information.
- Show public shipment status history.
- Display delayed status without exposing internal delay reasons or administrative notes.

### 🤖 AI-Powered Delay Prediction
- Estimate the probability of shipment delays.
- Classify predicted risk levels.
- Store prediction history and model versions.
- Provide predictive information to support logistics decisions.

**Important:** An AI delay prediction is not the same as an actual delayed shipment. Predictions represent estimated risk, while the `Delayed` shipment status represents a confirmed operational event.

### 📊 Dashboard & Reporting
- Monitor shipment statistics.
- View shipment distribution by status.
- Identify delayed shipments.
- Monitor driver and vehicle utilization.
- Support logistics management decisions.

---

## 👥 User Roles

| Role | Responsibilities |
|---|---|
| Administrator | Manage system users and administrative operations. |
| Logistics Manager | Manage shipments, drivers, vehicles, assignments, and shipment statuses. |
| Driver | View assigned shipment information and update permitted delivery statuses. |
| Customer | Track shipments through a public tracking interface. |

Customer tracking does not require a customer account in the initial MVP.

---

## 🔄 Shipment Lifecycle

The system follows a controlled shipment status workflow.

```text
                 ┌─────────┐
                 │ Pending │
                 └────┬────┘
                      │
                      ▼
                 ┌──────────┐
                 │ Assigned │
                 └────┬─────┘
                      │
                      ▼
                ┌──────────┐
                │ Picked Up│
                └────┬─────┘
                     │
                     ▼
                ┌──────────┐
                │In Transit│
                └────┬─────┘
                     │
              ┌──────┴──────┐
              ▼             ▼
         ┌─────────┐   ┌───────────┐
         │ Delayed │   │ Delivered │
         └────┬────┘   └───────────┘
              │
              │ Reassignment
              │ or continuation
              ▼
         ┌──────────┐
         │In Transit│
         └──────────┘

         Cancelled is a
         terminal status.
```

**Available statuses:**
- `Pending`
- `Assigned`
- `PickedUp`
- `InTransit`
- `Delayed`
- `Delivered`
- `Cancelled`

Delivered and Cancelled are terminal statuses.

A delayed shipment retains its active driver and vehicle assignment until it is reassigned or reaches a terminal status.

---

## 🏗️ System Architecture

LogisticsAI follows a layered architecture that separates the frontend, backend business logic, database operations, and AI prediction component.

```text
┌─────────────────────────────────────┐
│           React Frontend            │
│                                     │
│  Admin Dashboard                    │
│  Manager Dashboard                  │
│  Driver Interface                   │
│  Public Tracking Interface          │
└──────────────────┬──────────────────┘
                   │
                   │ HTTP / REST API
                   ▼
┌─────────────────────────────────────┐
│          ASP.NET Core API           │
│                                     │
│  Authentication & Authorization     │
│  Shipment Management                │
│  Driver & Vehicle Management        │
│  Assignment Management              │
│  Tracking Services                  │
│  Business Logic & Validation        │
└──────────────┬──────────────┬───────┘
               │              │
               ▼              ▼
┌──────────────────────┐  ┌──────────────────────┐
│    SQL Server DB     │  │    AI Prediction     │
│                      │  │       Service        │
│ Users                │  │                      │
│ Customers            │  │ Delay Prediction     │
│ Drivers              │  │ Risk Classification  │
│ Vehicles             │  │ Model Inference      │
│ Shipments            │  └──────────────────────┘
│ Assignments          │
│ Status History       │
│ Delay Predictions    │
└──────────────────────┘
```

The backend acts as the central application layer, enforcing business rules and coordinating communication between the database and AI service.

---

## 🛠️ Technology Stack

The MVP uses the repository's original .NET solution and SQL Server schema. The React client and Python service run alongside the API.

| Layer | Technology |
|---|---|
| Frontend | React 19, TypeScript, Vite 8 |
| Backend | C# / ASP.NET Core 11 Web API |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core 11 |
| AI / Machine Learning | Python 3.11+ standard library, logistic regression |
| API Communication | REST API |
| Authentication | JWT-based authentication |
| Version Control | Git & GitHub |
| Development Tools | Visual Studio / VS Code |

---

## 🗄️ Database Design

The database is designed to maintain shipment information, resource assignments, operational history, and AI prediction records.

### Main Entities

| Entity | Description |
|---|---|
| Users | Stores system user accounts and roles. |
| Customers | Stores customer information. |
| Drivers | Stores driver information and account associations. |
| Vehicles | Stores vehicle information and capacity. |
| Shipments | Stores shipment details and current status. |
| ShipmentAssignments | Stores current and historical driver/vehicle assignments. |
| ShipmentStatusHistory | Records shipment status transitions. |
| DelayPredictions | Stores AI-generated delay predictions. |

### Important Database Design Decisions

- Every shipment has a unique, unpredictable tracking number.
- Shipment assignments are stored separately from shipment records.
- A filtered unique index ensures that a driver cannot have multiple active assignments.
- Another filtered unique index prevents a vehicle from having multiple active assignments.
- A shipment cannot have multiple active assignments.
- Historical assignments are preserved rather than deleted.
- Shipment status changes are recorded in a dedicated history table.
- All timestamps are stored in UTC.
- `RowVersion` supports optimistic concurrency control.
- Foreign keys and constraints maintain data integrity.

---

## 🤖 AI Integration

One of the main components of LogisticsAI is its machine learning-based delivery-delay prediction system.

### Objective

Predict the likelihood that a shipment will be delivered later than its estimated delivery time.

### Model inputs and output

The Python service uses distance, weight, shipping method and promised delivery hours. It returns a probability, Low/Medium/High risk and a version. The API records the UTC timestamp. Estimated delay minutes remain null. See [training and verification](docs/requirements.md#python-model).

### Prediction workflow

Shipment creation and edits trigger a prediction attempt after the shipment commits. Dispatch can request additional estimates. The API validates each result, checks the shipment version again and stores a new history row. A service outage leaves the shipment available. A predicted risk never changes its delivery status.

---
## 📏 Business Rules

The system enforces several important operational rules:

1. A driver can have only one active shipment assignment at a time.
2. A vehicle can have only one active shipment assignment at a time.
3. A shipment can have only one active assignment at a time.
4. A Pending shipment must not have an active assignment.
5. Moving a shipment from Pending to Assigned must create an assignment record.
6. A shipment's weight must not exceed the assigned vehicle's capacity.
7. Drivers and vehicles must be active and available before assignment.
8. Reassignment must preserve the previous assignment history.
9. A Delayed shipment continues occupying its assigned driver and vehicle until reassignment or completion.
10. Delivered and Cancelled shipments must have zero active assignments.
11. Invalid shipment status transitions must be rejected.
12. Public tracking must not expose internal notes, delay reasons, or private driver information.
13. Concurrent assignment conflicts must be handled gracefully without creating duplicate active assignments.

---

## ⚙️ Getting Started

Use Windows PowerShell or PowerShell 7 from the repository root. Install Git, .NET SDK 11, SQL Server LocalDB (or configure a SQL Server database), Node.js 24 with npm and Python 3.11 or later. Use a serviced .NET 11 runtime, at least 11.0.1. See the [runtime advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg).

```powershell
.\Start-Local.ps1 -Initialize
```

Enter the first administrator email and a unique 12–128 character password when prompted. Initialization migrates the configured database and creates an admin only when none exists. Open [the web client](http://localhost:5173/), then choose **Staff sign in**. No credentials are included in the repository.

Stop the launcher with Ctrl+C. On subsequent starts run `.\Start-Local.ps1`. For separate terminals, alternative SQL Server configuration and deployment notes, see the [operator guide](docs/operations.md).

### Optional sample data

After initialization, [import the development examples](docs/operations.md#sample-data) to populate the dashboard with fictional customers, driver profiles, vehicles and shipments across all seven statuses. Use a separate terminal while the Python service is running to get risk scores for open shipments.

### First shipment

1. In **Staff accounts**, create a user with the Driver role. Link that account in **Drivers** with a license and phone.
2. Add a vehicle with sufficient capacity and register a customer.
3. In **Shipments**, create a job with a future estimated delivery. Copy its tracking number, review the demo prediction and assign a driver and vehicle.
4. Use an independent browser session to track the code on the public page. Sign in as the driver to confirm pickup, start transit and confirm delivery.
5. To try reassignment, report a delay while in transit. Dispatch can replace resources with a reason. Resume transit before delivery.

## 📁 Project Structure

| Path | Responsibility |
|---|---|
| [backend/LogisticsAI.Core](backend/LogisticsAI.Core) | Entities, enums and status rules |
| [backend/LogisticsAI.Infrastructure](backend/LogisticsAI.Infrastructure) | EF Core mappings and SQL Server migrations |
| [backend/LogisticsAI.Api](backend/LogisticsAI.Api) | Controllers, JWT access, transactional workflows and model client |
| [backend/LogisticsAI.Tests](backend/LogisticsAI.Tests) | HTTP and database integration tests |
| [frontend/src](frontend/src) | React tracking, dashboard and role-specific workspaces |
| [ai-service](ai-service) | Python training, model artifact, inference and tests |
| [docs](docs) | Design, behavior, verification and operations |

## 🧪 Testing

```powershell
dotnet test backend
python -m unittest discover -s ai-service
npm.cmd --prefix frontend ci
npm.cmd --prefix frontend test
npm.cmd --prefix frontend run build
```

The SQL Server tests create and remove test databases with unique names. They require LocalDB or a dedicated test instance configured via `LOGISTICS_TEST_SQL`. See the [test matrix](docs/requirements.md#integration-coverage) for details. The [HTTP examples](backend/LogisticsAI.Api/LogisticsAI.Api.http) accompany the development [OpenAPI document](http://localhost:5281/openapi/v1.json).

---
## 🔮 Future Improvements

Potential future enhancements include:

- Real-time GPS shipment tracking.
- Interactive shipment route visualization.
- Route optimization algorithms.
- AI-based delivery time estimation.
- Dynamic driver and vehicle allocation.
- Weather-aware delivery prediction.
- Automated delay notifications.
- Advanced analytics and performance reports.
- Mobile application for drivers.
- Customer accounts and shipment history.
- Containerized deployment using Docker.
- Cloud deployment and CI/CD automation.

---

## 🤝 Contributing

Contributions, suggestions, and improvements are welcome.

If you would like to contribute:

1. Fork the repository.
2. Create a feature branch.
3. Implement your changes.
4. Test your implementation.
5. Submit a pull request.

For major changes, please open an issue first to discuss the proposed modification.

---

## 📄 License

This project is currently under development.

A license should be added before public distribution. Until then, all rights are reserved by the project authors.

---

## 👨‍💻 Project Status

The [ten database-design milestones](docs/database-design.md#11-implementation-milestones) are implemented for local development. Production deployment and model validation on real operational data remain separate work. Keep each feature and fix on its own branch and document its verification steps.
