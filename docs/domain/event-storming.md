# Event storming

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

This document storms the approved workflows in [functional requirements](../requirements/03-functional-requirements-and-workflows.md). Rules are in [business rules and failures](../requirements/04-business-rules-and-failures.md). Terms already defined stay as they are in [actors and glossary](../requirements/02-actors-and-glossary.md).

A command is a request to do something. A domain event is a business fact that has happened. A policy is a business rule that reacts to a fact and requests the next action. Aggregate names here are candidates. Their boundaries are fixed in [aggregate design](aggregate-design.md).

Phase 1 is unchanged. Where the approved text leaves a real choice, this document uses a **reading** so the story can be followed, and the choice stays open in [domain overview](domain-overview.md). A reading is not a new locked decision.

## Readings used in the storms

| ID | Reading |
|---|---|
| RD-01 | An order exists when authorization succeeds. A declined or unavailable authorization is kept as a payment attempt. A stock rejection creates neither an order nor a payment attempt. |
| RD-02 | The SKU is the identity of the current list price and of the stock bucket. Catalogue owns the price. Inventory owns the quantities. The order owns the snapshot. |
| RD-03 | The cart keeps SKU and quantity. Placement reads the current list price and the current standard shipping charge and snapshots them. The shopper confirms those amounts. |
| RD-04 | Packing is warehouse progress on the shipment. Cancellation rights change when picking starts and when capture succeeds, not at pack and not only when handover is later confirmed. |
| RD-05 | Delivered and lost are the carrier facts that change the business. Other carrier progress is tracking on the shipment. |
| RD-06 | While capture has failed, dispatch is not confirmed, so support may still cancel, void, and release under BR-18. |
| RD-07 | Return quantities for a line cannot exceed the delivered quantity. More than one return request is allowed inside the 30-day window. |
| RD-08 | The cart is cleared when an order is confirmed. A stock rejection or a payment attempt leaves the cart in place. A guest cart still ends with the shopping session. |
| RD-09 | The checkout reference is allocated when the shopper confirms. Reservations are held against it. When authorization succeeds, that reference is the order reference. |
| RD-10 | A refund and a restock are separate facts. A fault refund does not increase stock. Marking units resellable does not itself refund money. |
| RD-11 | Submitting the same confirmation, payment result, or return request again is the same business fact. |
| RD-12 | Void-and-release cancellation stops when capture succeeds. If the parcel must then stay in the building, support records a fault after capture: refund the captured amount and restock only by marking units resellable. |
| RD-13 | A definite decline and a definite provider failure follow FS-02. An authorization with no result yet stays a pending checkout: the reservation remains held, a second authorization is not started, and the shopper is told the result is still unknown. |
| RD-14 | There is one current cart per guest session and one current cart per registered customer. |

Wishlist, reviews, coupons, exchanges, promotions, and any price other than the list price stay out of scope.

The RD-04 sentence was aligned on 2026-12-15 with [domain overview](domain-overview.md) and with the policies in Cycle C of this document. Void-style cancellation closes when capture succeeds. Handover confirmation is later. OD-11 stays open.

## Cycle A — Offer and selection

Sources: W-01, W-02, FR-01 through FR-06, BR-01 through BR-05, D-06.

CommerceFlow offers physical SKUs at a tax-inclusive list price and one standard shipping charge. A shopper builds a selection. Nothing in this cycle reserves stock or takes payment.

```mermaid
flowchart LR
  merchandiser[Merchandiser] -->|PublishProduct| product[Product]
  merchandiser -->|PublishSku| product
  merchandiser -->|SetSkuPrice| product
  merchandiser -->|SetStandardShippingCharge| shippingCharge[StandardShippingCharge]
  shopper[Shopper] -->|AddOrChangeSku| cart[Cart]
  cart -->|current price and orderability| product
  account[CustomerAccount] -->|owns persistent cart| cart
```

### Commands and events

