# Bounded contexts

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

A bounded context is a business boundary with one language and one set of invariants. It is not a deployable service. The recommended deployment cut is in [candidate service boundaries](candidate-service-boundaries.md), and it is coarser than this list.

The capability classes are in [business capabilities](business-capabilities.md). Words are in [ubiquitous language](ubiquitous-language.md).

## How the SKU sentence was resolved

The Phase 1 glossary says a SKU owns the current price and the stock count. Objective 2 says catalogue, price, stock, money, and shipment remain separate facts.

RD-02 is the reading used here.

- The SKU is the shared identity of those facts.
- Catalogue owns the current list price and whether the SKU is orderable.
- Inventory owns the quantities in the stock bucket.
- The order owns the snapshotted name, unit price, and quantity.
- Payment owns the money movement.
- Fulfilment owns shipment progress.

A price change and a reservation of the last unit are different decisions. Putting them in one context would force merchandising and the last-unit rule through one consistency boundary. Keeping them as one entity because the glossary says "owns" would also break the snapshot rule: a later price change would sit on the same model as the order line.

Price does not become its own context. The only price in scope is the list price, set by the merchandiser who publishes the SKU. A Pricing context would be a boundary with one command and no separate language. The order snapshot is how price becomes a separate fact without a separate context.

## Classification

| Context | Subdomain | Why |
|---|---|---|
| Order | Core | The commitment, the snapshot, the cancellation gates, and the difference between an order and a payment attempt. |
| Inventory | Core | The last unit is sold once, and a unit returns to sale only when it is resellable. |
| Catalogue | Supporting | What is offered and the current list price. |
| Cart | Supporting | The selection before commitment. |
| Fulfilment | Supporting | Warehouse work, the single shipment, and carrier progress. |
| Returns | Supporting | Return window, inspection, and fault decisions. |
| Payment | Generic | Provider execution and the record that money moved once. The decision of when to ask is Order and Fulfilment policy. |
| Customer Account | Generic | Registration and the reference a cart and an order can hold. |
| Notification | Generic | Email and the support alert. |

The order story is a read model in the Order language. It is not a tenth context. It decides no invariant.

```mermaid
flowchart LR
  subgraph coreDomain [Core]
    OrderCtx[Order]
    InventoryCtx[Inventory]
  end
  subgraph supportingDomain [Supporting]
    CatalogueCtx[Catalogue]
    CartCtx[Cart]
    FulfilmentCtx[Fulfilment]
    ReturnsCtx[Returns]
  end
  subgraph genericDomain [Generic]
    AccountCtx[CustomerAccount]
    PaymentCtx[Payment]
    NotificationCtx[Notification]
  end
```

## Catalogue

| | |
|---|---|
| Purpose | Decide what a shopper may buy, and the current list price and standard shipping charge they would snapshot. |
| Responsibilities | Publish a product. Publish a SKU under it. Set the SKU list price. Set the standard shipping charge. Answer orderability. |
| Core concepts | Product, SKU, list price, standard shipping charge, orderable. |
| Language | Publish, list price, orderable. This context does not say reservation, authorization, or shipment. |
| Commands | PublishProduct, PublishSku, SetSkuPrice, SetStandardShippingCharge. |
| Events | ProductPublished, SkuPublished, SkuPriceSet, StandardShippingChargeSet. |
| Policies | A SKU is orderable only when its product is published and it has a current price (BR-01). |
| Aggregate candidates | Product, StandardShippingCharge. |
| Invariants | One current list price per SKU. One current standard shipping charge for the business. Prices are tax-inclusive and in the business currency. |
| Data ownership | The current offer. Not the snapshot, not the stock bucket, not the cart. |
| Relationships | Cart and Order read the current offer when they display or confirm. Inventory learns the SKU identity so a stock bucket can exist. |

Withdrawing a product from sale is OD-08. This context has no such command yet.

## Inventory

