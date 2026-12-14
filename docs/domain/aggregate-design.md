# Aggregate design

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

An aggregate is the cluster of facts that must change together to keep one business rule true. The root is the only object other contexts address. This document names candidates inside the contexts in [bounded contexts](bounded-contexts.md). It does not define classes or tables.

One checkout crosses several aggregates on purpose. Reserving every SKU, taking a card hold, and confirming an order are one business story and several consistency boundaries. The story is a process in [domain workflows](domain-workflows.md).

## Where consistency has to be strong

| Rule | Single aggregate | Why a wider transaction is the wrong tool |
|---|---|---|
| The last unit is reserved once (FS-01) | StockItem for that SKU | The competing checkout is another shopper. The other SKUs on the same order are other buckets. |
| All-or-nothing lines | Each StockItem, plus a checkout policy that releases holds already taken | A single aggregate of every SKU would serialize unrelated shoppers. |
| Snapshot never changes (BR-03) | Order | Catalogue and account stay free to change. |
| Shopper cancel versus picking (FS-10) | Order | The warehouse and the shopper would otherwise both be writers. |
| Void versus capture (BR-15, RD-12) | Payment, after the Order dispatch gate has chosen which request may run | The provider must see one of the two operations. |
| The same money result twice (FS-05) | Payment | The duplicate arrives later, often after the shopper has gone. |
| Return quantities stay inside what was delivered (RD-07) | ReturnLedger for that order | Two partial requests are the same ceiling. |
| One current list price | Product, for its SKUs | A price change must not lock the stock bucket. |
| One current shipping charge | StandardShippingCharge | It is a business-wide amount, not a field on every product. |

Eventual consistency is the accepted gap between these boundaries: the order story, email, a stock bucket learning that a SKU exists, and a return ledger learning that delivery happened. NFR-04 describes that gap and asks for one place to read the latest known facts.

## Product

| | |
|---|---|
| Context | Catalogue |
| Root | Product |
| Entities | Sku. Each SKU has an identity, a name, optional selling attributes such as size or colour, and either no price or one current list price. |
| Value objects | Money: a tax-inclusive amount and the business currency. |
| Responsibilities | Publication of the grouping and of each SKU. The current list price. The orderability answer. |
| Invariants | A SKU is orderable only when the product is published and the SKU has a current price (BR-01). A SKU has one current price. Money uses the business currency. |
| Commands | PublishProduct, PublishSku, SetSkuPrice. |
| Events | ProductPublished, SkuPublished, SkuPriceSet. |
| Consistency | One product and its SKUs change together, so a SKU cannot be published under a product that is not published. |

Other contexts store the SKU identity, not a copy of this aggregate. The order copies the name and the price into its own snapshot at confirmation. That copy is not a Product.

There is no command to withdraw the product (OD-08) and no price history beyond the current price. History that matters commercially is the order snapshot.

## StandardShippingCharge

| | |
|---|---|
| Context | Catalogue |
| Root | StandardShippingCharge. The business has one. |
| Entities | None. |
| Value objects | Money. |
| Responsibilities | The current standard shipping charge. |
| Invariants | One current tax-inclusive charge (scope in the vision). |
| Commands | SetStandardShippingCharge. |
| Events | StandardShippingChargeSet. |
| Consistency | Replacing the current charge is one change. Open carts are not updated, because they do not store the charge (RD-03). |

This root is separate from Product because the charge is per order, not per SKU.

## StockItem

| | |
|---|---|
| Context | Inventory |
| Root | StockItem, identified by SKU. |
| Entities | Reservation: checkout reference, quantity, and state held, released, or dispatched. |
| Value objects | Quantity as a whole number of units. |
| Responsibilities | Available stock for one SKU. Accepting or refusing a reservation. Release. Recording that a held quantity has left in a shipment. Increasing available stock when units are marked resellable. |
| Invariants | A reserve of quantity Q succeeds only when available stock is at least Q, and it then reduces available by Q. A release of a held reservation increases available by that quantity once. Dispatch of a held reservation does not increase available. MarkResellable increases available by the accepted quantity and does not revive a dispatched reservation. Available stock excludes reserved, dispatched-and-not-resellable, and unsellable quantity (BR-10). |
| Commands | OpenStockBucket, ReserveStock, ReleaseReservation, RecordQuantityDispatched, MarkResellable. |
| Events | StockBucketOpened, StockReserved, StockReservationRejected, ReservationReleased, ReservedQuantityDispatched, QuantityMarkedResellable. |
| Consistency | One SKU, one decision at a time. That is the FS-01 boundary. |

