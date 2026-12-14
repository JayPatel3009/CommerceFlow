# Context map

| | |
|---|---|
| Phase | 2 — Domain discovery |
| Status | Proposed domain model |
| Updated | 2026-12-15 |

This map relates the contexts in [bounded contexts](bounded-contexts.md). Patterns are used in the DDD sense.

- **Customer-Supplier.** The upstream context supplies a fact or a decision. The downstream context must handle a refusal. The supplier does not weaken its invariant to make the customer easier.
- **Open Host Service.** The upstream context offers a stable set of facts for several consumers.
- **Published Language.** The names in [ubiquitous language](ubiquitous-language.md) and the events in [event storming](event-storming.md) are the shared vocabulary. Payloads below are the business facts that move, not a technical contract.
- **Conformist.** The downstream context takes the upstream language as it is.
- **Anti-Corruption Layer.** A translation sits on CommerceFlow's side of an external party, or on the edge of the order story, so foreign words do not enter the context.
- **Shared Kernel.** Not used. A shared kernel would mean two contexts change one model together. The SKU identity is a published identifier, not a shared model. Money as an amount and a currency is a value each context can express. It is not a shared order entity.

No relationship below requires one context to read another context's store.

```mermaid
flowchart LR
  Catalogue[Catalogue]
  Cart[Cart]
  Account[CustomerAccount]
  Order[Order]
  Inventory[Inventory]
  Payment[Payment]
  Fulfilment[Fulfilment]
  Returns[Returns]
  Notification[Notification]
  Story[OrderStory]
  Provider[PaymentProvider]
  Carrier[Carrier]
  Catalogue -->|offer facts| Cart
  Catalogue -->|offer facts| Order
  Catalogue -->|SKU identity| Inventory
  Account -->|customer reference| Cart
  Account -->|customer reference| Order
  Cart -->|selection| Order
  Order -->|reserve or release| Inventory
  Order -->|authorize or void| Payment
  Order -->|milestones| Fulfilment
  Fulfilment -->|capture| Payment
  Fulfilment -->|quantity dispatched| Inventory
  Fulfilment -->|delivered or lost| Returns
  Returns -->|refund amount| Payment
  Returns -->|mark resellable| Inventory
  Payment -->|provider language| Provider
  Fulfilment -->|carrier language| Carrier
  Order --> Story
  Payment --> Story
  Inventory --> Story
  Fulfilment --> Story
  Returns --> Story
  Order --> Notification
  Payment --> Notification
  Fulfilment --> Notification
  Returns --> Notification
```

## Relationships

### Catalogue supplies the offer

| | |
|---|---|
| Upstream | Catalogue |
| Downstream | Cart, Order, and Inventory |
| Pattern | Open Host Service and Published Language, with Cart and Order as customers |
| Information | SKU identity, product identity, SKU name, current list price, whether the SKU is orderable, current standard shipping charge. Inventory receives the SKU identity only. |
| Ownership | Catalogue owns the current values. Order copies name, price, and shipping onto the snapshot and then owns the copy. |
| Style | A synchronous read when the shopper is looking at a cart or confirming a checkout. The confirmation reads the price it will snapshot (RD-03). Inventory may learn a new SKU from SkuPublished and open a zero bucket. That follow-up can lag. |
| Failure | If Catalogue cannot answer at confirmation, the checkout is refused before any reservation. The shopper is told the offer could not be confirmed (NFR-06). A lagging zero bucket refuses a reservation until it exists, which is the same shopper-visible result as no stock. |

### Customer Account supplies a reference

| | |
|---|---|
| Upstream | Customer Account |
| Downstream | Cart and Order |
| Pattern | Customer-Supplier. The downstream conforms to the customer reference and does not take ownership of the account. |
| Information | Customer reference, and only when the shopper is registered. |
| Ownership | The account owns the identity. The cart stores the reference as its owner. The order stores the reference beside the purchaser snapshot. |
| Style | Synchronous read at registration-sensitive commands: open the persistent cart, stamp an order. |
| Failure | A guest needs no account. If a registered shopper's account cannot be read, the persistent cart cannot be opened. Guest checkout is still the path that needs no account. |

### Cart supplies the selection

| | |
|---|---|
| Upstream | Cart |
| Downstream | Order |
| Pattern | Customer-Supplier |
| Information | SKU identities and quantities. Not prices. |
| Ownership | Cart owns the selection until Order confirms an order, then asks the cart to clear (RD-08). |
| Style | Synchronous read inside ConfirmCheckout, because the shopper is waiting and the lines are the reservation request. |
| Failure | An empty cart refuses the checkout before reservation. If the cart cannot be read, the checkout is refused and no stock is held. |

