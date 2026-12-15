# Messaging architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

RabbitMQ is the broker. Wolverine is the .NET library that publishes, consumes, and stores the outbox and inbox in the service's own PostgreSQL database. The licence check and the rejected alternatives are in the [technology stack](technology-stack.md) and in [ADR 0005](../adr/0005-messaging-wolverine-and-rabbitmq.md).

Messages are for facts the shopper does not have to watch, and for commands that must be retried until they apply once. They are not a replacement for the synchronous waits in the [API architecture](api-architecture.md).

## Domain events and integration events

A domain event is a fact the aggregate records inside its own transaction. It can be handled in process. It is not a wire contract.

An integration event is a fact another service is allowed to hear. The application use case copies the fields the contract allows into the outbox, in the same database transaction as the aggregate change. The names are the event names in the bounded-context documents. Payloads carry identifiers and the business facts from the context map. They do not carry an aggregate, a provider payload, or a card number.

## Topology

One topic exchange per publishing service, named for that service. Consumers bind a queue with a routing key for the event types they handle. Each consumer has its own queue. Notification's queue and the order story's queue both receive `OrderConfirmed`. Neither consumes from the other's queue.

| Exchange | Published by | Consumed by |
|---|---|---|
| `catalogue` | Catalogue | Inventory, for `SkuPublished` |
| `ordering` | Ordering | Fulfilment, Notification, and Ordering's own story handlers |
| `inventory` | Inventory | Ordering's story |
| `payment` | Payment | Ordering's story, Notification |
| `fulfilment` | Fulfilment, including Returns | Inventory, Payment for refund commands where the command is asynchronous, Ordering's story, Notification |

Commands that must be retried and are not on the synchronous path are messages too: `RecordQuantityDispatched`, `MarkResellable`, `RefundPayment` after a return decision, and `OpenStockBucket`. A command message names one consumer. It is not a broadcast.

Wolverine may declare the topology in development. Production declares it explicitly so a missing binding fails a deployment check instead of dropping a message. Publisher confirms and confirmation tracking are on. Wolverine documents that without them the outbox can delete a row before the broker accepts the publish.

## Transactional outbox

The pattern is required wherever a service commits a fact that another service must eventually see, and a crash between the commit and the publish is a realistic failure. That is every integration event in the table above.

The flow:

1. The use case changes the aggregate and writes the outbox row in one local transaction.
2. The transaction commits. The shopper or the operator can be answered from that local commit when the call is synchronous.
3. A relay publishes the row and deletes it only after the broker confirms.
4. If the process dies after the commit, the relay publishes on restart.

The outbox is not used for the synchronous HTTP reserve or authorize. Those calls have their own idempotency. The outbox is used for the facts that follow the local commit, such as `OrderConfirmed` after the order row exists.

## Inbox and idempotent consumers

Delivery is at-least-once. A consumer treats the message identity as a primary key in its inbox, or as the business identity the aggregate already enforces.

| Consumer concern | Identity that makes the effect once |
|---|---|
| Notification | Source event id plus kind |
| Order story | Source event id. Re-applying the same fact does not change the story. |
| Open a zero bucket | SKU identity |
| Record quantity dispatched | Order reference plus SKU |
| Mark resellable | Inspection identity |
| Refund | Return or fault reference |
| Provider callback | Provider result identity |

The inbox stores the identity in the same transaction as the consumer's own write. A duplicate delivery finds the identity and acknowledges the message without a second effect.

## Acknowledgement, retry, and poison

A consumer acknowledges after the local transaction commits. A failure before that leaves the message unacknowledged, and Wolverine retries with exponential backoff. The retry delays are short at first and capped, so a down database does not become a hot loop.

A message that still fails after the retry budget, or that fails because the payload cannot be understood, goes to that queue's dead-letter queue. An operator can see the count. Replaying a dead letter is a deliberate action. A poison message is not retried forever.

Business refusals are not poison. `StockReservationRejected` is a result. A refund that Payment refuses because it would exceed the capture is a business result to record on the story, not a message to retry until the amount changes.

## Ordering

There is no global order across services. Inside one aggregate, the concurrency token is the order that matters. Two reserves of one SKU are serialized by `StockItem`. Two cancels and a pick are serialized by `Order`.

Consumers do not assume that `OrderDispatched` arrives before a tracking event from a parallel path in a way that lets them invent status. The story applies each fact it understands. A fact that arrives before the row it decorates waits and retries. It does not create a second order.

## Versioning

Every integration event carries a schema version. Additive fields are optional for old consumers. Removing a field, changing a type, or changing the meaning of a name is a new version, published under a new type name or an explicit version the consumer selects. Publishers keep the previous version until the consumers named in the context map have moved.

The contract test is a checked-in JSON schema per event version and a test that the sample payload matches it. A change to the schema without a version bump fails the test.

## Correlation and causation

Every message carries:

- the correlation id from the originating HTTP call, when there was one
- the causation id of the message or command that led to this one
- the business reference: checkout reference or order reference

A warehouse command that starts hours later starts a new correlation id and still carries the order reference. The order reference is how a human finds the trace. The correlation id is how a tool stitches one request.

## What is deliberately not messaged

- Browse.
- The cart.
- The offer read, the reserve, and the authorize on the confirm path.
- The picking gate.
- The capture call inside dispatch.

Putting those on the broker would make the shopper wait on a queue, and it would make an unknown payment result look like a message to send twice.
