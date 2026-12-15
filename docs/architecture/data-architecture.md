# Data architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

Each service has its own PostgreSQL database. There is no shared commerce database and no cross-service foreign key. Inside Ordering and Fulfilment, each module has its own schema so a join cannot quietly become a cross-aggregate transaction.

EF Core lives in the infrastructure project. The aggregate is an ordinary C# model. The infrastructure project maps it. The domain project does not reference EF Core, does not use data annotations as its source of rules, and does not expose `DbContext`.

```mermaid
flowchart LR
  subgraph catalogueDb [catalogue]
    catalogueTables[product schema]
  end
  subgraph orderingDb [ordering]
    cartSchema[cart schema]
    customerSchema[customer schema]
    orderSchema[order schema]
    storySchema[story schema]
  end
  subgraph inventoryDb [inventory]
    stockSchema[stock schema]
  end
  subgraph paymentDb [payment]
    moneySchema[payment schema]
  end
  subgraph fulfilmentDb [fulfilment]
    shipmentSchema[shipment schema]
    returnsSchema[returns schema]
  end
  subgraph notificationDb [notification]
    notifySchema[notification schema]
  end
```

## Ownership

| Database | Schema | Aggregate or state | Transaction boundary |
|---|---|---|---|
| `catalogue` | `catalogue` | Product, StandardShippingCharge | One product and its SKUs. The shipping charge is its own aggregate and its own transaction. |
| `ordering` | `cart` | Cart | One cart. |
| `ordering` | `customer` | Customer | One customer. |
| `ordering` | `ordering` | Order, PaymentAttempt, checkout process, cancellation process | One order, or one checkout process row. Not both plus a cart in one transaction. |
| `ordering` | `story` | Order story projection | One projection row. Never the Order aggregate. |
| `inventory` | `inventory` | StockItem | One SKU. |
| `payment` | `payment` | Payment | One payment. |
| `fulfilment` | `shipment` | Shipment, dispatch process | One shipment. |
| `fulfilment` | `returns` | ReturnLedger, return coordination | One ledger. |
| `notification` | `notification` | Notification | One tell-request. |

Checkout of several SKUs reserves several `StockItem` aggregates. Those are several transactions. If one refuses, the checkout process releases the holds it already took. That release is not one database transaction across SKUs, and it is not a transaction that includes Payment.

Clearing the cart after confirmation is a second local transaction in the cart schema, retried until the cart is clear. It is not inside the transaction that inserts the order. A crash between them resumes the clear. It does not create a second order.

## Mapping an aggregate without coupling it to EF Core

The domain type enforces the invariant in its methods. Infrastructure:

- Maps private state through EF Core's mapping API in the infrastructure assembly.
- Persists the aggregate and, in the same database transaction, the outbox rows for integration events the use case decided to publish.
- Uses a concurrency token on the aggregates that take concurrent commands: `StockItem`, `Order`, `Payment`, `ReturnLedger`, and `Shipment` where dispatch and a carrier scan can meet.
- Translates a concurrency conflict into a retry of the command against a fresh read, or into a refusal when the business rule says the second writer lost. For the last unit, the second reserve loses. That is the invariant, not a generic retry.

Domain events raised in memory are not the same thing as integration events. The application use case decides which facts leave the service. The domain does not reference the outbox.

## Constraints the schema must be able to express

These are requirements on the later migration. They are not the migration.

| Owner | Uniqueness | Why |
|---|---|---|
| Ordering checkout process | Confirmation key | BR-07, FS-06. The same key returns the stored outcome. |
| Ordering | Checkout reference, which becomes the order reference | RD-09. One identity from reserve through the order. |
| Inventory reservation | Checkout reference plus SKU | RD-11. A repeated reserve is the same fact. |
| Payment | Provider result identity, and the commerce operation identity | BR-08, FS-05. |
| Payment refund | Return or fault reference | A retried refund is one movement. |
| Inventory resellable mark | Inspection or receipt identity | A retried restock increases available stock once. |
| Notification | Source event identity plus kind | One tell-request. |
| Catalogue | One current price per SKU, one current standard shipping charge | BR-01 and the single charge in the vision. |

Indexes follow the access paths: SKU identity, checkout or order reference, purchaser email plus order reference on the story, and customer reference on the story for history. A query that does not have a named access path does not get an index in advance.

