# CommerceFlow

CommerceFlow is a single-retailer commerce and fulfilment business. A shopper buys physical goods from CommerceFlow's own catalogue and stock, from browse through delivery, including cancellation, refund, and return.

## Current phase

Phase 4 — implementation. Milestone 0, the repository foundation, is in place. The Phase 1 requirements remain the locked business model. The Phase 2 domain documents remain the domain model, with OD-01 through OD-13 still open. The architecture documents remain the accepted technical plan: six services, a database per service, and the sagas hosted in the services that already own the decision.

Milestone 0 is the solution shape, the package pins, a Catalogue host that exposes health checks only, architecture tests, and CI. Catalogue behaviour, PostgreSQL, and RabbitMQ begin in Milestone 1, after a separate plan.

## Plans

- [Phase 4 roadmap](docs/plans/phase-4-roadmap.md)
- [Milestone 0 — foundation](docs/plans/milestones/m0-foundation.md)
- [Engineering conventions](docs/plans/engineering-conventions.md)
- [Progress](docs/plans/progress.md)

## Requirements

- [Vision and scope](docs/requirements/01-vision-and-scope.md)
- [Actors and glossary](docs/requirements/02-actors-and-glossary.md)
- [Functional requirements and workflows](docs/requirements/03-functional-requirements-and-workflows.md)
- [Business rules and failures](docs/requirements/04-business-rules-and-failures.md)
- [Non-functional requirements and acceptance criteria](docs/requirements/05-non-functional-and-acceptance.md)

## Domain

- [Domain overview](docs/domain/domain-overview.md)
- [Event storming](docs/domain/event-storming.md)
- [Business capabilities](docs/domain/business-capabilities.md)
- [Bounded contexts](docs/domain/bounded-contexts.md)
- [Ubiquitous language](docs/domain/ubiquitous-language.md)
- [Aggregate design](docs/domain/aggregate-design.md)
- [Context map](docs/domain/context-map.md)
- [Domain workflows](docs/domain/domain-workflows.md)
- [Candidate service boundaries](docs/domain/candidate-service-boundaries.md)

## Architecture

- [Architecture overview](docs/architecture/architecture-overview.md)
- [Quality attributes](docs/architecture/quality-attributes.md)
- [Service architecture](docs/architecture/service-architecture.md)
- [Solution structure](docs/architecture/solution-structure.md)
- [Data architecture](docs/architecture/data-architecture.md)
- [API architecture](docs/architecture/api-architecture.md)
- [Messaging architecture](docs/architecture/messaging-architecture.md)
- [Distributed workflows](docs/architecture/distributed-workflows.md)
- [Security architecture](docs/architecture/security-architecture.md)
- [Resilience architecture](docs/architecture/resilience-architecture.md)
- [Observability architecture](docs/architecture/observability-architecture.md)
- [Testing architecture](docs/architecture/testing-architecture.md)
- [Infrastructure architecture](docs/architecture/infrastructure-architecture.md)
- [Deployment architecture](docs/architecture/deployment-architecture.md)
- [Technology stack](docs/architecture/technology-stack.md)
- [Implementation roadmap](docs/architecture/implementation-roadmap.md)

## Decisions

- [Monorepo and one solution per service](docs/adr/0001-monorepo-and-solution-per-service.md)
- [Six service boundaries](docs/adr/0002-six-service-boundaries.md)
- [Database per service and schema per module](docs/adr/0003-database-per-service-and-schema-per-module.md)
- [Synchronous and asynchronous communication](docs/adr/0004-synchronous-versus-asynchronous-communication.md)
- [Wolverine and RabbitMQ](docs/adr/0005-messaging-wolverine-and-rabbitmq.md)
- [Outbox and inbox](docs/adr/0006-outbox-and-inbox.md)
- [Saga ownership](docs/adr/0007-saga-ownership.md)
- [YARP at the edge](docs/adr/0008-yarp-edge-gateway.md)
- [Keycloak](docs/adr/0009-keycloak-identity.md)
- [Observability stack](docs/adr/0010-observability-stack.md)
- [Local Compose and deferred platform](docs/adr/0011-local-compose-and-deferred-platform.md)

## Build

Prerequisite: the .NET 10 SDK, feature band 10.0.405 (the 10.0.1xx band is the same runtime line). No Docker, database, or broker is required for Milestone 0.

```bash
dotnet test src/BuildingBlocks/CommerceFlow.BuildingBlocks.sln
dotnet test src/Catalogue/CommerceFlow.Catalogue.sln
dotnet test tests/CommerceFlow.ArchitectureTests/CommerceFlow.ArchitectureTests.sln
```

There is one solution per deployable service. A single solution that referenced every service would make a cross-service project reference look convenient. CI runs the same three commands.
