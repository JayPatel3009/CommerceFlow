# Non-functional requirements and acceptance criteria

| | |
|---|---|
| Phase | 1 — Business requirements |
| Status | Agreed business model |
| Updated | 2026-12-15 |

These are business-level qualities and the checks that show the model is understood. Technology choices that satisfy them (tracing, idempotency keys, authorization servers, and so on) wait for Phase 3. The qualities themselves are already in scope.

Rules cited here are in [business rules and failures](04-business-rules-and-failures.md). Workflows are in [functional requirements and workflows](03-functional-requirements-and-workflows.md).

## Non-functional requirements

| ID | Quality | Business statement |
|---|---|---|
| NFR-01 | Durability of a commitment | A confirmed order remains on record if a later step fails. Support can still explain what happened. |
| NFR-02 | Single charge | The shopper is charged once for one captured order. A repeated payment result does not capture or refund again. |
| NFR-03 | Stock honesty | Available stock never includes a unit that is reserved, a unit that has shipped and has not been marked resellable, or a unit rejected as unsellable. |
| NFR-04 | One order story | The shopper and support see one coherent status when payment, stock, and shipment update at different times. |
| NFR-05 | Payment data minimisation | Card numbers are not stored. Staff see the minimum purchaser and address detail their role needs. |
| NFR-06 | Honest checkout | Checkout tells the shopper when stock or payment cannot be confirmed. The shopper is never left unsure whether a confirmed order exists. |
| NFR-07 | Recoverable failure | A declined payment, a failed capture, a lost parcel, and an unsellable return each end in the outcome defined for FS-02, FS-04, FS-07, and FS-08. They do not leave money captured and stock reserved with no owner. |
| NFR-08 | Auditability for support | For any order reference, support can answer where the order is and what happened to the money, including a failed attempt that never became a confirmed order. |

NFR-02, NFR-03, and NFR-06 are the business reasons later design will care about idempotency, a single stock promise, and a clear checkout result. This phase records the requirement. It does not choose the mechanism.

## Acceptance criteria

### Place and reserve

**AC-01 Confirmed order**

- Given a published SKU with a current price and enough available quantity
- When a guest or a registered shopper places an order
- Then one confirmed order exists after authorization, the order holds a snapshot of price, purchaser, and ship-to, and that quantity is reserved

**AC-02 Last unit**

- Given two shoppers placing an order for the last unit
- When both confirm
- Then one order is reserved and the other is rejected with no authorization

**AC-03 Authorization declined**

- Given a reserved order
- When authorization is declined or the payment provider is unavailable
- Then the reservation is released and there is no confirmed order
- And the failed attempt is still available to support

**AC-04 Duplicate confirmation or capture**

- Given the same checkout confirmation, or the same capture result, is submitted twice
- When the duplicate is processed
- Then there is still one order and at most one capture

### Cancel and dispatch

**AC-05 Shopper cancels before picking**

- Given a confirmed order that the warehouse has not started picking
- When the shopper cancels
- Then the authorization is voided and the stock is released

**AC-06 Shopper cancels after picking starts**

- Given picking has started
- When the shopper tries to cancel
- Then the order stays in fulfilment

**AC-07 Support cancels before dispatch**

- Given an order in picking
- When support cancels before dispatch
- Then the authorization is voided and the stock is released

**AC-08 Capture then dispatch**

- Given an order ready to dispatch
- When capture succeeds
- Then the shipment is confirmed and the shopper is notified
- When capture fails
- Then the shipment is not confirmed, the parcel remains with the warehouse, and support is alerted

### Return and fault

**AC-09 Change-of-mind return**

- Given a delivered order inside 30 days
- When the shopper returns part of the quantity and the warehouse accepts it as resellable
- Then that quantity is refunded at the snapshotted item price, the original shipping charge is kept, and available stock increases by the accepted quantity

**AC-10 Lost after dispatch**

- Given a delivered or dispatched order the carrier reports as lost
- When support records the fault
- Then the affected item prices and the shipping charge are refunded
- And stock does not increase

**AC-11 Unsellable return**

- Given returned goods the warehouse rejects as unsellable
- When the return is closed
- Then stock does not increase and a change-of-mind refund is not issued
- And the order remains delivered unless support issues a separate fault refund

### Coherence

**AC-12 One story**

- Given a confirmed order whose payment, stock, or shipment step has failed or is still incomplete
- When the shopper or support looks up the order
- Then they see the current commercial status, the payment result, and the shipment result as one story
- And the confirmed order is still on record

## Trace from criteria to rules

| Criteria | Primary rules |
|---|---|
| AC-01 | BR-01, BR-02, BR-06, BR-11 |
| AC-02 | BR-06, BR-11 |
| AC-03 | BR-12 |
| AC-04 | BR-07, BR-08 |
| AC-05 | BR-16 |
| AC-06 | BR-17 |
| AC-07 | BR-18 |
| AC-08 | BR-13, BR-14, BR-25 |
| AC-09 | BR-19, BR-20, BR-21, BR-24 |
| AC-10 | BR-22, BR-23 |
| AC-11 | BR-24 |
| AC-12 | BR-12, NFR-01, NFR-04, NFR-08 |

AC-01's "confirmed" includes authorization. Capture is covered by AC-08, when the order is ready to dispatch.
