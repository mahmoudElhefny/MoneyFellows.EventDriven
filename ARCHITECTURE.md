# MoneyFellows Event-Driven Financial Transactions Platform

## Architecture Documentation

**Platform:** .NET 8 | **Pattern:** Event-Driven Microservices | **Messaging:** RabbitMQ via MassTransit
**Last Updated:** February 2026

---

## Table of Contents

1. [Overview](#1-overview)
2. [Architecture Diagram](#2-architecture-diagram)
3. [Solution Structure](#3-solution-structure)
4. [Architectural Principles](#4-architectural-principles)
5. [Clean Architecture and Layer Separation](#5-clean-architecture-and-layer-separation)
6. [CQRS with MediatR](#6-cqrs-with-mediatr)
7. [Event-Driven Architecture](#7-event-driven-architecture)
8. [Outbox Pattern](#8-outbox-pattern)
9. [Domain Event Dispatching](#9-domain-event-dispatching)
10. [Idempotent Consumers](#10-idempotent-consumers)
11. [Retry Policy and Dead-Letter Queue](#11-retry-policy-and-dead-letter-queue)
12. [Observability](#12-observability)
13. [Data Layer](#13-data-layer)
14. [Deployment and Infrastructure](#14-deployment-and-infrastructure)
15. [Testing Strategy](#15-testing-strategy)
16. [Security Considerations](#16-security-considerations)
17. [Glossary](#17-glossary)

---

## 1. Overview

MoneyFellows is a financial transactions platform built on an event-driven microservices architecture using .NET 8. The system is composed of two bounded contexts -- **Transactions** and **Payments** -- that communicate asynchronously through integration events published over RabbitMQ. The architecture prioritizes reliability, consistency, and auditability, which are non-negotiable requirements in the financial domain.

The platform applies Domain-Driven Design (DDD) tactically within each service, uses CQRS to separate read and write concerns, and implements the Transactional Outbox pattern to guarantee at-least-once delivery of domain events across service boundaries.

### Core Design Goals

- **Reliability:** Financial operations must never be silently lost. The outbox pattern and idempotent consumers ensure exactly-once processing semantics.
- **Loose Coupling:** Services communicate exclusively through integration events. There are no synchronous inter-service calls.
- **Auditability:** Every state transition produces a domain event. Correlation IDs trace operations end-to-end across services.
- **Testability:** Clean Architecture enforces dependency inversion, making the domain and application layers fully testable without infrastructure dependencies.

---

## 2. Architecture Diagram

```
+------------------------------------------------------------------+
|                        API Gateway / Clients                      |
|                    (X-Correlation-Id propagation)                 |
+----------------+-----------------------------------+--------------+
                 |                                   |
                 v                                   v
+----------------+----------------+  +---------------+--------------+
|  Transactions API  (Port 5100) |  |  Payments API   (Port 5200)  |
|  ASP.NET Core REST API         |  |  ASP.NET Core REST API       |
|  - Correlation ID Middleware   |  |  - Correlation ID Middleware |
|  - Global Exception Handling   |  |  - Global Exception Handling |
|  - Health Checks               |  |  - Health Checks             |
+----------------+----------------+  +---------------+--------------+
                 |                                   |
                 v                                   v
+----------------+----------------+  +---------------+--------------+
|  Application Layer             |  |  Application Layer            |
|  - MediatR Command Handlers   |  |  - MediatR Command Handlers  |
|  - MediatR Query Handlers      |  |  - MediatR Query Handlers    |
|  - FluentValidation Pipeline   |  |  - FluentValidation Pipeline |
|  - DTOs / Mapping              |  |  - DTOs / Mapping            |
+----------------+----------------+  +---------------+--------------+
                 |                                   |
                 v                                   v
+----------------+----------------+  +---------------+--------------+
|  Domain Layer                  |  |  Domain Layer                 |
|  - Transaction Aggregate       |  |  - Payment Aggregate          |
|  - Domain Events               |  |  - Domain Events              |
|  - Value Objects               |  |  - Value Objects              |
|  - Repository Interfaces       |  |  - Repository Interfaces      |
+----------------+----------------+  +---------------+--------------+
                 |                                   |
                 v                                   v
+----------------+----------------+  +---------------+--------------+
|  Infrastructure Layer          |  |  Infrastructure Layer         |
|  - EF Core DbContext           |  |  - EF Core DbContext          |
|  - Repository Implementations  |  |  - Repository Implementations |
|  - Outbox Processor (BG Svc)   |  |  - MassTransit Consumers      |
|  - MassTransit Publisher       |  |  - MassTransit Publisher       |
|  - DomainEvent Interceptor     |  |  - DomainEvent Interceptor    |
+----------------+----------------+  +---------------+--------------+
                 |                                   |
                 |         EVENT FLOW                |
                 v                                   v
+----------------+-----------------------------------+--------------+
|                                                                   |
|                    RabbitMQ 3 (Management)                        |
|                    Message Broker                                 |
|                                                                   |
|  +-------------------+  +-------------------+  +--------------+  |
|  | transaction.created|  | payment.completed |  | Dead Letter  |  |
|  | Exchange / Queue   |  | Exchange / Queue  |  | Queue (DLQ)  |  |
|  +-------------------+  +-------------------+  +--------------+  |
|                                                                   |
+------------------------------------------------------------------+
                 |
                 v
+------------------------------------------------------------------+
|                    PostgreSQL 16                                   |
|                                                                   |
|  +-------------------------+  +----------------------------+     |
|  | transactions_db         |  | payments_db                |     |
|  | - Transactions table    |  | - Payments table           |     |
|  | - OutboxMessages table  |  | - OutboxMessages table     |     |
|  +-------------------------+  +----------------------------+     |
+------------------------------------------------------------------+
```

### Event Flow Sequence

```
+-------------+       +------------------+       +----------+       +-----------------+
|   Client    |       | Transactions API |       | RabbitMQ |       |  Payments API   |
+------+------+       +--------+---------+       +-----+----+       +--------+--------+
       |                       |                        |                     |
       | POST /transactions    |                        |                     |
       +---------------------->|                        |                     |
       |                       |                        |                     |
       |               [1. Validate Command]            |                     |
       |               [2. Create Transaction]          |                     |
       |               [3. Raise Domain Event]          |                     |
       |               [4. SaveChanges]                 |                     |
       |                  |                             |                     |
       |                  |-- Interceptor dispatches    |                     |
       |                  |   domain events locally     |                     |
       |                  |                             |                     |
       |                  |-- Write OutboxMessage       |                     |
       |                  |   (same DB transaction)     |                     |
       |                  |                             |                     |
       |   201 Created    |                             |                     |
       |<-----------------+                             |                     |
       |                       |                        |                     |
       |               [5. OutboxProcessor polls]       |                     |
       |                       +----------------------->|                     |
       |                       | Publish Integration    |                     |
       |                       | Event                  |                     |
       |                       |                        |                     |
       |                       | [6. Mark as Published] |                     |
       |                       |                        +-------------------->|
       |                       |                        | Deliver to Consumer |
       |                       |                        |                     |
       |                       |                        |        [7. Idempotency Check]
       |                       |                        |        [8. Create Payment]
       |                       |                        |        [9. Acknowledge]
       |                       |                        |<--------------------+
       |                       |                        |                     |
```

---

## 3. Solution Structure

```
MoneyFellows.EventDriven.sln
|
+-- src/
|   +-- Shared/
|   |   +-- MoneyFellows.Shared.Kernel
|   |   |   Entity, AggregateRoot, IDomainEvent, DomainException,
|   |   |   IRepository<T>, IUnitOfWork
|   |   |
|   |   +-- MoneyFellows.Shared.Contracts
|   |       Integration event contracts shared across services
|   |       (e.g., TransactionCreatedIntegrationEvent)
|   |
|   +-- TransactionsService/
|   |   +-- MoneyFellows.Transactions.Domain
|   |   |   Aggregates, Entities, Value Objects, Domain Events,
|   |   |   Repository Interfaces, Domain Services
|   |   |
|   |   +-- MoneyFellows.Transactions.Application
|   |   |   MediatR Handlers (Commands, Queries), DTOs,
|   |   |   FluentValidation Validators, Pipeline Behaviors
|   |   |
|   |   +-- MoneyFellows.Transactions.Infrastructure
|   |   |   EF Core DbContext, Repository Implementations,
|   |   |   MassTransit Configuration, Outbox Pattern (OutboxMessage,
|   |   |   OutboxProcessor), MassTransit Consumers,
|   |   |   DomainEventSaveChangesInterceptor
|   |   |
|   |   +-- MoneyFellows.Transactions.Api
|   |       ASP.NET Core REST API, Controllers, Middleware
|   |       (CorrelationId, ExceptionHandling), Health Checks,
|   |       Program.cs (Composition Root)
|   |
|   +-- PaymentsService/
|       +-- MoneyFellows.Payments.Domain
|       +-- MoneyFellows.Payments.Application
|       +-- MoneyFellows.Payments.Infrastructure
|       +-- MoneyFellows.Payments.Api
|
+-- tests/
|   +-- MoneyFellows.Transactions.Domain.Tests     (33 tests)
|   +-- MoneyFellows.Payments.Domain.Tests          (22 tests)
|   +-- MoneyFellows.IntegrationTests               (6 tests)
|
+-- docker-compose.yml
```

### Project Dependency Graph

```
MoneyFellows.Shared.Kernel          <-- No dependencies (pure domain primitives)
       ^
       |
MoneyFellows.Shared.Contracts       <-- Depends on Kernel (uses IDomainEvent)
       ^
       |
+------+---------------------+
|                             |
Transactions.Domain     Payments.Domain        <-- Depend on Kernel
       ^                      ^
       |                      |
Transactions.Application  Payments.Application  <-- Depend on Domain
       ^                      ^
       |                      |
Transactions.Infrastructure  Payments.Infrastructure  <-- Depend on Application + Contracts
       ^                      ^
       |                      |
Transactions.Api         Payments.Api           <-- Depend on Infrastructure (Composition Root)
```

---

## 4. Architectural Principles

### 4.1 Dependency Rule

Dependencies flow strictly inward. The Domain layer has zero knowledge of infrastructure concerns. The Application layer depends only on domain abstractions. Infrastructure implements interfaces defined by inner layers. The API layer serves as the composition root where all dependencies are wired.

### 4.2 Bounded Context Autonomy

Each service owns its data store, its domain model, and its deployment lifecycle. There is no shared database between services. Cross-service communication happens exclusively through integration events defined in `MoneyFellows.Shared.Contracts`.

### 4.3 Eventual Consistency

The system embraces eventual consistency between bounded contexts. When a transaction is created in the Transactions service, the Payments service will eventually receive the integration event and create the corresponding payment record. The outbox pattern guarantees this event will be delivered.

### 4.4 Fail-Safe Design

Every integration point is designed to handle failures gracefully:
- Outbox pattern prevents event loss during publish failures.
- Idempotent consumers prevent duplicate processing.
- Retry policies with exponential backoff handle transient failures.
- Dead-letter queues capture poison messages for manual inspection.

---

## 5. Clean Architecture and Layer Separation

Each microservice follows Clean Architecture (also known as Hexagonal / Ports and Adapters) with four explicit layers. The dependency flow is strictly unidirectional:

```
Domain  <--  Application  <--  Infrastructure  <--  API
(innermost)                                    (outermost)
```

### 5.1 Domain Layer

The innermost layer containing enterprise business rules. It has no dependencies on any other project except `MoneyFellows.Shared.Kernel`.

**Contents:**
- **Aggregate Roots** -- Enforce invariants and transactional boundaries (e.g., `Transaction`, `Payment`). Extend `AggregateRoot` from the shared kernel.
- **Entities** -- Objects with identity that belong to an aggregate.
- **Value Objects** -- Immutable objects defined by their attributes (e.g., `Money`, `TransactionStatus`).
- **Domain Events** -- Records of something significant that happened within the domain (implement `IDomainEvent`). Raised by aggregates via `AddDomainEvent()`.
- **Repository Interfaces** -- Abstractions for persistence (e.g., `ITransactionRepository : IRepository<Transaction>`).
- **Domain Exceptions** -- Strongly typed exceptions extending `DomainException` for business rule violations.

### 5.2 Application Layer

Orchestrates use cases by coordinating domain objects. Contains no business logic itself -- it delegates to the domain.

**Contents:**
- **Commands** -- Represent write intentions (e.g., `CreateTransactionCommand`). Handled by `IRequestHandler<TCommand, TResponse>`.
- **Queries** -- Represent read intentions (e.g., `GetTransactionByIdQuery`). Handled separately from commands per CQRS.
- **Pipeline Behaviors** -- Cross-cutting concerns wired into the MediatR pipeline (validation, logging).
- **FluentValidation Validators** -- Input validation rules for each command/query.
- **DTOs** -- Data transfer objects for API responses, decoupled from domain entities.
- **Mapping** -- Domain-to-DTO and DTO-to-Domain transformation logic.

### 5.3 Infrastructure Layer

Implements the interfaces defined in the Domain and Application layers. Contains all external concerns.

**Contents:**
- **EF Core DbContext** -- Database configuration, entity mappings, and the `OutboxMessage` table.
- **Repository Implementations** -- Concrete implementations of `ITransactionRepository`, `IPaymentRepository`, etc.
- **MassTransit Configuration** -- Bus setup, endpoint configuration, consumer registration.
- **Outbox Processor** -- Background service (`OutboxProcessor`) that polls for unpublished outbox messages and publishes them to RabbitMQ.
- **Domain Event Interceptor** -- `DomainEventSaveChangesInterceptor` that captures domain events during `SaveChanges`.
- **Consumers** -- MassTransit consumers that handle incoming integration events from other services.

### 5.4 API Layer (Composition Root)

The outermost layer. Hosts the ASP.NET Core application and wires all dependencies via the built-in DI container.

**Contents:**
- **Controllers** -- Thin REST controllers that delegate to MediatR.
- **Middleware** -- Correlation ID propagation, global exception handling, request/response logging.
- **Health Checks** -- Liveness and readiness probes for PostgreSQL, RabbitMQ, and custom checks.
- **Program.cs** -- Service registration, middleware pipeline configuration, Serilog setup.

---

## 6. CQRS with MediatR

### 6.1 Pattern Overview

The system implements the Command Query Responsibility Segregation (CQRS) pattern using MediatR as the in-process mediator. Commands and queries are distinct objects with dedicated handlers, enforcing a clear separation between operations that modify state and operations that read state.

### 6.2 Command Flow

```
Controller
    |
    v
MediatR.Send(CreateTransactionCommand)
    |
    v
ValidationBehavior<CreateTransactionCommand>  (FluentValidation)
    |
    v
LoggingBehavior<CreateTransactionCommand>      (Serilog structured log)
    |
    v
CreateTransactionCommandHandler
    |
    +-- Load aggregate from repository
    +-- Invoke domain method (raises domain event)
    +-- Persist via IUnitOfWork.SaveChangesAsync()
    +-- Return DTO
```

### 6.3 Query Flow

```
Controller
    |
    v
MediatR.Send(GetTransactionByIdQuery)
    |
    v
GetTransactionByIdQueryHandler
    |
    +-- Query database (read-optimized path)
    +-- Map to DTO
    +-- Return DTO
```

### 6.4 Pipeline Behaviors

MediatR pipeline behaviors provide a clean mechanism for cross-cutting concerns without polluting handler logic:

| Behavior | Responsibility |
|---|---|
| `ValidationBehavior<TRequest, TResponse>` | Runs all registered `IValidator<TRequest>` instances before the handler executes. Throws `ValidationException` on failure with structured error details. |
| `LoggingBehavior<TRequest, TResponse>` | Logs the request type, correlation ID, execution time, and outcome (success/failure) using Serilog structured logging. |

### 6.5 FluentValidation Integration

Every command has a corresponding validator class. Validators are automatically discovered and registered via assembly scanning. The `ValidationBehavior` in the MediatR pipeline ensures that no invalid command ever reaches a handler.

```
CreateTransactionCommand  -->  CreateTransactionCommandValidator
    - Amount must be > 0
    - Currency must be a valid ISO 4217 code
    - UserId must not be empty
```

---

## 7. Event-Driven Architecture

### 7.1 Event Taxonomy

The system distinguishes between two categories of events:

| Event Type | Scope | Transport | Example |
|---|---|---|---|
| **Domain Event** | Internal to a bounded context | In-process (MediatR) | `TransactionCreatedDomainEvent` |
| **Integration Event** | Cross-service communication | RabbitMQ (MassTransit) | `TransactionCreatedIntegrationEvent` |

Domain events are raised by aggregate roots during business operations. They are dispatched in-process during `SaveChanges` by the `DomainEventSaveChangesInterceptor`. Domain event handlers within the same service may translate these into integration events and write them to the outbox.

Integration events are defined in `MoneyFellows.Shared.Contracts` and represent the public API of a bounded context. They are published to RabbitMQ via MassTransit after the outbox processor picks them up.

### 7.2 MassTransit Configuration

MassTransit is configured as the abstraction layer over RabbitMQ. Each service registers its consumers, configures retry policies, and sets up exchanges and queues using MassTransit conventions.

Key configuration points:
- **Message Topology:** MassTransit auto-creates exchanges and queues based on message type names and consumer conventions.
- **Serialization:** Messages are serialized as JSON with full type metadata for deserialization.
- **Consumer Registration:** Consumers are discovered via assembly scanning in the Infrastructure layer.

### 7.3 Integration Event Contracts

Integration events live in `MoneyFellows.Shared.Contracts`, which is referenced by both services. This shared library contains only data contracts (records/classes with public properties) -- no behavior. This is the single coupling point between services, kept intentionally minimal.

```
MoneyFellows.Shared.Contracts/
    IntegrationEvents/
        TransactionCreatedIntegrationEvent.cs
        TransactionUpdatedIntegrationEvent.cs
        PaymentCompletedIntegrationEvent.cs
        PaymentFailedIntegrationEvent.cs
```

---

## 8. Outbox Pattern

### 8.1 Problem Statement

In a distributed system, a service must both persist a state change to its database and publish an event to the message broker. These two operations cannot be wrapped in a single distributed transaction without introducing significant complexity (two-phase commit). If the service writes to the database but crashes before publishing the event, the event is lost. If it publishes first but the database write fails, the system becomes inconsistent.

### 8.2 Solution: Transactional Outbox

The outbox pattern solves this by writing the integration event to an `OutboxMessages` table in the same database transaction as the domain state change. A separate background process (`OutboxProcessor`) polls this table and publishes unpublished messages to RabbitMQ.

### 8.3 OutboxMessage Table Schema

| Column | Type | Description |
|---|---|---|
| `Id` | `Guid` | Primary key |
| `Type` | `string` | Fully qualified CLR type name of the integration event |
| `Content` | `string` | JSON-serialized event payload |
| `OccurredOnUtc` | `DateTime` | When the event was created |
| `ProcessedOnUtc` | `DateTime?` | When the event was successfully published (null if pending) |
| `Error` | `string?` | Error details if publishing failed |

### 8.4 OutboxProcessor Background Service

The `OutboxProcessor` is an `IHostedService` (or `BackgroundService`) that runs on a configurable polling interval. Its responsibilities:

1. **Poll** the `OutboxMessages` table for records where `ProcessedOnUtc IS NULL`, ordered by `OccurredOnUtc`.
2. **Deserialize** each message back to its CLR type using the stored `Type` metadata.
3. **Publish** the event to RabbitMQ via MassTransit's `IPublishEndpoint`.
4. **Mark as processed** by setting `ProcessedOnUtc` to the current UTC timestamp.
5. **Record errors** in the `Error` column if publishing fails, allowing for retry on the next poll cycle.

```
+-------------------+         +-------------------+         +----------+
|  SaveChangesAsync |         |  OutboxProcessor  |         | RabbitMQ |
+--------+----------+         +--------+----------+         +-----+----+
         |                             |                          |
    [Domain State +                    |                          |
     OutboxMessage                     |                          |
     in SAME transaction]              |                          |
         |                     [Poll every N seconds]             |
         |                             |                          |
         +-----> OutboxMessages ------>+                          |
                   table               |                          |
                                [Deserialize message]             |
                                       |                          |
                                [Publish to broker] ------------->|
                                       |                          |
                                [Mark ProcessedOnUtc]             |
                                       |                          |
```

### 8.5 Guarantees

- **At-least-once delivery:** If the processor crashes after publishing but before marking the message as processed, the message will be re-published on the next cycle. Consumers must be idempotent (see Section 10).
- **Ordering:** Messages are processed in `OccurredOnUtc` order within a single service instance. Cross-service ordering is not guaranteed and should not be relied upon.
- **No event loss:** Because the outbox write is in the same database transaction as the domain operation, events cannot be lost due to process crashes or network failures.

---

## 9. Domain Event Dispatching

### 9.1 DomainEventSaveChangesInterceptor

The `DomainEventSaveChangesInterceptor` is an EF Core `SaveChangesInterceptor` that hooks into the `SaveChanges` / `SaveChangesAsync` pipeline. It performs the following steps:

1. **Before SaveChanges:** Scans all tracked entities that implement `AggregateRoot` and collects their pending domain events.
2. **Clear Events:** Removes the domain events from the aggregates to prevent re-dispatching.
3. **After SaveChanges:** Dispatches each collected domain event through MediatR's `IPublisher.Publish()` for in-process handling.

### 9.2 Why After SaveChanges?

Domain events are dispatched **after** the database transaction commits successfully. This ensures that handlers only process events for state changes that have been durably persisted. If `SaveChanges` throws an exception, no domain events are dispatched, maintaining consistency.

### 9.3 Domain Event to Integration Event Translation

A domain event handler within the same service is responsible for translating a domain event into an integration event and writing it to the outbox:

```
TransactionCreatedDomainEvent
    |
    v
TransactionCreatedDomainEventHandler (in-process, same service)
    |
    +-- Creates TransactionCreatedIntegrationEvent
    +-- Serializes to JSON
    +-- Writes OutboxMessage to database
    +-- (OutboxProcessor publishes it later)
```

This two-step process (domain event -> outbox -> integration event) cleanly separates internal domain concerns from external communication contracts.

---

## 10. Idempotent Consumers

### 10.1 Problem

Because the outbox pattern guarantees at-least-once delivery, a consumer may receive the same integration event more than once. Without idempotency, this would result in duplicate payment records or other inconsistencies.

### 10.2 Implementation

The Payments service implements idempotency at the consumer level using a natural business key check:

```
PaymentRepository.GetByTransactionIdAsync(transactionId)
```

When the `TransactionCreatedIntegrationEvent` consumer in the Payments service receives an event, it first queries whether a payment already exists for the given `TransactionId`. If a payment is found, the consumer acknowledges the message without creating a duplicate. If no payment exists, the consumer proceeds with normal processing.

### 10.3 Idempotency Decision Flow

```
Consumer receives TransactionCreatedIntegrationEvent
    |
    v
PaymentRepository.GetByTransactionIdAsync(event.TransactionId)
    |
    +-- Payment exists? --> Log "Already processed" --> ACK message --> DONE
    |
    +-- Payment not found? --> Create Payment --> Save --> ACK message --> DONE
```

### 10.4 Design Considerations

- The `TransactionId` column on the Payments table should have a unique index to prevent race conditions where two concurrent consumer instances attempt to insert simultaneously.
- The idempotency check and the payment creation should occur within the same database transaction.
- This approach uses natural key deduplication rather than a separate idempotency store, which is simpler and sufficient for this use case.

---

## 11. Retry Policy and Dead-Letter Queue

### 11.1 MassTransit Retry Configuration

MassTransit is configured with an exponential backoff retry policy for all consumers:

| Retry Attempt | Delay |
|---|---|
| 1st retry | 1 second |
| 2nd retry | 5 seconds |
| 3rd retry | 15 seconds |

After three failed retry attempts, the message is moved to the dead-letter queue (DLQ) for manual inspection and remediation.

### 11.2 Retry Behavior

```
Message received by consumer
    |
    v
Processing attempt 1 --> FAILURE
    |
    [Wait 1 second]
    |
    v
Processing attempt 2 --> FAILURE
    |
    [Wait 5 seconds]
    |
    v
Processing attempt 3 --> FAILURE
    |
    [Wait 15 seconds]
    |
    v
Processing attempt 4 --> FAILURE
    |
    v
Move to Dead-Letter Queue (_error queue in MassTransit)
```

### 11.3 Dead-Letter Queue

MassTransit automatically creates error queues (named `<queue-name>_error`) for each consumer endpoint. Messages that exhaust all retries are moved to this queue with full exception details preserved in message headers. This enables:

- **Operational visibility:** Monitoring tools can alert on DLQ depth.
- **Manual retry:** Operators can inspect failed messages and re-queue them after fixing the underlying issue.
- **Root cause analysis:** Exception stack traces and message payloads are preserved for debugging.

### 11.4 Transient vs. Permanent Failures

The retry policy is designed for transient failures (network timeouts, temporary database unavailability, resource contention). Permanent failures (deserialization errors, business rule violations) will exhaust retries and land in the DLQ. Consumer implementations should distinguish between these where possible and throw specific exception types.

---

## 12. Observability

### 12.1 Correlation ID Propagation

Every inbound HTTP request is assigned a correlation ID, either extracted from the `X-Correlation-Id` header (if provided by the caller) or generated as a new GUID. This correlation ID is:

1. **Stored in `HttpContext.Items`** for access throughout the request pipeline.
2. **Included in all log entries** via Serilog's `LogContext.PushProperty("CorrelationId", ...)`.
3. **Propagated to integration events** as a property on the event contract.
4. **Returned in the HTTP response** via the `X-Correlation-Id` response header.
5. **Forwarded to downstream consumers** through MassTransit message headers.

This enables end-to-end tracing of a single business operation across both services and the message broker.

### 12.2 Structured Logging with Serilog

All services use Serilog with structured logging. Log entries are enriched with:

| Property | Source | Purpose |
|---|---|---|
| `CorrelationId` | HTTP header / generated | Trace operations across services |
| `RequestMethod` | HTTP context | Identify the operation type |
| `RequestPath` | HTTP context | Identify the endpoint |
| `UserId` | Authentication context | Audit trail |
| `MachineName` | Environment | Identify which instance handled the request |
| `Timestamp` | Serilog | Chronological ordering |

Log output is structured as JSON, making it compatible with centralized logging platforms (Elasticsearch/Kibana, Seq, Datadog, Azure Monitor).

### 12.3 Health Checks

Each API service exposes health check endpoints:

| Endpoint | Purpose |
|---|---|
| `/health/live` | Liveness probe -- confirms the process is running |
| `/health/ready` | Readiness probe -- confirms dependencies (PostgreSQL, RabbitMQ) are reachable |

Health checks are integrated with:
- **PostgreSQL:** Verifies database connectivity via `NpgSql` health check.
- **RabbitMQ:** Verifies broker connectivity via MassTransit's built-in health check.

These endpoints are designed for use with container orchestrators (Docker Compose, Kubernetes) to manage service lifecycle.

---

## 13. Data Layer

### 13.1 Entity Framework Core with PostgreSQL

Each service has its own isolated PostgreSQL database, enforcing the bounded context boundary at the data level. EF Core is used as the ORM with the following configuration:

- **Code-First Migrations:** Database schema is managed through EF Core migrations, versioned alongside application code.
- **Fluent API Configuration:** Entity mappings are defined using the Fluent API in `IEntityTypeConfiguration<T>` classes, keeping the domain entities free of persistence attributes.
- **Connection Strings:** Configured via `appsettings.json` and overridden by environment variables in Docker Compose.

### 13.2 Database-per-Service

| Service | Database | Key Tables |
|---|---|---|
| Transactions | `transactions_db` | `Transactions`, `OutboxMessages` |
| Payments | `payments_db` | `Payments`, `OutboxMessages` |

### 13.3 Unit of Work

The `IUnitOfWork` interface (defined in `MoneyFellows.Shared.Kernel`) is implemented by each service's `DbContext`. It exposes `SaveChangesAsync()` as the single commit point, ensuring that all changes within a use case are persisted atomically.

### 13.4 Testing with InMemory Provider

Domain and integration tests use EF Core's InMemory provider as a lightweight substitute for PostgreSQL. This enables fast, isolated tests without requiring a running database instance. The InMemory provider is configured in test projects and injected via the same DI abstractions used in production.

> **Note:** The InMemory provider does not enforce relational constraints (foreign keys, unique indexes). Integration tests that validate these constraints should use a real PostgreSQL instance via Testcontainers or a dedicated test database.

---

## 14. Deployment and Infrastructure

### 14.1 Docker Compose Orchestration

The `docker-compose.yml` file defines the complete local development environment:

| Service | Image | Ports | Purpose |
|---|---|---|---|
| `postgres` | `postgres:16` | `5432:5432` | Relational database for both services |
| `rabbitmq` | `rabbitmq:3-management` | `5672:5672`, `15672:15672` | Message broker with management UI |
| `transactions-api` | Custom Dockerfile | `5100:8080` | Transactions microservice |
| `payments-api` | Custom Dockerfile | `5200:8080` | Payments microservice |

### 14.2 Service Dependencies and Startup Order

Docker Compose `depends_on` with health checks ensures services start in the correct order:

```
PostgreSQL  -->  starts first, health check on port 5432
RabbitMQ    -->  starts second, health check on port 5672
Transactions API  -->  waits for PostgreSQL + RabbitMQ
Payments API      -->  waits for PostgreSQL + RabbitMQ
```

### 14.3 Environment Configuration

Environment-specific configuration follows the standard ASP.NET Core configuration hierarchy:

1. `appsettings.json` -- Base configuration
2. `appsettings.{Environment}.json` -- Environment overrides
3. Environment variables -- Docker Compose / orchestrator overrides
4. User secrets -- Local development secrets (not committed to source control)

Key environment variables for Docker Compose:

| Variable | Example Value | Purpose |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `Host=postgres;Database=transactions_db;...` | PostgreSQL connection |
| `RabbitMQ__Host` | `rabbitmq` | RabbitMQ hostname |
| `RabbitMQ__Username` | `guest` | RabbitMQ credentials |
| `RabbitMQ__Password` | `guest` | RabbitMQ credentials |

### 14.4 Network Configuration

All services communicate over a Docker bridge network created by Compose. Service-to-service communication uses Docker DNS resolution (service names as hostnames). Only the API ports and the RabbitMQ management UI are exposed to the host.

---

## 15. Testing Strategy

### 15.1 Test Pyramid

```
              +-------------------+
             /   Integration (6)   \        End-to-end flows across
            /   MoneyFellows.       \       services and infrastructure
           /   IntegrationTests      \
          +--------------------------+
         /     Domain Unit Tests      \     Pure domain logic,
        /    Transactions (33)         \    no infrastructure
       /     Payments (22)              \   dependencies
      +----------------------------------+
```

### 15.2 Domain Unit Tests (55 total)

**MoneyFellows.Transactions.Domain.Tests (33 tests)**

Test coverage areas:
- Aggregate root creation and invariant enforcement
- Domain event raising on state transitions
- Value object equality and validation
- Domain exception scenarios for invalid operations
- Business rule validation

**MoneyFellows.Payments.Domain.Tests (22 tests)**

Test coverage areas:
- Payment aggregate creation and lifecycle
- Payment status transitions and guards
- Domain event generation
- Edge cases and boundary conditions

### 15.3 Integration Tests (6 tests)

**MoneyFellows.IntegrationTests**

Integration tests validate cross-cutting concerns:
- API endpoint request/response contracts
- MediatR pipeline (validation + handler) execution
- Database persistence via EF Core InMemory provider
- End-to-end command processing flows

### 15.4 Test Conventions

- Tests follow the **Arrange-Act-Assert** pattern.
- Test names use the format `MethodUnderTest_Scenario_ExpectedResult`.
- Domain tests have zero infrastructure dependencies -- they test pure domain logic.
- Integration tests use `WebApplicationFactory<T>` for in-process API testing.

---

## 16. Security Considerations

### 16.1 Input Validation

All inbound commands are validated through FluentValidation before reaching the domain layer. The `ValidationBehavior` pipeline behavior rejects malformed requests with structured error responses before any state mutation occurs.

### 16.2 Exception Handling

Global exception handling middleware catches unhandled exceptions and returns sanitized error responses. Internal details (stack traces, connection strings) are never exposed to API consumers. All exceptions are logged with full details server-side for debugging.

### 16.3 Configuration Secrets

Database credentials and broker credentials are managed through environment variables, never hardcoded. In production deployments, these should be sourced from a secrets management solution (Azure Key Vault, AWS Secrets Manager, HashiCorp Vault).

### 16.4 Transport Security

In production deployments, all inter-service communication should be encrypted:
- HTTPS for API endpoints (TLS termination at the load balancer or reverse proxy).
- TLS for RabbitMQ connections.
- SSL for PostgreSQL connections.

---

## 17. Glossary

| Term | Definition |
|---|---|
| **Aggregate Root** | A cluster of domain objects treated as a single unit for data changes. Only the root entity is directly accessible from outside the aggregate. |
| **Bounded Context** | A logical boundary within which a particular domain model applies. Each microservice in this system represents one bounded context. |
| **CQRS** | Command Query Responsibility Segregation -- separating read and write operations into distinct models. |
| **Dead-Letter Queue (DLQ)** | A queue that stores messages that could not be processed successfully after exhausting all retry attempts. |
| **Domain Event** | An in-process event representing something that happened within a bounded context. |
| **Idempotent Consumer** | A message consumer that produces the same result regardless of how many times it processes the same message. |
| **Integration Event** | A cross-service event published to the message broker for consumption by other bounded contexts. |
| **MediatR** | An in-process mediator library for .NET that implements the Mediator pattern, used for CQRS command/query dispatching. |
| **MassTransit** | A .NET distributed application framework that provides an abstraction over message brokers (RabbitMQ, Azure Service Bus, etc.). |
| **Outbox Pattern** | A reliability pattern where events are written to a database table (outbox) in the same transaction as the domain state change, then published asynchronously by a background processor. |
| **Pipeline Behavior** | A MediatR concept analogous to middleware, enabling cross-cutting concerns (validation, logging) to be applied to all requests. |
| **Transactional Outbox** | See Outbox Pattern. Emphasizes that the outbox write is part of the same database transaction as the business operation. |
| **Unit of Work** | A pattern that maintains a list of objects affected by a business transaction and coordinates the writing of changes. Implemented by EF Core's `DbContext`. |

---

*This document describes the architecture as of the current implementation. It should be reviewed and updated as the system evolves.*