| Actor | Command | Success event | Failure |
|---|---|---|---|
| Merchandiser | PublishProduct | ProductPublished | — |
| Merchandiser | PublishSku | SkuPublished | The product is unpublished, so the SKU is not offered. |
| Merchandiser | SetSkuPrice | SkuPriceSet | A price is tax-inclusive and uses the business currency. |
| Merchandiser | SetStandardShippingCharge | StandardShippingChargeSet | The charge is a single tax-inclusive amount for an order. |
| Shopper | AddSkuToCart | SkuAddedToCart | The SKU is not orderable (BR-01). |
| Shopper | ChangeCartQuantity | CartQuantityChanged | Quantity must be a positive whole number. |
| Shopper | RemoveSkuFromCart | SkuRemovedFromCart | — |
| Shopper | ClearCart | CartCleared | — |
| Shopper | Register | CustomerRegistered | The account scope beyond a cart and later order history is OD-04. |

### Policies

- When a product is published and a SKU under it has a current price, the SKU is orderable (BR-01).
- When a merchandiser sets a new list price or a new shipping charge, open carts and later checkouts see the new amount. Placed orders keep their snapshot (BR-03, RD-03).
- When a shopper changes a cart, stock and payment stay as they were (BR-04).
- When a guest session ends, the guest cart ends (BR-05). No business duration is defined (OD-06).
- When a registered customer has a cart, it remains until a confirmed order clears it or the shopper clears it (BR-05, RD-08).

### State

- A product moves from unpublished to published. This model has no approved command to withdraw it (OD-08).
- A SKU has no current price, then has a current list price. The price is one amount at a time.
- The business has one current standard shipping charge.
- A cart is an open selection of SKU quantities. It has no reservation and no payment.

### Read models

- The shopper browses published products, their SKUs, the current tax-inclusive price, and can see the current shipping charge before confirming.
- The cart shows its lines with the current list price so the shopper knows what placement will snapshot.

### Account scope in this cycle

A registered customer is a shopper with an account, one persistent cart, and, after later cycles, a history of orders placed while registered. Guest checkout does not require an account (D-03). This model does not include an address book, a profile beyond the identity that owns the cart, or a later claim of a guest order (OD-04).

### Business exceptions

- The shopper adds a SKU that is unpublished or has no price. The cart rejects the line.
- The merchandiser changes a price while the cart is open. The cart shows the new price. Nothing is reserved, so no shopper holds the old price.
- Two devices add to the same registered cart. The cart is one selection; the last accepted quantity change for a SKU is the selection that placement will confirm.

## Cycle B — Commitment

Sources: W-03, W-04, FR-07 through FR-15, BR-06 through BR-12, BR-26, BR-27, FS-01, FS-02, FS-05, FS-06, AC-01 through AC-04, NFR-02, NFR-06.

The shopper confirms a cart, a purchaser name, a purchaser email, and one ship-to address. CommerceFlow reserves every line or stops. It authorizes only after every line is held. Success creates one order. A definite payment failure keeps a payment attempt and releases the stock.

```mermaid
flowchart TD
  confirm[ConfirmCheckout] --> reserve[ReserveEveryLine]
  reserve -->|any line short| rejected[CheckoutRejected]
  reserve -->|all lines held| authorize[AuthorizePayment]
  authorize -->|authorized| confirmed[OrderConfirmed]
  authorize -->|declined or unavailable| attempt[PaymentAttemptRecorded]
  attempt --> released[ReservationReleased]
  authorize -->|no result yet| pending[CheckoutPending]
```

### Commands and events

| Actor | Command | Success event | Failure |
|---|---|---|---|
| Shopper | ConfirmCheckout | CheckoutSubmitted | The cart is empty, the ship-to is missing, or the purchaser name or email is missing. |
| Order policy | ReserveStock, per line | StockReserved | StockReservationRejected for that SKU. |
| Order policy | ReleaseReservation | ReservationReleased | Repeated release of the same reservation is the same release (RD-11). |
| Payment | AuthorizePayment | PaymentAuthorized | PaymentDeclined, or PaymentUnavailable. |
| Order | ConfirmOrder | OrderConfirmed | — |
| Order | RecordPaymentAttempt | PaymentAttemptRecorded | — |
| Shopper | Clear or retry | a new ConfirmCheckout | The same confirmation key returns the original outcome (FS-06). |

### Policies

