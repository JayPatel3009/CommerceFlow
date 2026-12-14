# Business capabilities

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

A capability is something the business must be able to do. It is not a service, a database, or a bounded context. The context cut is in [bounded contexts](bounded-contexts.md). The storms that produced this list are in [event storming](event-storming.md).

Classification:

- **Core.** The promise CommerceFlow makes, and the rules that make that promise true: one unit sold once, one confirmation one order, money moved once, and a coherent explanation when the promise breaks.
- **Supporting.** Required to sell and deliver physical goods, with language of its own, and with less of the commitment risk.
- **Generic.** Every retailer needs it, and CommerceFlow's rules do not make it distinctive. It still has to be correct.

Promotions, wishlists, reviews, exchanges, and marketplace selling are absent because they are out of scope in [vision and scope](../requirements/01-vision-and-scope.md).

## Capability map

```mermaid
flowchart TD
  offer[OfferTheCatalogue]
  cart[HoldASelection]
  account[RecogniseAShopper]
  commit[CommitAnOrder]
  stock[PromiseStock]
  money[CommitAndReturnMoney]
  cards[ExecuteCardPayments]
  fulfil[FulfilAndHandOver]
  aftersales[MakeReturnsAndFaultsRight]
  tell[TellTheShopper]
  story[ExplainTheOrder]
  offer --> cart
  offer --> commit
  account --> cart
  cart --> commit
  commit --> stock
  commit --> money
  money --> cards
  commit --> fulfil
  fulfil --> money
  fulfil --> stock
  aftersales --> money
  aftersales --> stock
  commit --> tell
  money --> tell
  fulfil --> tell
  aftersales --> tell
  commit --> story
  stock --> story
  money --> story
  fulfil --> story
  aftersales --> story
```

## Offer the catalogue

| | |
|---|---|
| Class | Supporting |
| Purpose | Let a shopper see what CommerceFlow sells and the current tax-inclusive list price. |
| Problem | A shopper cannot commit to a SKU that is unpublished or unpriced, and a later price change must not rewrite an order. |
| Responsibilities | Publish products and SKUs. Set the current list price of a SKU. Set the one standard shipping charge. Answer whether a SKU is orderable right now. |
| Rules | BR-01, BR-03, BR-27, FR-01 through FR-03. |
| Depends on | Nothing inside CommerceFlow. The selling currency is configuration for one market. |
| Advantage | Low. List price without promotions is ordinary retail. The snapshot rule is what protects the promise, and that rule belongs to committing an order. |

Price stays inside this capability. A separate pricing capability would exist to evaluate promotions, tiers, or coupons. Those are out of scope. The current list price is part of offering the SKU.

## Hold a selection

| | |
|---|---|
| Class | Supporting |
| Purpose | Let a shopper gather SKU quantities before any commitment. |
| Problem | If a cart reserved stock, abandoned sessions would lock the last unit. If a cart took payment, browsing would charge the shopper. |
| Responsibilities | Add, change, and remove quantities. Keep a guest cart for the shopping session. Keep one registered cart until a confirmed order or until the shopper clears it. Show the current list price without storing it as a commitment. |
| Rules | BR-04, BR-05, FR-04 through FR-06, RD-03, RD-08, RD-14. |
| Depends on | Offer the catalogue, for orderability and the current price. Recognise a shopper, for the persistent cart. |
| Advantage | Low. The rule that the cart holds nothing is what keeps the stock promise honest. |

## Recognise a shopper

| | |
|---|---|
| Class | Generic |
| Purpose | Tell a guest from a registered customer, and give the registered customer one cart and a history of orders placed on the account. |
| Problem | Purchase must work without an account, and a later account change must not rewrite a placed order (D-03). |
| Responsibilities | Register a customer. Own the identity that a persistent cart and later orders can refer to. |
| Rules | D-03, FR-06, FR-11. The order still stores a purchaser snapshot either way. |
| Depends on | Nothing at registration. Commit an order stamps the customer reference when the shopper is registered. |
| Advantage | None. Identity is generic. The narrow scope is OD-04: no address book and no later claim of a guest order in this model. |

