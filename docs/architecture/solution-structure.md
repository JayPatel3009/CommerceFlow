# Solution structure

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

One git repository. One .NET solution per deployable service, plus a building-blocks solution and a contracts solution. Directories in this document are the plan. They are not created in Phase 3.

A single solution that references every service would make a project reference from Payment to Ordering look like a convenience. A repository per service would make the learning loop slower than the lesson is worth. The monorepo keeps one history. The solution boundary keeps the compiler honest.

## Tree

```text
CommerceFlow/
  docs/
  src/
    BuildingBlocks/
      CommerceFlow.BuildingBlocks.sln
      CommerceFlow.BuildingBlocks/
    Contracts/
      CommerceFlow.Contracts.sln
      CommerceFlow.Contracts.Catalogue/
      CommerceFlow.Contracts.Ordering/
      CommerceFlow.Contracts.Inventory/
      CommerceFlow.Contracts.Payment/
      CommerceFlow.Contracts.Fulfilment/
      CommerceFlow.Contracts.Notification/
    Catalogue/
      CommerceFlow.Catalogue.sln
      CommerceFlow.Catalogue.Domain/
      CommerceFlow.Catalogue.Application/
      CommerceFlow.Catalogue.Infrastructure/
      CommerceFlow.Catalogue.Api/
    Ordering/
      CommerceFlow.Ordering.sln
      CommerceFlow.Ordering.Cart.Domain/
      CommerceFlow.Ordering.Cart.Application/
      CommerceFlow.Ordering.Customers.Domain/
      CommerceFlow.Ordering.Customers.Application/
      CommerceFlow.Ordering.Orders.Domain/
      CommerceFlow.Ordering.Orders.Application/
      CommerceFlow.Ordering.Story/
      CommerceFlow.Ordering.Infrastructure/
      CommerceFlow.Ordering.Api/
    Inventory/
      CommerceFlow.Inventory.sln
      CommerceFlow.Inventory.Domain/
      CommerceFlow.Inventory.Application/
      CommerceFlow.Inventory.Infrastructure/
      CommerceFlow.Inventory.Api/
    Payment/
      CommerceFlow.Payment.sln
      CommerceFlow.Payment.Domain/
      CommerceFlow.Payment.Application/
      CommerceFlow.Payment.Infrastructure/
      CommerceFlow.Payment.Api/
    Fulfilment/
      CommerceFlow.Fulfilment.sln
      CommerceFlow.Fulfilment.Shipments.Domain/
      CommerceFlow.Fulfilment.Shipments.Application/
      CommerceFlow.Fulfilment.Returns.Domain/
      CommerceFlow.Fulfilment.Returns.Application/
      CommerceFlow.Fulfilment.Infrastructure/
      CommerceFlow.Fulfilment.Api/
    Notification/
      CommerceFlow.Notification.sln
      CommerceFlow.Notification.Domain/
      CommerceFlow.Notification.Application/
      CommerceFlow.Notification.Infrastructure/
      CommerceFlow.Notification.Api/
    Gateway/
      CommerceFlow.Gateway.sln
      CommerceFlow.Gateway.Api/
    Simulations/
      CommerceFlow.Simulations.sln
      CommerceFlow.Simulations.PaymentProvider/
      CommerceFlow.Simulations.Carrier/
  tests/
    CommerceFlow.ArchitectureTests/
    Catalogue/
    Ordering/
    Inventory/
    Payment/
    Fulfilment/
    Notification/
    EndToEnd/
```

Test projects sit beside the service they own, under `tests/`, and are included in that service's solution. The architecture test project is included in a small `tests/CommerceFlow.ArchitectureTests` solution that references every production assembly it is allowed to inspect. It references them to reflect on them. It does not ship.

## Building blocks

| | |
|---|---|
| Purpose | Types every service needs that contain no business rule. |
| Owns | A correlation-id accessor, a clock abstraction, and a small set of error codes used at the HTTP edge. |
| Must not depend on | Any service, EF Core, Wolverine, or ASP.NET Core domain types. |
| Allowed dependencies | The base class library. |
| Not allowed inside it | `Order`, `Sku`, `Money` as a commerce value, reservation rules, or integration events. Money as an amount plus a currency can be duplicated as a value object inside each domain that needs it. A shared `Money` type becomes a kernel the moment two contexts must ship a change to it together. |

