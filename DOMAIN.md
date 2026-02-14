# MoneyFellows Financial Transactions Platform -- Domain Documentation

## Table of Contents

1. [Overview](#overview)
2. [Strategic Design](#strategic-design)
3. [Bounded Contexts](#bounded-contexts)
   - [Transactions Service](#transactions-service)
   - [Payments Service](#payments-service)
4. [Aggregates and Entities](#aggregates-and-entities)
5. [State Machines](#state-machines)
6. [Domain Rules and Invariants](#domain-rules-and-invariants)
7. [Domain Events](#domain-events)
8. [Integration Events](#integration-events)
9. [Event Flow](#event-flow)
10. [DDD Patterns Applied](#ddd-patterns-applied)
11. [Glossary](#glossary)

---

## Overview

The MoneyFellows Financial Transactions Platform is a domain-driven system responsible for managing the full lifecycle of financial transactions and their associated payment processing. The platform is decomposed into two bounded contexts -- **Transactions Service** and **Payments Service** -- that collaborate through well-defined integration events to ensure reliable, consistent, and auditable financial operations.

This document serves as the authoritative reference for the domain model, its rules, state transitions, event contracts, and the patterns that govern the architecture.

---

## Strategic Design

### Context Map

```
+---------------------------+                          +------------------------+
|                           |  TransactionSubmitted    |                        |
|   Transactions Service    | -----------------------> |    Payments Service    |
|                           |  (Integration Event)     |                        |
|   - Transaction (Agg.)    |                          |   - Payment (Agg.)     |
|   - TransactionItem (Ent.)|  PaymentConfirmed        |                        |
|                           | <----------------------- |                        |
|                           |  PaymentFailed           |                        |
|                           | <----------------------- |                        |
+---------------------------+                          +------------------------+
```

### Relationship Type

The two bounded contexts communicate via an **asynchronous event-driven** integration model. The Transactions Service acts as the **upstream** context, publishing `TransactionSubmittedIntegrationEvent` messages. The Payments Service acts as the **downstream** consumer of that event and, in turn, publishes `PaymentConfirmedIntegrationEvent` and `PaymentFailedIntegrationEvent` back to the Transactions Service. This forms a **partnership** relationship where both services collaborate to complete the end-to-end financial workflow.

---

## Bounded Contexts

### Transactions Service

**Responsibility:** Manages the entire lifecycle of financial transactions from creation through final resolution (completion, failure, or cancellation).

**Core Concepts:**
- A **Transaction** is the primary aggregate root that encapsulates all data and behavior related to a single financial operation.
- A **TransactionItem** is an entity owned by the Transaction aggregate, representing an individual line item within the transaction.

**Ownership Boundaries:**
- Transaction identity and metadata
- Transaction item composition
- Transaction state management
- Business rule enforcement for all state transitions
- Publication of transaction-related domain and integration events

---

### Payments Service

**Responsibility:** Processes payment intents that are triggered when transactions are submitted. The Payments Service owns the payment execution logic and reports the outcome back to the Transactions Service.

**Core Concepts:**
- A **Payment** is the primary aggregate root representing a payment intent linked to a specific transaction.
- Payments are created reactively in response to integration events from the Transactions Service.

**Ownership Boundaries:**
- Payment identity and metadata
- Payment state management
- Idempotent payment creation (one payment per transaction)
- Payment confirmation and failure logic
- Publication of payment-related domain and integration events

---

## Aggregates and Entities

### Transaction Aggregate (Transactions Service)

| Property         | Type                  | Description                                                |
|------------------|-----------------------|------------------------------------------------------------|
| Id               | Unique Identifier     | Globally unique identifier for the transaction             |
| Status           | TransactionStatus     | Current state of the transaction                           |
| Items            | List<TransactionItem> | Collection of line items belonging to this transaction     |
| TotalAmount      | Decimal / Money       | Computed total of all item amounts                         |
| CreatedAt        | DateTime              | Timestamp of transaction creation                          |
| UpdatedAt        | DateTime              | Timestamp of last modification                             |
| CancellationReason | String (nullable)  | Reason provided when a transaction is cancelled            |

**Invariants:**
- The `Items` collection is only mutable when the transaction is in `Draft` status.
- `TotalAmount` must be strictly greater than zero before a transaction can be submitted.
- At least one `TransactionItem` must exist before submission.
- `CancellationReason` must be non-null and non-empty when cancelling.

---

### TransactionItem Entity (Transactions Service)

| Property    | Type              | Description                                        |
|-------------|-------------------|----------------------------------------------------|
| Id          | Unique Identifier | Globally unique identifier for the item            |
| Amount      | Decimal / Money   | Monetary value of the line item                    |
| Description | String            | Human-readable description of the item             |
| CreatedAt   | DateTime          | Timestamp of item creation                         |

**Invariants:**
- An item can only be added to a transaction that is in `Draft` status.
- `Amount` must be a positive value.

---

### Payment Aggregate (Payments Service)

| Property      | Type              | Description                                            |
|---------------|-------------------|--------------------------------------------------------|
| Id            | Unique Identifier | Globally unique identifier for the payment             |
| TransactionId | Unique Identifier | Reference to the originating transaction               |
| Status        | PaymentStatus     | Current state of the payment                           |
| Amount        | Decimal / Money   | Payment amount (derived from the transaction total)    |
| CreatedAt     | DateTime          | Timestamp of payment creation                          |
| UpdatedAt     | DateTime          | Timestamp of last modification                         |

**Invariants:**
- Only one Payment may exist per `TransactionId` (idempotency constraint).
- State transitions are strictly enforced: only valid transitions from `Pending` are allowed.
- `Confirmed` and `Failed` are terminal states; no further transitions are permitted.

---

## State Machines

### Transaction State Machine

```
                        +-------+
                        | Draft |
                        +---+---+
                            |
               +------------+------------+
               |                         |
          [Submit]                  [Cancel]
          (requires >= 1 item,     (requires reason)
           total > 0)                    |
               |                         v
          +----v-----+            +-----------+
          | Submitted |            | Cancelled |
          +----+------+            +-----------+
               |
        +------+-------+
        |              |
   [StartPayment]  [Cancel]
        |          (requires reason)
        v              |
  +-----+--------+    |
  | PaymentStarted|    v
  +-----+---------+ +----------+
        |            | Cancelled |
   +----+----+       +----------+
   |         |
[Complete] [Fail]
   |         |
   v         v
+--+---+ +--+--+
|Completed| |Failed|
+---------+ +------+
```

**Valid Transitions:**

| From           | To             | Trigger / Guard                                          |
|----------------|----------------|----------------------------------------------------------|
| Draft          | Submitted      | Submit -- requires at least one item and total amount > 0 |
| Draft          | Cancelled      | Cancel -- requires a cancellation reason                  |
| Submitted      | PaymentStarted | StartPayment -- payment processing has begun              |
| Submitted      | Cancelled      | Cancel -- requires a cancellation reason                  |
| Submitted      | Completed      | Complete -- direct completion allowed                     |
| Submitted      | Failed         | Fail -- direct failure allowed                            |
| PaymentStarted | Completed      | Complete -- payment has been confirmed                    |
| PaymentStarted | Failed         | Fail -- payment has failed                                |

**Terminal States:** `Completed`, `Failed`, `Cancelled`

---

### Payment State Machine

```
  +----------+
  |  Pending |
  +----+-----+
       |
  +----+----+
  |         |
[Confirm] [Fail]
  |         |
  v         v
+-+-------+ +-+----+
|Confirmed| |Failed|
+---------+ +------+
```

**Valid Transitions:**

| From    | To        | Trigger / Guard                      |
|---------|-----------|--------------------------------------|
| Pending | Confirmed | Confirm -- payment successfully processed |
| Pending | Failed    | Fail -- payment processing failed         |

**Terminal States:** `Confirmed`, `Failed`

---

## Domain Rules and Invariants

### Transactions Service Rules

| #  | Rule                                                                                         | Enforced At              |
|----|----------------------------------------------------------------------------------------------|--------------------------|
| T1 | A newly created transaction must start in the `Draft` status.                                | Transaction constructor  |
| T2 | Transaction items can only be added when the transaction is in `Draft` status.               | AddItem method           |
| T3 | A transaction must contain at least one item before it can be submitted.                     | Submit method            |
| T4 | The total amount of all items must be strictly greater than zero before submission.           | Submit method            |
| T5 | A transaction can only be cancelled from `Draft` or `Submitted` status.                      | Cancel method            |
| T6 | Cancellation requires a non-null, non-empty reason string.                                   | Cancel method            |
| T7 | A transaction can only be completed from `PaymentStarted` or `Submitted` status.             | Complete method          |
| T8 | A transaction can only be marked as failed from `PaymentStarted` or `Submitted` status.      | Fail method              |
| T9 | Terminal states (`Completed`, `Failed`, `Cancelled`) allow no further state transitions.      | All transition methods   |

### Payments Service Rules

| #  | Rule                                                                                         | Enforced At              |
|----|----------------------------------------------------------------------------------------------|--------------------------|
| P1 | A payment is created only in response to a `TransactionSubmittedIntegrationEvent`.           | Payment factory / handler|
| P2 | Payment creation is idempotent: only one payment may exist per transaction.                  | Creation handler / repo  |
| P3 | A payment can only be confirmed from `Pending` status.                                       | Confirm method           |
| P4 | A payment can only be marked as failed from `Pending` status.                                | Fail method              |
| P5 | `Confirmed` and `Failed` are terminal states; no further transitions are permitted.          | All transition methods   |
| P6 | A newly created payment must start in the `Pending` status.                                  | Payment constructor      |

---

## Domain Events

Domain events are raised within a bounded context to signal that something meaningful has occurred within the domain. They are consumed by handlers within the same service boundary to trigger side effects, projections, or further domain logic.

### Transactions Service Domain Events

#### TransactionCreated

Raised when a new transaction is instantiated.

```
TransactionCreated {
    TransactionId : Guid
    CreatedAt     : DateTime
}
```

#### TransactionSubmitted

Raised when a transaction transitions from `Draft` to `Submitted`.

```
TransactionSubmitted {
    TransactionId : Guid
    TotalAmount   : Decimal
    SubmittedAt   : DateTime
}
```

#### TransactionCancelled

Raised when a transaction transitions to `Cancelled` from either `Draft` or `Submitted`.

```
TransactionCancelled {
    TransactionId      : Guid
    CancellationReason : String
    CancelledAt        : DateTime
}
```

#### TransactionCompleted

Raised when a transaction transitions to `Completed` from `PaymentStarted` or `Submitted`.

```
TransactionCompleted {
    TransactionId : Guid
    CompletedAt   : DateTime
}
```

#### TransactionFailed

Raised when a transaction transitions to `Failed` from `PaymentStarted` or `Submitted`.

```
TransactionFailed {
    TransactionId : Guid
    FailedAt      : DateTime
}
```

---

### Payments Service Domain Events

#### PaymentCreated

Raised when a new payment is instantiated in response to a submitted transaction.

```
PaymentCreated {
    PaymentId     : Guid
    TransactionId : Guid
    Amount        : Decimal
    CreatedAt     : DateTime
}
```

#### PaymentConfirmed

Raised when a payment transitions from `Pending` to `Confirmed`.

```
PaymentConfirmed {
    PaymentId     : Guid
    TransactionId : Guid
    ConfirmedAt   : DateTime
}
```

#### PaymentFailed

Raised when a payment transitions from `Pending` to `Failed`.

```
PaymentFailed {
    PaymentId     : Guid
    TransactionId : Guid
    FailedAt      : DateTime
}
```

---

## Integration Events

Integration events are the contracts used for cross-boundary communication between bounded contexts. They are published to a message broker (e.g., RabbitMQ, Azure Service Bus, Kafka) and consumed by the subscribing service. Integration events are distinct from domain events: they carry only the information needed by the downstream consumer and are versioned independently.

### TransactionSubmittedIntegrationEvent

**Publisher:** Transactions Service
**Consumer:** Payments Service
**Trigger:** Raised after the `TransactionSubmitted` domain event is persisted.

```
TransactionSubmittedIntegrationEvent {
    TransactionId : Guid
    TotalAmount   : Decimal
    SubmittedAt   : DateTime
}
```

**Purpose:** Instructs the Payments Service to create a new payment intent for the submitted transaction.

---

### PaymentConfirmedIntegrationEvent

**Publisher:** Payments Service
**Consumer:** Transactions Service
**Trigger:** Raised after the `PaymentConfirmed` domain event is persisted.

```
PaymentConfirmedIntegrationEvent {
    PaymentId     : Guid
    TransactionId : Guid
    ConfirmedAt   : DateTime
}
```

**Purpose:** Informs the Transactions Service that the payment associated with the transaction has been successfully confirmed, allowing the transaction to transition to `Completed`.

---

### PaymentFailedIntegrationEvent

**Publisher:** Payments Service
**Consumer:** Transactions Service
**Trigger:** Raised after the `PaymentFailed` domain event is persisted.

```
PaymentFailedIntegrationEvent {
    PaymentId     : Guid
    TransactionId : Guid
    FailedAt      : DateTime
}
```

**Purpose:** Informs the Transactions Service that the payment associated with the transaction has failed, allowing the transaction to transition to `Failed`.

---

## Event Flow

The end-to-end lifecycle of a transaction and its associated payment follows this sequence:

```
Transactions Service                         Message Broker                        Payments Service
======================                       ==============                        ================

1. User creates Transaction
   -> Status: Draft
   -> Raises: TransactionCreated

2. User adds TransactionItem(s)
   (only allowed in Draft)

3. User submits Transaction
   -> Status: Submitted
   -> Raises: TransactionSubmitted
   -> Publishes: ----------------------> TransactionSubmitted ------------------>
                                          IntegrationEvent
                                                                                  4. Handler receives event
                                                                                     -> Creates Payment (Pending)
                                                                                     -> Idempotency check on TransactionId
                                                                                     -> Raises: PaymentCreated

                                                                                  5a. Payment processing succeeds
                                                                                      -> Status: Confirmed
                                                                                      -> Raises: PaymentConfirmed
                                          PaymentConfirmed       <------------------  -> Publishes:
                                          IntegrationEvent

6a. Handler receives event  <-----------
    -> Transaction Status: Completed
    -> Raises: TransactionCompleted

                                                                                  5b. Payment processing fails
                                                                                      -> Status: Failed
                                                                                      -> Raises: PaymentFailed
                                          PaymentFailed          <------------------  -> Publishes:
                                          IntegrationEvent

6b. Handler receives event  <-----------
    -> Transaction Status: Failed
    -> Raises: TransactionFailed
```

### Sequence Summary

| Step | Service              | Action                          | Resulting State       | Event Raised                          |
|------|----------------------|---------------------------------|-----------------------|---------------------------------------|
| 1    | Transactions Service | Create Transaction              | Draft                 | TransactionCreated                    |
| 2    | Transactions Service | Add Item(s)                     | Draft                 | --                                    |
| 3    | Transactions Service | Submit Transaction              | Submitted             | TransactionSubmitted (domain + integration) |
| 4    | Payments Service     | Create Payment                  | Pending               | PaymentCreated                        |
| 5a   | Payments Service     | Confirm Payment                 | Confirmed (terminal)  | PaymentConfirmed (domain + integration)     |
| 5b   | Payments Service     | Fail Payment                    | Failed (terminal)     | PaymentFailed (domain + integration)        |
| 6a   | Transactions Service | Complete Transaction            | Completed (terminal)  | TransactionCompleted                  |
| 6b   | Transactions Service | Fail Transaction                | Failed (terminal)     | TransactionFailed                     |

### Alternative Flows

- **Cancellation from Draft:** A user may cancel a transaction before submission. This terminates the flow immediately without any payment being created. A cancellation reason is required.
- **Cancellation from Submitted:** A user may cancel a transaction after submission but before payment processing completes. A cancellation reason is required. Note: race conditions with payment processing should be handled at the application layer.
- **Duplicate Payment Prevention:** If the Payments Service receives a `TransactionSubmittedIntegrationEvent` for a transaction that already has an associated payment, the creation is silently ignored (idempotency).

---

## DDD Patterns Applied

### Aggregates

Both **Transaction** and **Payment** are modeled as aggregate roots. They serve as consistency boundaries, ensuring that all invariants are enforced within a single transactional scope. External entities reference aggregates only by their identity (ID), never by direct object reference.

- **Transaction Aggregate** encapsulates `TransactionItem` entities. All modifications to items must go through the Transaction aggregate root to enforce business rules.
- **Payment Aggregate** is a standalone aggregate with no child entities. It maintains its own state machine and invariants independently.

### Entities

**TransactionItem** is an entity within the Transaction aggregate. It has its own identity (`Id`) but exists only within the lifecycle and boundary of its parent Transaction. It cannot be accessed or modified independently of the aggregate root.

### Domain Events

Domain events capture the fact that something meaningful happened within the domain. They are raised by aggregates during state transitions and are dispatched after the aggregate is persisted (to ensure consistency). Domain events enable:

- Decoupled side effects within a bounded context
- Audit trail and event sourcing capabilities
- Triggering of integration event publication

### Repository Pattern

Each aggregate root has a dedicated repository interface that abstracts persistence concerns:

- `ITransactionRepository` -- Provides methods to load, save, and query Transaction aggregates.
- `IPaymentRepository` -- Provides methods to load, save, and query Payment aggregates, including lookup by `TransactionId` for idempotency checks.

Repositories operate on whole aggregates, loading the complete state (including child entities) and persisting changes atomically.

### Unit of Work

The Unit of Work pattern coordinates the persistence of aggregate changes and the dispatch of domain events within a single atomic operation. This ensures that:

- Aggregate state changes and domain events are committed together.
- If persistence fails, no domain events are dispatched.
- Integration events are published only after successful commit, preventing phantom messages.

### Domain Exceptions

Business rule violations are expressed as domain-specific exceptions rather than generic errors. This provides clear, actionable feedback to the application layer. Examples include:

- `InvalidTransactionStateException` -- Raised when an invalid state transition is attempted (e.g., submitting a completed transaction).
- `EmptyTransactionException` -- Raised when attempting to submit a transaction with no items.
- `InvalidAmountException` -- Raised when the total amount is zero or negative at submission time.
- `CancellationReasonRequiredException` -- Raised when a cancellation is attempted without providing a reason.
- `DuplicatePaymentException` -- Raised (or silently handled) when a payment already exists for a given transaction.
- `InvalidPaymentStateException` -- Raised when an invalid payment state transition is attempted.

---

## Glossary

| Term                    | Definition                                                                                                     |
|-------------------------|----------------------------------------------------------------------------------------------------------------|
| **Aggregate**           | A cluster of domain objects treated as a single unit for data changes, with a designated root entity.          |
| **Aggregate Root**      | The entry point entity of an aggregate through which all external interactions must occur.                     |
| **Bounded Context**     | A logical boundary within which a particular domain model is defined and applicable.                           |
| **Domain Event**        | A record of something that happened within the domain, raised by aggregates during state transitions.          |
| **Entity**              | A domain object defined by its identity rather than its attributes.                                            |
| **Idempotency**         | The property that an operation produces the same result regardless of how many times it is executed.           |
| **Integration Event**   | An event published across bounded context boundaries to enable inter-service communication.                    |
| **Invariant**           | A business rule that must always hold true within an aggregate's consistency boundary.                         |
| **Repository**          | An abstraction that encapsulates the logic required to access and persist aggregates.                          |
| **State Machine**       | A model describing the allowed states and transitions of an entity, enforcing valid lifecycle progression.     |
| **Terminal State**      | A state from which no further transitions are permitted.                                                       |
| **Unit of Work**        | A pattern that maintains a list of objects affected by a business transaction and coordinates persistence.     |
| **Value Object**        | A domain object defined by its attributes rather than its identity (e.g., Money, Address).                    |

---

*This document is the canonical reference for the MoneyFellows Financial Transactions Platform domain model. All implementation decisions should align with the rules, invariants, and patterns described herein.*
