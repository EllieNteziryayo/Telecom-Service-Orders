# Telecom Service Order Management System

[![Telecom CI](https://github.com/EllieNteziryayo/Telecom-Service-Orders/actions/workflows/ci.yml/badge.svg)](https://github.com/EllieNteziryayo/Telecom-Service-Orders/actions/workflows/ci.yml)

A C# and ASP.NET Core REST API that manages fiber internet orders from customer registration through installation and service activation. PostgreSQL prevents technician double-booking, and Apache Kafka processes installation completion events asynchronously.

## Features

- Register customers and add service addresses.
- Create, retrieve, update, and cancel service orders.
- Register technicians and schedule or reschedule installations.
- Prevent concurrent requests from double-booking a technician.
- Enforce valid order status transitions and record status history.
- Process installation completion events through Kafka.
- Run six operational SQL reports and 28 automated tests.

## Technology Stack

| Area | Technology |
|---|---|
| Language and framework | C#, ASP.NET Core 10 |
| Database and data access | PostgreSQL 18, Entity Framework Core 10, Npgsql |
| Messaging | Apache Kafka, Confluent.Kafka |
| Local Kafka environment | Docker Compose |
| Testing | xUnit |
| Continuous integration | GitHub Actions, local Jenkins |
| API documentation | Swagger UI, OpenAPI |
| Project planning | Jira |
| Version control | Git, GitHub |

## Application Architecture

Controllers expose the REST endpoints and use DTOs to define request and response data. Business services enforce order and scheduling rules, and EF Core handles PostgreSQL access. The background Kafka consumer calls the service logic to complete installations asynchronously.

```mermaid
flowchart LR
    Client["API client or Swagger UI"] --> Controllers
    Controllers --> Services["Business services"]
    Services --> EF["Entity Framework Core"]
    EF --> PostgreSQL[(PostgreSQL)]
    Controllers --> Producer["Kafka producer"]
    Producer --> Kafka["installation-completed topic"]
    Kafka --> Consumer["Background consumer"]
    Consumer --> Services
```

## Database Design

```mermaid
erDiagram
    Customer ||--o{ ServiceAddress : owns
    Customer ||--o{ ServiceOrder : places
    ServiceAddress ||--o{ ServiceOrder : receives
    ServiceOrder ||--o| Appointment : has
    Technician ||--o{ Appointment : performs
    ServiceOrder ||--o{ OrderStatusHistory : records
```

PostgreSQL enforces data integrity through keys and constraints. A GiST exclusion constraint prevents overlapping, non-cancelled appointments for the same technician. Appointment ranges include the start and exclude the end, so one appointment can begin exactly when another ends.

## Order Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Created
    Created --> Scheduled
    Scheduled --> InstallationCompleted
    InstallationCompleted --> Active
    Created --> Cancelled
    Scheduled --> Cancelled
    Active --> [*]
    Cancelled --> [*]
```

The API rejects activation before installation is complete. It records status changes so a service order coordinator can trace an order’s progress.

## REST API Endpoints

### Customers

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/Customers` | Register a customer |
| GET | `/api/Customers/{id}` | Retrieve a customer |
| POST | `/api/Customers/{id}/addresses` | Add a service address |

### Service Orders

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/orders` | Create a service order |
| GET | `/api/orders` | List orders or filter by status |
| GET | `/api/orders/{id}` | Retrieve an order |
| PUT | `/api/orders/{id}` | Update the internet plan on an eligible order |
| POST | `/api/orders/{id}/cancel` | Cancel an eligible order |
| POST | `/api/orders/{id}/complete` | Complete an installation |
| POST | `/api/orders/{id}/activate` | Activate internet service |
| GET | `/api/orders/{id}/history` | Retrieve order status history |
| POST | `/api/orders/{id}/complete-async` | Publish an installation completion event |

### Technicians

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/technicians` | Register a technician |
| GET | `/api/technicians` | List technicians |
| GET | `/api/technicians/{id}` | Retrieve a technician |

### Appointments

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/orders/{id}/schedule` | Schedule an installation |
| PUT | `/api/orders/{id}/appointment` | Reschedule an installation |

## Concurrency Control

The PostgreSQL exclusion constraint protects against double-booking when two requests compete for the same technician and time slot. The API returns `409 Conflict` for the rejected booking, and the unsuccessful transaction rolls back.

In a manual concurrency test, one request returned `201 Created` and its order moved to `Scheduled`. The other returned `409 Conflict` and its order stayed `Created`.

## Apache Kafka Integration

The asynchronous completion endpoint publishes an event to the `installation-completed` topic and returns `202 Accepted`. A background consumer processes the event and updates the order. The consumer commits its Kafka offset after handling the message.

```mermaid
sequenceDiagram
    participant Client
    participant API
    participant Kafka
    participant Consumer
    participant PostgreSQL

    Client->>API: POST /api/orders/{id}/complete-async
    API->>Kafka: Publish installation completion event
    Kafka-->>API: Acknowledge delivery
    API-->>Client: 202 Accepted
    Kafka->>Consumer: Deliver event
    Consumer->>PostgreSQL: Complete installation
    PostgreSQL-->>Consumer: Transaction committed
    Consumer->>Kafka: Commit consumer offset
```

Order lifecycle rules prevent a duplicate completion history entry when an order is already complete. In a manual end-to-end test, replaying the same Kafka event left exactly one `InstallationCompleted` entry in the order’s history.

## Operational SQL Reporting

The queries are in [Reports/OperationalReports.sql](Reports/OperationalReports.sql). All six reports were verified in pgAdmin using demo data.

1. Total service orders by status
2. Completed installations per technician
3. Average time from order creation to service activation
4. Total cancelled orders
5. Upcoming installations
6. Customers with multiple service orders

## Getting Started

### Prerequisites

- .NET 10 SDK
- PostgreSQL 18
- Docker Desktop or another Docker environment with Docker Compose
- Git

The commands below use PowerShell.

### 1. Clone the repository

```powershell
git clone https://github.com/EllieNteziryayo/Telecom-Service-Orders.git
cd Telecom-Service-Orders
```

### 2. Create the database and configure the connection string

Create a database named `telecom_service_orders` using pgAdmin or PostgreSQL command-line tools. From the repository root, store the development connection string with .NET User Secrets.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=telecom_service_orders;Username=postgres;Password=YOUR_PASSWORD" --project TelecomServiceOrders.Api
```

Replace `YOUR_PASSWORD` with your local PostgreSQL password. Use connection-string quoting if the password contains special characters such as semicolons.

### 3. Apply database migrations

If `dotnet-ef` is already installed globally, use `dotnet tool update` in place of `dotnet tool install` to align the version.

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --project TelecomServiceOrders.Api -- --environment Development
```

### 4. Start Kafka

Start Docker Desktop, then run:

```powershell
docker compose up -d
```

Once Kafka is ready, create the topic if it does not already exist:

```powershell
docker exec telecom-kafka /opt/kafka/bin/kafka-topics.sh --create --if-not-exists --topic installation-completed --bootstrap-server localhost:9092 --partitions 1 --replication-factor 1
```

To use the synchronous endpoints without Kafka, skip the Docker commands and run `$env:Kafka__Enabled = 'false'` in the PowerShell terminal before starting the API. To restore the configured Kafka behavior in that terminal, run `Remove-Item Env:Kafka__Enabled` before restarting the API.

### 5. Build and run the API

```powershell
dotnet build TelecomServiceOrders.sln
dotnet run --project TelecomServiceOrders.Api
```

Open Swagger UI at <http://localhost:5057/swagger/index.html>. If your launch profile uses a different port, use the URL printed in the terminal.

## Automated Testing

| Test category | Total |
|---|---:|
| Order status transition unit tests | 11 |
| Customer validation unit tests | 5 |
| PostgreSQL API integration tests | 12 |
| **Total** | **28** |

Integration tests create an isolated temporary PostgreSQL database and apply the project’s migrations. They cover scenarios such as the order lifecycle and concurrent bookings. Kafka is disabled during the standard automated integration tests. Kafka publishing, consumption, and event replay were verified separately through manual testing.

With PostgreSQL running, run the tests from the repository root:

```powershell
$password = Read-Host "Enter your PostgreSQL password" -AsSecureString
$env:TEST_POSTGRES_PASSWORD = [System.Net.NetworkCredential]::new("", $password).Password

try {
    dotnet test TelecomServiceOrders.sln
} finally {
    Remove-Item Env:TEST_POSTGRES_PASSWORD
    Remove-Variable password
}
```

## Continuous Integration

GitHub Actions runs on pushes and pull requests targeting the main branch. The workflow uses an Ubuntu runner and a temporary PostgreSQL service to restore dependencies, build the solution in Release mode, run the tests, and upload TRX test results.

A local Windows Jenkins pipeline also checks out the project, restores dependencies, builds in Release mode, runs the tests, and archives the TRX results. Jenkins supplies the PostgreSQL test password through a stored credential.

**All 28 automated tests passed locally, in GitHub Actions, and in Jenkins build #1.**

## Project Screenshots

### Swagger API overview

![Swagger overview showing all 17 REST API endpoints](docs/screenshots/swagger-api-overview.png)

### SQL reporting

![Completed installations by technician in pgAdmin](docs/screenshots/sql-technician-performance.png)

### CI results

- [GitHub Actions run with all 28 tests passing](docs/screenshots/ci-test-results.png)
- [Jenkins build #1 with all 28 tests passing](docs/screenshots/jenkins-test-results.png)

## Project Structure

```text
Telecom-Service-Orders/
├── .github/workflows/
│   └── ci.yml
├── docs/
│   └── screenshots/
│       ├── ci-test-results.png
│       ├── jenkins-test-results.png
│       ├── sql-technician-performance.png
│       └── swagger-api-overview.png
├── Reports/
│   └── OperationalReports.sql
├── TelecomServiceOrders.Api/
│   ├── Consumers/
│   ├── Controllers/
│   ├── Data/
│   ├── DTOs/
│   ├── Enums/
│   ├── Events/
│   ├── Migrations/
│   ├── Models/
│   ├── Producers/
│   ├── Services/
│   └── Program.cs
├── TelecomServiceOrders.Tests/
│   ├── IntegrationTests/
│   └── UnitTests/
├── docker-compose.yml
├── TelecomServiceOrders.sln
└── README.md
```

## Author

Ellie Nteziryayo  
B.S. Computer Science, University of Central Oklahoma  
[GitHub profile](https://github.com/EllieNteziryayo)