- When the shopper confirms, allocate one checkout reference (RD-09) and read the current orderable SKUs, list prices, and standard shipping charge. Snapshot SKU name, unit price, quantity, currency, shipping charge, purchaser name, purchaser email, and ship-to address (BR-02).
- When any line cannot be reserved, release every line already held for this checkout, tell the shopper which SKU is unavailable, and do not authorize (FR-10, BR-06, BR-11).
- When every line is reserved, authorize the order total: the sum of snapshotted line totals plus the snapshotted shipping charge (BR-27).
- When authorization succeeds, the checkout reference becomes an order, the reservation stays, and the cart is cleared (FR-13, RD-08).
- When authorization is declined or the provider is definitely unavailable, release the reservation, record a payment attempt with the snapshot, leave no order, and tell the shopper they can retry (FR-14, FS-02, RD-01).
- When the same confirmation is submitted again, return the same outcome and do not create a second order or a second reservation (BR-07, FS-06).
- When the same provider result is applied again, money moves once (BR-08, FS-05).
- When no authorization result has arrived, keep the checkout pending and the reservation held. Do not start a second authorization for that confirmation (RD-13, NFR-06).

### State

- **Checkout pending.** Reservation held or being decided. No order. The shopper is told the result is not final.
- **Checkout rejected.** One or more SKUs were short. No reservation remains. No payment was attempted. The shopper is told the unavailable SKU.
- **Payment attempt.** Reservation was held and then released. The attempt keeps the snapshot and the payment result so support can explain it (FR-29). It is not an order.
- **Order confirmed.** Authorization is held. Every line is reserved for its full quantity. The snapshot is fixed.

### Read models

- The shopper sees a definite result: confirmed, rejected for a named SKU, payment failed and retryable, or still pending.
- Support can open a payment attempt that never became an order (FR-29, NFR-08).

### External system

The payment provider authorizes. CommerceFlow stores the provider result and the provider reference. It stores no card number (BR-26).

### Business exceptions

| Situation | Outcome |
|---|---|
| FS-01 Two checkouts want the last unit | One StockReserved. The other is CheckoutRejected for that SKU. The winner's reservation is unchanged. No authorization runs for the loser. |
| FS-02 Decline or provider unavailable | Payment attempt, reservation released, no order, shopper may retry with a new confirmation. |
| FS-06 The same confirmation arrives twice | One outcome. |
| FS-05 The same authorization result arrives twice | One authorization record. |
| Catalogue has no price at the moment of confirm | The SKU is not orderable. The checkout is rejected before reservation (BR-01). |
| The first line reserves and a later line is short | The first reservation is released before the shopper is answered. |
| Authorization result is unknown | Checkout stays pending under the checkout reference (RD-13). |

### Stock intake

Reservation, release, dispatch, and resellable return are the stock movements this model defines. How units first become available, and how a miscount is corrected outside cancellation, is OD-01. A published SKU can have a stock bucket of zero. Zero available rejects placement.

### Concurrency

The stock bucket for one SKU accepts one reservation decision at a time, which is what makes FS-01 true. All-or-nothing across SKUs is a checkout policy: reserve each bucket, and release the holds already taken if any bucket refuses. That policy is wider than one stock bucket.

## Cycle C — Fulfilment through delivery

Sources: W-05 through W-08, FR-16 through FR-23, BR-09, BR-13 through BR-18, BR-22 where capture has already succeeded, FS-03, FS-04, FS-09, FS-10, AC-05 through AC-08.

A confirmed order is picked as a whole, packed for the snapshotted ship-to, and dispatched by capturing payment and then confirming the carrier handover. The shopper is told it has shipped only after that confirmation.

```mermaid
flowchart TD
  confirmed[OrderConfirmed] -->|StartPicking| picking[Picking]
  picking -->|shopper cancel| stillPicking[StaysInFulfilment]
  confirmed -->|shopper or support cancel| voided[VoidAndRelease]
  picking -->|support cancel| voided
  picking -->|PackParcel| packed[Packed]
  packed -->|Dispatch| capture[CapturePayment]
  capture -->|failed| held[HeldForSupport]
  held -->|support cancel| voided
  capture -->|captured| handover[HandoverConfirmed]
  handover --> dispatched[OrderDispatched]
  dispatched --> delivered[OrderDelivered]
```

### Commands and events