| | |
|---|---|
| Purpose | Promise a quantity of a SKU to one checkout, and keep available stock honest. |
| Responsibilities | Reserve, refuse, release, record that reserved quantity has been dispatched, and increase available stock when units are marked resellable. |
| Core concepts | Stock bucket, available stock, reservation, resellable. |
| Language | Reserve, release, available, dispatched quantity, resellable. This context does not say payment, shopper, or shipment address. |
| Commands | OpenStockBucket, ReserveStock, ReleaseReservation, RecordQuantityDispatched, MarkResellable. | |
| Events | StockBucketOpened, StockReserved, StockReservationRejected, ReservationReleased, ReservedQuantityDispatched, QuantityMarkedResellable. |
| Policies | Reserve the full requested quantity or refuse. Two checkouts cannot hold the same unit (BR-06, FS-01). |
| Aggregate candidates | StockItem, one per SKU. |
| Invariants | BR-10 and NFR-03. A repeated reserve or release for the same checkout reference and SKU is the same fact (RD-11). |
| Data ownership | Quantities and reservations. The SKU's name and price are not owned here. |
| Relationships | Order asks for the hold during checkout and for release on cancel or payment failure. Fulfilment records dispatch of the quantity. Returns asks for a resellable mark. |

How units first become available is OD-01. A new SKU starts at zero available. Zero refuses reservation.

## Cart

| | |
|---|---|
| Purpose | Hold a shopper's selection before commitment. |
| Responsibilities | Add, change, remove, and clear SKU quantities. Keep the guest cart for the session and one registered cart until a confirmed order or a clear. |
| Core concepts | Cart, cart line. |
| Language | Add, change, remove, clear. This context does not say reserved or paid. |
| Commands | AddSkuToCart, ChangeCartQuantity, RemoveSkuFromCart, ClearCart. |
| Events | SkuAddedToCart, CartQuantityChanged, SkuRemovedFromCart, CartCleared. |
| Policies | Cart changes do not reserve stock and do not take payment (BR-04). The displayed price is the current list price (RD-03). |
| Aggregate candidates | Cart. |
| Invariants | One current cart per guest session and one per registered customer (RD-14). A line quantity is a positive whole number. |
| Data ownership | The open selection and who it belongs to. Not the price history and not the order. |
| Relationships | Catalogue is the source of orderability and current price. Customer Account supplies the customer reference for a persistent cart. Order clears the cart when an order is confirmed (RD-08, OD-09). |

## Order

| | |
|---|---|
| Purpose | Own the commercial commitment and the gates that say whether it still stands. |
| Responsibilities | Run checkout. Snapshot purchaser, ship-to, lines, and shipping. Confirm the order after authorization. Record a payment attempt after a definite authorization failure. Accept or refuse cancellation. Record picking, dispatch, and delivery as commercial milestones. Keep a confirmed order on record. |
| Core concepts | Checkout, checkout reference, order, order line, purchaser snapshot, ship-to snapshot, commercial status, payment attempt, dispatch gate. |
| Language | Confirm, snapshot, cancel, picking started, dispatched, delivered. Warehouse detail and provider detail are translated into these words. |
| Commands | ConfirmCheckout, ConfirmOrder, RecordPaymentAttempt, StartPicking, CancelOrder, BeginDispatch, AbandonDispatch, CompleteDispatch, RecordDelivery. |
| Events | OrderConfirmed, PaymentAttemptRecorded, PickingStarted, OrderCancelled, OrderDispatched, OrderDelivered. |
| Policies | One confirmation produces one outcome (BR-07). Authorization runs only after a full reservation (BR-11). Shopper cancellation closes when picking starts (BR-17). Void-style support cancellation closes when capture succeeds (RD-12). |
| Aggregate candidates | Order, PaymentAttempt. Checkout pending is process state of the confirmation, recovered until it becomes one of those two records or a stock rejection. |
| Invariants | The snapshot has no command that edits it (BR-03). One ship-to, one currency, every line at full quantity (BR-09). Commercial status moves only along the approved path. |
| Data ownership | The snapshot, the commercial status, the payment attempt's commercial record, and the customer reference when the shopper was registered. Not the stock quantities, not the provider reference, not the carrier scans. |
| Relationships | Reads Catalogue at confirm. Commands Inventory and Payment during checkout and cancellation. Tells Fulfilment that picking may start. Accepts dispatch and delivery milestones. Supplies the snapshot to Returns when the window opens. Feeds the order story. |

