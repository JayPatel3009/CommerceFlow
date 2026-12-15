# Service architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

The bounded contexts stay as written in [bounded contexts](../domain/bounded-contexts.md). This document places them in processes. A service is the deployable unit. A module inside a service is still a separate language and a separate aggregate.

The six services are the deployment cut from [candidate service boundaries](../domain/candidate-service-boundaries.md). Phase 3 accepts that cut. Returns stays inside Fulfilment until return policy needs a different release cadence from the warehouse. There is no seventh orchestrator.

```mermaid
flowchart LR
  catalogue[Catalogue]
  ordering[Ordering]
  inventory[Inventory]
  payment[Payment]
  fulfilment[Fulfilment]
  notification[Notification]
  catalogue -->|current offer at confirm| ordering
  ordering -->|reserve and release| inventory
  ordering -->|authorize and void| payment
  fulfilment -->|capture and refund| payment
  fulfilment -->|dispatched and resellable| inventory
  ordering -->|picking gate and snapshot| fulfilment
  ordering -->|facts| notification
  payment -->|facts| notification
  fulfilment -->|facts| notification
```

## Responsibility matrix

| Question | Catalogue | Ordering | Inventory | Payment | Fulfilment | Notification |
|---|---|---|---|---|---|---|
| Business capability | Offer the catalogue | Hold a selection, recognise a shopper, commit an order, explain the order | Promise stock | Execute card payments | Fulfil and hand over, and make returns and faults right | Tell the shopper and alert support |
| Contexts | Catalogue | Cart, Customer Account, Order, order story | Inventory | Payment | Fulfilment, Returns | Notification |
| Subdomain | Supporting | Core, plus supporting and generic modules | Core | Generic | Supporting | Generic |
| Aggregates | Product, StandardShippingCharge | Cart, Customer, Order, PaymentAttempt | StockItem | Payment | Shipment, ReturnLedger | Notification |
| Process state | None | Checkout saga, cancellation saga | None | Unknown provider-result reconciliation | Dispatch saga, return coordination | None |
| Database | `catalogue` | `ordering` | `inventory` | `payment` | `fulfilment` | `notification` |
| Deploy alone because | A price change must not wait on checkout, and checkout must be able to refuse when the offer cannot be read | The commitment and the lookup have to stay up when email is down | The last unit must not share a transaction with a card call | Provider outages and duplicate callbacks stay off the order | The warehouse can record a parcel when email is down | A mail failure must not roll back a sale |
| Does not own | Snapshots, carts, stock, money | Available quantity, provider references, warehouse progress, email | Prices, shopper identity, refund amounts | When to ask for money, card numbers, cancellation policy | The commercial cancel gate, the provider call, available stock | Whether an order is confirmed or a refund is allowed |

## Catalogue

| | |
|---|---|
| Responsibilities | Publish a product and its SKUs. Set the current list price. Set the one standard shipping charge. Answer orderability and the current offer. |
| Exclusions | Snapshots, carts, stock quantities, payments, withdraw-from-sale (OD-08). |
| Public API | Browse for shoppers. Merchandiser commands to publish and reprice. A synchronous offer read used by Ordering at confirm and by the cart when it displays a price. |
| Integration events | `ProductPublished`, `SkuPublished`, `SkuPriceSet`, `StandardShippingChargeSet`. Inventory uses `SkuPublished` to open a zero bucket. That follow-up may lag. |
| Dependencies | None upstream. |
| Operational needs | Its own database and a health check. A merchandiser can publish while Ordering is busy. |

## Ordering

| | |
|---|---|
| Responsibilities | Guest and registered carts. Customer registration as a commerce reference. Checkout coordination. The order, the payment attempt, and the cancellation gates. Guest and support lookup through the order story. |
| Exclusions | Available stock, provider references, warehouse progress, return inspection, sending email. The projection is not a writer of commercial status, money, stock, or shipment. |
| Modules | Cart, Customer Account, Order, and the order story. They do not share aggregates. The checkout process is application state in the Order module. It is not an aggregate. |
| Public API | Cart commands. Registration. Confirm checkout. Cancel. Guest lookup by email plus order reference. Registered order history. Support lookup. The picking gate used by Fulfilment. |
| Integration events | `OrderConfirmed`, `PaymentAttemptRecorded`, `PickingStarted`, `OrderCancelled`, `OrderDispatched`, `OrderDelivered`. Ordering also consumes payment, inventory, fulfilment, and returns facts into the story only. |
| Dependencies | Catalogue, Inventory, and Payment on the confirm path, synchronously. Fulfilment for warehouse milestones. |
| Operational needs | The coordinator of checkout and cancellation. It cannot confirm while Inventory or Payment has not answered. That is the business rule. It can record a commitment while email is down. |

The risk inside this service is a developer treating the projection as the order. The Order module is the only writer of commercial status. The story project references integration contracts, not the Order aggregate's internals, and it has no command that changes an order.

Customer Account stays here because the approved behaviour is a reference, one cart, and a history query. Keycloak holds the password. The Customer aggregate holds the subject identifier.

## Inventory

