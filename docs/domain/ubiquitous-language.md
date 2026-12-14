# Ubiquitous language

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

The seed vocabulary is [actors and glossary](../requirements/02-actors-and-glossary.md). This document keeps those definitions and adds the words the storms needed. A new synonym for a term here needs a deliberate update.

Context names are the bounded contexts in [bounded contexts](bounded-contexts.md).

## Terms

### Product

| | |
|---|---|
| Definition | A published grouping that shoppers browse. Shoppers order a SKU under the product. |
| Context | Catalogue. |
| Related | SKU, orderable. |
| Ambiguity | "Product" is sometimes used outside this model to mean the thing in the warehouse. Here the warehouse counts a SKU. |

### SKU

| | |
|---|---|
| Definition | The sellable unit. Price, stock, and order lines refer to a SKU. Size and colour are reasons a product has more than one SKU. |
| Context | Catalogue identifies it and owns the current list price. Inventory owns the stock bucket keyed by it. Order stores a snapshot of its name and unit price. |
| Related | Product, list price, stock bucket, order line. |
| Ambiguity | Variant, item, and article are not terms in this model. Use SKU. |

### List price

| | |
|---|---|
| Definition | The current tax-inclusive amount charged for one unit of a SKU. The price on an order is a snapshot of the list price at placement. |
| Context | Catalogue owns the current list price. The order owns the snapshot. |
| Related | Price, standard shipping charge, order total. |
| Ambiguity | The Phase 1 glossary defines Price. List price is that price, named so it stays distinct from a promotional price. Promotional prices are out of scope. |

### Price

The Phase 1 term. Use it as the tax-inclusive amount for one unit at a moment in time. On an order, it is always the snapshot.

### Standard shipping charge

| | |
|---|---|
| Definition | The single shipping amount the business charges for an order. It is set by the business, tax-inclusive, and snapshotted at placement. |
| Context | Catalogue owns the current charge. The order owns the snapshot. |
| Related | Order total, refund. |
| Ambiguity | It is not a carrier rate. Carrier-rate shopping is out of scope. Return shipping is paid by the shopper and is not this charge. |

### Order total

| | |
|---|---|
| Definition | The sum of snapshotted line totals plus the snapshotted shipping charge, in the single business currency (BR-27). |
| Context | Order names the amount. Payment collects or returns it. |
| Related | List price, standard shipping charge, refund. |
| Ambiguity | A partial refund is not a new order total. The order total stays the original snapshot. |

### Cart

| | |
|---|---|
| Definition | A shopper's current selection before any commitment. Changing it does not reserve stock and does not take payment. |
| Context | Cart. |
| Related | Cart line, checkout. |
| Ambiguity | A cart is not an order and not a reservation. |

### Cart line

| | |
|---|---|
| Definition | A SKU and a positive whole-number quantity on a cart. It stores no price. |
| Context | Cart. |
| Related | Order line. |
| Ambiguity | At placement the cart line becomes an order line by copying SKU, quantity, and the list price at that moment. It is not the same entity. |

### Customer

| | |
|---|---|
| Definition | A registered shopper. The account owns one persistent cart and is a reference on orders placed while registered. |
| Context | Customer Account. |
| Related | Shopper, guest, purchaser snapshot. |
| Ambiguity | The purchaser on an order is the snapshot, even when a customer reference is also stored. Changing the account does not change the snapshot. |

### Guest

| | |
|---|---|
| Definition | A shopper with no account. The guest cart lasts for the shopping session. The guest looks up an order with the purchaser email and the order reference. |
| Context | Customer Account distinguishes the guest. Cart owns the session cart. The order story answers the lookup. |
| Related | Customer, purchaser snapshot. |
| Ambiguity | A guest order is still an order. It has a snapshot and no customer reference. |

### Checkout

| | |
|---|---|
| Definition | The act of confirming a cart with a purchaser name, a purchaser email, and one ship-to address. It has one checkout reference. |
| Context | Order. |
| Related | Order, payment attempt, checkout pending. |
| Ambiguity | Checkout is the process. It is not itself an order. |

### Checkout reference

| | |
|---|---|
| Definition | The identity of one confirmation. Reservations are held against it. When authorization succeeds, it is the order reference. The same confirmation key returns this same reference and outcome. |
| Context | Order allocates it. Inventory and Payment store it on their own records. |
| Related | Order reference, idempotent confirmation. |
| Ambiguity | A retry after a definite failure is a new confirmation and a new reference. A repeat of the same confirmation is not a retry. |