The race between shopper cancellation and picking, and between support cancellation and capture, is serialized on the order. That is why those gates live here even though the warehouse and the provider sit in other contexts.

## Payment

| | |
|---|---|
| Purpose | Record authorization, capture, void, and refund, and apply each provider result once. |
| Responsibilities | Call the provider through a translation boundary. Persist the result and the provider reference. Reject a second application of the same result. Store no card number. Enforce that a void applies only before capture and a refund applies only after capture. |
| Core concepts | Payment, authorization, capture, void, refund, provider reference. |
| Language | Authorize, capture, void, refund, declined, unavailable. Provider-specific codes stay inside the translation boundary. |
| Commands | AuthorizePayment, CapturePayment, VoidPayment, RefundPayment. |
| Events | PaymentAuthorized, PaymentDeclined, PaymentUnavailable, PaymentCaptured, PaymentCaptureFailed, PaymentVoided, PaymentRefunded. |
| Policies | The same result moves money once (BR-08, FS-05). The amount is the amount the caller states. This context does not reprice a SKU. |
| Aggregate candidates | Payment, one per order that has been authorized. A decline is the provider result correlated to the payment attempt. |
| Invariants | BR-15. The sum of refunds cannot exceed the captured amount. No card data (BR-26, NFR-05). |
| Data ownership | Money state and provider references for one commerce reference. |
| Relationships | Order requests authorization and void. Fulfilment requests capture as part of dispatch. Returns names the refund amount. The provider is outside the context, behind an anti-corruption translation. |

When to authorize, capture, void, or refund is decided by Order, Fulfilment, and Returns. Payment decides whether that request is legal for the current money state and whether it has already been applied.

## Fulfilment

| | |
|---|---|
| Purpose | Pick, pack, and hand over one parcel, and record what the carrier says. |
| Responsibilities | Open warehouse work when picking starts. Pack the whole order for the snapshotted ship-to. Request dispatch. Hold the parcel when capture fails. Confirm handover only after capture. Record tracking, delivery, and loss. |
| Core concepts | Fulfilment, shipment, shipment progress, handover, tracking, held for support. |
| Language | Pick, pack, handover, tracking, delivered, lost. This context does not decide the list price or the refund amount. |
| Commands | OpenPicking, PackParcel, DispatchShipment, ConfirmHandover, RecordTracking, RecordDelivery, RecordLoss. |
| Events | ParcelPacked, DispatchHeld, ShipmentHandedOver, TrackingRecorded, ShipmentDelivered, ShipmentLost. |
| Policies | One shipment, every line, full quantity, one address (BR-09, FR-17). Handover follows a successful capture (BR-13). Capture failure leaves the parcel in the building and alerts support (BR-14). |
| Aggregate candidates | Shipment, one per order. |
| Invariants | There is one shipment for the order. Handover is not recorded when capture has failed. Tracking does not change the commercial cancellation gates. |
| Data ownership | Warehouse progress and carrier progress for that shipment. The commercial status is a milestone on the order, copied from these facts. |
| Relationships | Follows Order for permission to pick and for the snapshot. Asks Payment to capture during dispatch. Tells Inventory when reserved quantity has been dispatched. Tells Returns and Order when the parcel is delivered or lost. The carrier sits behind a translation boundary. |

Packed is recorded here and is not a commercial status (RD-04).

## Returns

| | |
|---|---|
| Purpose | Decide whether delivered goods come back, and whether a fault means CommerceFlow owes a refund. |
| Responsibilities | Accept a return request inside the window and inside the delivered quantity. Record warehouse acceptance or rejection. Record a fault. Name the refund. Ask Inventory to mark units resellable only when the warehouse says they are. |
| Core concepts | Return, return window, change of mind, fault, resellable, unsellable. |
| Language | Request, accept, reject, fault, refund due. This context does not capture or void. |
| Commands | RequestReturn, AcceptReturn, RejectReturn, RecordFault. |
| Events | ReturnRequested, ReturnAccepted, ReturnRejected, FaultRecorded, RefundDue. |
| Policies | BR-19 through BR-24. Change-of-mind refund waits for acceptance (BR-21). Fault and restock are separate (RD-10). |
| Aggregate candidates | ReturnLedger, one per order, holding the delivered ceiling, the requests, and the faults. |
| Invariants | Requested quantity stays within delivered quantity not already committed (RD-07, OD-10). A rejected change-of-mind return does not refund and does not restock. |
| Data ownership | Return and fault decisions, and the delivered quantities they are judged against. Not the money movement and not the stock bucket. |
| Relationships | Order supplies the snapshot and the delivery milestone. The warehouse operator accepts or rejects here. Inventory receives MarkResellable. Payment receives the named refund. Notification hears acceptance, rejection, and refund completion. |

