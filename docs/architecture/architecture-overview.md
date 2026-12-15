# Architecture overview

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

This document is the technical reading of the locked business model and the Phase 2 domain model. It records the baseline check, the architectural style, and the review against the acceptance criteria. Detail lives in the documents linked below.

Phase 1 stays the business model. Phase 2 stays the domain model. Open decisions OD-01 through OD-13 stay open. This phase chooses how that model is built, run, and observed.

## Documents

| Document | What it settles |
|---|---|
| [Quality attributes](quality-attributes.md) | Principles and the recommended measures for the non-functional requirements. |
| [Service architecture](service-architecture.md) | What each of the six services owns and what it refuses. |
| [Solution structure](solution-structure.md) | The monorepo and the project dependency rules. |
| [Data architecture](data-architecture.md) | Database per service, schema per module, and where consistency is strong. |
| [API architecture](api-architecture.md) | Which crossings wait on HTTP, and the external API shape. |
| [Messaging architecture](messaging-architecture.md) | RabbitMQ, Wolverine, outbox, inbox, and delivery rules. |
| [Distributed workflows](distributed-workflows.md) | Checkout, dispatch, cancellation, delivery, fault, and return. |
| [Security architecture](security-architecture.md) | Keycloak, guests, staff roles, and the threat pass. |
| [Resilience architecture](resilience-architecture.md) | Timeouts, retries, and the failure behaviour that must stay correct. |
| [Observability architecture](observability-architecture.md) | How one order is traced, and which metrics matter. |
| [Testing architecture](testing-architecture.md) | What a unit test may claim, and what needs a real database or broker. |
| [Infrastructure architecture](infrastructure-architecture.md) | The local Compose platform. No Compose file is created in this phase. |
| [Deployment architecture](deployment-architecture.md) | CI now, containers next, Kubernetes only when a second instance is required. |
| [Technology stack](technology-stack.md) | Versions, licences, and the sources checked on 2026-12-15. |
| [Implementation roadmap](implementation-roadmap.md) | The Phase 4 slice order. |
| [ADRs](../adr/) | The decisions, the alternatives, and the business failure that justified each one. |

## Baseline validation

The Phase 3 execution plan accepted the proposed domain model as the architecture baseline. The domain documents remain marked proposed because the open decisions are not locked. Phase 1 files were not edited.

Every functional requirement, business rule, failure scenario, non-functional requirement, and acceptance criterion already has a home in the [domain overview coverage table](../domain/domain-overview.md). This phase did not move those homes.

### Readings the architecture follows

| Reading | Architecture consequence |
|---|---|
| RD-12, OD-11 | Void-style cancellation closes when capture succeeds. A crash after capture resumes handover. It does not void and it does not refund because of the crash. |
| RD-13, OD-12 | A missing authorization or capture result stays pending. The saga reconciles with the provider. It does not send a second money request, and it does not treat silence as FS-02. |
| RD-08, OD-09 | The cart clears only when an order is confirmed. |
| RD-07, OD-10 | Several return requests are allowed. The ledger ceiling is the delivered quantity. |
| RD-02 | Catalogue owns the current price. Inventory owns quantities. The order owns the snapshot. |

### Wording that was aligned

[Event storming](../domain/event-storming.md) RD-04 said cancellation rights change when dispatch is confirmed. The domain overview, RD-12, and Cycle C of the same storm already close void-style cancellation at capture success. The RD-04 sentence was aligned to capture success on 2026-12-15. OD-11 stays open.

The cancellation sequence diagram in the workflow document returns `OrderCancelled` after void and release. The written steps cancel the order first, then retry void and release, and leave an unfinished void visible on the story. Architecture follows the written steps. The diagram is the happy path.

### Open decisions carried forward

