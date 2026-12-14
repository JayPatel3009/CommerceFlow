# Domain workflows

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

These are the business processes that cross the contexts in [bounded contexts](bounded-contexts.md). A **saga** here means the business coordination of those contexts: the steps, the outcome that counts as success, and the compensation when a step refuses. It is not an implementation, a library, or a database design.

Orchestration fits where the next step depends on a refusal, and where a specific compensation must run. That is checkout, dispatch, and cancellation. Choreography fits where a fact is announced and consumers react without a new business decision. That is email and the order story. Returns sit in between: a human inspection can take days, and the refund rule still needs one coordinator so money is not returned before the rule allows it.

Readings RD-01 through RD-14 and the open decisions are listed in [domain overview](domain-overview.md).

## Checkout

Participants: Cart, Catalogue, Inventory, Payment, Order, Notification.

The shopper confirms one cart. The saga owns the checkout reference until it has produced an order, a payment attempt, or a stock rejection.

```mermaid
sequenceDiagram
  participant Shopper
  participant Order
  participant Catalogue
  participant Inventory
  participant Payment
  Shopper->>Order: ConfirmCheckout
  Order->>Catalogue: ReadOffer
  Catalogue-->>Order: PricesAndOrderability
  Order->>Inventory: ReserveStock
  Inventory-->>Order: StockReserved
  Order->>Payment: AuthorizePayment
  Payment-->>Order: PaymentAuthorized
  Order-->>Shopper: OrderConfirmed
```

### Steps

1. Accept ConfirmCheckout only for a new confirmation key, or return the outcome already stored for that key (BR-07, FS-06).
2. Read the cart lines. An empty selection stops here.
3. Read Catalogue. A SKU that is not orderable stops here, before any reservation (BR-01).
4. Snapshot name, unit price, quantity, currency, shipping charge, purchaser, and ship-to from that read (BR-02).
5. Reserve every line for its full quantity.
6. If any line is refused, release every hold already taken for this checkout reference, tell the shopper the unavailable SKU, and stop. Do not authorize (FR-10, FS-01).
7. Authorize the order total.
8. On authorization, create the Order, clear the cart (RD-08), and email the purchaser.
9. On a definite decline or a definite unavailable result, release every hold, record the PaymentAttempt, leave the cart, and email the purchaser that payment was declined (FS-02).
10. If no authorization result arrives, stay pending (RD-13).

### Success

One order, every line reserved, payment authorized, one email request, one cart cleared.

### Failure and compensation

| Failure | Compensation | Shopper hears |
|---|---|---|
| SKU not orderable, or cart empty | None. No hold was taken. | The checkout is refused. |
| One or more lines short | Release holds already taken. | The unavailable SKU. No order. |
| Definite payment failure | Release every hold. Record the attempt. | They can retry. |
| No payment result | None yet. The hold stays with the checkout reference. | The result is not known yet. |
| Crash after reserve and before a definite result | Resume the same checkout. Do not reserve again. Do not authorize again if a request was already sent. | Pending, until the result exists. |
| Crash after authorization and before the Order exists | Create the Order from the stored authorization. Do not authorize again. | Confirmed, once the resume finishes. |

### Timeout and retry

A repeated confirmation key is not a retry. A shopper retry after a definite failure is a new confirmation key and a new checkout reference.

Reconcile an unknown authorization with the provider before choosing FS-02. Treating "no answer" as "unavailable" would release the stock and then lose a late approval, or approve twice. RD-13 is the working rule (OD-12).

There is no second saga for the same confirmation.

### Consistency

Strong inside each StockItem and inside the eventual Payment and Order roots. The saga itself is the consistency of the sequence. A hold without an order is allowed only while the checkout reference still owns it.

### Why a saga

The policy "release everything if any line or the payment fails, and never authorize early" is one policy with compensations. Choreography would leave each context to guess whether it should release. One coordinator keeps BR-11 and FS-01 intact.

## Dispatch

Participants: Order, Fulfilment, Payment, Inventory, Notification.

The warehouse has packed the order and asks to dispatch. Capture and handover are one business decision with a durable gate.

Fulfilment coordinates dispatch because the parcel and the handover are there. Order only grants or refuses the gate, so a cancellation and a capture cannot both win.

```mermaid
sequenceDiagram
  participant Warehouse
  participant Fulfilment
  participant Order
  participant Payment
  participant Inventory
  Warehouse->>Fulfilment: DispatchShipment
  Fulfilment->>Order: BeginDispatch
  Order-->>Fulfilment: DispatchAllowed
  Fulfilment->>Payment: CapturePayment
  Payment-->>Fulfilment: PaymentCaptured
  Fulfilment->>Order: CompleteDispatch
  Fulfilment->>Inventory: RecordQuantityDispatched
  Fulfilment-->>Warehouse: OrderDispatched
```

