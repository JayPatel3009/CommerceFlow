# Distributed workflows

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

The business steps are the workflows in [domain workflows](../domain/domain-workflows.md). This document places each saga in a service and names the local transactions. A saga here is process state in the service that already owns the decision. It is not a seventh product and it is not a distributed transaction.

Why there is no two-phase commit across services: a shared commit would couple stock contention to the card provider and would hide the compensation the business rules describe. Each service commits its own fact. The saga remembers what has been done and what must still be done, and it resumes without doing the money or the stock movement twice.

## Where process state lives

| Process | Host | Why this host |
|---|---|---|
| Checkout | Ordering, Order module | The policy "reserve all, then authorize, release if either fails" is one policy. |
| Cancellation | Ordering, Order module | The order accepts or refuses the cancel. Void and release finish it. |
| Dispatch | Fulfilment, Shipment module | The parcel and the handover are there. The order only grants the gate. |
| Delivery | Fulfilment, Shipment module | One carrier fact must be acknowledged by the order milestone and the return ledger. The branch is success or retry. |
| Fault and return | Fulfilment, Returns module | The refund rule depends on inspection or on a support decision. Email only listens. |

Choreography, with no process manager: Notification, the order story, and opening a zero stock bucket.

## Checkout

Participants: Cart, Catalogue, Inventory, Payment, Order, then Notification by event.

```mermaid
sequenceDiagram
  participant Shopper
  participant Ordering
  participant Catalogue
  participant Inventory
  participant Payment
  Shopper->>Ordering: ConfirmCheckout
  Ordering->>Catalogue: ReadOffer
  Catalogue-->>Ordering: PricesAndOrderability
  Ordering->>Inventory: ReserveStock
  Inventory-->>Ordering: ReservedOrRejected
  Ordering->>Payment: AuthorizePayment
  Payment-->>Ordering: AuthorizedDeclinedOrUnknown
  Ordering-->>Shopper: ConfirmedAttemptPendingOrRefused
```

| Step | Local transaction | If this step fails |
|---|---|---|
| Store the confirmation key | Ordering checkout row | A duplicate key returns the stored outcome. |
| Read the cart and Catalogue | None in Ordering | Empty cart or an unordered SKU refuses. No hold. Catalogue down refuses. |
| Reserve each line | One `StockItem` transaction per SKU | Release holds already taken. Tell the shopper the SKU. Do not authorize. |
| Authorize | Payment records the request before the provider call | Definite decline or definite unavailable: release holds, record `PaymentAttempt`, leave the cart. No result: stay pending, do not authorize again. |
| Create the order | Ordering inserts `Order` | If authorization already succeeded, resume by creating the order. Do not authorize again. |
| Clear the cart | Cart schema | Retry the clear. Do not create a second order. |
| Publish `OrderConfirmed` | Outbox in the order transaction | Relay publishes after restart. |

The shopper hears one of four outcomes: confirmed, refused, payment attempt, or pending. Pending holds the reservation under the checkout reference.

A shopper retry after a definite failure is a new confirmation key.

## Dispatch

Participants: Fulfilment, Order, Payment, Inventory, then Notification by `OrderDispatched`.

```mermaid
sequenceDiagram
  participant Warehouse
  participant Fulfilment
  participant Ordering
  participant Payment
  participant Inventory
  Warehouse->>Fulfilment: DispatchShipment
  Fulfilment->>Ordering: BeginDispatch
  Ordering-->>Fulfilment: AllowedOrRefused
  Fulfilment->>Payment: CapturePayment
  Payment-->>Fulfilment: CapturedFailedOrUnknown
  Fulfilment->>Ordering: CompleteDispatch
  Fulfilment->>Inventory: RecordQuantityDispatched
```

| Step | Boundary | Failure |
|---|---|---|
| `BeginDispatch` | Order row. Status stays Picking. The gate is taken. | If cancellation won, dispatch does not start. |
| Capture | Payment | Definite failure: mark the shipment held, `AbandonDispatch`, alert support, no shipped email. Unknown: keep the gate, reconcile, do not capture again and do not void. Success: continue. |
| Handover and `CompleteDispatch` | Shipment, then the order milestone | Crash after capture resumes here. It does not capture again and it does not refund. |
| `RecordQuantityDispatched` | Inventory | Retry. Do not void. Available stock was already reduced. |