| ID | Working rule used by this architecture | When it must be decided |
|---|---|---|
| OD-01 | Buckets still start at zero. | Before Phase 4 Inventory code. The recommendation is a real `ReceiveStock` command in the business model. A development seed that writes stock around Inventory teaches the wrong invariant. Miscount correction outside cancellation stays unresolved. |
| OD-02 | No automatic second capture. The shipment stays held for support. | Before any retry-capture feature. |
| OD-03 | No authorization expiry. | Before any hold-expiry timer. |
| OD-04 | Customer is a reference, one cart, and history. No address book. | Before any profile feature. |
| OD-05 | The caller names the refund. Payment refuses a total above the capture. No pro-rata shipping split is invented. | Before a second fault that would include shipping again. |
| OD-06 | Guest cart ends with the server-side session. Recommended lifetime: 24 hours of inactivity. That number is a technical default, not a business rule. | Before the guest API is built, if 24 hours is wrong. |
| OD-07 | Support alert is an email to a configured support address. | Before a different channel is required. |
| OD-08 | No withdraw command. | Before a product can be taken off sale. |
| OD-09 | Cart clears only on a confirmed order. | Only if the business rejects RD-08. |
| OD-10 | Multiple returns under one delivered ceiling. | Only if the business wants a single request. |
| OD-11 | RD-12. | Only if void should remain legal after capture and before handover. |
| OD-12 | RD-13. | Only if silence should be treated as a decline. |
| OD-13 | No inspection deadline. | Before a returns SLA is promised. |

## Architectural style

CommerceFlow is a set of independently deployable services. Each service is a modular monolith: one process, one database, and modules that do not share aggregates.

Six services:

| Service | Contexts in the process |
|---|---|
| Catalogue | Catalogue |
| Ordering | Cart, Customer Account, Order, the checkout process, the order story |
| Inventory | Inventory |
| Payment | Payment |
| Fulfilment | Fulfilment and Returns, separate aggregates |
| Notification | Notification |

The edge is a YARP gateway. It authenticates, routes, and propagates correlation. It does not price, reserve, authorize, or decide a cancellation.

```mermaid
flowchart TB
  shopper[Shopper]
  staff[Staff]
  gateway[Gateway_YARP]
  idp[Keycloak]
  shopper --> gateway
  staff --> gateway
  gateway --> idp
  gateway --> catalogue[Catalogue]
  gateway --> ordering[Ordering]
  gateway --> fulfilment[Fulfilment]
  catalogue --> ordering
  ordering --> inventory[Inventory]
  ordering --> payment[Payment]
  fulfilment --> ordering
  fulfilment --> payment
  fulfilment --> inventory
  payment --> provider[PaymentProvider]
  fulfilment --> carrier[Carrier]
  ordering --> broker[RabbitMQ]
  payment --> broker
  inventory --> broker
  fulfilment --> broker
  notification[Notification] --> broker
```

Inside each service the dependency direction is inward:

```mermaid
flowchart LR
  host[ApiHost] --> application[Application]
  host --> infrastructure[Infrastructure]
  application --> domain[Domain]
  infrastructure --> application
  infrastructure --> domain
```

The domain project does not reference ASP.NET Core, EF Core, Wolverine, or the RabbitMQ client. Infrastructure implements ports declared by the application. The host composes them.

## Why this shape

The domain already named the failures that have to be able to happen apart: the offer cannot be read, the last unit is gone, the provider declines or goes silent, the warehouse cannot hand over, and email fails without undoing the sale. Six processes with six databases make those failures real. One process with module boundaries would keep the language clean and would hide FS-02, FS-04, and FS-05 behind a local transaction.

A service per context was considered and rejected in the domain documents. Cart, Customer Account, and the order story have no outage the business needs to survive alone. Returns shares the warehouse actors with Fulfilment. Extra deployables would add health checks and tracing cost before that pressure exists.

A central saga process was rejected. Checkout is already Ordering's decision. Dispatch is already Fulfilment's decision. A seventh service would own the confirmation key twice.

## What the architecture protects