A checkout of several SKUs reserves several StockItems. If one rejects, the checkout policy releases the ones that held. Those releases are further commands, retried until each reservation is released. They are not one database transaction across SKUs.

OpenStockBucket creates the bucket at zero available when Catalogue publishes a SKU. No command in this model receives supplier deliveries or writes off a miscount (OD-01). A miscount discovered during picking is a cancellation that releases the reservation (FS-03), which returns the reserved quantity to available. It does not invent a general stock adjustment.

## Cart

| | |
|---|---|
| Context | Cart |
| Root | Cart |
| Entities | CartLine: SKU identity and a positive quantity. No price. |
| Value objects | Owner: a guest session or a customer reference. |
| Responsibilities | The open selection. |
| Invariants | One current cart for that owner (RD-14). Lines refer to orderable SKUs at the time they are added. Quantity is a positive whole number. The cart holds no reservation and no payment (BR-04). |
| Commands | AddSkuToCart, ChangeCartQuantity, RemoveSkuFromCart, ClearCart. |
| Events | SkuAddedToCart, CartQuantityChanged, SkuRemovedFromCart, CartCleared. |
| Consistency | The lines of one cart. Two devices editing one registered cart are two commands on this root. |

ClearCart runs when an order is confirmed (RD-08). A stock rejection or a payment attempt leaves the cart (OD-09). The guest cart ends when the session ends. The session length is OD-06 and is not an invariant of this aggregate.

The price the shopper sees is a read of Catalogue at view time. Confirmation reads Catalogue again and snapshots that read (RD-03).

## Order

| | |
|---|---|
| Context | Order |
| Root | Order. The identity is the checkout reference. |
| Entities | OrderLine: SKU identity, snapshotted name, snapshotted unit price, quantity. |
| Value objects | PurchaserSnapshot, ShipToSnapshot, Money for the shipping charge, currency, optional customer reference. |
| Responsibilities | The accepted commitment. Commercial status. The cancellation gates. The dispatch gate. Milestones for picking, dispatch, and delivery. |
| Invariants | Created only with a full set of held reservations and a successful authorization (RD-01, BR-11). The snapshot has no edit command (BR-02, BR-03). One ship-to, one currency, one shipment's worth of lines at full quantity (BR-09). Shopper CancelOrder succeeds only in Confirmed. Support CancelOrder succeeds only in Confirmed or Picking, and only when the dispatch gate is clear (BR-16, BR-17, BR-18, RD-12). StartPicking succeeds only in Confirmed. CompleteDispatch succeeds only after the dispatch gate was taken and capture has succeeded. RecordDelivery succeeds only from Dispatched. There is no path from Dispatched or Delivered to Cancelled. |
| Commands | ConfirmOrder, StartPicking, CancelOrder, BeginDispatch, AbandonDispatch, CompleteDispatch, RecordDelivery. |
| Events | OrderConfirmed, PickingStarted, OrderCancelled, OrderDispatched, OrderDelivered. |
| Consistency | One order, including the race between cancel and pick and the acceptance of dispatch. |

Commercial status values: Confirmed, Picking, Dispatched, Delivered, Cancelled.

BeginDispatch sets the dispatch gate while status stays Picking. AbandonDispatch clears the gate after capture failure, so support can cancel (RD-06). CompleteDispatch moves status to Dispatched. A crash after capture, while the dispatch decision still stands, retries CompleteDispatch. It does not cancel the order.

The order stores the checkout reference and the knowledge that each line was reserved. It does not store available quantities. It stores that payment was authorized, not the provider reference.

ConfirmOrder is the command that creates the root. The work before that command — reading prices, reserving, authorizing — is the checkout process. If that process stops, this root is not created.

## PaymentAttempt

