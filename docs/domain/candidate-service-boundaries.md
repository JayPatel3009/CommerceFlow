# Candidate service boundaries

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

This is a deployment recommendation. It is not the bounded-context model, and it is not a technical design. Messaging, databases, and libraries are Phase 3 choices. The contexts in [bounded contexts](bounded-contexts.md) stay intact inside whichever process hosts them.

A service here means a part of CommerceFlow that can be deployed on its own and that owns its data. Contexts grouped into one service still do not share aggregates, and they still do not read each other's business rules.

## What has to cross a process boundary

The workflows in [domain workflows](domain-workflows.md) teach the distributed problem only when these owners can fail apart:

- Catalogue can be unable to price a confirmation.
- Inventory can refuse the last unit.
- Payment can decline, stall, or capture late.
- Fulfilment can be unable to hand over.
- Notification can fail without undoing the sale.

Those five failure modes are the reason the recommendation is several services. A further split, one service per context, adds operating cost without a new failure mode the business has asked for.

## Recommendation

Six services.

| Service | Contexts hosted | Deploy alone because |
|---|---|---|
| Catalogue | Catalogue | Merchandising changes price and publication on its own cadence. Checkout must be able to refuse when the offer cannot be read. |
| Ordering | Cart, Order, Customer Account, and the order story projection | This is the commercial commitment and the place a shopper or support looks it up. |
| Inventory | Inventory | The last-unit rule has its own contention. A stock decision must not share a transaction with a card call or an order status change. |
| Payment | Payment | Provider outages, provider callbacks, and the rule that money moves once need a boundary that stores no card data and does not own the order. |
| Fulfilment | Fulfilment and Returns | One warehouse staff performs pick, pack, handover, and inspection. Return policy is a separate context with a separate aggregate, hosted here until its release cadence differs. |
| Notification | Notification | Email and support alerts must be able to fail and retry without rolling back confirmation, dispatch, or refund. |

```mermaid
flowchart LR
  CatalogueSvc[Catalogue]
  OrderingSvc[Ordering]
  InventorySvc[Inventory]
  PaymentSvc[Payment]
  FulfilmentSvc[Fulfilment]
  NotificationSvc[Notification]
  CatalogueSvc -->|current offer| OrderingSvc
  OrderingSvc -->|reserve and release| InventorySvc
  OrderingSvc -->|authorize and void| PaymentSvc
  FulfilmentSvc -->|capture and refund| PaymentSvc
  FulfilmentSvc -->|dispatched and resellable| InventorySvc
  OrderingSvc -->|pick and milestones| FulfilmentSvc
  OrderingSvc --> NotificationSvc
  PaymentSvc --> NotificationSvc
  FulfilmentSvc --> NotificationSvc
```

The arrows are the context-map relationships, drawn between the services that host those contexts. Returns lives inside Fulfilment, so refund and restock leave that service. The order story lives inside Ordering and still treats Payment, Inventory, and Fulfilment as the owners of their facts.

## Catalogue

| | |
|---|---|
| Capability | Offer the catalogue. |
| Context | Catalogue. |
| Responsibilities | Products, SKUs, the current list price, the standard shipping charge, and the orderability answer. |
| Exclusions | Snapshots, carts, stock quantities, payments. |
| Data ownership | The current offer. |
| Autonomy | Merchandisers can publish and reprice when Ordering is busy. Ordering can refuse a checkout when Catalogue is down, before any reservation. |
| Dependencies | None upstream. Ordering, and a zero stock bucket in Inventory, depend on it. |
| Operational cost | One more store and one synchronous read on the confirm path. That read is the price the shopper snapshots, so the cost is accepted. |

## Ordering

| | |
|---|---|
| Capability | Hold a selection, recognise a shopper, commit an order, explain the order. |
| Contexts | Cart, Order, Customer Account, and the order story read model. |
| Responsibilities | The persistent and guest carts, registration, checkout coordination, the order, the payment attempt, cancellation gates, and guest or support lookup. |
| Exclusions | Available stock, provider references, warehouse progress, return inspection, sending email. |
| Data ownership | Carts, customers, orders, payment attempts, checkout process state, and the projection. The projection is not the source of commercial status, money, stock, or shipment. |
| Autonomy | The commitment can be recorded when email is down. It cannot confirm when Inventory or Payment has not answered, and that is the business rule rather than a flaw. |
| Dependencies | Catalogue, Inventory, and Payment on the confirm path. Fulfilment for warehouse milestones. Events from Payment, Inventory, Fulfilment, and Returns to feed the story. |
| Operational cost | This service is the coordinator of checkout and cancellation. Grouping the thin account and the cart here avoids two extra services that have no independent failure mode. The risk is a developer treating the projection as the order. The module boundary has to keep the Order aggregate as the writer of commercial status. |

Customer Account stays here because the approved behaviour is a reference, one cart, and a history query. A separate identity product can replace the registration module later without moving the order snapshot.

## Inventory

