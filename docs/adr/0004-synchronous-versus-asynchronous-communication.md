# ADR 0004 — Synchronous and asynchronous communication

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

The context map already lists the crossings where the next business step depends on the answer, and the crossings that may lag. Phase 3 chooses the transport. It does not add waits.

## Decision

HTTP for the synchronous waits: the offer read, reserve, authorize, the picking gate, capture, and the cancel decision. RabbitMQ for email, the order story, a new zero stock bucket, marking quantity dispatched, opening the return ledger, and the retried commands that finish a saga after the shopper has been answered. The gateway routes and authenticates. It does not orchestrate checkout. Browse calls Catalogue only.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Every crossing on the broker, including reserve and authorize | The shopper would wait on a queue, and a timeout would look like a second message to send. RD-13 forbids a second authorize. |
| HTTP for email and the projection | A mail outage would become a checkout dependency. |
| Broker request/reply for the confirm path | Hides the timeout inside the messaging library and puts the broker on the critical path of a sale. |

## Consequences

Service-to-service HTTP uses service tokens and the budgets in the resilience document. A timeout on authorize or capture is an unknown result, not a decline. Integration event names stay the ubiquitous language.
