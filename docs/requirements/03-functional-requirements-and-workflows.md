# Functional requirements and workflows

| | |
|---|---|
| Phase | 1 — Business requirements |
| Status | Agreed business model |
| Updated | 2026-12-15 |

Requirements below are business capabilities. They do not assign work to services. Rules cited as `BR-*` are defined in [business rules and failures](04-business-rules-and-failures.md). Terms are defined in [actors and glossary](02-actors-and-glossary.md).

## Functional requirements

### Catalogue and price

| ID | Requirement |
|---|---|
| FR-01 | A shopper can browse published products and the SKUs under them, each with its current tax-inclusive price. |
| FR-02 | A merchandiser can publish a product, publish a SKU under that product, set the SKU's current price, and set the standard shipping charge. |
| FR-03 | A SKU can be ordered only when its product is published and the SKU has a current price. |

### Cart

| ID | Requirement |
|---|---|
| FR-04 | A shopper can add, change, and remove SKU quantities in a cart. |
| FR-05 | Cart changes do not reserve stock and do not take payment. |
| FR-06 | A guest cart lasts for the shopping session. A registered customer's cart persists until checkout or until the shopper clears it. |

### Place an order

| ID | Requirement |
|---|---|
| FR-07 | A guest or a registered shopper can place an order by confirming a cart, a purchaser name, a purchaser email, and one ship-to address. |
| FR-08 | The order stores a snapshot of SKU name, unit price, quantity, currency, shipping charge, purchaser name, purchaser email, and ship-to address. Later catalogue, price, or account changes leave the snapshot as it was. |
| FR-09 | Placement reserves every line for its full quantity, or rejects the order before any authorization. One confirmation produces at most one order. |
| FR-10 | When any line cannot be reserved, the shopper is told which SKU is unavailable. No authorization is attempted. |
| FR-11 | A guest can look up an order with the purchaser email and the order reference. A registered customer can also see their order history. |

### Payment

| ID | Requirement |
|---|---|
| FR-12 | After every line is reserved, CommerceFlow authorizes payment with the external provider for the order total (items plus the snapshotted shipping charge). |
| FR-13 | When authorization succeeds, the order is confirmed. The reservation stays in place. |
| FR-14 | When authorization is declined or the provider is unavailable, the reservation is released, the order is not confirmed, and the failed attempt is kept. The shopper is told they can retry. |
| FR-15 | The same authorization, capture, void, or refund result applied twice moves money once. |

### Fulfilment and dispatch

| ID | Requirement |
|---|---|
| FR-16 | A warehouse operator can start picking a confirmed order. Starting the pick closes customer cancellation. |
| FR-17 | The warehouse fulfils the order as a whole: every line, full quantity, one shipment, one ship-to address. |
| FR-18 | Dispatch captures payment and then confirms the carrier handover. The shopper is told the order has shipped only after that confirmation. |
| FR-19 | When capture fails, the parcel stays in the warehouse, support is alerted, and dispatch is not confirmed. |
| FR-20 | The carrier reports progress. Delivery confirmation moves the order to delivered. |

### Cancellation

| ID | Requirement |
|---|---|
| FR-21 | The shopper can cancel a confirmed order before picking has started. CommerceFlow voids the authorization and releases the reservation. |
| FR-22 | After picking has started, a shopper cancellation leaves the order in fulfilment. |
| FR-23 | Support can cancel an order until dispatch. CommerceFlow voids the authorization and releases the reservation. This includes a pick that cannot be completed because of damage or a miscount. |

### Return and refund

| ID | Requirement |
|---|---|
| FR-24 | Within 30 days of delivery, the shopper can request a return of any delivered quantity, including part of a line. |
| FR-25 | The warehouse can accept returned goods as resellable or reject them. Accepted resellable quantity becomes available stock. Rejected goods do not. |
| FR-26 | A change-of-mind refund pays the snapshotted item prices for the accepted quantity. The original shipping charge stays. The shopper pays return shipping. The refund waits until the warehouse has accepted the goods. |
| FR-27 | Support can record that CommerceFlow is at fault (lost or damaged in transit, or not as described). The refund covers the affected item prices and the shipping charge. When there are no goods to inspect, support can refund without waiting for a resellable return, and stock does not increase. |

### Notification and support

| ID | Requirement |
|---|---|
| FR-28 | CommerceFlow emails the purchaser when the order is confirmed, payment is declined, the order is cancelled, it is dispatched, it is delivered, a return is accepted or rejected, and a refund is completed. |
| FR-29 | Support can look up any order or failed payment attempt and see one story: commercial status, payment result, reservation or stock outcome, and shipment progress. |

