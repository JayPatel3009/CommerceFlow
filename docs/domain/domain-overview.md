# Domain overview

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

CommerceFlow sells its own physical goods from its own stock. A shopper discovers a published SKU, sees a tax-inclusive list price, builds a cart, and confirms a checkout. CommerceFlow reserves every line or refuses, authorizes payment only after the reservation, and creates an order only when that authorization succeeds. The warehouse picks and packs the whole order, captures payment, and only then hands one parcel to the carrier. When the promise breaks before capture, CommerceFlow voids the hold and releases the stock. When money has been captured, CommerceFlow refunds, and it returns units to sale only when the warehouse marks them resellable.

Phase 1 remains the locked business model:

- [Vision and scope](../requirements/01-vision-and-scope.md)
- [Actors and glossary](../requirements/02-actors-and-glossary.md)
- [Functional requirements and workflows](../requirements/03-functional-requirements-and-workflows.md)
- [Business rules and failures](../requirements/04-business-rules-and-failures.md)
- [Non-functional requirements and acceptance criteria](../requirements/05-non-functional-and-acceptance.md)

This phase does not amend those documents. It turns them into a domain model. Readings below are how this model follows the approved text where the text needed a precise interpretation. Open decisions are choices Phase 1 does not make. They are not locked, and Phase 3 should not treat them as locked.

## Documents

| Document | What it settles |
|---|---|
| [Event storming](event-storming.md) | Commands, events, and outcomes for offer, commitment, fulfilment, and after-sales. |
| [Business capabilities](business-capabilities.md) | What the business does, classed as core, supporting, or generic. |
| [Bounded contexts](bounded-contexts.md) | Language boundaries. A context is not a service. |
| [Ubiquitous language](ubiquitous-language.md) | The vocabulary, including words that must stay distinct. |
| [Aggregate design](aggregate-design.md) | Where a rule must be true in one consistency boundary. |
| [Context map](context-map.md) | Who supplies which fact, and which crossings wait. |
| [Domain workflows](domain-workflows.md) | Checkout, dispatch, cancellation, delivery, fault, and return, including compensation. |
| [Candidate service boundaries](candidate-service-boundaries.md) | A coarser deployment cut than the context list. |

## Core, supporting, and generic

The core is the promise: commit one order, sell the last unit once, and move money once at the approved moment.

Supporting work makes that promise sellable and deliverable: the catalogue and list price, the cart, warehouse fulfilment, returns and faults, and the order story.

Generic work is registration, the card provider, and email.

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
  CatalogueCtx --> OrderCtx
  CartCtx --> OrderCtx
  OrderCtx --> InventoryCtx
  OrderCtx --> PaymentCtx
  OrderCtx --> FulfilmentCtx
  FulfilmentCtx --> PaymentCtx
  ReturnsCtx --> PaymentCtx
  ReturnsCtx --> InventoryCtx
