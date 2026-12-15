# ADR 0007 — Saga ownership without a central orchestrator

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

Checkout, dispatch, cancellation, and returns cross services and have compensations. Email and the order story do not. The domain workflows already assign orchestration to the context that branches on a refusal, and choreography to consumers that only react.

## Decision

Process state lives in the deciding service. Ordering stores checkout and cancellation. Fulfilment stores dispatch, delivery acknowledgement, and return coordination. Notification and the order story subscribe. No seventh service runs the sagas. There is no shared transaction across the participants.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Choreography for checkout | Each context would guess whether to release stock. BR-11 and FS-01 need one coordinator. |
| A central process manager | Another place to fail, and a second owner of the confirmation key. |
| Orchestration for email | A mail failure would be allowed to compensate the sale. The business rule is the opposite. |

## Consequences

A crash resumes the same process row. Authorize, capture, void, and refund are not repeated as new operations. Unknown payment results stay pending (RD-13). Void closes when capture succeeds (RD-12). The sequence diagrams in the workflow document are the technical placement of the domain workflows, not a new business process.