OD-02 stands: a failed capture is not automatically retried. Support may void-cancel under RD-06. A business decision not to hand over after a successful capture is a fault, not a crash path.

## Cancellation

```mermaid
sequenceDiagram
  participant Actor as ShopperOrSupport
  participant Ordering
  participant Payment
  participant Inventory
  Actor->>Ordering: CancelOrder
  Ordering-->>Actor: CancelledOrRefused
  Ordering->>Payment: VoidPayment
  Ordering->>Inventory: ReleaseReservation
```

The order moves to Cancelled in its own transaction when the command is accepted, and that is the response. Void and release are then retried to completion. The story shows an unfinished void until Payment records it.

Shopper cancel is legal only in Confirmed. Support cancel is legal in Confirmed or Picking while the dispatch gate is clear. There is no refund on this path.

If void is refused because capture already happened, the saga stops and support sees it. The fault path is the refund path. The cancel saga does not also refund.

## Delivery

Fulfilment records `ShipmentDelivered`, then asks Ordering to record the commercial milestone, opens the return ledger with the delivered quantities and the snapshot copy, and publishes the fact Notification turns into the delivered email. A repeated delivery report is the same delivery. If the order milestone or the ledger lags, the shipment delivery remains the source fact and the others retry.

Tracking that is not delivery or loss changes nothing downstream.

## Loss and fault

A carrier loss is recorded on the shipment and does not move money by itself. Support records the fault. That keeps a false loss report from refunding with no person accountable.

The fault saga then refunds the affected item prices and the shipping charge, and does not mark stock resellable when there are no goods to inspect.

Cannot-supply after capture is the same refund shape. Restock happens only if the warehouse marks the units resellable. The refund does not wait for that mark.

OD-05 stands. A later fault that would include shipping again is not given an invented split. Payment still refuses a refund total above the capture.

## Return

```mermaid
sequenceDiagram
  participant Shopper
  participant Returns
  participant Warehouse
  participant Inventory
  participant Payment
  Shopper->>Returns: RequestReturn
  Warehouse->>Returns: AcceptOrReject
  Returns->>Inventory: MarkResellable
  Returns->>Payment: RefundPayment
```

Request and inspection can be days apart. The ledger is the consistency boundary for the delivered ceiling. After acceptance of a change of mind, restock and refund are independent commands with their own identities. If refund fails and restock succeeded, the units stay available and the story shows the refund outstanding. Neither is reversed to hide the gap.

Rejection sends no change-of-mind refund and no restock. The order stays Delivered. A fault refund can still be recorded separately.

## Failure scenarios

| Scenario | Process | Ending the architecture implements |
|---|---|---|
| FS-01 Last unit | Checkout | One reservation. The other checkout stops before authorization and releases any holds it took. |
| FS-02 Definite decline or definite unavailable | Checkout | Payment attempt. Holds released. No order. |
| Unknown provider result | Checkout or dispatch | Pending. Hold or gate stays. No second money request. This is RD-13, not FS-02. |
| FS-03 Cannot pick | Cancellation | Void and release before dispatch. |
| FS-04 Capture fails | Dispatch | Held for support. No shipped email. No automatic second capture. |
| FS-05 Duplicate payment result | Payment aggregate | Money moves once, whichever saga delivered the duplicate. |
| FS-06 Duplicate confirmation | Checkout | The stored outcome. |
| FS-07 Lost after dispatch | Fault | Support records the fault. Refund items and shipping. Stock unchanged. |
| FS-08 Unsellable return | Return | No change-of-mind refund. Stock unchanged. Order stays delivered. |
| FS-09 Later step fails | The saga that owns the gap | The order remains. The story stays readable. |
| FS-10 Shopper cancels after picking | Cancellation | Refused. Authorization stays until dispatch or a support cancellation. |

## Sagas this design refuses

The same refusals as the domain workflows: capture at checkout, reserve on add-to-cart, partial shipment, and exchange of goods for goods. Also refused here: a central orchestrator, and a shared database transaction across the services in any of these processes.