| Actor | Command | Success event | Failure |
|---|---|---|---|
| Warehouse operator | StartPicking | PickingStarted | The order is not confirmed, or the shopper cancellation already won the race. |
| Warehouse operator | PackParcel | ParcelPacked | The pick cannot be completed (damage or miscount): support or the warehouse cancels (FS-03). |
| Warehouse operator | DispatchShipment | DispatchRequested | A shopper cancellation is no longer the path. Support cancellation is refused once capture has succeeded (RD-12). |
| Payment | CapturePayment | PaymentCaptured | PaymentCaptureFailed. |
| Warehouse operator | ConfirmHandover | ShipmentHandedOver, OrderDispatched | Handover is recorded only after PaymentCaptured (BR-13). |
| Shopper | CancelOrder | OrderCancelled | Picking has started (FR-22, FS-10). |
| Customer support | CancelOrder | OrderCancelled | Dispatch has been confirmed, or capture has already succeeded (RD-12). |
| Payment | VoidPayment | PaymentVoided | The payment is already captured (BR-15). |
| Inventory | ReleaseReservation | ReservationReleased | — |
| Carrier | RecordTracking | TrackingRecorded | Tracking does not change payment or stock (RD-05). |
| Carrier | RecordDelivery | ShipmentDelivered, OrderDelivered | — |
| Carrier | RecordLoss | ShipmentLost | Loss is a fault path in Cycle D. |

### Policies

- When picking starts, the shopper can no longer cancel (BR-17). Support can cancel until the void path closes (BR-18, RD-12).
- When the operator packs, the shipment records packed. Commercial cancellation rights do not change at pack (RD-04).
- When dispatch is requested, set a dispatch gate on the order so a new cancellation waits until capture returns.
- When capture succeeds, void-style cancellation is finished. Confirm the handover, mark the reserved quantity as dispatched, move the order to dispatched, and email the shopper (FR-18, BR-13).
- When capture fails, leave the parcel in the warehouse, raise a support alert, do not email the shopper that the order has shipped, and clear the dispatch gate so support can still cancel (FR-19, FS-04, RD-06).
- When cancellation is accepted, the order is cancelled, the purchaser is emailed (BR-25), and the saga voids the authorization and releases every reservation until both are recorded (BR-16, BR-18). There is no refund on this path (W-07).
- When the same capture result arrives twice, capture once (BR-08).
- When the carrier confirms delivery, the order is delivered, the shopper is emailed, and the 30-day return window starts (W-08).
- When a later step fails, the confirmed order remains on record (FS-09, NFR-01).

### State

Commercial status on the order:

| Status | Shopper may cancel | Support may void-cancel | Money | Stock |
|---|---|---|---|---|
| Confirmed | Yes | Yes | Authorization held | Reserved |
| Picking | No | Yes, until capture succeeds | Authorization held | Reserved |
| Dispatched | No | No | Captured | In the shipment |
| Delivered | No | No | Captured | In the shipment |
| Cancelled | No | No | Voided | Released |

Shipment progress, recorded beside that status: awaiting pick, picking, packed, held for support, handed over, delivered, lost.

Packed is warehouse progress during picking (RD-04, G10). Held for support is the capture-failure outcome (FS-04).

### The capture and cancel race

Support cancellation and dispatch can be requested together while the order is in picking.

The order accepts one of those commands first.

- Cancellation accepted first. Capture is not requested. The saga voids and releases.
- Dispatch accepted first. Capture runs. A cancellation command waits.
- Capture fails. The dispatch gate clears. Support may cancel and void (RD-06). Another capture attempt is OD-02.
- Capture succeeds. The handover proceeds because the dispatch decision stands. A crash after capture retries the handover. It does not become a refund by itself.
- Capture succeeds and the business then decides the goods will not be supplied. That is a fault after capture (BR-22), handled in Cycle D: refund, and restock only when the warehouse marks the units resellable (RD-10, RD-12).

This is the boundary between BR-15 (a void applies only before capture) and BR-18 (support may cancel until dispatch). RD-12 is the reading that keeps both rules true. It is open for correction (OD-11).

### Authorization lifetime

No approved rule expires an authorization because picking is slow (OD-03). The hold remains until void, capture, or a later decision.

### Read models

- The warehouse sees orders cleared to pick, the snapshotted lines, and the snapshotted ship-to.
- The shopper sees confirmed, in fulfilment, dispatched, or delivered, and tracking notes that do not pretend the parcel has shipped early.
- Support sees the commercial status, the payment result, and the shipment progress, including held for support (FR-29).