### Checkout pending

| | |
|---|---|
| Definition | A confirmation whose authorization result has not arrived. The reservation stays held. The shopper is told the result is unknown. |
| Context | Order, as a process state. It is not an order and not a payment attempt. |
| Related | Payment attempt, RD-13. |
| Ambiguity | Pending is different from a definite provider failure, which is a payment attempt (FS-02). |

### Order

| | |
|---|---|
| Definition | The accepted commitment to supply SKUs for payment. It exists when authorization succeeds. It has one ship-to address, one currency, one shipment, and a fixed snapshot. |
| Context | Order. |
| Related | Order line, commercial status, payment attempt. |
| Ambiguity | Phase 1 also uses "order" loosely for a placement that is then rejected. In this model a rejected placement and a failed authorization are not orders (RD-01). Fulfilment, payment, and shipment are facts about an order, owned in their own contexts. |

### Order reference

The shopper-facing identity of an order. It is the checkout reference of a confirmation that became an order. Guest lookup uses it with the purchaser email.

### Order line

| | |
|---|---|
| Definition | One SKU, a quantity, the snapshotted SKU name, and the snapshotted unit price on an order. Fulfilment takes every line at its full quantity. |
| Context | Order. |
| Related | Cart line, reservation. |
| Ambiguity | A later catalogue change does not change the line. A return refers to delivered quantity of a line and does not edit the line. |

### Purchaser snapshot

The name and email stored on the order or the payment attempt at confirmation. Notifications and guest lookup use this email.

### Ship-to snapshot

The delivery address stored on the order at confirmation. One order has one ship-to address. Fulfilment delivers that snapshot.

### Commercial status

| | |
|---|---|
| Definition | The order's commitment state: confirmed, picking, dispatched, delivered, or cancelled. |
| Context | Order owns it. The order story displays it. |
| Related | Shipment progress, payment result. |
| Ambiguity | Packed, held for support, tracking, and lost are shipment progress. They can change while the commercial status stays on picking or dispatched. |

### Payment attempt

| | |
|---|---|
| Definition | The kept record of a confirmation that reserved stock and then received a definite authorization decline or a definite provider failure. It holds the snapshot. It is not an order. The reservation has been released. |
| Context | Order owns the attempt and the snapshot. Payment owns the provider result. |
| Related | Checkout, order, FS-02. |
| Ambiguity | A stock rejection is not a payment attempt. No authorization was tried. |

### Payment

| | |
|---|---|
| Definition | The money record against one order: authorization, capture, void, or refund. |
| Context | Payment. |
| Related | Payment authorization, capture, void, refund. |
| Ambiguity | "Payment" is not the card and not the order. Card numbers are not stored. |

### Payment authorization

A hold for the order total, placed only after every line is reserved. Success is what allows the order to exist.

### Payment capture

Taking the authorized amount. Capture is part of dispatch, before the carrier handover is confirmed.

### Void

Reversal of an authorization that has not been captured. Cancellation before that point voids. It is not a refund.

### Refund

Money returned against a captured payment. A change-of-mind refund covers accepted item prices and leaves the shipping charge. A fault refund covers the affected item prices and the shipping charge, subject to OD-05 when the fault is partial or repeated.

### Reservation

| | |
|---|---|
| Definition | A quantity of a SKU held for one checkout reference so it cannot be sold to anyone else. |
| Context | Inventory. |
| Related | Available stock, stock bucket. |
| Ambiguity | A cart does not contain a reservation. After dispatch the quantity is in the shipment and is no longer a reservation. |

### Stock bucket

| | |
|---|---|
| Definition | The quantities CommerceFlow promises for one SKU. |
| Context | Inventory. |
| Related | SKU, available stock. |
| Ambiguity | The Phase 1 sentence "a SKU owns the stock count" means the bucket is keyed by SKU (RD-02). Catalogue does not mutate the bucket. |

### Available stock

The quantity of a SKU that can still be promised to a new order. Reserved quantity is unavailable. Shipped quantity that has not been marked resellable is unavailable. Quantity rejected as unsellable is unavailable.

### Reserved stock

Quantity held by reservations. It is a portion of the stock bucket, not a second product.

### Resellable