| | |
|---|---|
| Context | Order |
| Root | PaymentAttempt. The identity is the checkout reference that failed authorization. |
| Entities | The same line snapshot as an order would have held. |
| Value objects | PurchaserSnapshot, ShipToSnapshot, shipping charge, and the definite result: declined or unavailable. |
| Responsibilities | Keep the failed attempt so support can explain it (FR-14, FR-29). |
| Invariants | Created only after a reservation was held and then released, and only for a definite authorization failure (FS-02, RD-01). It never becomes an Order. A second recording of the same checkout reference is the same attempt (RD-11). |
| Commands | RecordPaymentAttempt. |
| Events | PaymentAttemptRecorded. |
| Consistency | One attempt. |

A stock rejection does not create this root. An unknown authorization result does not create it either (RD-13). The checkout process holds that case until a definite result arrives.

## Payment

| | |
|---|---|
| Context | Payment |
| Root | Payment, identified by the order reference once authorization has succeeded. A declined provider result is stored against the checkout reference and does not open an authorized payment. |
| Entities | Refund: amount, the return or fault reference that asked for it, and the provider reference. |
| Value objects | Money, provider reference, result identity. No card number, no card token that would let CommerceFlow charge again on its own. |
| Responsibilities | Apply authorize, capture, void, and refund once each per provider result. |
| Invariants | Authorize records a hold for the stated order total. A second application of the same authorization result does not create a second hold (BR-08). Void succeeds only from an authorized, uncaptured payment (BR-15). Capture succeeds only from that same state, and a repeated capture result captures once. Capture failure leaves the payment authorized. Refund succeeds only when the payment is captured, each refund result is applied once, and the sum of refund amounts cannot exceed the captured amount. |
| Commands | AuthorizePayment, CapturePayment, VoidPayment, RefundPayment. |
| Events | PaymentAuthorized, PaymentDeclined, PaymentUnavailable, PaymentCaptured, PaymentCaptureFailed, PaymentVoided, PaymentRefunded. |
| Consistency | One payment. Void and capture are mutually exclusive commands on this root, which is what makes the in-flight race safe after the order has allowed one of them. |

Payment does not decide the commercial amount. The caller passes the snapshotted total or the refund amount. Whether a fault includes shipping is decided before RefundPayment is called (OD-05). This aggregate only refuses an amount the captured total cannot cover.

## Shipment

| | |
|---|---|
| Context | Fulfilment |
| Root | Shipment, one per order. |
| Entities | Tracking observation: what the carrier reported, and when, for progress that is neither the delivery fact nor the loss fact. |
| Value objects | The ship-to snapshot and the lines copied from the order when the shipment is opened. |
| Responsibilities | Warehouse progress and carrier progress for the single parcel. |
| Invariants | One shipment (BR-09). Every line is present at its full quantity. ConfirmHandover is recorded only after the dispatch process has a successful capture (BR-13). Capture failure records held for support and does not record handover (BR-14). A second delivery or loss report for the same fact is the same fact (RD-11). |
| Commands | OpenShipment, OpenPicking, PackParcel, MarkHeldForSupport, ConfirmHandover, RecordTracking, RecordDelivery, RecordLoss. |
| Events | ParcelPacked, DispatchHeld, ShipmentHandedOver, TrackingRecorded, ShipmentDelivered, ShipmentLost. |
| Consistency | One shipment. |

Progress values: awaiting pick, picking, packed, held for support, handed over, delivered, lost.

OpenPicking on the shipment follows PickingStarted on the order. The order is the writer that closes shopper cancellation. The shipment does not reopen it.

ConfirmHandover is the warehouse fact. Order.CompleteDispatch is the commercial milestone. The dispatch process records both, and retries until both are recorded after a successful capture. Available stock does not depend on the shipment update, because the units were already reserved. Inventory.RecordQuantityDispatched is retried so the reservation cannot later be released as if the parcel were still held.

## ReturnLedger