### External system

The carrier accepts one parcel for the order and reports progress, delivery, and loss (D-05, one shipment).

### Business exceptions

| Situation | Outcome |
|---|---|
| FS-03 Damage or miscount during the pick | Support or the warehouse cancels before dispatch. Void and release. |
| FS-04 Capture fails | Held for support. No shipped email. Reservation remains. Authorization remains, so a void is still possible. |
| FS-10 Shopper cancels after picking starts | The order stays in fulfilment. The authorization stays until dispatch or a support cancellation. |
| FS-09 A later step fails | The order remains. Support can still explain it. |
| FS-05 Duplicate capture result | One capture. |
| Shopper cancels before picking | Void and release. Email. |
| Carrier reports an in-transit scan | TrackingRecorded only (RD-05). |

## Cycle D — After-sales, notification, and the order story

Sources: W-09, W-10, W-11, FR-11, FR-24 through FR-29, BR-19 through BR-27, FS-07, FS-08, AC-09 through AC-12.

After delivery, the shopper may return delivered quantity inside 30 days. After dispatch, support may record that CommerceFlow is at fault. Email follows the outcomes in BR-25. Support and the shopper read one story.

```mermaid
flowchart TD
  delivered[OrderDelivered] --> request[ReturnRequested]
  request -->|accepted resellable| restock[QuantityMarkedResellable]
  restock --> mindRefund[ChangeOfMindRefund]
  request -->|rejected| stays[OrderStaysDelivered]
  dispatched[OrderDispatched] --> fault[FaultRecorded]
  fault --> faultRefund[FaultRefund]
  faultRefund --> stockUnchanged[StockUnchangedUnlessMarkedResellable]
```

### Commands and events

| Actor | Command | Success event | Failure |
|---|---|---|---|
| Shopper | RequestReturn | ReturnRequested | Outside 30 days of delivery, or the quantity is above the delivered quantity still returnable (BR-19, RD-07). |
| Warehouse operator | AcceptReturn | ReturnAccepted | — |
| Warehouse operator | RejectReturn | ReturnRejected | — |
| Warehouse operator | MarkResellable | QuantityMarkedResellable | Rejected goods are not marked resellable (BR-24). |
| Customer support | RecordFault | FaultRecorded | Used for loss, damage in transit, not as described when support takes the fault path, and unable to supply after capture. |
| Payment | RefundPayment | PaymentRefunded | A refund applies only to captured money, and the same result refunds once (BR-08, BR-15). |
| Notification | EmailPurchaser | ShopperEmailed | The recipient is the purchaser snapshot email. |
| Notification | AlertSupport | SupportAlerted | Channel is OD-07. |
| Shopper or support | LookUpOrder | — | Guest lookup requires the purchaser email and the order reference. |

### Policies

- When delivery is recorded, the return window opens for 30 days and the delivered quantity of each line is the ceiling for returns (BR-19).
- When the shopper requests a change-of-mind return, wait until the warehouse accepts the goods before refunding (BR-21).
- When those goods are accepted as resellable, increase available stock by that quantity and refund the snapshotted item prices for that quantity. The original shipping charge stays with CommerceFlow. The shopper pays return shipping, which is outside CommerceFlow's charges (BR-20, FR-25, FR-26).
- When change-of-mind goods are rejected as unsellable, leave stock unchanged, do not issue a change-of-mind refund, and leave the order delivered (BR-24, FS-08).
- When CommerceFlow is at fault, refund the affected item prices and the shipping charge (BR-22). If there are no goods to inspect, support refunds without a resellable return and stock does not increase (BR-23, FS-07).
- When goods are in the building after a successful capture and will not be supplied, record the fault, refund, and increase stock only if the warehouse marks those units resellable (BR-22, BR-24, RD-10).
- When a return is accepted or rejected, or a refund completes, email the purchaser (BR-25).
- Repeating the same return submission or the same refund result does not create a second return or a second movement of money (RD-11, BR-08).

### How much shipping a fault refunds

BR-22 refunds "the shipping charge" with the affected items. It does not say what a second fault, or a fault for part of the quantity, does with shipping. Until that is decided (OD-05), the model records the item amount and whether the policy asks to include shipping, and Payment refuses a refund above the captured total. The documents do not pretend a pro-rata shipping rule exists.