| Need | How |
|---|---|
| Capability ownership | One service owns each fact. The order story copies facts and writes none of them. |
| Independent evolution | Contexts in one process still have separate projects and schemas. A return-policy change does not require an Order aggregate change. |
| Independent deployment | Each service has its own solution, database, and migration set. Catalogue can ship a price change while Ordering is busy. |
| Fault isolation | Email, the projection, and a zero stock bucket lag. Checkout refuses when Catalogue, Inventory, or Payment cannot answer. |
| Scale | Stock contention is on `StockItem`, not on the card call. Catalogue reads can later be cached. Payment and stock stay authoritative reads. |
| Change | Domain rules are testable without the broker. Architecture tests forbid a shared domain library. |
| Security | Keycloak holds credentials. Ordering holds a customer reference. Payment holds provider references and no card number. |
| A later cloud move | Each service is a container with configuration and a health check. Kubernetes is deferred until more than one instance is required. |

## Synchronous and asynchronous

Synchronous HTTP is used only where the context map already waits:

- Confirm reads Catalogue, the cart, Inventory, then Payment.
- Start picking waits on the order.
- Dispatch waits on capture.
- Cancellation is decided on the order. Void and release then run, and are retried until recorded.

Browse is a Catalogue read. It does not call Ordering, Inventory, or Payment.

Everything else is an integration event or a retried command on RabbitMQ: email, the order story, a new zero stock bucket, marking quantity dispatched, opening the return ledger.

## External systems

| System | Where the translation sits | What CommerceFlow stores |
|---|---|---|
| Payment provider | Payment anti-corruption adapter | Provider reference and the commerce result. No PAN, no CVV, no reusable card token. |
| Carrier | Fulfilment anti-corruption adapter | Tracking observations, delivery, and loss in shipment language. |
| Identity provider | Gateway and each service's token validation | The subject identifier. The Customer aggregate stores that subject as a reference, not a password. |
| Email | Notification | The tell-request and the snapshot email. |

The first provider and the first carrier are simulators in the local platform. They implement the same ports as a later real integration.

## Consolidation review

Checked on 2026-12-15 against the context map, the six-service cut, and AC-01 through AC-12.

| Check | Result |
|---|---|
| AC-01 confirmed order | Checkout saga in Ordering. Order is created only after authorization. Snapshot is on the order. Reservation stays on `StockItem`. |
| AC-02 last unit | `StockItem` is the consistency boundary. The losing checkout is rejected before authorization. |
| AC-03 declined authorization | Definite failure releases holds and writes `PaymentAttempt`. Unknown result stays pending under RD-13. |
| AC-04 duplicate confirm or capture | Confirmation key and provider result identity. Payment applies a result once. |
| AC-05 shopper cancel before picking | Order accepts cancel, then void and release are retried to completion. |
| AC-06 shopper cancel after picking | Order refuses. No void. |
| AC-07 support cancel before dispatch | Allowed in Confirmed or Picking while the dispatch gate is clear. |
| AC-08 capture then dispatch | Fulfilment captures, then handover. Capture failure holds the parcel and alerts support. |
| AC-09 change-of-mind return | Returns names the item refund. Inventory increases stock only on `MarkResellable`. Shipping charge stays. |
| AC-10 lost after dispatch | Support records the fault. Refund includes shipping. Stock does not increase. |
| AC-11 unsellable return | No change-of-mind refund and no stock increase. A separate fault refund remains possible. |
| AC-12 one story | The projection in Ordering assembles the latest known facts and may lag. |
| No shared database | One PostgreSQL database per service. |
| No shared aggregate library | Building blocks contain no business rules. Contracts contain messages, not aggregates. |
| No extra synchronous hop on browse | Catalogue answers browse alone. |
| No card data | Payment's model and the log policy both forbid it. |
| Open decisions still open | Listed above. None are described as a locked business rule. |

Service names and saga owners agree across the service, messaging, workflow, and deployment documents. Ordering owns checkout and cancellation. Fulfilment owns dispatch and return coordination. Notification and the order story only listen.
