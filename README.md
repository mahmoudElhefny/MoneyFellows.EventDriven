# MoneyFellows Event-Driven Financial Transactions Platform

A production-ready, event-driven microservices platform for managing financial transactions and payments. Built with clean architecture principles, domain-driven design, and asynchronous messaging to ensure reliability, scalability, and maintainability.

The system is composed of two independently deployable services -- **Transactions** and **Payments** -- that communicate exclusively through domain events over RabbitMQ, enabling loose coupling and eventual consistency across service boundaries.

---

## Tech Stack

| Layer              | Technology                          |
|--------------------|-------------------------------------|
| Runtime            | .NET 8 / ASP.NET Core              |
| Database           | PostgreSQL 16                       |
| ORM                | Entity Framework Core 8             |
| Messaging          | RabbitMQ 3 with MassTransit         |
| Mediation          | MediatR (CQRS)                      |
| Validation         | FluentValidation                    |
| Logging            | Serilog (structured logging)        |
| Testing            | xUnit, MassTransit Test Harness     |
| Containerization   | Docker / Docker Compose             |

---

## Prerequisites

- **Docker Desktop** (v4.x or later) -- required for the containerized workflow
- **.NET 8 SDK** -- required for local development and running tests outside of Docker

---

## Quick Start (Docker Compose)

The fastest way to get the entire platform running, including PostgreSQL, RabbitMQ, and both application services:

```bash
docker-compose up --build
```

Once all containers are healthy, the following endpoints are available:

| Service                | URL                          |
|------------------------|------------------------------|
| Transactions API       | http://localhost:5100        |
| Payments API           | http://localhost:5200        |
| Swagger (Transactions) | http://localhost:5100/swagger |
| Swagger (Payments)     | http://localhost:5200/swagger |
| Health Check (Transactions) | http://localhost:5100/health |
| Health Check (Payments)     | http://localhost:5200/health |
| RabbitMQ Management    | http://localhost:15672       |

RabbitMQ management credentials: **guest / guest**

To stop and remove all containers:

```bash
docker-compose down
```

To stop and also remove persisted volumes (database data, message broker state):

```bash
docker-compose down -v
```

---

## Running Without Docker (Local Development)

For local development without Docker, you need PostgreSQL and RabbitMQ running on your machine.

### 1. Start Infrastructure

Ensure the following services are available locally:

- **PostgreSQL 16** -- running on `localhost:5432`
- **RabbitMQ 3** -- running on `localhost:5672` (AMQP) and `localhost:15672` (management)

### 2. Update Connection Strings

Edit the `appsettings.json` (or `appsettings.Development.json`) in each API project to point to your local instances:

**Transactions Service** (`src/TransactionsService/MoneyFellows.Transactions.Api/appsettings.json`):
```json
{
  "ConnectionStrings": {
    "TransactionsDb": "Host=localhost;Port=5432;Database=transactions_db;Username=postgres;Password=postgres",
    "RabbitMq": "rabbitmq://localhost"
  }
}
```

**Payments Service** (`src/PaymentsService/MoneyFellows.Payments.Api/appsettings.json`):
```json
{
  "ConnectionStrings": {
    "PaymentsDb": "Host=localhost;Port=5432;Database=payments_db;Username=postgres;Password=postgres",
    "RabbitMq": "rabbitmq://localhost"
  }
}
```

### 3. Run Each Service

Open two terminal windows and start each service independently:

```bash
# Terminal 1 -- Transactions Service
dotnet run --project src/TransactionsService/MoneyFellows.Transactions.Api

# Terminal 2 -- Payments Service
dotnet run --project src/PaymentsService/MoneyFellows.Payments.Api
```

---

## Running Tests

Run the full test suite from the solution root:

```bash
dotnet test
```

The solution contains **61 tests** across three test projects:

| Test Project                              | Tests | Scope                                  |
|-------------------------------------------|-------|----------------------------------------|
| MoneyFellows.Transactions.Domain.Tests    | 33    | Transaction domain logic and rules     |
| MoneyFellows.Payments.Domain.Tests        | 22    | Payment domain logic and rules         |
| MoneyFellows.IntegrationTests             | 6     | Cross-service workflow verification    |

Integration tests use the **EF Core InMemory provider** for database isolation and the **MassTransit Test Harness** for in-process message broker simulation. No external infrastructure is required to run the test suite.

To run a specific test project:

```bash
dotnet test tests/MoneyFellows.Transactions.Domain.Tests
dotnet test tests/MoneyFellows.Payments.Domain.Tests
dotnet test tests/MoneyFellows.IntegrationTests
```