### Steps

1. The warehouse asks Fulfilment to dispatch. Fulfilment calls Order.BeginDispatch while the order is Picking and the gate is free. If a cancellation won first, dispatch does not start.
2. Fulfilment asks Payment to capture the authorized amount.
3. On capture failure, Fulfilment marks the shipment held for support, asks Order to AbandonDispatch, alerts support, and does not email the shopper about shipping (FS-04, RD-06).
4. On capture success, Fulfilment confirms handover, asks Order to complete the commercial dispatch, asks Inventory to mark the reserved quantity dispatched, and the dispatched email follows OrderDispatched.
5. If the process is interrupted after capture success and the dispatch decision still stands, Fulfilment resumes at handover. It does not capture again and does not refund because of the interruption.

### Success

Payment captured, handover confirmed, commercial status dispatched, reservations marked dispatched, one dispatched email.

### Failure and compensation

| Failure | What the business does |
|---|---|
| Capture fails | No compensation of money, because the hold is still an authorization. Support may cancel and void (RD-06). Another capture attempt is OD-02. The saga stops in held for support. |
| Capture succeeds and the business will not hand over the parcel | This is not a crash. Record a fault after capture (BR-22, RD-12). Refund. Restock only if the warehouse marks the units resellable. |
| Inventory update fails after handover | Retry RecordQuantityDispatched. Do not void. Available stock is already reduced. |
| The same capture result arrives again | PaymentCaptured once (FS-05). |

### Timeout and retry

Capture has the same unknown-result problem as authorization. An unknown capture result is reconciled before a second capture and before a void. The dispatch gate stays held while the result is unknown, so support cancellation waits. That wait is what keeps void and capture from both succeeding.

No authorization expiry cancels this flow (OD-03).

### Consistency

The order gate and the payment root are the strong points. Handover, the commercial milestone, and the inventory label are retried to completion after capture. They may appear in the order story at different times (NFR-04).

### Why a saga

Handover is illegal without capture, and a failed capture has a different business ending from a successful one. Fulfilment owns that branch. Order owns the gate. Notification and the projection only listen.

## Cancellation

Participants: Order, Payment, Inventory, Notification.

```mermaid
sequenceDiagram
  participant Actor as ShopperOrSupport
  participant Order
  participant Payment
  participant Inventory
  Actor->>Order: CancelOrder
  Order->>Payment: VoidPayment
  Payment-->>Order: PaymentVoided
  Order->>Inventory: ReleaseReservation
  Order-->>Actor: OrderCancelled
```

### Steps

1. The shopper may cancel only while the order is Confirmed. Support may cancel while the order is Confirmed or Picking and the dispatch gate is clear (BR-16, BR-17, BR-18, FS-10).
2. The order moves to Cancelled when that command is accepted. From then on the commitment has ended.
3. Void the authorization.
4. Release every reservation.
5. Email the purchaser when the cancellation is recorded.

### Success

Commercial status cancelled, authorization voided, reservations released, one email. No refund (W-07).

### Failure and compensation

There is nothing to undo in the business sense once cancellation is accepted. Void and release are the completion of the cancellation, not optional side effects.

| Gap | Retry |
|---|---|
| Void has no result yet | Reconcile. Do not refund. Do not release in a way that forgets the money. Release may proceed because the order is already cancelled and will not dispatch. The story shows the void as unfinished until it is recorded. |
| Release has no result yet | Retry ReleaseReservation for each line. |
| Void is refused because capture already happened | The cancel command should have been refused by the gate (RD-12). If this still occurs, stop and let support see it. Do not also refund inside the cancel saga. The fault path is the refund path. |

### Why a saga

Two other contexts must finish the cancellation, and a crash between them is the normal failure. The shopper-facing commitment ends at the order. The saga finishes the money and the stock. NFR-07 is met when both have an owner: the cancellation saga owns them until they are recorded.

## Delivery

Participants: Fulfilment, Order, Returns, Notification. The carrier is external.

1. A tracking observation records progress and changes nothing else (RD-05).
2. Delivery records ShipmentDelivered, then OrderDelivered, opens the return ledger with the delivered quantities and the 30-day window, and emails the purchaser.
3. A repeated delivery confirmation is the same delivery.

Success is the order delivered, the window open, and one email.

If the order milestone or the ledger lags, the shipment delivery is still the source fact. The others retry. The shopper email follows OrderDelivered so the email is not sent before the commercial status exists. If that email is late, the story can still show delivered.

This is a short saga because three contexts must acknowledge one carrier fact. The branch is only success or retry. Loss does not travel this path.

## Loss and fault after dispatch

Participants: Fulfilment or Support, Returns, Payment, Inventory, Notification.

### Carrier loss