### Order asks Inventory to promise stock

| | |
|---|---|
| Upstream | Inventory, for the accept or refuse decision |
| Downstream | Order, which must live with the refusal |
| Pattern | Customer-Supplier |
| Information | Checkout reference, SKU, quantity. The result is reserved or rejected. Release sends the same identity. Dispatch of quantity sends the order reference, the SKU, and the quantity. |
| Ownership | Inventory owns available stock and the reservation. Order owns the fact that its commitment required those holds. |
| Style | Synchronous on the confirm path and on the cancel path. The shopper is waiting, and authorization must not start without the holds (BR-11). RecordQuantityDispatched can be retried after handover. Available stock is already reduced, so a lag does not sell the unit twice. It must complete so a later release cannot free a unit that has shipped. |
| Coupling | Checkout is blocked when Inventory is unavailable. That is accepted: selling without a hold would break FS-01. The compensation risk is a hold with no finished checkout. The checkout reference owns that hold until release or confirmation (NFR-07). |

### Order and Fulfilment ask Payment to move money

| | |
|---|---|
| Upstream | Payment, for the money result |
| Downstream | Order for authorization and void. Fulfilment for capture. Returns for the refund amount, with Payment still the supplier of the movement. |
| Pattern | Customer-Supplier inside CommerceFlow. Anti-Corruption Layer between Payment and the payment provider. |
| Information | Commerce reference, amount, currency, and which operation. The provider reference comes back and stays in Payment. Decline and unavailable are definite results. |
| Ownership | Payment owns the money record. The caller owns the reason the operation was requested. |
| Style | Synchronous where the next business step depends on the result: authorize before telling the shopper the order exists, capture before handover, void before treating cancellation as financially finished. A duplicate or late provider callback is applied as the same result. |
| Failure | A definite authorization failure is FS-02. An unknown result stays checkout pending (RD-13). Capture failure is FS-04. Payment unavailable at dispatch does not confirm handover. A void or refund that has no definite result is retried for the same request. It is not a second movement. |

Provider words such as processor codes, card brand payloads, and card numbers stop at the anti-corruption boundary. Order learns authorized, declined, unavailable, captured, capture failed, voided, or refunded.

### Order and Fulfilment coordinate the warehouse

| | |
|---|---|
| Upstream | Order, for permission to pick, the snapshot, and the commercial milestones |
| Downstream | Fulfilment |
| Pattern | Customer-Supplier. Each side keeps its own aggregate. |
| Information | Order reference, lines, ship-to snapshot, PickingStarted, the dispatch gate outcome, delivery as a commercial milestone. Fulfilment returns packed, held, handed over, tracking, delivered, and lost. |
| Ownership | Order owns commercial status. Fulfilment owns shipment progress. |
| Style | StartPicking is synchronous so the operator and a shopper cancellation meet on the order. Later warehouse steps publish their facts. Dispatch capture is synchronous inside the dispatch decision, as described in the payment relationship. |
| Coupling | If Order is unavailable, picking does not start. That protects FS-10. If Fulfilment lags after PickingStarted, the shopper is already unable to cancel and the warehouse catches up. That lag is visible on the order story as picking started without warehouse progress yet. |

### Fulfilment tells Inventory the quantity has shipped

| | |
|---|---|
| Upstream | Fulfilment, for the fact of handover |
| Downstream | Inventory |
| Pattern | Customer-Supplier |
| Information | Order reference, SKU, quantity, after handover is confirmed. |
| Ownership | Inventory owns the reservation state. After this command the quantity is dispatched, not reserved. |
| Style | Retried command after handover. Eventual for the reservation label. Strong for available stock, which was already reduced at reserve time. |
| Failure | A retry until the reservation is marked dispatched. A cancel must not release that quantity once handover is confirmed. The order is already Dispatched, so void-style cancel is refused. |

### Delivery opens returns

| | |
|---|---|
| Upstream | Fulfilment for delivery or loss. Order for the snapshot. |
| Downstream | Returns |
| Pattern | Customer-Supplier. Returns conforms to the delivered quantities and the snapshot. |
| Information | Order reference, delivered quantities, delivery time, unit prices, shipping charge. Loss is a fault input. |
| Ownership | Returns owns the ledger and the decisions. The snapshot copy on the ledger is a copy. |
| Style | Asynchronous after ShipmentDelivered or ShipmentLost. A return request that arrives before the ledger has opened is refused or waited until the ledger exists. The shopper-facing rule is the delivery time plus 30 days, not the moment the projection caught up. |
| Failure | If the ledger is late, RequestReturn cannot be judged yet. The order story shows delivery from Fulfilment so support can see why. |

