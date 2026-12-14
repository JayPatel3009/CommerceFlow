# Actors and glossary

| | |
|---|---|
| Phase | 1 — Business requirements |
| Status | Agreed business model |
| Updated | 2026-12-15 |

Names in this glossary are the words later models, events, and conversations should keep. A new synonym for an existing term needs a deliberate update here.

See also [vision and scope](01-vision-and-scope.md) and [business rules](04-business-rules-and-failures.md).

## Actors

### Shopper

A person buying from CommerceFlow. A shopper is either a guest or a registered customer.

A shopper can browse the catalogue, build a cart, place an order, cancel before picking starts, look up an order, and request a return of delivered quantity inside the return window.

A guest identifies the order with an email address and an order reference. A guest cart lasts for the shopping session.

### Registered customer

A shopper with an account. Purchase rights match a guest. The account adds a history of that shopper's orders and a cart that persists until checkout or until the shopper clears it.

The order still stores its own purchaser and ship-to snapshot. Later changes to the account do not rewrite placed orders.

### Merchandiser

Decides what CommerceFlow offers. Publishes products and SKUs, sets the current tax-inclusive price of a SKU, and sets the standard shipping charge.

A merchandiser does not change the price, name, or shipping charge already snapshotted on an order.

### Warehouse operator

Runs the building. Starts picking, which closes customer cancellation. Packs the order. Confirms dispatch only after payment capture has succeeded. Receives returned goods. Marks quantity resellable, which is the only way returned units become available to sell again.

### Customer support

Looks up any order, including a payment attempt that never became a confirmed order. Cancels an order until dispatch. Records loss or damage after dispatch. Accepts or rejects a return. Issues a fault refund when there are no goods to inspect.

Support sees the minimum purchaser and address detail the role needs. Support does not see card numbers. CommerceFlow does not store them.

### Payment provider

An external party that authorizes, captures, voids, and refunds. CommerceFlow records the result against the order. The same result applied twice does not move money twice.

### Carrier

An external party that accepts one parcel for an order and reports delivery progress, including delivery and loss.

## Glossary

### Product

A published grouping that shoppers browse. A product may contain several SKUs. Shoppers do not order a product directly when it has SKUs. They order a SKU.

### SKU

The sellable unit. A SKU owns the current price and the stock count. Size and colour are reasons a product has more than one SKU. An order line refers to a SKU.

### Price

The tax-inclusive amount charged for one unit of a SKU at a moment in time. The price on an order is a snapshot taken when the order is placed.

### Cart

A shopper's current selection before any commitment. Adding, changing, or abandoning a cart does not reserve stock and does not take payment.

A guest cart lasts for the shopping session. A registered cart persists until checkout or until the shopper clears it.

### Order

The accepted commitment to supply SKUs for payment. An order has one ship-to address, one currency, and one shipment.

The order owns a snapshot of purchaser name, purchaser email, ship-to address, SKU name, unit price, quantity, currency, and shipping charge. Catalogue, account, and price-list changes after placement do not rewrite that snapshot.

A rejected placement does not become an order. A declined authorization is kept as a failed attempt and does not become a confirmed order.

### Order line

One SKU, a quantity, and the snapshotted unit price on an order. Fulfilment accepts every line at its full quantity, or it accepts none of them.

### Reservation

A quantity of a SKU held for one order so it cannot be sold to anyone else. Reservation happens at placement, for every line, or the placement is rejected before authorization.

The reservation is released when authorization is declined, when the customer cancels before picking, or when support cancels before dispatch. Quantity that has been dispatched is no longer a reservation. It is in the shipment.

### Available stock

The quantity of a SKU that can still be promised to a new order. Reserved quantity is unavailable. Shipped quantity that has not come back is unavailable. Quantity rejected as unsellable is unavailable. Quantity becomes available again only when the warehouse marks it resellable.

### Payment

The money record against one order: authorization, capture, void, or refund. Authorization follows a successful reservation. Capture happens as part of dispatch, before the carrier handover is confirmed. A void reverses an authorization that has not been captured. A refund returns money already captured. A partial return refunds the accepted quantity at the snapshotted item price.

### Shipment

The single handover of the whole order to a carrier. Dispatch is confirmed only after capture succeeds. If capture fails, the parcel stays with the warehouse, support is alerted, and the shopper is told the order has shipped only once dispatch is actually confirmed.

### Return

A shopper's request to send some or all delivered quantity back. A return may be requested within 30 days of delivery. The warehouse accepts or rejects the goods it receives. A rejected return leaves the order delivered.

### Refund

Money returned against a captured payment.

A change-of-mind refund covers the snapshotted item prices for the quantity the warehouse accepted. The original shipping charge stays with CommerceFlow. The shopper pays return shipping.

A fault refund covers the affected item prices and the shipping charge. Support may issue it without a resellable return when the carrier reports loss or the goods cannot be inspected. Stock increases only when the warehouse marks units resellable.

### Purchaser snapshot

The name and email stored on the order at placement. Notifications and guest lookup use this email. It is a copy, independent of any later account change.

### Ship-to snapshot

The delivery address stored on the order at placement. One order has one ship-to address.

### Standard shipping charge

The single shipping amount the business charges for an order. It is set by the business and snapshotted at placement.
