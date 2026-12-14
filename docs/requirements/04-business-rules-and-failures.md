# Business rules and failures

| | |
|---|---|
| Phase | 1 — Business requirements |
| Status | Agreed business model |
| Updated | 2026-12-15 |

These rules are invariants of the business model in [vision and scope](01-vision-and-scope.md). Workflows that apply them are in [functional requirements and workflows](03-functional-requirements-and-workflows.md).

## Business rules

### Catalogue and commercial snapshot

| ID | Rule |
|---|---|
| BR-01 | A SKU can be ordered only when its product is published and it has a current price. |
| BR-02 | The order snapshots SKU name, unit price, quantity, currency, shipping charge, purchaser name, purchaser email, and ship-to address. |
| BR-03 | A later price, catalogue, or account change does not rewrite an existing order. |

### Cart

| ID | Rule |
|---|---|
| BR-04 | Adding to a cart, changing a cart, or abandoning a cart does not change stock and does not take payment. |
| BR-05 | A guest cart lasts for the shopping session. A registered cart persists until checkout or until the shopper clears it. |

### Placement and stock

| ID | Rule |
|---|---|
| BR-06 | Placement reserves every line for the full quantity, or rejects the order before authorization. Two shoppers competing for the last unit produce one reservation. |
| BR-07 | One shopper confirmation produces at most one order. Repeating the same confirmation does not create a second order. |
| BR-08 | Applying the same authorization, capture, void, or refund result twice does not move money twice. |
| BR-09 | One order has one ship-to address, one currency, and one shipment. Fulfilment is all-or-nothing. |
| BR-10 | Available stock excludes quantity that is reserved, quantity that has shipped and has not been marked resellable again, and quantity rejected as unsellable. |

### Payment commitment

| ID | Rule |
|---|---|
| BR-11 | Authorization runs only after the reservation is held. |
| BR-12 | A declined authorization, or an unavailable payment provider, releases the reservation and leaves no confirmed order. The failed attempt is kept so support can explain it. |
| BR-13 | Capture is part of dispatch. The carrier handover is confirmed only after capture succeeds. |
| BR-14 | When capture fails, the parcel stays with the warehouse, support is alerted, and dispatch is not confirmed. The shopper is told the order has shipped only after dispatch is confirmed. |
| BR-15 | A void applies to an authorization that has not been captured. A refund applies to money that has been captured. |

### Cancellation

| ID | Rule |
|---|---|
| BR-16 | The shopper can cancel before picking starts. CommerceFlow voids the authorization and releases the reservation. |
| BR-17 | After picking starts, the shopper can no longer cancel. The order stays in fulfilment. |
| BR-18 | Support can cancel until dispatch, including during picking. CommerceFlow voids the authorization and releases the reservation. |

### Return, refund, and restock

| ID | Rule |
|---|---|
| BR-19 | A return may be requested within 30 days of delivery, for any delivered quantity, including part of a line. |
| BR-20 | A change-of-mind return refunds the snapshotted item prices for the quantity the warehouse accepted. The original shipping charge stays. The shopper pays return shipping. |
| BR-21 | The change-of-mind refund waits until the warehouse accepts the goods. |
| BR-22 | When CommerceFlow is at fault (lost, damaged in transit, not as described, or unable to supply after capture), the refund covers the affected item prices and the shipping charge. |
| BR-23 | A fault refund with no goods to inspect can be issued by support. Stock does not increase. |
| BR-24 | Quantity returns to available stock only when the warehouse marks it resellable. Goods rejected as unsellable do not increase stock and do not receive a change-of-mind refund. A fault refund can still be issued. |

### Notification

| ID | Rule |
|---|---|
| BR-25 | Email the purchaser when the order is confirmed, payment is declined, the order is cancelled, it is dispatched, it is delivered, a return is accepted or rejected, and a refund is completed. |

### Money and privacy

| ID | Rule |
|---|---|
| BR-26 | CommerceFlow records payment results and does not store card numbers. |
| BR-27 | Prices and the standard shipping charge are tax-inclusive. The order total is the sum of snapshotted line totals plus the snapshotted shipping charge. |

## How void, refund, and restock fit together

Before dispatch, money has been authorized and stock is still a reservation. Cancellation voids the authorization and releases the reservation (BR-16, BR-18). There is nothing to refund.

At dispatch, capture succeeds or the parcel does not leave as a confirmed shipment (BR-13, BR-14).

After dispatch, money has been captured. Giving it back is a refund (BR-15, BR-22). Stock increases only if those units are back in the warehouse and marked resellable (BR-24). A loss in transit refunds items and shipping and leaves stock unchanged (BR-23).

If capture succeeded and the goods are still in the building because CommerceFlow cannot supply them, support treats that as fault after capture (BR-22). The units already in hand become available again only when marked resellable (BR-24).

## Failure scenarios

Each scenario is a business outcome the model already requires. Phase 2 and later will show which capabilities participate. They should not invent a second outcome.

| ID | Situation | Required outcome |
|---|---|---|
| FS-01 | Two shoppers confirm an order for the last unit. | One reservation is held. The other shopper is told the SKU is unavailable. No authorization is attempted for the shopper who lost. |
| FS-02 | The payment provider declines or is unavailable at checkout. | No confirmed order. The reservation is released. The failed attempt is kept. The shopper is told to retry. |
| FS-03 | After authorization, the warehouse cannot pick the goods (damage or miscount). | Support or the warehouse cancels before dispatch. The authorization is voided. The reservation is released. |
| FS-04 | Capture fails when the order is ready to dispatch. | Dispatch is not confirmed. The parcel stays in the warehouse. Support is alerted. The shopper is not sent a shipped email. |
| FS-05 | The same payment result arrives twice. | Money moves once. The order and payment story stay on the first result. |
| FS-06 | The shopper confirms checkout twice. | One order exists. |
| FS-07 | The carrier reports the parcel lost after dispatch. | Support refunds the affected item prices and the shipping charge. Stock does not increase. |
| FS-08 | Returned goods are unsellable. | Stock does not increase. A change-of-mind refund is not issued. The order stays delivered. Support can still issue a fault refund when CommerceFlow is at fault. |
| FS-09 | A confirmed order's later step fails (pick, capture, carrier, return). | The confirmed order remains on record. Support can still see status, money, and shipment. |
| FS-10 | A shopper tries to cancel after picking has started. | The order stays in fulfilment. The authorization stays in place until dispatch or a support cancellation. |
