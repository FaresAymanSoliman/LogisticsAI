# LogisticsAI 🚚
### Intelligent Logistics & Shipment Management System

**LogisticsAI** is a smart logistics management platform designed to simplify shipment operations, optimize resource allocation, and improve delivery visibility through AI-powered delay prediction.

The system provides logistics managers with tools to manage shipments, drivers, and vehicles, while allowing customers to track their shipments in real time using a unique tracking number. It also integrates a machine learning component to estimate the probability of delivery delays and support better operational decisions.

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

The following technologies represent the planned project stack. Exact versions and final implementation choices should be documented as development progresses.

| Layer | Technology |
|---|---|
| Frontend | React.js |
| Backend | C# / ASP.NET Core Web API |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| AI / Machine Learning | Python |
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

### Potential Input Features

The model may use features such as:

- Shipment distance.
- Shipment weight.
- Shipping method.
- Origin and destination information.
- Historical delivery performance.
- Previous delay patterns.
- Other relevant operational features, depending on dataset availability.

### Prediction Output

| Output | Description |
|---|---|
| Delay Probability | Probability between 0 and 1. |
| Risk Level | Low, Medium, or High. |
| Estimated Delay | Predicted delay duration in minutes, if supported by the model. |
| Model Version | Identifies the model used to generate the prediction. |
| Prediction Timestamp | Records when the prediction was generated. |

### Prediction Workflow

1. A shipment is created or reaches a prediction-triggering event.
2. The backend collects the required shipment features.
3. The AI service receives the input data.
4. The trained model generates a prediction.
5. The prediction is returned to the backend.
6. The prediction is stored in the database.
7. The dashboard displays the predicted risk level.

AI predictions support decision-making and do not automatically change the shipment's actual status.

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

The following instructions describe the expected local development setup. They will become fully reproducible once the source code, configuration files, and AI service are committed.

### Prerequisites

Install the following tools:

- [Git](https://git-scm.com/)
- [Node.js](https://nodejs.org/)
- [Visual Studio](https://visualstudio.microsoft.com/) or [Visual Studio Code](https://code.visualstudio.com/)
- [.NET SDK](https://dotnet.microsoft.com/download)
- [Microsoft SQL Server](https://www.microsoft.com/en-us/sql-server)
- [SQL Server Management Studio](https://learn.microsoft.com/en-us/ssms/)
- [Python](https://www.python.org/)

### 1. Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/LogisticsAI.git
cd LogisticsAI
```

### 2. Backend Setup

Navigate to the backend directory:

```bash
cd backend
```

Restore dependencies:

```bash
dotnet restore
```

Configure the SQL Server connection string in the appropriate application configuration or environment variables.

Apply database migrations:

```bash
dotnet ef database update
```

Run the API:

```bash
dotnet run
```

### 3. Frontend Setup

Navigate to the frontend directory:

```bash
cd frontend
```

Install dependencies:

```bash
npm install
```

Start the development server:

```bash
npm run dev
```

### 4. AI Service Setup

Navigate to the AI service directory:

```bash
cd ai-service
```

Create and activate a Python virtual environment:

```bash
python -m venv venv
```

Install dependencies:

```bash
pip install -r requirements.txt
```

Start the AI service using its configured entry point.

> **Note:** Directory names, migration commands, API configuration, and service startup commands should be adjusted to match the actual repository implementation.

---

## 📁 Project Structure

Proposed repository structure:

```text
LogisticsAI/
│
├── frontend/
│   ├── public/
│   └── src/
│       ├── components/
│       ├── pages/
│       ├── services/
│       ├── hooks/
│       ├── context/
│       └── assets/
│
├── backend/
│   ├── Controllers/
│   ├── Models/
│   ├── DTOs/
│   ├── Services/
│   ├── Repositories/
│   ├── Data/
│   ├── Middleware/
│   └── Migrations/
│
├── ai-service/
│   ├── models/
│   ├── datasets/
│   ├── notebooks/
│   ├── preprocessing/
│   ├── training/
│   ├── prediction/
│   └── requirements.txt
│
├── docs/
│   ├── requirements/
│   ├── diagrams/
│   ├── database/
│   └── architecture/
│
├── .gitignore
└── README.md
```

---

## 🧪 Testing

Testing is essential to ensure that shipment operations remain reliable and consistent.

Important test scenarios include:

- User authentication and authorization.
- Shipment creation and validation.
- Valid and invalid status transitions.
- Initial shipment assignment.
- Driver and vehicle availability validation.
- Vehicle capacity validation.
- Shipment reassignment.
- Concurrent assignment attempts.
- Assignment history preservation.
- Automatic assignment release after delivery or cancellation.
- Public tracking data privacy.
- AI prediction output validation.

Database integration tests should verify that no driver, vehicle, or shipment can have more than one active assignment.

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

<ins>Development in Progress</ins>

LogisticsAI is being developed as a software engineering project, with a focus on practical logistics management, database integrity, scalable backend architecture, and AI-powered predictive analytics.

**Built with a combination of software engineering principles, modern web technologies, and machine learning.**