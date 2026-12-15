# Quality attributes

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Recommended targets, pending any business change |
| Updated | 2026-12-15 |

Phase 1 states qualities and does not state numbers. Every number in this document is a recommendation for the learning platform. It is not a customer promise and it is not a change to the business model. A number that is wrong should be replaced here before it is used as a test threshold.

The principles below are the constraints the rest of the architecture follows.

## Principles

1. A service owns its data. No service reads or writes another service's tables.
2. There is no shared kernel. Identifiers and integration event names are the published language. Aggregates are not.
3. A call waits only where the context map already says the next business step depends on the answer.
4. A confirmation key and a provider result are applied once.
5. The order snapshot has no update command.
6. A refund and a restock are separate facts. Neither is reversed to hide a gap in the other.
7. An unknown payment result is reconciled. It is not retried as a new authorize or a new capture.
8. The order story may lag. It is the one place to read the latest known facts, and it writes none of them.
9. Card numbers, CVV, and reusable card tokens are not stored and are not logged.
10. A pattern is introduced where a CommerceFlow failure needs it. CQRS is the order story. A cache is not introduced for stock or money.

## Recommended measures

| Quality | Recommendation | Label |
|---|---|---|
| Checkout latency, healthy dependencies | The gateway returns a terminal checkout outcome, or an explicit pending outcome, within 3 seconds at the 95th percentile. | Recommendation. Phase 1 has no latency target. |
| Checkout budget | 10 seconds is the end-to-end deadline. Past that, the shopper is told the result is not known yet if money was requested, or that checkout was refused if money was not requested. | Recommendation. |
| Authorize or capture call | 8 seconds. On timeout the saga stays pending and reconciles. | Recommendation. Implements RD-13. |
| Catalogue browse | 300 milliseconds at the 95th percentile from the gateway when the Catalogue database is healthy. | Recommendation. |
| Single charge and single order | 100 percent of duplicate confirmation keys and duplicate provider results produce the first outcome. | This restates BR-07 and BR-08. The percentage is the test bar, not a new rule. |
| Stock honesty | Concurrent checkout tests produce zero oversells. Available quantity matches the `StockItem` invariant. | This restates NFR-03 and FS-01. |
| Durability of a commitment | 100 percent of orders that reached `OrderConfirmed` remain readable by reference after a later step fails. | This restates NFR-01 and AC-12. |
| Availability | No business availability target exists. The first operational target, if one is later approved, is 99.5 percent monthly for the gateway, excluding planned maintenance. | Recommendation. Do not treat this as agreed. |
| Recovery point | A committed local transaction is not lost when the process crashes before a message is published. The outbox is the mechanism. | Architecture requirement derived from the crash cases in the workflows. |
| Guest session | 24 hours of inactivity, then the guest cart is gone. | Technical default for OD-06. Not a business rule. |

## Scenarios

### Payment provider goes silent during checkout

| | |
|---|---|
| Quality | Recoverable failure, honest checkout (NFR-06, NFR-07, RD-13) |
| Stimulus | Authorize is sent and no definite result returns before the 8 second call timeout. |
| Environment | Catalogue and Inventory are healthy. One checkout is in progress. The provider is slow or partitioned. |
| Affected component | Ordering checkout saga and Payment. |
| Expected response | Payment records the attempt as unknown. Ordering keeps the reservation against the checkout reference, does not authorize again, and tells the shopper the result is not known yet. A later definite result is applied once. A definite decline then releases stock and records a payment attempt. |
| Measure | Zero second authorizations for that checkout reference. The shopper response is either confirmed, refused, a payment attempt, or pending. It is never an empty error. |

### Two shoppers take the last unit

| | |
|---|---|
| Quality | Stock honesty (NFR-03, FS-01, AC-02) |
| Stimulus | Two confirmations for the same SKU arrive while available quantity is 1. |
| Environment | Inventory is the only writer of that `StockItem`. |
| Affected component | `StockItem`. |
| Expected response | One reservation is held. The other confirmation is rejected with that SKU named, and no authorization is attempted for the loser. Holds already taken on other SKUs of the losing checkout are released. |
| Measure | Available quantity never goes below zero. Exactly one of the two checkouts proceeds to payment. |

### Capture fails at dispatch

| | |
|---|---|
| Quality | Honest shipment (BR-13, BR-14, FS-04) |
| Stimulus | Payment returns a definite capture failure. |
| Environment | The order is Picking, the dispatch gate was granted, the parcel is packed. |
| Affected component | Fulfilment dispatch saga, Payment, Ordering. |
| Expected response | Handover is not confirmed. The parcel stays in the warehouse. Support is alerted. The shopper is not sent a shipped email. The dispatch gate clears so support can void-cancel. No second capture is started (OD-02). |
| Measure | Zero `OrderDispatched` events for that order. One support alert. Authorization remains uncaptured until a later void or a later business decision. |

### Broker is unavailable after a local commit

| | |
|---|---|
| Quality | Durability (NFR-01) and at-least-once delivery |
| Stimulus | Ordering commits `OrderConfirmed` and the outbox row. RabbitMQ then refuses connections. |
| Environment | The Ordering database is up. The broker is down. |
| Affected component | Ordering outbox relay, Notification, the order story. |
| Expected response | The order remains. The shopper can be told the order is confirmed by the synchronous response already returned. Email and the projection catch up when the broker returns. The outbox row is not deleted until the broker accepts the publish, with publisher confirms enabled. |
| Measure | After recovery, Notification and the story each observe the event once as a business fact. A duplicate delivery does not send a second email. |

### Process crashes after commit and before publish

| | |
|---|---|
| Quality | Recoverable failure |
| Stimulus | The database transaction commits. The process dies before the relay publishes. |
| Environment | Any service that publishes an integration event. |
| Affected component | That service's outbox. |
| Expected response | Restart loads the unpublished row and publishes it. Consumers apply it idempotently. |
| Measure | The business fact exists once in the owner and at least once on the wire. Consumers' stored identities make the effect once. |

### Duplicate refund

| | |
|---|---|
| Quality | Single charge (NFR-02, BR-08, FS-05) |
| Stimulus | The same return or fault reference is submitted to Payment twice, or the provider callback is delivered twice. |
| Environment | The payment is captured. |
| Affected component | `Payment`. |
| Expected response | One refund movement. The sum of refunds stays at or below the captured amount. |
| Measure | One provider refund for that reference. The second request returns the first result. |

### Inventory is down at checkout

| | |
|---|---|
| Quality | Honest checkout (NFR-06, FS-01) |
| Stimulus | Ordering cannot complete `ReserveStock`. |
| Environment | Payment is healthy. |
| Affected component | Ordering checkout saga. |
| Expected response | Checkout is refused before authorization. Any hold already taken for this checkout is released by retry. The shopper is told the offer or the stock could not be confirmed. |
| Measure | Zero authorizations for a checkout that did not hold every line. |

### Shopper looks up an order while a step is unfinished

| | |
|---|---|
| Quality | One order story (NFR-04, NFR-08, AC-12) |
| Stimulus | Support or the shopper reads the order after confirmation, while void, email, or shipment progress is incomplete. |
| Environment | The projection has the last facts it received. A source may be down. |
| Affected component | Order story in Ordering. |
| Expected response | The response shows commercial status, the payment result it knows, and the shipment result it knows. A missing part is reported as not known yet. Previously projected facts remain. |
| Measure | The confirmed order reference still resolves. The projection does not invent Dispatched. |