### Returns asks for money and for restock

| | |
|---|---|
| Upstream | Returns, for the decision |
| Downstream | Payment and Inventory |
| Pattern | Customer-Supplier |
| Information | RefundDue: order reference, amount, and the return or fault reference. MarkResellable: SKU and quantity, only when the warehouse has judged the units resellable. |
| Ownership | Returns owns the reason and the amount. Payment owns the movement. Inventory owns the available quantity. |
| Style | Commands, retried until the target has applied them once. They are independent of each other (RD-10). |
| Failure | A refund retry uses the same return or fault reference so BR-08 holds. A restock retry uses the same inspection decision. A failed refund does not roll back an acceptance, and a failed restock does not roll back a refund. The order story shows which of the two is still outstanding (NFR-07). |

### Notification conforms

| | |
|---|---|
| Upstream | Order, Payment, Fulfilment, Returns |
| Downstream | Notification |
| Pattern | Conformist on the Published Language |
| Information | The event, the purchaser snapshot email when the message is to the shopper, and the commerce reference. |
| Ownership | The upstream context owns the fact. Notification owns the tell-request. |
| Style | Asynchronous. A failure to email does not undo the business fact. |
| Failure | The notification is retried as the same request. The shopper can still look up the order story when email is late. |

Events that request a shopper email: OrderConfirmed, PaymentDeclined, OrderCancelled, OrderDispatched, OrderDelivered, ReturnAccepted, ReturnRejected, PaymentRefunded.

SupportAlerted follows PaymentCaptureFailed, and follows a compensation that remains unfinished long enough that support must see it. The wait for "long enough" is an operational timeout in a later phase. The business outcome that support can see the story is already required (NFR-08).

### The order story translates

| | |
|---|---|
| Upstream | Order, Payment, Inventory, Fulfilment, Returns |
| Downstream | The order story projection |
| Pattern | Anti-Corruption Layer into order language, then a conformist projection |
| Information | The facts listed for the story in the bounded-context document. Provider codes become authorized, declined, captured, voided, refunded, or capture failed. Carrier wording becomes shipment progress. |
| Ownership | Each source owns its fact. The projection owns the assembled view and may lag. |
| Style | Asynchronous. Guest lookup and support lookup read the projection. When a fact is missing, the story says that part is not known yet rather than inventing a status (NFR-06, AC-12). |
| Failure | A source being down stops new facts from arriving. It does not remove facts already projected. Support can still explain the last known story (NFR-01). |

## Synchronous work on the shopper and warehouse path

These are the synchronous crossings this model accepts, and why.

| Crossing | Why it waits |
|---|---|
| Confirm reads Catalogue, Cart, then Inventory, then Payment | The shopper must hear a definite outcome, and authorization is illegal without the holds. |
| StartPicking waits on Order | So a shopper cancellation cannot succeed after picking has started. |
| Dispatch waits on Payment capture | Handover before capture would break BR-13. |
| Cancel waits on the Order decision | The gate is the commercial rule. Void and release then run, and are retried if the first attempt has no result. |

Everything else is an event or a retried command that the shopper does not have to watch: email, the projection, marking quantity dispatched, opening the return ledger, and creating a zero stock bucket.

## Shared kernel

No shared kernel is recommended.

The tempting versions, and why they fail:

- A shared Order entity that Inventory and Payment both edit. They would couple stock contention to card capture and would invite a shared database.
- A shared SKU class with price and quantity together. That undoes RD-02.
- A shared library of aggregates. A published language of identifiers and event names is enough. A library of behaviour becomes a kernel the moment two contexts must ship a change together.

## Coupling that will hurt if it is ignored

| Risk | What keeps it inside the model |
|---|---|
| Catalogue deployed with a price change that orders read mid-confirm | The snapshot is the price returned for that confirmation. A later change is a later confirmation. |
| Inventory holds stock and the process crashes | The checkout reference owns the hold. Recovery releases it or confirms the order. It does not reserve again. |
| Capture succeeds and handover is not recorded | The dispatch decision stands. Handover is retried. A business choice to keep the goods is a fault, not a crash path. |
| Refund recorded and restock not recorded, or the reverse | They are separate facts. The story shows the gap. Neither is reversed to hide the gap. |
| Notification or the projection is down | The commercial record remains. Email and the story catch up. |