## Contracts

| | |
|---|---|
| Purpose | The published language on the wire: integration event names and the fields a consumer is allowed to rely on. |
| Owns | One project per publishing context. Records and schema version constants. No behaviour. |
| Must not depend on | Domain projects, infrastructure, Wolverine, EF Core. |
| Allowed dependencies | The base class library. |
| How it supports the context | A consumer references the publisher's contract project. It does not reference the publisher's domain. |

A contract change that removes or retypes a field is a new schema version. The old version stays until every consumer has moved.

## A typical service project

Catalogue, Inventory, Payment, and Notification use one domain project and one application project. Ordering and Fulfilment split those by module so a Cart type cannot call an Order method without a project reference the architecture test forbids.

| Project | Purpose | Owns | Must not depend on | Allowed dependencies |
|---|---|---|---|---|
| Domain | The aggregate, its invariants, and its domain events. | Entities, value objects, and the rules that must be true in one transaction. | ASP.NET Core, EF Core, Wolverine, RabbitMQ, other services' domain, contracts. | Building blocks only if a type there is truly generic. Prefer no reference. |
| Application | Use cases and ports. | Command handlers, the checkout or dispatch process, and interfaces for the clock, the bus, and repositories. | EF Core, the broker client, other services' infrastructure. | Its own domain. Contracts when it publishes or consumes. Other modules' application ports only through an explicit interface, never through their aggregates. |
| Infrastructure | Adapters. | EF Core mappings, migrations, the outbox enrolment, HTTP clients, the provider or carrier adapter. | Other services' infrastructure and domain. | Its own application and domain. Wolverine and EF Core live here. |
| Api | The host. | HTTP endpoints, authentication middleware, composition root, health checks. | Business decisions that belong in the domain. | Application, infrastructure, and the host framework. |
| Story (Ordering only) | The projection. | Handlers that write the read model from integration events. | The Order aggregate. A command that confirms or cancels. | Ordering contracts and the other services' contract projects. Infrastructure maps the read schema. |

The Api project is the composition root. Domain and application do not reference the host.

## Dependency rules the architecture test enforces

- A domain assembly references neither `Microsoft.EntityFrameworkCore` nor `WolverineFx` nor `Microsoft.AspNetCore`.
- Catalogue does not reference Ordering, Inventory, Payment, Fulfilment, or Notification production assemblies, except Catalogue's own contracts if it publishes them.
- No service references another service's Infrastructure or Domain assembly.
- `CommerceFlow.Ordering.Story` does not reference `CommerceFlow.Ordering.Orders.Domain`.
- `CommerceFlow.Ordering.Cart.Domain` does not reference `CommerceFlow.Ordering.Orders.Domain`.
- `CommerceFlow.Fulfilment.Shipments.Domain` does not reference `CommerceFlow.Fulfilment.Returns.Domain`.
- Building blocks do not reference a service.
- The gateway does not reference a domain assembly.

Application-to-application calls inside Ordering go through a port in the calling module. Checkout in the Order application asks a cart port to clear the cart. It does not new up a `Cart`.

## What a service solution contains

Each service solution builds and tests that service without compiling the others. Contracts are the exception: a service solution references the contract projects it publishes or consumes. That is a source dependency on a schema, not a runtime dependency on the other process.

The gateway solution references YARP and no domain project. Routes are configuration.

Simulations are separate hosts. Payment and Fulfilment call them through the same ports they would use for a real provider and a real carrier.

## Central package management

One `Directory.Packages.props` at the repository root pins the versions from the technology stack. Each service still chooses which packages it references. A domain project references none of the infrastructure packages. Central versions do not centralise the domain model.

## Documentation

`docs/requirements`, `docs/domain`, `docs/architecture`, and `docs/adr` stay where they are. Implementation notes that belong to a service go in that service's README when the service exists. They do not replace the architecture set.