| | |
|---|---|
| Capability | Promise stock. |
| Context | Inventory. |
| Responsibilities | Stock buckets, reservations, release, dispatched quantity, and resellable increases. |
| Exclusions | Prices, shopper identity, payment, warehouse addresses, refund amounts. |
| Data ownership | Quantities and reservations, keyed by SKU and checkout reference. |
| Autonomy | The bucket can refuse a unit while Payment is down, and it can accept a resellable mark while checkout is idle. It does not sell a unit that it cannot record. |
| Dependencies | SKU identity from Catalogue. Commands from Ordering and Fulfilment. |
| Operational cost | A separate store and a synchronous call during checkout. That call is the FS-01 boundary. Sharing Ordering's store would make it easy to reserve stock and confirm an order in one local transaction, which hides the compensation the platform exists to practise. |

Intake of new stock is OD-01. This service has no extra responsibility hidden for it.

## Payment

| | |
|---|---|
| Capability | Execute card payments, under the timing decided by Ordering and Fulfilment. |
| Context | Payment. |
| Responsibilities | Authorization, capture, void, refund, provider result identity, and the translation boundary in front of the provider. |
| Exclusions | Repricing, cancellation policy, the decision that a return is accepted, card numbers. |
| Data ownership | The money record and provider references. |
| Autonomy | A provider outage is contained here. Catalogue and the warehouse stay up. Checkout and dispatch wait, because their next step depends on the result. |
| Dependencies | Commands from Ordering and Fulfilment. The external provider. |
| Operational cost | A separate store, secret handling, and duplicate callbacks. The cost is the point of the boundary: card data and provider language stay out of the order. |

## Fulfilment

| | |
|---|---|
| Capability | Fulfil and hand over. Make returns and faults right. |
| Contexts | Fulfilment and Returns. |
| Responsibilities | The shipment, carrier progress, the return ledger, inspection, and fault decisions. Dispatch coordination that asks Payment to capture before handover. |
| Exclusions | The commercial cancellation gate, which stays on the order. The provider call, which stays in Payment. Available stock, which stays in Inventory. |
| Data ownership | Shipments, tracking, return ledgers, and fault records. Copies of the ship-to and the prices are snapshots, not the Catalogue or Order aggregates. |
| Autonomy | The warehouse can pack and record tracking when email is down. It cannot start picking if Ordering has not accepted PickingStarted, and it cannot confirm handover if capture has not succeeded. |
| Dependencies | Ordering for the snapshot and the gates. Payment for capture and refund. Inventory for dispatched quantity and resellable marks. The carrier. |
| Operational cost | One service hosts two contexts. That is a coupling of release: a return-policy change ships with the warehouse service. The aggregates stay separate, so a return ledger is not updated by packing a parcel. Split Returns out when that release coupling becomes the problem. Until then, two services would mean two deployments for one warehouse team and no extra failure mode. |

## Notification

| | |
|---|---|
| Capability | Tell the shopper, and alert support. |
| Context | Notification. |
| Responsibilities | One tell-request per source event and kind. Delivery to the purchaser snapshot email. A support alert whose channel is OD-07. |
| Exclusions | Deciding that an order is confirmed, that a refund is allowed, or that a parcel has shipped. |
| Data ownership | The notification record. |
| Autonomy | A mail failure retries here. Ordering does not roll back. |
| Dependencies | Events from Ordering, Payment, and Fulfilment. |
| Operational cost | Small. The value is the isolation. Folding it into Ordering would make a mail outage look like a checkout dependency. |

## Alternatives

### Five services, Catalogue inside Ordering

Catalogue becomes a module of Ordering, with the same aggregate boundary and a rule that a price change and an order confirmation do not share a transaction.

This is a sound first slice if operating a sixth service gets in the way of learning the checkout saga. The lost demonstration is a confirmation that fails because the offer cannot be read while stock and payment are healthy. The recommendation keeps Catalogue separate so that failure stays visible.

### Eight or nine services

Cart, Customer Account, Returns, and the order story could each be a service. Each has a real context or read model. None has a distinct outage the business needs to survive on its own yet. Account and cart are thin. The story must not become a second writer. Returns shares the warehouse actors with Fulfilment. Extra services would multiply deployment, health, and tracing cost before those pressures exist.

### One modular process

All nine contexts can live in one process and still keep these aggregates, which is how a team protects a domain model while it is still discovering the language. CommerceFlow's aim is to practise independent data ownership, partial failure, and compensation across a confirmation and a dispatch. One process hides the failures FS-02, FS-04, and FS-05 are there to expose. The recommendation is the six services above, with the module boundaries kept strict inside Ordering and Fulfilment.

### One service per entity

Rejected in the capability and context documents. An order-line service or a price service would split a single invariant across a network.

## What this recommendation does not decide

- The transport for a synchronous call or an event.
- How a process resumes a saga after a crash. The business requirement is in the workflow document: resume the same checkout, capture, void, or refund, and do not perform it twice.
- How the order story stores a copy. It may lag. It is not the owner.
- Containers, repositories, and environments.

Those belong to the technical architecture, after this domain model is accepted.

## Conceptual boundaries versus this cut

| Conceptual boundary | Initial home |
|---|---|
| Catalogue | Catalogue service |
| Cart | Ordering service |
| Customer Account | Ordering service |
| Order, payment attempt, checkout process | Ordering service |
| Order story | Ordering service, as a projection |
| Inventory | Inventory service |
| Payment | Payment service |
| Fulfilment | Fulfilment service |
| Returns | Fulfilment service, separate aggregate |
| Notification | Notification service |

Accepting this recommendation does not merge the languages. It chooses where the processes run.
