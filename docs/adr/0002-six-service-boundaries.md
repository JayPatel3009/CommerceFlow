# ADR 0002 — Six service boundaries

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

The domain model separates nine contexts and recommends six deployable services so catalogue, stock, payment, the warehouse, and email can fail apart. Bounded contexts are not automatically services.

## Decision

Deploy Catalogue, Ordering, Inventory, Payment, Fulfilment, and Notification. Ordering hosts Cart, Customer Account, Order, the checkout and cancellation processes, and the order story. Fulfilment hosts Shipment and ReturnLedger as separate aggregates. There is no central saga service.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Catalogue inside Ordering | Sound if six processes get in the way of learning. It hides the failure where the offer cannot be read while stock and payment are healthy. That failure is already named. |
| One service per context | Cart, account, returns, and the story have no independent outage the business has asked to survive. Extra services add health and tracing cost. |
| One modular process | Protects the language and hides FS-02, FS-04, and FS-05 inside one local transaction. |
| A seventh orchestrator | Checkout is Ordering's decision. Dispatch is Fulfilment's decision. A new process would own the confirmation key twice. |

## Consequences

Returns ships on the warehouse cadence until that coupling hurts. The order story must not gain a command that writes commercial status. Split a hosted context out only when its release pressure is real.