### State

- A return request is requested, then accepted or rejected.
- A fault record is recorded, then the refund completes or is still outstanding.
- The order stays delivered when a return is rejected (FR-25).
- Loss moves shipment progress to lost. The commercial order remains on record. Stock does not increase (FS-07).

### Notification policy

Email the purchaser snapshot when the order is confirmed, payment is declined, the order is cancelled, it is dispatched, it is delivered, a return is accepted or rejected, and a refund is completed (BR-25).

A support alert is a separate outcome for capture failure (FR-19) and for a checkout or compensation that support must see. It is not a shopper email.

The same source event produces one email request. A later operational retry of sending is still that one request.

### The order story

Support and the shopper see one story (FR-29, NFR-04, AC-12):

- commercial status
- payment result
- reservation or stock outcome
- shipment progress
- return and refund outcome, when any

Guest lookup uses purchaser email plus order reference (FR-11). A registered customer also sees orders placed on that account. A payment attempt is part of the story and is labeled as an attempt, not as a confirmed order.

The story is assembled from the contexts that own the facts. It may lag a fact that has just happened. Each part names its source so support can still answer from the latest known fact (NFR-01, NFR-08).

### Business exceptions

| Situation | Outcome |
|---|---|
| FS-07 Lost after dispatch | Fault refund of affected items and shipping. Stock unchanged. |
| FS-08 Unsellable return | Stock unchanged. No change-of-mind refund. Order stays delivered. Support may still record a fault refund. |
| Return of 1 of 3, accepted | Refund 1 at the snapshotted unit price. Shipping stays. Available stock increases by 1. |
| Fault for goods still in the building | Refund. Available stock increases only when marked resellable. |
| Second submission of the same return | The same return. |
| Request after 30 days | Refused. |

## Concurrency, duplicates, and time

| Case | Where it is decided | Business result |
|---|---|---|
| Two shoppers, one unit | One stock bucket | One reservation (FS-01). |
| Same confirmation twice | Checkout reference | One order (FS-06). |
| Same payment result twice | Payment record | Money moves once (FS-05). |
| Shopper cancel and start picking | The order, one writer | One of the two commands wins (FS-10, BR-16). |
| Support cancel and capture | The order's dispatch gate, then the payment record | Void only if capture has not succeeded (RD-12). |
| Two partial returns | One return ledger per order | Quantities stay within what was delivered (RD-07). |
| Price change during an open cart | Catalogue, then snapshot at confirm | The order stores the price at confirm (BR-02, BR-03). |
| Return window | Delivery time plus 30 days | Requests outside the window are refused (BR-19). |
| Guest cart | Session | Ends with the session. No duration is specified. |
| Authorization age | — | No expiry is specified (OD-03). |

## Event index

| Event | Cycle | What became true |
|---|---|---|
| ProductPublished, SkuPublished, SkuPriceSet, StandardShippingChargeSet | A | What CommerceFlow offers, and at what list price. |
| SkuAddedToCart, CartQuantityChanged, SkuRemovedFromCart, CartCleared, CustomerRegistered | A | The selection or the account changed. Stock and money did not. |
| StockReserved, StockReservationRejected, ReservationReleased | B, C | A quantity is held, refused, or returned to available. |
| PaymentAuthorized, PaymentDeclined, PaymentUnavailable | B | The provider gave a definite authorization result. |
| OrderConfirmed, PaymentAttemptRecorded | B | A commitment exists, or only a failed attempt exists. |
| PickingStarted, ParcelPacked | C | Warehouse work began or the parcel is packed. |
| PaymentCaptured, PaymentCaptureFailed, PaymentVoided | C | Money was captured, capture failed, or the hold was voided. |
| ShipmentHandedOver, OrderDispatched, TrackingRecorded, ShipmentDelivered, OrderDelivered, ShipmentLost | C, D | The parcel's progress. |
| OrderCancelled | C | The commitment ended before void-style cancellation closed. |
| ReturnRequested, ReturnAccepted, ReturnRejected, QuantityMarkedResellable | D | A return was judged, and stock increased only when marked resellable. |
| FaultRecorded, PaymentRefunded | D | CommerceFlow owed captured money back, and the refund was recorded. |
| ShopperEmailed, SupportAlerted | D | The purchaser or support was told. |
