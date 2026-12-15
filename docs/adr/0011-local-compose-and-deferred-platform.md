# ADR 0011 — Local Compose, and what is deferred

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

The platform has to run on a developer machine without a paid cloud service, and it has to be the same shape CI can start with Testcontainers. Kubernetes, Redis, and Azure are easy to add early and expensive to understand.

## Decision

Docker Compose runs PostgreSQL 18 (six databases on one server), RabbitMQ, Keycloak, the six services, YARP, the payment and carrier simulators, and the observability containers named in the infrastructure document. Redis is not in the first stack. Kubernetes is not introduced until a service needs more than one instance or a rollout the host cannot do. Azure is a later learning phase and is not on the critical path. CI is GitHub Actions running the tests, with image build when a service exists.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Redis for catalogue prices | No measured read problem. Confirm must read the current price anyway. A stale cache would contradict the snapshot rule if someone treated the cache as the charge. |
| Kubernetes first | The cluster becomes the thing that fails, and the business failures are harder to see. |
| One shared database container with one shared login | Saves a role and costs the ownership rule. Six databases and six roles on one server keep the rule, at the cost of a slightly longer init script. |

## Consequences

The Compose file is created in Phase 4, not in this phase. A service's connection string names only its database. Production can move a database to its own server without a model change.
