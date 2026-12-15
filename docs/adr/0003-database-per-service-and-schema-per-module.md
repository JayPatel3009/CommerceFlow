# ADR 0003 — Database per service and schema per module

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

Stock, money, and the order snapshot are separate facts with separate consistency rules. A shared transaction across them would make the last-unit rule and the card call succeed or fail together, which is the coupling the domain refused.

## Decision

One PostgreSQL database per service. No cross-database foreign keys and no grants across those databases. Inside Ordering, separate schemas for cart, customer, ordering, and story. Inside Fulfilment, separate schemas for shipment and returns. A use case does not update two aggregates in one transaction. EF Core is confined to infrastructure.

## Alternatives

| Option | Why it was not taken |
|---|---|
| One database, one schema per service | Operationally one database. A future query will join across services because it can. Local Compose may use one Postgres server with six databases. That is a host saving, not shared ownership. |
| One schema per service, modules separated by convention | Easier, and the first join across Cart and Order will look like a shortcut. Schemas make the shortcut obvious in review. |
| CQRS for every service | The only read model that assembles other owners' facts is the order story. Catalogue, stock, and payment are authoritative reads. |

## Consequences

Migrations are per service and per schema. Checkout of several SKUs is several stock transactions plus a process that releases partial holds. The story may lag, and that lag is the accepted answer to NFR-04.