## Workflows

### Order lifecycle

```mermaid
flowchart TD
  place[PlaceOrder] --> reserve[ReserveAllLines]
  reserve -->|any line short| rejected[OrderRejected]
  reserve -->|all lines held| authorize[AuthorizePayment]
  authorize -->|declined| payFailed[PaymentFailedAndStockReleased]
  authorize -->|authorized| confirmed[Confirmed]
  confirmed -->|customer cancels| voided[VoidAndReleaseStock]
  confirmed --> picking[PickingStarted]
  picking -->|support cancels| voided
  picking --> capture[CaptureOnDispatch]
  capture -->|capture failed| held[HeldForSupport]
  capture -->|captured| dispatched[Dispatched]
  dispatched --> delivered[Delivered]
  delivered --> returnReq[ReturnRequested]
  returnReq -->|accepted or our fault| refunded[Refunded]
  returnReq -->|rejected| delivered
```

Customer cancellation closes when picking starts. Support can still cancel until dispatch. After dispatch, the path is a return, or a support decision that CommerceFlow failed.

### W-01 Discover and price

The shopper browses published products and SKUs and sees the current tax-inclusive price (FR-01, FR-03). Unpublished products and SKUs without a price are not offered for order.

### W-02 Build a cart

The shopper adds and changes SKU quantities (FR-04). Stock is unchanged (FR-05, BR-04). Leaving the session drops a guest cart. A registered cart remains until checkout or until the shopper clears it (FR-06).

### W-03 Place an order

The shopper confirms the cart with purchaser name, purchaser email, and one ship-to address (FR-07). CommerceFlow attempts to reserve every line (FR-09).

- Every line is reserved. The flow continues to authorization (W-04).
- Any line is short. The order is rejected, the shopper is told the SKU is unavailable, and no authorization is attempted (FR-10). Another shopper who already holds the last unit is unaffected.

Repeating the same confirmation does not create a second order (FR-09, BR-07).

### W-04 Authorize payment

CommerceFlow asks the payment provider to authorize the order total (FR-12).

- Authorized. The order becomes confirmed. The reservation remains. The shopper is emailed (FR-13, FR-28).
- Declined or provider unavailable. The reservation is released. There is no confirmed order. The attempt is kept for support. The shopper is told to retry (FR-14).

### W-05 Pick and pack

A warehouse operator starts picking a confirmed order (FR-16). From that moment the shopper can no longer cancel (FR-22). The operator packs the whole order for the snapshotted ship-to address (FR-17).

If the goods cannot be picked, support or the warehouse cancels before dispatch (FR-23, W-07).

### W-06 Dispatch and capture

The order is ready for the carrier. CommerceFlow captures the authorized amount (FR-18).

- Capture succeeds. The carrier handover is confirmed. The shopper is emailed that the order is dispatched. The carrier then reports progress until delivery (FR-20, FR-28).
- Capture fails. The parcel stays in the warehouse. Support is alerted. The shopper receives a shipped email only after a later successful dispatch (FR-19).

The same capture result applied twice still captures once (FR-15, BR-08).

### W-07 Cancel before dispatch

- Shopper, before picking: void the authorization and release the reservation (FR-21). Email the shopper (FR-28).
- Shopper, after picking has started: the order stays in fulfilment (FR-22).
- Support, any time before dispatch: void the authorization and release the reservation (FR-23). This is the path for damage or a miscount discovered during the pick.

There is no refund on this path. The payment was authorized and is voided. It was not captured.

### W-08 Deliver

The carrier confirms delivery (FR-20). The shopper is emailed (FR-28). The 30-day return window starts.

### W-09 Return after delivery

Inside 30 days, the shopper requests a return of some or all delivered quantity (FR-24). The warehouse receives the goods.

- Accepted as resellable. Those units become available stock (FR-25). A change-of-mind refund pays the snapshotted item prices for that quantity. Original shipping stays. The shopper pays return shipping (FR-26).
- Rejected as unsellable. Stock is unchanged. A change-of-mind refund is not issued. The order remains delivered (FR-25).
- CommerceFlow is at fault (not as described). Support can refund the affected item prices and the shipping charge (FR-27).

### W-10 Fault after dispatch

The carrier reports loss, or support records damage in transit (FR-27). Support refunds the affected item prices and the shipping charge without waiting for goods to come back. Stock does not increase. The shopper is emailed when the refund completes (FR-28).

### W-11 Support answers "where is my order?"

Support looks up the order, or the failed attempt, and sees commercial status, payment result, stock outcome, and shipment progress as one story (FR-29). Guest lookup uses purchaser email plus order reference (FR-11).