| | |
|---|---|
| Responsibilities | Open a zero bucket when a SKU is published. Reserve the full quantity or refuse. Release. Record that a reserved quantity has been dispatched. Increase available stock when units are marked resellable. |
| Exclusions | Prices, shopper identity, payment, warehouse addresses, refund amounts. Intake of new stock is OD-01. Do not hide a receipt inside a seed script that bypasses this service. |
| Public API | Synchronous reserve and release for Ordering. `RecordQuantityDispatched` and `MarkResellable` as retried commands from Fulfilment. |
| Integration events | `StockBucketOpened`, `StockReserved`, `StockReservationRejected`, `ReservationReleased`, `ReservedQuantityDispatched`, `QuantityMarkedResellable`. |
| Dependencies | SKU identity from Catalogue. Commands from Ordering and Fulfilment. |
| Operational needs | Optimistic concurrency on one `StockItem`. A reserve that cannot be recorded is a refusal, not a guess. |

## Payment

| | |
|---|---|
| Responsibilities | Authorize, capture, void, and refund through a provider adapter. Persist the provider reference and the result. Apply each result once. Refuse a void after capture, a capture after void, and a refund above the captured total. Store no card data. |
| Exclusions | Repricing, cancellation policy, the decision that a return is accepted, and any reusable credential that would let CommerceFlow charge the card again on its own. |
| Public API | Synchronous authorize, capture, and void for the sagas that are waiting. Refund as a retried command from Returns. A provider callback endpoint that is authenticated and idempotent. |
| Integration events | `PaymentAuthorized`, `PaymentDeclined`, `PaymentUnavailable`, `PaymentCaptured`, `PaymentCaptureFailed`, `PaymentVoided`, `PaymentRefunded`. |
| Dependencies | Commands from Ordering and Fulfilment. The external provider, behind the adapter. |
| Operational needs | Provider secrets, duplicate callbacks, and reconciliation of an unknown result. A provider outage stays in this service. Checkout and dispatch wait because their next step depends on the result. |

When to ask is decided by Ordering, Fulfilment, and Returns. Payment decides whether the request is legal for the current money state and whether it has already been applied.

## Fulfilment

| | |
|---|---|
| Responsibilities | Open warehouse work when picking may start. Pack the whole order. Run the dispatch decision: ask for capture, hold the parcel on failure, confirm handover only after capture. Record tracking, delivery, and loss. Own the return ledger, inspection, and fault decisions. Ask Payment to refund and Inventory to mark units resellable as separate commands. |
| Exclusions | The commercial cancellation gate, which stays on the order. The provider call, which stays in Payment. Available stock, which stays in Inventory. |
| Modules | Shipment and ReturnLedger. Packing a parcel does not update the ledger. Accepting a return does not update the shipment's handover. |
| Public API | Warehouse commands for pick, pack, dispatch, and inspection. Support commands to record a fault and to decide a return. Shopper return requests. |
| Integration events | `ParcelPacked`, `DispatchHeld`, `ShipmentHandedOver`, `TrackingRecorded`, `ShipmentDelivered`, `ShipmentLost`, `ReturnRequested`, `ReturnAccepted`, `ReturnRejected`, `FaultRecorded`, `RefundDue`. |
| Dependencies | Ordering for the snapshot and the gates. Payment for capture and refund. Inventory for dispatched quantity and resellable marks. The carrier, behind an adapter. |
| Operational needs | One deployment for one warehouse team. The cost is release coupling: a return-policy change ships with the warehouse service. Split Returns into its own service when that coupling is the problem. Until then, two deployments would not add a failure mode. |

## Notification

| | |
|---|---|
| Responsibilities | One tell-request per source event and kind. Email the purchaser snapshot address for the BR-25 outcomes. Email a configured support address for capture failure and for compensation that has stayed unfinished past the operational threshold. |
| Exclusions | Deciding that an order is confirmed, that a refund is allowed, or that a parcel has shipped. |
| Public API | None for shoppers. An operator may inspect a notification record. Shoppers look at the order story when email is late. |
| Integration events | Consumes the upstream events. Publishes `ShopperEmailed` and `SupportAlerted` for the story, so support can see that the tell was requested. |
| Dependencies | Events from Ordering, Payment, and Fulfilment, including Returns events published by Fulfilment. |
| Operational needs | Retry the same request. A mail outage does not become a checkout dependency. |

Shopper emails: `OrderConfirmed`, `PaymentDeclined`, `OrderCancelled`, `OrderDispatched`, `OrderDelivered`, `ReturnAccepted`, `ReturnRejected`, `PaymentRefunded`.

The support channel is OD-07. Until that is changed, the channel is email.

## How the services stay loosely coupled

- A caller sends a command or reads a published offer. It does not query another service's tables.
- Integration events carry the facts named in the ubiquitous language. They do not carry aggregates.
- Ordering does not tell Notification whether to roll back. Notification cannot roll back.
- Fulfilment does not mark stock resellable inside the same transaction as a refund. They are two commands.
- The gateway is not in the saga. A shopper calls Ordering. Ordering calls Inventory and Payment.

## What would justify a split later

| Split | Pressure that would justify it |
|---|---|
| Returns out of Fulfilment | Return policy ships on a different cadence from pick and pack, or a different team owns inspection. |
| Cart out of Ordering | Cart traffic or availability has to move independently of checkout, and the team is ready to operate another service. |
| Customer Account out of Ordering | Registration grows past a reference. Identity stays in Keycloak either way. |
| Order story out of Ordering | The projection's load disturbs checkout, and the team will keep it a reader. |
| Catalogue into Ordering | Operating six services is getting in the way of learning the saga, and the lost demonstration (offer unreadable while stock and payment are healthy) is accepted for that slice. This is a retreat, not the baseline. |
