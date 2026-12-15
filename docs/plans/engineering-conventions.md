# Engineering conventions

| | |
|---|---|
| Status | In force from Milestone 0 |
| Updated | 2026-12-15 |

These conventions apply the accepted architecture. They are not a second architecture.

## Solutions and projects

One git repository. One solution per deployable service, plus a Building Blocks solution and, from Milestone 1, a contracts solution. A service solution builds and tests that service without compiling the others. Contract projects are the exception: a service references the contract it publishes or consumes.

Namespaces match project names. `CommerceFlow.Catalogue.Domain` is the namespace and the assembly.

Dependency direction inside a service is inward. The API project is the composition root. Domain and application do not reference the host.

| Project | May reference | May not reference |
|---|---|---|
| Domain | Building blocks, and only when a type there is generic | ASP.NET Core, EF Core, Wolverine, RabbitMQ, another service, contracts |
| Application | Its own domain, building blocks, contracts it publishes or consumes | EF Core, the broker client, another service's infrastructure |
| Infrastructure | Its own application and domain, EF Core, Wolverine | Another service's domain or infrastructure |
| Api | Its own application and infrastructure, the host framework | Business decisions that belong in the domain |
| Building blocks | The base class library | Any service, EF Core, Wolverine, ASP.NET Core |
| Contracts | The base class library | Domain, infrastructure, Wolverine, EF Core |

`Money` is a value object inside each domain that needs it. A shared `Money` type is a shared kernel.

## C# and application shape

Public IO methods are asynchronous and take a `CancellationToken`. They pass that token through. A clock read is not IO and stays synchronous.

Use-case classes live in the application project. Minimal endpoints in the API project call them. Endpoints do not decide orderability, stock, or money.

There is no generic repository, no MediatR, and no static service locator. An interface exists where a test must replace a port or where infrastructure must implement one. A single implementation with no replacement is a concrete class.

Domain events stay in memory. The use case copies an integration event into the outbox. The domain does not reference the outbox.

## Configuration and secrets

Configuration is environment variables bound through the .NET configuration stack. Names are the ones in the infrastructure architecture, when a service needs them.

Secrets stay in user secrets or a gitignored env file. The sample file, when one exists, contains obvious local values. Images and git history do not contain real secrets.

## Persistence

EF Core maps private state in the infrastructure project. The domain does not use data annotations as its rules and does not expose `DbContext`.

Each service owns its migrations and applies them to its own database. Ordering will not alter the cart schema and the order schema in the same migration file. The same split applies to shipment and returns.

Concurrency tokens arrive with the aggregates that take concurrent commands: `StockItem`, `Order`, `Payment`, `ReturnLedger`, `Shipment`, and a product while two price edits can meet.

## HTTP and messaging

External errors use `application/problem+json` from Milestone 1: status, a stable code, a human detail, and the correlation id. Stack traces and provider payloads are not in the body.

Validation runs at the edge of the use case. The aggregate still enforces the invariant.

Integration events carry a schema version, the correlation id, the causation id, and the business reference. Publishers keep the previous version until the consumers named in the context map have moved.

Retries use exponential backoff with a cap. A business refusal is not poison and is not retried until the facts change.

## Tests

| Claim | Where it is proved |
|---|---|
| An invariant on an aggregate | A domain unit test that constructs the aggregate |
| A use-case branch | An application test with faked ports |
| A unique key, a transaction, optimistic concurrency, a migration, or the outbox | PostgreSQL via Testcontainers, from Milestone 1 |
| A published event schema | A contract test, from Milestone 1 |
| A forbidden project reference | The architecture test suite |
| A shopper path across processes | An end-to-end test, when that path exists |

A pull request that changes a business rule without a test at the layer that can see that rule is incomplete.

## Logging

Structured logging starts with Serilog in Milestone 1. Every request log includes the correlation id, the service name, and the checkout or order reference when the code has one.

Logs may include outcome codes, SKU identity, quantities, money amounts, and provider result codes. They exclude card data, a full ship-to address, purchaser email, authorization headers, and raw provider bodies.