| | |
|---|---|
| Context | Returns |
| Root | ReturnLedger, one per delivered order. |
| Entities | ReturnRequest: lines and quantities, reason change of mind or not as described, state requested, accepted, or rejected. FaultRecord: the affected quantities, whether the goods are in hand, and whether shipping is included in the amount this fault asks to refund. |
| Value objects | Delivered quantity per line, copied when the ledger opens. Unit prices and the shipping charge copied from the order snapshot. The delivery time that opens the 30-day window. |
| Responsibilities | The ceiling on returns. Acceptance and rejection. Fault decisions. The refund amount that follows from those decisions. The request to mark specific units resellable. |
| Invariants | A request is inside 30 days of delivery (BR-19). The sum of quantities on open and accepted requests for a line cannot exceed the delivered quantity (RD-07). Accepting a change-of-mind request names a refund of the snapshotted item prices for the accepted quantity and excludes the original shipping charge (BR-20). Rejection names no change-of-mind refund and no restock (BR-24). A fault names a refund of the affected item prices and the shipping charge (BR-22), except that OD-05 is unresolved when a later fault would include shipping again. A fault with no goods to inspect names no restock (BR-23). |
| Commands | OpenReturnLedger, RequestReturn, AcceptReturn, RejectReturn, RecordFault. |
| Events | ReturnRequested, ReturnAccepted, ReturnRejected, FaultRecorded, RefundDue. |
| Consistency | One order's return ceiling, so two partial requests cannot exceed what was delivered. |

RefundDue carries the amount and the commerce reference. Payment performs the refund. QuantityMarkedResellable is an Inventory event, requested only when the warehouse marks units resellable. Accepting a resellable return does both. Recording a loss does the refund only (RD-10).

Multiple requests inside the window are the working reading RD-07. It is open as OD-10.

## Customer

| | |
|---|---|
| Context | Customer Account |
| Root | Customer |
| Entities | None in this model. |
| Value objects | The identity the shopper registered with: a name and an email are enough for the account to exist. They are not the purchaser snapshot. |
| Responsibilities | A stable customer reference. |
| Invariants | Registration does not create an order or a cart. The aggregate stores no order history. History is a query over orders stamped with this reference. |
| Commands | RegisterCustomer. |
| Events | CustomerRegistered. |
| Consistency | One customer. |

Address book, profile edits, and claiming a guest order are OD-04 and are not commands.

## Notification

| | |
|---|---|
| Context | Notification |
| Root | Notification, identified by the source event and the kind of message. |
| Entities | None. |
| Value objects | Recipient: the purchaser snapshot email, or the support role for an alert. Kind: one of the BR-25 outcomes, or a support alert. |
| Responsibilities | Remember that this outcome already produced a tell-request. |
| Invariants | One source event and one kind produce one request (so a duplicate domain event does not become a second business notification). The shopper recipient is the snapshot email. |
| Commands | EmailPurchaser, AlertSupport. |
| Events | ShopperEmailed, SupportAlerted. |
| Consistency | One notification record. |

Sending mail may be retried operationally. That retry is the same request. The channel used to alert support is OD-07.

## Checkout is a process, not an aggregate

Checkout pending, the idempotency key of a confirmation, and the list of reservations taken so far are the state of the checkout process. They exist so a crash can finish the confirmation without a second order and without a second authorization (BR-07, RD-13).

When the process finishes:

- success creates an Order
- a definite payment failure creates a PaymentAttempt
- a stock rejection creates neither, and the process keeps the rejection so the same confirmation returns it again (FS-06)

The process is specified in [domain workflows](domain-workflows.md). It is not a root that catalogue, stock, and money are folded into.

## What is deliberately not an aggregate

| Candidate that was rejected | Reason |
|---|---|
| The whole order journey as one root | Confirmation, stock, money, the parcel, and a return weeks later would be one transaction. A price change and a carrier scan would contend. |
| Order line as a root | A line's quantity and price are part of the snapshot. Cancelling one line is out of scope. All-or-nothing fulfilment means the lines are confirmed and cancelled together. |
| Reservation as a root of its own | The invariant is the available quantity of the SKU. The reservation is an entity inside that bucket so two reserves cannot both pass. |
| A shared SKU master owned by every context | Each context stores the SKU identity and the facts it owns. The order's copy of the name and price is a snapshot, not a shared entity. |
| The order story | It is a projection. If it were a root, support lookup would become a second writer of status. |
