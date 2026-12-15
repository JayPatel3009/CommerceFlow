# ADR 0008 — YARP as an edge gateway

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

Shoppers and staff need one front door for TLS, authentication, correlation, and routing. The business decisions sit in the services. A gateway that confirms a checkout would become a second Ordering service.

## Decision

A YARP host is the only public HTTP entry for shoppers and staff. It validates tokens, forwards correlation and trace context, and routes by path prefix to Catalogue, Ordering, and Fulfilment. Inventory and Payment are reached by those services, not by the browser. Payment's provider callback is a separate authenticated route.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Clients call each service directly | Every service becomes a public authentication surface. Correlation becomes optional. |
| The gateway calls Inventory and Payment during confirm | The saga moves out of Ordering. Timeouts and idempotency keys gain a second owner. |
| NGINX or Traefik as the first gateway | Capable products. YARP keeps the edge in the same stack as the services and is the project standard. An external proxy can still sit in front later. |

## Consequences

`Yarp.ReverseProxy` 2.3.0 is the pin, MIT, and it is older than .NET 10. Recheck the package before the gateway project is created. The gateway references no domain assembly.
