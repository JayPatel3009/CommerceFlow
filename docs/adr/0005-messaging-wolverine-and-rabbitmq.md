# ADR 0005 — Messaging with Wolverine and RabbitMQ

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan, after the licence check |

## Context

The platform needs an open-source broker and a .NET library that can run a transactional outbox against PostgreSQL. Familiar libraries are not assumed to still be free.

## Decision

RabbitMQ server 4.4.x, MPL 2.0. Wolverine 7.0.x (`WolverineFx` and `WolverineFx.RabbitMQ`), MIT, with publisher confirms and confirmation tracking enabled. The durable inbox and outbox use the service's PostgreSQL database through the EF Core integration.

If Wolverine 7.0, which shipped on 11 December 2026, blocks the first slice, fall back to the still-MIT 6.68 line and note the pin here. Do not switch to a commercial bus to get past a defect.

## Alternatives

| Option | Why it was not taken |
|---|---|
| `RabbitMQ.Client` 7.3.0 alone | Apache-2.0 or MPL-2.0, maintained by the RabbitMQ team, and a sound production choice. CommerceFlow would then own outbox, inbox, retry, and dead-letter code before the first saga. The RabbitMQ team recommends an AMQP 1.0 client for brand-new applications. Wolverine's transport is AMQP 0-9-1. That is accepted because RabbitMQ 4.4 still supports it and the outbox is the requirement. Revisit if Wolverine gains a first-class AMQP 1.0 transport. |
| MassTransit 9 and later | Commercial licence from Massient. Not the open baseline. |
| MassTransit 8 | Remains Apache-2.0 and is unsupported under the current vendor agreement. An unsupported bus is a poor teaching foundation. |
| No broker, database polling only | Removes the broker outage the workflows are meant to survive. |

## Consequences

Wolverine stays in the infrastructure and host projects. Domain projects do not reference it. Topology is explicit outside local development so a missing binding fails a check instead of dropping a message. Sources and versions are in the technology stack, checked 2026-12-15.