## Commit an order

| | |
|---|---|
| Class | Core |
| Purpose | Turn a confirmation into one accepted commitment, or into a clear refusal. |
| Problem | Two confirmations must not create two orders. A refusal must be distinguishable from a confirmed order. The shopper must not be left unsure which of those happened. |
| Responsibilities | Accept purchaser and ship-to details. Snapshot the commercial facts. Ask for a full reservation before payment. Confirm the order when authorization succeeds. Keep a payment attempt when authorization definitely fails. Enforce shopper and support cancellation rights. Remember that a confirmed order stays on record. |
| Rules | D-03, D-04, D-05, BR-02, BR-03, BR-06, BR-07, BR-09, BR-11, BR-12, BR-16 through BR-18, FR-07 through FR-14, FS-02, FS-06, FS-09, FS-10, NFR-01, NFR-06. |
| Depends on | Offer the catalogue for the facts being snapshotted. Promise stock for the hold. Commit and return money for the authorization result. |
| Advantage | High for this business. The commitment point, the snapshot, and the cancellation gates are the commercial policy. |

## Promise stock

| | |
|---|---|
| Class | Core |
| Purpose | Sell the last unit once, and return a unit to sale only when it can actually be sold. |
| Problem | Two shoppers can confirm the last unit together. A reserved unit, a shipped unit, and an unsellable unit must stay out of the available count. |
| Responsibilities | Hold a full-quantity reservation per line or refuse that line. Release a hold when checkout fails or the order is cancelled before dispatch. Move a hold into the shipment at dispatch. Increase available stock only when the warehouse marks quantity resellable. |
| Rules | BR-06, BR-10, BR-24, FR-09, FR-10, FR-25, FS-01, NFR-03. |
| Depends on | The SKU identity from offering the catalogue. The checkout reference or order reference from committing an order. A mark-resellable decision from returns and faults. |
| Advantage | High. "The last unit is sold once" is an explicit objective. How quantity first arrives in the building is OD-01. |

## Commit and return money

| | |
|---|---|
| Class | Core |
| Purpose | Take a hold at confirmation, take the money at dispatch, and give money back only by the operation that matches what happened. |
| Problem | Capturing at checkout would turn every early cancellation into a refund. Voiding a capture, or refunding an authorization, would move the wrong money. A repeated result would charge or refund twice. |
| Responsibilities | Decide when to authorize, capture, void, and refund. Authorize only after a full reservation. Capture as part of dispatch, before handover. Void only an uncaptured authorization. Refund only captured money, for an amount the after-sales rules name. Treat one provider result as one movement. |
| Rules | D-04, BR-08, BR-11 through BR-15, BR-20 through BR-23, BR-26, FR-12 through FR-15, FR-18, FR-19, FS-02, FS-04, FS-05, NFR-02, NFR-07. |
| Depends on | A confirmed reservation before authorization. A dispatch decision before capture. A return or fault decision before a refund amount is known. |
| Advantage | High. Authorize-then-capture at dispatch is a deliberate commercial policy. The card network itself is generic and is the next capability. |

The boundary inside this capability matters. The policy of when money moves is core. The conversation with the card provider is generic. Those are split below so the later context cut does not treat a payment provider as a product advantage.

## Execute card payments

| | |
|---|---|
| Class | Generic |
| Purpose | Ask an external provider to authorize, capture, void, and refund, and record the result. |
| Problem | Provider language, provider failures, and card data must stay out of the commercial snapshot. |
| Responsibilities | Translate a money command into a provider request. Store the provider reference and the result. Refuse a second application of the same result. Store no card numbers. |
| Rules | BR-08, BR-26, FR-15, NFR-02, NFR-05. |
| Depends on | Amount, currency, and the commerce reference supplied by the money policy. |
| Advantage | None. Any retailer uses a provider. Isolation still matters, because a provider outage is FS-02 and a duplicate callback is FS-05. |

