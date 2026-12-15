# ADR 0006 — Transactional outbox and idempotent inbox

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

A service can commit an order and crash before `OrderConfirmed` reaches the broker. Consumers can see the same message twice. Both are normal. The business rules forbid a second order, a second capture, a second refund, and a second email as a second business fact.

## Decision

Every integration event is written to an outbox table in the same local transaction as the aggregate change. A relay publishes after commit and deletes the row only after the broker confirms. Consumers record a business identity, or a message identity, in the same transaction as their own write, and acknowledge only after that commit. Duplicate delivery is a no-op. Messages that exceed the retry budget go to a dead-letter queue.

The synchronous reserve and authorize calls are not outbox messages. They are idempotent HTTP calls. The outbox carries the facts that follow the local commit.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Publish inside the database transaction via a distributed transaction | Couples the database to the broker and is the tool the domain model avoided. |
| Publish after commit with no outbox | The crash window is exactly the failure the workflows describe. The event is lost. |
| At-most-once delivery | A lost `OrderConfirmed` means no email and no story update, with no record that the fact was unpublished. |

## Consequences

At-least-once delivery is the contract. Idempotency is mandatory for every consumer. Publisher confirms are part of the decision, because without them the outbox can delete a row the broker never accepted. Wolverine's RabbitMQ performance notes are the source of that constraint.