```

Payment is generic because a provider is generic. The decision to authorize after a full reservation and to capture at dispatch is core policy, and it lives in the Order and Fulfilment workflows, not inside the provider.

The recommended deployment is six services: Catalogue, Ordering, Inventory, Payment, Fulfilment, and Notification. Ordering hosts Cart, Customer Account, and the order story. Fulfilment hosts Returns. The languages stay separate. Detail and the alternatives are in the service-boundary document.

## How a unit is promised

1. The merchandiser publishes a product and a SKU and sets a list price. The stock bucket for that SKU starts at zero until some approved movement increases it. Intake of new stock is an open decision.
2. The shopper's cart stores SKU and quantity. It does not store a price and does not hold stock.
3. Confirmation reads the current price and the standard shipping charge and snapshots them with the purchaser and the ship-to address.
4. Each SKU is reserved in its own bucket, or the checkout releases any holds it took and stops before payment.
5. Authorization success creates the order. A definite authorization failure releases the holds and keeps a payment attempt. An unknown result keeps the checkout pending and does not authorize a second time.
6. Picking closes shopper cancellation. Support may void and release until capture succeeds.
7. Dispatch captures, then confirms handover, then treats the quantity as in the shipment.
8. Delivery opens 30 days in which delivered quantity can be returned. Change of mind refunds accepted units at the snapshotted item price and leaves the shipping charge. Fault refunds affected items and the shipping charge. Stock increases only when units are marked resellable.

## Readings

These are the interpretations the rest of the domain documents apply. If a reading is wrong, correct it before any technical design depends on it.

| ID | Reading |
|---|---|
| RD-01 | An order exists when authorization succeeds. A definite authorization failure is a payment attempt. A stock rejection is neither. |
| RD-02 | The SKU identifies the list price and the stock bucket. Catalogue owns the price. Inventory owns the quantities. The order owns the snapshot. |
| RD-03 | The cart stores SKU and quantity. Placement snapshots the current list price and the current standard shipping charge. |
| RD-04 | Packing is shipment progress. Cancellation rights change at picking started and at capture, not at pack. |
| RD-05 | Delivered and lost change the business. Other carrier progress is tracking. |
| RD-06 | After capture fails, support may still cancel, void, and release, because dispatch is not confirmed. |
| RD-07 | Return quantities cannot exceed delivered quantity. More than one request is allowed inside the window. |
| RD-08 | The cart clears when an order is confirmed. A rejection or a payment attempt leaves the cart. |
| RD-09 | The checkout reference becomes the order reference when authorization succeeds. |
| RD-10 | A refund and a restock are separate facts. |
| RD-11 | The same confirmation, payment result, or return request is the same fact when it is submitted again. |
| RD-12 | Void-style cancellation ends when capture succeeds. Keeping the goods after that is a fault refund, not a void. A crash after a successful capture resumes handover. |
| RD-13 | A missing authorization result is checkout pending. It is not treated as FS-02. |
| RD-14 | One current cart per guest session and one per registered customer. |

RD-12 reconciles BR-15 and BR-18 at the moment of capture. BR-18 lets support cancel until dispatch. BR-15 says a void applies only before capture. The working rule is that the dispatch decision holds the cancellation gate while capture is in flight, void remains available if capture fails, and a successful capture continues to handover. A later choice not to supply the goods uses the fault path in BR-22.

## Open decisions

| ID | Topic | What the model does until this is decided |
|---|---|---|
| OD-01 | How available stock is first received, and how a miscount is corrected outside a cancellation. | Buckets start at zero. The only increases in the model are release of a reservation and a resellable mark. |
| OD-02 | Whether a failed capture may be attempted again. | The saga stops in held for support. Support may void-cancel under RD-06. |
| OD-03 | Whether an authorization expires if picking is delayed. | No expiry is modeled. |
| OD-04 | Account behaviour beyond registration, one cart, and history of orders placed while registered. | No address book and no claim of a guest order. |
| OD-05 | How much of the shipping charge a partial or repeated fault refunds. | The refund amount is named by the fault policy. Payment refuses a total above the capture. No pro-rata rule is invented. |
| OD-06 | How long a shopping session lasts. | The guest cart ends with the session. No duration is a business rule. |
| OD-07 | The channel of a support alert. | The alert is required. The channel is not chosen. |
| OD-08 | Withdrawing a published product or SKU from sale. | No withdraw command. |
| OD-09 | Whether RD-08 is the cart rule that was meant by "until checkout". | The model clears the cart only when an order is confirmed. |
| OD-10 | Whether RD-07's multiple requests were intended. | The ledger enforces the delivered ceiling and allows more than one request. |
| OD-11 | Whether RD-12 is the right reconciliation of void and capture. | Dispatch uses that reconciliation. |
| OD-12 | Whether RD-13 is the right handling of a missing provider result. | Pending checkout holds the reservation and does not authorize again. |
| OD-13 | How long the warehouse may take to inspect a return. | No inspection deadline. |

Wishlist, reviews, coupons, exchanges, promotions, partial shipment, backorder, and multiple warehouses stay out of scope. They are not open decisions. They require a change to the Phase 1 vision before they enter the model.

## Coverage

Every functional requirement and business rule has a home. The primary home is listed. Workflows and other contexts still participate where the storms say they do.

| Requirement | Home |
|---|---|
| FR-01, FR-02, FR-03, BR-01 | Catalogue. Product and StandardShippingCharge. |
| FR-04, FR-05, FR-06, BR-04, BR-05 | Cart. |
| FR-07, FR-08, BR-02, BR-03, BR-09 | Order snapshot and commercial status. |
| FR-09, FR-10, BR-06, BR-10, BR-11, FS-01 | Checkout workflow and StockItem. |
| FR-12, FR-13, FR-14, BR-07, BR-12, FS-02, FS-06 | Checkout workflow, Order, PaymentAttempt. |
| FR-15, BR-08, BR-15, BR-26, FS-05 | Payment. |
| FR-16, FR-17, FR-21, FR-22, FR-23, BR-16, BR-17, BR-18, FS-03, FS-10 | Order gates and the cancellation workflow. |
| FR-18, FR-19, FR-20, BR-13, BR-14, FS-04 | Dispatch workflow and Shipment. |
| FR-24 through FR-27, BR-19 through BR-24, FS-07, FS-08 | ReturnLedger and the return and fault workflows. |
| FR-28, BR-25 | Notification. |
| FR-11, FR-29, BR-27 | Order story, order total on the snapshot. |
| NFR-01, NFR-08, FS-09, AC-12 | The order and the payment attempt remain. The story reads them. |
| NFR-02, AC-04 | Payment idempotency and the checkout key. |
| NFR-03, AC-02 | StockItem. |
| NFR-04 | The story may lag. It is the one place to look. |
| NFR-05 | No card data in Payment. The story shows the minimum purchaser and address detail. |
| NFR-06, AC-01, AC-03 | Checkout ends in confirmed, rejected, payment attempt, or pending. |
| NFR-07 | Each failure workflow names the owner of money and of stock. |
| AC-05, AC-06, AC-07 | Cancellation workflow. |
| AC-08 | Dispatch workflow. |
| AC-09, AC-10, AC-11 | Return and fault workflows. |

## What Phase 3 is free to design

Phase 3 can choose stores, message transport, identity technology, API shape, and how a saga process is hosted. It should keep these business constraints:

- Database per service, and no shared order or stock model.
- The synchronous waits listed in the context map, and no extra synchronous chain on the browse path.
- Idempotent application of a confirmation and of a provider result.
- The snapshot, the cancellation gates, and the separation of refund from restock.
- Open decisions left open, or brought back as a business-model change before they are coded.

Phase 3 is the point to draw the technical architecture. This phase stops at the domain.