## Fulfil and hand over

| | |
|---|---|
| Class | Supporting |
| Purpose | Pick, pack, and hand the whole order to one carrier at the snapshotted address, and record delivery progress. |
| Problem | A partial shipment would break the promise of one shipment. Telling the shopper the order has shipped before capture and handover would be a false promise. |
| Responsibilities | Pick only a confirmed order. Pack every line for one ship-to. Request capture and confirm handover only after capture succeeds. Hold the parcel and alert support when capture fails. Record carrier tracking, delivery, and loss. |
| Rules | D-05, BR-09, BR-13, BR-14, FR-16 through FR-20, FS-03, FS-04. |
| Depends on | The order snapshot and the permission to pick. The money capability for capture. The stock capability once quantity leaves the reservation and is in the shipment. The carrier as an external party. |
| Advantage | Moderate. All-or-nothing fulfilment and capture-before-handover are specific. Warehouse execution and carrier scans are ordinary. |

## Make returns and faults right

| | |
|---|---|
| Class | Supporting |
| Purpose | Take back delivered quantity, and refund when the rules say CommerceFlow owes money. |
| Problem | A change-of-mind refund before the goods are accepted would pay for stock that has not come back. A fault with no goods must still be paid. Restocking unsellable goods would sell them again. |
| Responsibilities | Accept a return inside 30 days for delivered quantity, including part of a line. Accept or reject the goods. Record loss, damage, not-as-described, and inability to supply after capture. Name the refund amount. Ask for restock only when units are marked resellable. |
| Rules | BR-19 through BR-24, FR-24 through FR-27, FS-07, FS-08, AC-09 through AC-11. |
| Depends on | Delivery, so the window and the delivered quantity exist. The order snapshot, for unit prices and the shipping charge. Promise stock for the resellable mark. Commit and return money for the refund. |
| Advantage | Moderate. The split between change of mind, fault, and resellable stock is specific policy. The ceiling on a partial or repeated shipping refund is OD-05. |

## Tell the shopper

| | |
|---|---|
| Class | Generic |
| Purpose | Email the purchaser when an approved outcome has happened. |
| Problem | A shopper who is not told, or who is told the parcel shipped before handover, cannot trust the promise. |
| Responsibilities | Email on confirmation, payment declined, cancellation, dispatch, delivery, return accepted, return rejected, and refund completed (BR-25). Use the purchaser snapshot email. Raise a support alert when capture fails. |
| Rules | BR-25, FR-19, FR-28. |
| Depends on | The events from commit, money, fulfilment, and after-sales. |
| Advantage | None. Email is the only channel in this model. The alert channel for support is OD-07. |

## Explain the order

| | |
|---|---|
| Class | Supporting |
| Purpose | Let support and the shopper see commercial status, money, stock, and shipment as one story. |
| Problem | Those facts change at different times. A confirmed order must remain explainable when a later step fails. |
| Responsibilities | Look up a confirmed order or a payment attempt. Answer a guest with email plus order reference. Show a registered customer their order history. Show the minimum purchaser and address detail the role needs, and no card number. |
| Rules | FR-11, FR-29, NFR-01, NFR-04, NFR-05, NFR-08, AC-12. |
| Depends on | Every capability that records a fact on the story. This capability decides none of those facts. |
| Advantage | Moderate. The requirement is coherence across separate facts, which is an objective of the business model. The capability is a read model, not a place that invents status. |

## What this classification refuses

- A capability per entity. Product, SKU, order line, and address are words inside capabilities above.
- A capability per technical component. A cache, a queue, or a database is not a business capability.
- A pricing capability while the only price is the list price.
- A tax capability while every price is tax-inclusive in one country.
- An exchange capability. After-sales returns goods and refunds money.