1. Fulfilment records ShipmentLost.
2. Support, or the policy that a loss is always CommerceFlow's fault, records a fault with no goods to inspect (FS-07, BR-23).
3. Refund the affected item prices and the shipping charge.
4. Do not mark stock resellable.
5. Email the purchaser when the refund completes.

The approved model lets support record the fault (FR-27). The workflow does not auto-refund on a carrier message until that command exists. A carrier loss that support has not yet recorded stays visible on the shipment. That keeps a false loss report from moving money with no person accountable. This is a reading of "support refunds" in FS-07.

### Cannot supply after capture

1. Capture has succeeded and the parcel is still in the building.
2. Support records a fault (BR-22, RD-12).
3. Refund items and shipping.
4. The warehouse marks units resellable only when they can be sold (BR-24). The refund does not wait for that mark (RD-10).

### Why a saga

The refund must happen once, and the restock must not be implied by the refund. A coordinator issues the two commands and does not treat one as compensation for the other.

## Return after delivery

Participants: Returns, Inventory, Payment, Notification. The shopper and the warehouse operator are the actors.

```mermaid
sequenceDiagram
  participant Shopper
  participant Returns
  participant Warehouse
  participant Inventory
  participant Payment
  Shopper->>Returns: RequestReturn
  Warehouse->>Returns: AcceptReturn
  Returns->>Inventory: MarkResellable
  Returns->>Payment: RefundPayment
```

### Steps

1. RequestReturn inside the window, within the remaining delivered quantity (BR-19, RD-07).
2. The warehouse later accepts as resellable or rejects as unsellable. There is no inspection time limit in the model (OD-13).
3. Change of mind, accepted: mark resellable, refund the item prices for that quantity, leave the shipping charge, email acceptance and email again when the refund completes (BR-20, BR-21).
4. Change of mind, rejected: no refund, no restock, the order stays delivered, email the rejection (FS-08).
5. Not as described, or a support fault on those goods: the fault refund rules apply. Restock only if the goods were marked resellable. A rejected inspection can still be a fault refund (BR-24).

### Success

The request has a terminal inspection, the refund has been recorded when the rule requires one, available stock has increased when the units were marked resellable, and the emails in BR-25 have been requested.

### Failure and compensation

A return is not compensated by cancelling the order. The order stays delivered.

| Gap | Behaviour |
|---|---|
| The same request submitted twice | The same return (RD-11). |
| Refund retry | The same return or fault reference, so money moves once. |
| Restock retry | The same inspection, so available stock increases once. |
| Refund fails and restock succeeded | The story shows the refund outstanding. The units stay available. Support can see the gap. |
| Shipping on a second partial fault | Unresolved (OD-05). The saga must not invent a split of the shipping charge. |

### Timeout

The only approved clock is 30 days from delivery for the request. Warehouse inspection has no approved deadline. A request still open is visible on the order story.

### Why a saga

Days can pass between the request and the inspection, and the refund depends on the reason and the inspection. That is orchestration with a human step, not a chain of immediate events. Email remains choreography on the resulting events.

## How the failure scenarios sit on these workflows

| Scenario | Workflow | Ending |
|---|---|---|
| FS-01 Last unit | Checkout | One reservation. The other checkout is rejected before authorization. |
| FS-02 Payment declined or unavailable | Checkout | Payment attempt. Holds released. No order. |
| FS-03 Cannot pick | Cancellation | Void and release before dispatch. |
| FS-04 Capture fails | Dispatch | Held for support. No shipped email. |
| FS-05 Duplicate payment result | Whichever saga received it | Money moves once. |
| FS-06 Duplicate confirmation | Checkout | The first outcome. |
| FS-07 Lost after dispatch | Fault | Refund items and shipping. Stock unchanged. |
| FS-08 Unsellable return | Return | No change-of-mind refund. Stock unchanged. Order delivered. |
| FS-09 Later step fails | Any saga after confirmation | The order remains. The story stays readable. |
| FS-10 Shopper cancels after picking | Cancellation | Refused. The order stays in fulfilment. |

## What is not a saga

| Work | Why |
|---|---|
| Browsing the catalogue | One context answers a read. |
| Editing a cart | One aggregate. No compensation. |
| Recording a tracking scan | One shipment. No downstream business decision. |
| Sending email | A consumer. Failure does not compensate the sale. |
| Assembling the order story | A projection. It must not start compensations of its own. |

## Sagas this model refuses

- A saga that captures at checkout and refunds on every early cancel. That is the payment policy Phase 1 rejected.
- A saga that reserves stock when a SKU is added to the cart. The cart is not a commitment.
- A saga that ships part of the order and backorders the rest. Partial shipment is out of scope.
- A saga that exchanges goods for goods. The after-sales path refunds money and, separately, restocks when the units are resellable.
