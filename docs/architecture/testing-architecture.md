# Testing architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

Tests follow the business invariants first. A unit test of `StockItem` proves the last unit. A Testcontainers test proves the unique constraint and the outbox survive a real PostgreSQL transaction. An end-to-end test proves the saga resumes. One layer does not substitute for another.

xUnit, AwesomeAssertions, and Testcontainers are the tools. Licences are in the [technology stack](technology-stack.md). In-memory EF Core is not used to claim that persistence works.

## Pyramid

| Layer | Share of effort | Proves |
|---|---|---|
| Domain unit tests | The bulk of the business rules | Invariants, value objects, state transitions |
| Application unit tests | Use cases with faked ports | A checkout step calls reserve before authorize, and calls release when a line is refused |
| Integration tests | Every persistence and messaging rule that a fake cannot prove | EF Core mappings, unique keys, concurrency, outbox, inbox, HTTP contracts of one service |
| Contract tests | The published schemas and the synchronous payloads | A producer and a consumer still agree |
| Architecture tests | A small fixed set | Forbidden project references |
| End-to-end | The acceptance criteria, few and slow | A shopper path across the real processes, including one crash and one duplicate |

## Domain tests

Each aggregate's test project references only the domain assembly.

| Owner | Rules that live here |
|---|---|
| Product | Orderable only when published and priced. One current price. Currency. |
| StandardShippingCharge | One current charge. |
| Cart | Positive quantities. No price on the line. One cart per owner is an application concern if it needs a query; the aggregate refuses a non-positive quantity. |
| StockItem | Reserve reduces available only when enough remains. Second reserve of the same checkout and SKU is the same fact. Release once. Dispatch does not increase available. Mark resellable increases available once. |
| Order | Created only with the facts the command supplies. Snapshot has no edit. Shopper cancel only from Confirmed. Support cancel only while the gate is clear. No path from Dispatched to Cancelled. |
| PaymentAttempt | Does not become an order. |
| Payment | Void only before capture. Capture once. Refund once per reference. Sum of refunds cannot exceed the capture. |
| Shipment | One shipment. Handover not recorded when capture failed. |
| ReturnLedger | Inside 30 days. Ceiling on delivered quantity. Change of mind excludes shipping. Fault names its amount. Rejection names no restock. |
| Notification | One request per source event and kind. |

## Application tests

Use cases receive faked catalogue, inventory, and payment ports. They assert the sequence: no authorize before every line is held; release on a refused line; pending when the port returns unknown; no second authorize when the process says a request was sent. These tests do not open a database.

## Integration tests

Testcontainers starts PostgreSQL, and where the test is about the broker, RabbitMQ. The test uses the service's real infrastructure assembly.

Use a real database when the claim is about a unique index, a transaction, optimistic concurrency, a migration, or the outbox row being committed with the aggregate. Use a fake when the claim is about a branch in a use case.

WebApplicationFactory hosts one service. The factory points that service at the containers. External services are fakes unless the test is end-to-end.

Provider and carrier simulators are used from Payment and Fulfilment tests. A test can ask the payment simulator to decline, to stay silent, or to send the same callback twice.

## Contract tests

Each integration event version has a JSON schema in the contract project and a sample payload. A test fails if the sample does not match, or if the schema changes without a version change.

Synchronous confirm calls have a checked-in example of the offer read, the reserve request, and the authorize request. The caller and the callee tests both load that example. A full consumer-driven contract product such as Pact is a later option if those examples start to drift. It is not required to start.

## End-to-end

A Compose-based or Testcontainers-based journey covers AC-01 through AC-12, including:

- two concurrent confirms for the last unit
- a declined authorization and the surviving payment attempt
- the same idempotency key twice
- the same capture callback twice
- shopper cancel before picking, and the refusal after picking
- capture failure with no shipped email
- a change-of-mind return and an unsellable return
- a loss recorded by support
- a kill of the Ordering process after the order insert and before the broker accepts `OrderConfirmed`, then a restart, then one email

That last test is the crash-after-commit test. It is allowed to be slow. It is not optional.

## Architecture tests

The `tests/CommerceFlow.ArchitectureTests` project loads the built assemblies and fails when a forbidden reference from the [solution structure](solution-structure.md) is present. The test reads assembly references. It does not start a host.

## Ownership

The team that changes an aggregate changes its domain tests in the same slice. The team that changes a contract changes the schema test. End-to-end tests are owned with the saga they cover: Ordering for checkout and cancellation, Fulfilment for dispatch and returns.

A pull request that changes a business rule without a test at the layer that can see that rule is incomplete.

## What is not a test strategy

- A suite that is only end-to-end. A failed run would not say which invariant broke.
- In-memory databases as proof of a unique constraint or an isolation behaviour.
- Mocks of `StockItem` inside a domain test. The domain test constructs the aggregate.