Inspection lives here because acceptance changes the refund and restock policy. The warehouse actor works in this context and in Fulfilment. That is the same person, two languages: pack and hand over, versus accept or reject a return.

## Customer Account

| | |
|---|---|
| Purpose | Represent a registered shopper as a stable reference. |
| Responsibilities | Register the customer. Be the owner key of the persistent cart. Be the optional reference stamped on an order placed while registered. |
| Core concepts | Customer, guest. |
| Language | Register. This context does not say reservation or refund. |
| Commands | RegisterCustomer. |
| Events | CustomerRegistered. |
| Policies | Purchase does not require registration (D-03). The order snapshot is independent of later account changes. |
| Aggregate candidates | Customer. |
| Invariants | The account does not contain orders or carts. It is referred to by them. |
| Data ownership | The registered identity this model needs, and nothing more (OD-04). |
| Relationships | Cart stores the customer reference. Order stores it beside the purchaser snapshot when the shopper is registered. |

Guest lookup does not read this context. It uses the snapshot on the order story.

## Notification

| | |
|---|---|
| Purpose | Tell the purchaser, and alert support, when an approved outcome has happened. |
| Responsibilities | Send the BR-25 emails to the purchaser snapshot address. Raise a support alert for capture failure and for compensation that support must see. |
| Core concepts | Shopper email, support alert. |
| Language | The upstream event names. This context adds no business judgement. |
| Commands | EmailPurchaser, AlertSupport, both requested by policy when an upstream event arrives. |
| Events | ShopperEmailed, SupportAlerted. |
| Policies | BR-25 and FR-19. One source event produces one email request. |
| Aggregate candidates | Notification, one per source event and kind. |
| Invariants | The recipient email for a shopper message is the snapshot email, not a later account email. |
| Data ownership | The record that a request to tell someone was made. Not the order. |
| Relationships | Conformist consumer of Order, Payment, Fulfilment, and Returns events. |

## Order story

The order story is the supporting capability "explain the order." It is a projection in order language:

- commercial status, from Order
- payment result, translated from Payment
- stock outcome, translated from Inventory
- shipment progress, translated from Fulfilment
- return and refund outcome, translated from Returns

Guest identity for lookup is purchaser email plus order reference. A registered history is the set of orders stamped with that customer reference. Payment attempts appear as attempts.

The projection is eventually consistent with its sources. Coherence means one place to read the latest known facts, which is what NFR-04 asks for when the facts update at different times. The source context remains the owner of each fact.

Support sees the minimum purchaser and address detail, and no card number (NFR-05).

## What was considered and left as one context

| Alternative | Why it was not taken |
|---|---|
| A Pricing context | The only price is the list price, edited by the same merchandiser who publishes the SKU. |
| A Shipment context separate from Fulfilment | One order has one shipment and no carrier-rate shopping. Carrier progress uses the same lifecycle as pick and pack. |
| Returns inside the Order aggregate | The return window, partial quantities, and inspection are a later language. Folding them into the order makes one aggregate own confirmation and a 30-day after-sales ledger. |
| Returns inside Fulfilment only | The warehouse inspects, and the refund rules are commercial. The context is separate. The first deployment may still host them together. |
| The order story as a context | It has no commands that change the business. Making it a context would create a second writer for status. |
| One Commerce context for catalogue, cart, stock, order, and payment | Those words already conflict inside Phase 1. One context would need a translation boundary in the middle of itself. |
