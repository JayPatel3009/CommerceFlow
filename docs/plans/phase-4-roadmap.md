# Phase 4 roadmap

| | |
|---|---|
| Phase | 4 — Implementation |
| Status | Milestone 0 complete. Milestone 1 has not started. |
| Updated | 2026-12-15 |

This roadmap is the implementation order for the accepted architecture. It does not replace [the architecture roadmap](../architecture/implementation-roadmap.md), the domain model, or the ADRs. A milestone is complete only when its acceptance criteria have been run and recorded in [progress](progress.md).

Phase 1 stays the business model. Phase 2 stays the domain model, including OD-01 through OD-13. Phase 3 stays the technical plan: six services, a database per service, sagas in the services that already own the decision.

## Principles

- One capability at a time. A service project appears when that milestone needs the service.
- Domain projects do not reference ASP.NET Core, EF Core, or Wolverine. Contracts carry messages, not aggregates. Building blocks contain no commerce type, including `Money`.
- A pattern arrives with the failure it prevents. The outbox arrives with the first integration event. Keycloak arrives when a real token must be issued.
- Domain rules are unit-tested. Unique keys, concurrency, and the outbox are tested on PostgreSQL through Testcontainers. In-memory EF Core is not evidence of persistence.
- Each milestone after Milestone 0 has its own plan and approval before code.

## Sequence

```mermaid
flowchart LR
  m0[M0_Foundation]
  m1[M1_CatalogueOffer]
  m2[M2_Stock]
  m3[M3_Checkout]
  m4[M4_Payment]
  m5[M5_Dispatch]
  m6[M6_StoryAndMail]
  m7[M7_Returns]
  m8[M8_IdentityHardening]
  m9[M9_ObserveAndE2E]
  m0 --> m1 --> m2 --> m3 --> m4 --> m5 --> m6 --> m7 --> m9
  m3 --> m8
  m8 --> m9
```

Checkout is the core promise, and it is Milestone 3. Milestone 0 makes the compiler enforce boundaries. Milestone 1 proves an aggregate, a database, and the outbox. Milestone 2 proves the last unit. Milestone 3 then only has to prove the saga.

| Milestone | Objective | Depends on | Acceptance, in short |
|---|---|---|---|
| M0 Foundation | Solution shape, pins, Catalogue health host, architecture tests, CI | .NET 10 SDK | The three solutions test clean. No database and no second service. |
| M1 Catalogue offer | Publish a product and SKU, set the price and the shipping charge, browse, offer read | M0, PostgreSQL 18, RabbitMQ 4.4 | FR-01, FR-02, FR-03, BR-01. Offer read can time out. Outbox commits with the product. |
| M2 Stock | Zero bucket on `SkuPublished`, `ReceiveStock`, all-or-nothing reserve, last unit | M1 and OD-01 | BR-06, BR-10, AC-02. Two concurrent reserves produce one hold. |
| M3 Checkout | Cart, guest session, confirm saga, fake payment port, idempotency key | M1 offer read, M2 reserve | AC-01, AC-03, AC-04, RD-13. Cart clears only on confirmation. |
| M4 Payment | Simulator behind the anti-corruption port | M3 | Duplicate callbacks apply once. Unknown results stay pending. |
| M5 Dispatch | Picking gate, capture, handover, crash resume | M3 order, M4 capture | AC-05 through AC-08. Capture failure holds the parcel. |
| M6 Story and mail | Order story and the local mail sink | Events from M3–M5 | AC-12. Notification down does not undo the order. |
| M7 Returns | Ledger, inspection, fault, refund and restock as separate commands | Delivery facts, M4 refund | AC-09 through AC-11. |
| M8 Identity | Keycloak, staff roles, service credentials, guest lookup control | A slice that needs a real login | A shopper token is rejected on a warehouse route. |
| M9 Observe and prove | Collector, Jaeger, Prometheus, Grafana dashboard JSON, the acceptance journey | The journeys it claims | AC-01 through AC-12, including crash after commit. |

## What each milestone introduces

- **M0.** `global.json`, central package versions, BuildingBlocks (`IClock`, correlation-id accessor), the four Catalogue projects with no product model, health endpoints, architecture tests, GitHub Actions. Wolverine 7.0.2 is pinned and not referenced. See [Milestone 0](milestones/m0-foundation.md).
- **M1.** problem+json, validation at the use-case edge, EF Core fluent mapping, the `catalogue` migrations, Wolverine outbox with publisher confirms, Serilog JSON logs, correlation id, JSON schemas for `ProductPublished`, `SkuPublished`, `SkuPriceSet`, and `StandardShippingChargeSet`. Compose runs Postgres and RabbitMQ only. Merchandiser routes check a `merchandiser` policy. Tests mint a JWT with a test signing key. That is a test authority, not a second identity provider.
- **M2.** Optimistic concurrency on `StockItem`. Idempotency on checkout reference plus SKU. A concurrent-reserve integration test. Blocked until OD-01 adds a real `ReceiveStock` command. A seed that writes quantity around the aggregate is rejected.
- **M3.** Checkout process state, the confirmation key, HTTP clients with the resilience timeouts. Minimal YARP routes for `/v1/catalogue` and `/v1/checkout`. Ordering modules are separate projects from the first Ordering commit.
- **M4–M7.** Payment simulator, inbox, dispatch and return process state, notification sink. No shared saga library.
- **M8.** Keycloak realm import, service client credentials, audience checks. The guest path in M3 does not wait for this. It moves earlier only if a registered cart is required first.
- **M9.** OpenTelemetry collector, Jaeger, Prometheus, Grafana dashboard JSON. Grafana's source stays out of the repository. The crash-after-commit end-to-end test is part of this milestone, not optional.

CI grows with the slices. Testcontainers jobs start at M1. Image build starts with the first Dockerfile, which is M1. Image push, Azure, and Kubernetes wait until a second machine or a second instance is a real need.

## Dependency kinds

```mermaid
flowchart TB
  sdk[DotNet10Sdk]
  m0[M0]
  pg[PostgreSQL18]
  mq[RabbitMQ44]
  m1[M1_Offer]
  od01[OD01_ReceiveStock]
  m2[M2_Stock]
  m3[M3_Checkout]
  m4[M4_Payment]
  kc[Keycloak]
  m8[M8_Identity]
  sdk --> m0 --> m1
  pg --> m1
  mq --> m1
  m1 --> m2
  od01 --> m2
  m2 --> m3
  m1 --> m3
  m3 --> m4
  m3 --> m8
  kc --> m8
```

Technical prerequisites are the SDK, the database, and the broker. Business prerequisites are the upstream fact and, for stock, OD-01. Runtime dependencies, such as "Catalogue down refuses checkout", are in the resilience architecture. They are not project references.

## Later, on purpose

A React or Angular frontend, Redis, Kubernetes, Azure, promotions, and a real payment provider. Each waits until the workflow it would sit on exists.

## Working agreement

Conventions for code that lands from Milestone 0 onward are in [engineering conventions](engineering-conventions.md). The repeatable loop for every later milestone is: understand the requirement, plan, wait for approval, implement, run the tests, update the documents, then report what is left.