## Consistency

| Strong | Eventual |
|---|---|
| Last unit inside one `StockItem` | A new SKU's zero bucket after `SkuPublished` |
| Snapshot and cancellation gate inside one `Order` | Email |
| One money movement inside one `Payment` | The order story |
| Return ceiling inside one `ReturnLedger` | `RecordQuantityDispatched` after handover. Available stock was already reduced at reserve. |
| One current list price inside one `Product` | Opening the return ledger after delivery |

The shopper-facing checkout result is synchronous, so the saga finishes or returns pending before the HTTP call returns. The database transactions inside that saga are still local. There is no distributed transaction across Ordering, Inventory, and Payment.

## CQRS

The order story is the read model, and it is the only one in the first slice. Guest lookup, registered history, and support lookup read `story`. They do not assemble a live join across Payment, Inventory, and Fulfilment.

Commercial commands read and write the Order aggregate. They do not read the projection to decide a cancellation. If the projection is missing a fact, the story says that part is not known yet.

Catalogue browse reads the catalogue database. A later cache is allowed only for that read, and only after a measurement. The confirm path reads Catalogue again and snapshots that read. A cached browse price is a display. It is not the price that is charged.

No reporting database spans services in the first slice. Support's question is answered by the story.

## Migrations

Each service owns its migrations and applies them as a step in its own deployment, before or as that service becomes ready. A migration runs against that service's database only.

Ordering's migrations are split by schema. A cart migration must not alter the order tables in the same migration file. The same rule separates shipment and returns.

Expand-then-contract is the rule when a column is renamed or a payload grows. A migration that locks a hot table for a rewrite is a design problem to be called out in review, not a default.

## Retention and audit

| Data | Retention stance |
|---|---|
| Order, payment attempt, payment, shipment, return ledger | Kept. Support must explain a past order (NFR-08). No silent deletion in the first slice. |
| Checkout process rows that have reached a terminal outcome | Kept with the outcome so a duplicate key still returns it. |
| Outbox and inbox rows | Deleted after they are published or handled, on a short operational window. They are not the business record. |
| Notification records | Kept long enough to show that a tell was requested. The body of an email is not a second copy of the order. |
| Provider payloads | Store the commerce result and the provider reference. Do not store the raw card payload. |
| Guest carts | Removed when the session expires (OD-06 default: 24 hours of inactivity). |

Audit of a money movement is the payment row and its result identity. Audit of a stock movement is the reservation row and its state. A separate audit log is not added until a requirement asks for a tamper-evident trail beyond those records.

## Per service, without a schema

**Catalogue.** Product, SKU, current list price, publication, one standard shipping charge. Read mostly on the browse path, written by merchandisers. Optimistic concurrency on the product so two price edits do not lose one quietly.

**Ordering.** Cart lines are SKU and quantity. Customer is a subject reference, name, and email, and is not the purchaser snapshot. Order is the snapshot, commercial status, and the dispatch gate. Payment attempt is the definite authorization failure. Checkout process stores the confirmation key, the holds taken, and whether authorize has been sent. Story stores the assembled view keyed by order reference, with purchaser email for guest lookup.

**Inventory.** One row cluster per SKU: available quantity and the reservations keyed by checkout reference. `ReceiveStock` is not in the model until OD-01 is accepted. The mapping should leave room for a later receipt command without pretending the command exists.

**Payment.** One payment per commerce reference after a successful authorization. Declines stay attached to the checkout reference and do not open an authorized payment. Refund children carry the return or fault reference and the amount. No card column exists, so a later migration cannot "just add PAN" without a review that should reject it.

**Fulfilment.** Shipment copies the ship-to and the lines when it is opened. Those copies are not foreign keys to Ordering. Return ledger copies delivered quantities, unit prices, the shipping charge, and the delivery time. Refund amount is a decision on the ledger. The money movement is not.

**Notification.** Source event id, kind, recipient, and state of the tell-request.

## Search

Shopper browse is a filter over published products in Catalogue: name and SKU attributes, with cursor pagination. There is no cross-service search index in the first slice. Order lookup is by reference, by email plus reference, or by customer reference. Those are equality lookups on the story, not a search engine.