---

## API Endpoints

### Transactions Service (port 5100)

| Method | Endpoint                              | Description                          |
|--------|---------------------------------------|--------------------------------------|
| POST   | `/api/transactions`                   | Create a new transaction             |
| POST   | `/api/transactions/{id}/items`        | Add line items to a transaction      |
| POST   | `/api/transactions/{id}/submit`       | Submit a transaction for processing  |
| POST   | `/api/transactions/{id}/cancel`       | Cancel a pending transaction         |
| GET    | `/api/transactions/{id}`              | Retrieve transaction details         |

### Payments Service (port 5200)

| Method | Endpoint                              | Description                          |
|--------|---------------------------------------|--------------------------------------|
| POST   | `/api/payments/start`                 | Initiate a new payment               |
| POST   | `/api/payments/{id}/confirm`          | Confirm a successful payment         |
| POST   | `/api/payments/{id}/fail`             | Mark a payment as failed             |

---

## Event-Driven Workflow

The platform follows an event-driven choreography pattern. Services react to domain events published over RabbitMQ rather than making synchronous calls to each other.

```
+---------------------+          +--------------------+          +---------------------+
|                     |          |                    |          |                     |
|  Transaction        |  event   |                    |  event   |  Transaction        |
|  Submitted          +--------->+  Payment Created   +--------->+  Completed          |
|                     |          |                    |          |                     |
+---------------------+          +--------+-----------+          +---------------------+
                                          |
                                          |
                                 +--------+-----------+
                                 |                    |
                                 |  Payment Confirmed |
                                 |  or Payment Failed |
                                 |                    |
                                 +--------+-----------+
                                          |
                                          |  event
                                          v
                                 +--------------------+
                                 |                    |
                                 |  Transaction       |
                                 |  Completed / Failed|
                                 |                    |
                                 +--------------------+
```

**Step-by-step flow:**

1. A client submits a transaction via the Transactions API.
2. The Transactions Service publishes a **TransactionSubmitted** event.
3. The Payments Service consumes the event and creates a new payment record.
4. Upon payment resolution, the Payments Service publishes either a **PaymentConfirmed** or **PaymentFailed** event.
5. The Transactions Service consumes the payment outcome event and transitions the transaction to **Completed** or **Failed** accordingly.

This design ensures that each service owns its own data and state transitions, with the message broker providing reliable, asynchronous communication between bounded contexts.

---

## Project Structure

```
MoneyFellows.EventDriven.sln
|
+-- src/
|   +-- Shared/
|   |   +-- MoneyFellows.Shared.Contracts        # Shared event contracts and DTOs
|   |   +-- MoneyFellows.Shared.Kernel            # Common base classes and abstractions
|   |
|   +-- TransactionsService/
|   |   +-- MoneyFellows.Transactions.Api          # API host, controllers, middleware
|   |   +-- MoneyFellows.Transactions.Application  # Commands, queries, handlers (MediatR)
|   |   +-- MoneyFellows.Transactions.Domain       # Entities, value objects, domain rules
|   |   +-- MoneyFellows.Transactions.Infrastructure # EF Core, repositories, messaging
|   |
|   +-- PaymentsService/
|       +-- MoneyFellows.Payments.Api              # API host, controllers, middleware
|       +-- MoneyFellows.Payments.Application      # Commands, queries, handlers (MediatR)
|       +-- MoneyFellows.Payments.Domain           # Entities, value objects, domain rules
|       +-- MoneyFellows.Payments.Infrastructure   # EF Core, repositories, messaging
|
+-- tests/
|   +-- MoneyFellows.Transactions.Domain.Tests     # Transaction domain unit tests
|   +-- MoneyFellows.Payments.Domain.Tests         # Payment domain unit tests
|   +-- MoneyFellows.IntegrationTests              # Cross-service integration tests
|
+-- docker-compose.yml
+-- init-db.sql
```

Each service follows **clean architecture** with clear separation between API, Application, Domain, and Infrastructure layers. The Domain layer has zero external dependencies, the Application layer depends only on the Domain, and Infrastructure concerns (database access, messaging) are pushed to the outermost layer.

---

## Further Reading

- **[DOMAIN.md](DOMAIN.md)** -- Detailed documentation of domain models, aggregate roots, value objects, and business rules for both bounded contexts.
- **[ARCHITECTURE.md](ARCHITECTURE.md)** -- In-depth architecture documentation covering design decisions, messaging patterns, error handling strategies, and deployment considerations.

---

## License

This project is proprietary to MoneyFellows. All rights reserved.