A warehouse judgement that returned or unshipped units can be promised again. Available stock increases only on this judgement (BR-24).

### Unsellable

A warehouse judgement that returned goods cannot be promised again. Available stock does not increase. A change-of-mind refund is not issued.

### Fulfilment

| | |
|---|---|
| Definition | The warehouse work of picking and packing the whole order for the snapshotted ship-to, through to the decision to dispatch. |
| Context | Fulfilment. |
| Related | Shipment, picking, dispatch. |
| Ambiguity | Fulfilment is the work. The shipment is the handover and its progress. The order's commercial status is neither of those records. |

### Picking

Warehouse work that has started on a confirmed order. When it starts, the shopper can no longer cancel. Support may still void-cancel until capture succeeds.

### Dispatch

The decision to capture payment and hand the parcel to the carrier. Dispatch is confirmed only after capture succeeds. The shopper is told the order has shipped only then.

### Dispatch gate

The order's lock while a capture for an accepted dispatch is in flight. It serializes that capture against a support cancellation. It is not a shopper-facing status.

### Shipment

The single handover of the whole order to a carrier. One order has one shipment.

### Shipment progress

Awaiting pick, picking, packed, held for support, handed over, delivered, or lost. Packed and held for support do not by themselves change commercial cancellation rights (RD-04, RD-06).

### Held for support

The shipment state after capture fails. The parcel stays in the warehouse. Dispatch is not confirmed. Support has been alerted.

### Tracking

Carrier progress that is neither delivery nor loss. It is recorded for the order story and does not change payment, stock, or cancellation (RD-05).

### Handover

The moment the carrier accepts the parcel. It is confirmed only after capture succeeds.

### Return

A shopper's request to send some or all delivered quantity back, inside 30 days of delivery, including part of a line.

### Return window

The 30 days after delivery during which a return may be requested.

### Change of mind

A return reason whose refund covers the snapshotted item prices of the quantity the warehouse accepted. The original shipping charge stays. The refund waits until acceptance. The shopper pays return shipping.

### Fault

CommerceFlow's responsibility after it has taken money or failed the supply: lost, damaged in transit, not as described when support takes this path, or unable to supply after capture. The refund covers the affected item prices and the shipping charge.

### Return shipping

The cost the shopper bears to send change-of-mind goods back. CommerceFlow does not charge or refund it in this model.

### Order story

| | |
|---|---|
| Definition | The one read model of commercial status, payment result, stock outcome, shipment progress, and any return or refund. |
| Context | A projection that speaks order language. It is not an aggregate and decides no rule. |
| Related | Explain the order, guest lookup. |
| Ambiguity | The story can lag the context that owns a fact. The owned record remains the source of that fact. |

### Support alert

The required notice to customer support, including when capture fails. It is distinct from a shopper email. The channel is OD-07.

## Words that must stay distinct

| Word pair | Keep them apart because |
|---|---|
| Product and SKU | Shoppers browse a product and buy a SKU. |
| Cart line and order line | Only the order line has a snapshotted price. |
| Checkout and order | The order exists when authorization succeeds. |
| Order and payment attempt | Support looks up both, and only the order is a commitment. |
| Checkout pending and payment attempt | Pending has no definite provider result and still holds stock. |
| Price and list price on an order | The current list price can change. The order snapshot cannot. |
| Authorization and capture | The hold is taken at confirmation. The money is taken at dispatch. |
| Void and refund | A void undoes a hold. A refund returns captured money. |
| Reservation and available stock | Available is what a new order can take. Reserved is already promised. |
| Reservation and shipment | Dispatch ends the reservation. The quantity is then in the shipment. |
| Fulfilment and shipment | Fulfilment is the warehouse work. The shipment is the carrier handover and its progress. |
| Commercial status and shipment progress | Picking changes the shopper's cancellation right. Packed does not. |
| Cancellation and return | Cancellation is before the void path closes, and it voids. A return is after delivery, and it may refund. |
| Change of mind and fault | They refund different amounts and they wait on different evidence. |
| Refund and resellable | Money and stock move for different reasons (RD-10). |
| Customer and purchaser snapshot | The account can change. The snapshot is the purchaser of that order. |

## Actor words

Shopper, registered customer, merchandiser, warehouse operator, customer support, payment provider, and carrier keep the Phase 1 definitions. A registered customer is the actor. Customer is the account term above.
