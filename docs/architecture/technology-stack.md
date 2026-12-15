# Technology stack

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Verified 2026-12-15 |
| Updated | 2026-12-15 |

Versions and licences below were checked against the publisher's site or the package page on 2026-12-15. Pin these when the solution is created. A later patch inside the same major line is a servicing update. A new major is a new decision.

The mandatory set is what Phase 4 needs. The deferred set is named so it is not pulled forward by habit.

## Mandatory

### .NET 10 LTS

| | |
|---|---|
| Choice | .NET 10, latest patch 10.0.16 on 2026-12-08. ASP.NET Core and EF Core ship on the same patch line. |
| Licence | Microsoft's .NET is free to use under the project's open-source licences. Runtime servicing follows Microsoft's support policy. |
| Compatibility | The baseline for every project. |
| Support | LTS. Active support until 14 November 2028. |
| Why | The project rule is the latest supported LTS. .NET 10 is that release. |
| Alternative | .NET 11 is STS, released 10 November 2026, supported until 14 November 2028. It is newer and it is a shorter promise. It is not the baseline. |
| Source | [Support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), last updated 8 December 2026. [Download page](https://dotnet.microsoft.com/en-us/download/dotnet). |

### PostgreSQL 18

| | |
|---|---|
| Choice | PostgreSQL 18.7. One server in local development, one database per service. |
| Licence | PostgreSQL License, a permissive licence. The project states it will stay open source. |
| Compatibility | Npgsql EF Core provider 10 targets this generation of the server. |
| Support | Major 18 is supported until 14 November 2030. |
| Why | 18 has had a year of minor releases. 19.0 shipped on 19 November 2026 and is only weeks old. Stay on 18 until the provider notes for 19 are checked. |
| Alternative | PostgreSQL 19.0, supported until 19 November 2031. Revisit after Npgsql documents it as a tested server. |
| Source | [Versioning policy](https://www.postgresql.org/support/versioning/). [18.7 release notes](https://www.postgresql.org/docs/18/release-18-7.html). [Licence](https://www.postgresql.org/about/licence/). |

### EF Core and Npgsql

| | |
|---|---|
| Choice | `Microsoft.EntityFrameworkCore` aligned with the installed .NET 10 SDK patch (10.0.16 on the check date). `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4. |
| Licence | EF Core follows .NET. Npgsql uses the PostgreSQL License. |
| Compatibility | The 10.0.4 provider targets `net10.0` and accepts EF Core 10 from 10.0.4 up to, and not including, 11. |
| Why | EF Core is the project standard. The provider stays in the infrastructure project so the domain does not reference it. |
| Alternative | Dapper or a hand-written SQL mapper. That is appropriate for a narrow query. It is extra machinery for aggregate persistence that EF Core already does. Use SQL directly only where a measured query needs it. |
| Rejected | Npgsql EF Core 11.0.0. That line tracks the next EF Core major and is the wrong pin for a .NET 10 LTS service. |
| Source | [Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/10.0.4) (10.0.4 listed 20 November 2026; the 10.0.3 page shows the newer 10.0.4). |

### RabbitMQ 4.4

| | |
|---|---|
| Choice | RabbitMQ server 4.4.2, with the management plugin in local development. |
| Licence | MPL 2.0 for the server and the tier-1 plugins. MPL is file-level copyleft. Running the official image does not require CommerceFlow to adopt the MPL. |
| Support | 4.4.2 was released 14 December 2026. The 4.4 series requires Erlang 27 or newer. Use the official image, which carries a compatible Erlang. |
| Why | The broker has to be open source, locally runnable, and able to give each service its own queues, a dead-letter queue, and publisher confirms. |
| Alternative | A database-only outbox with no broker. That can deliver messages, and it removes the broker failure mode the platform is meant to practise. |
| Source | [4.4.2 release](https://github.com/rabbitmq/rabbitmq-server/releases). [Server licence](https://github.com/rabbitmq/rabbitmq-server). |

### Wolverine with the RabbitMQ transport

| | |
|---|---|
| Choice | `WolverineFx` 7.0.2 and `WolverineFx.RabbitMQ` on the same 7.0.2 line, with the EF Core plus PostgreSQL durable outbox. |
| Licence | MIT. Confirmed on the repository licence and on the NuGet listing. |
| Compatibility | 7.0.2 depends on `Microsoft.Extensions.*` 10.x, so it matches the .NET 10 baseline. The RabbitMQ transport uses the RabbitMQ .NET client. |
| Support | 7.0.0 shipped 11 December 2026 and 7.0.2 shipped 12 December 2026. The project is actively maintained. 7.0 is days old. If a defect blocks the first slice, fall back to the 6.68.x line, which is also MIT and was still shipping on 12 December 2026, and record that in the ADR. |
| Why | CommerceFlow needs a transactional outbox, an inbox, retries, and RabbitMQ, without writing a private messaging framework before the first saga. Wolverine provides those and stays out of the domain project. |
| Required configuration | Enable publisher confirms and confirmation tracking on the RabbitMQ transport. Wolverine's own docs state that the durable outbox deletes a row when the publish call returns, and without confirms that can happen before the broker accepts the message. |
| Alternative | `RabbitMQ.Client` 7.3.0 alone. Licence is Apache-2.0 or MPL-2.0, at the user's choice. The RabbitMQ team maintains it. Current release 7.3.0 was published 23 November 2026. The team also recommends the AMQP 1.0 client for brand-new applications. Using the client directly is a sound production choice and a large amount of outbox, inbox, and retry code to own. That code is the lesson, and it is also the reason the first slice would slip. |
| Rejected | MassTransit 9 and later. The vendor licence is commercial. Version 8 and earlier stay Apache-2.0 and are unsupported under the current agreement. An unsupported or paid bus is the wrong baseline for this project. |
| Source | [Wolverine licence](https://github.com/JasperFx/wolverine/blob/main/LICENSE). [RabbitMQ transport](https://wolverinefx.net/guide/messaging/transports/rabbitmq/). [Durability and confirms](https://wolverinefx.net/guide/messaging/transports/rabbitmq/performance). [RabbitMQ.Client](https://www.nuget.org/packages/RabbitMQ.Client/). [Client licence](https://www.rabbitmq.com/client-libraries/dotnet). [MassTransit commercial agreement](https://massient.com/license), updated 17 September 2026. |

Re-checked on 15 December 2026 while pinning Milestone 0. `WolverineFx` 7.1.1 was published on 14 December 2026, and the 7.1.0 notes record behaviour changes from 7.0.x. Milestone 0 does not reference Wolverine. The pin remains **7.0.2**. Adopting 7.1.x waits until the first milestone that references it, and that move is recorded in ADR 0005 after those behaviour changes are read. A defect in 7.0.2 still falls back to the 6.68 line, not to an unreviewed 7.1 pin.

### YARP

| | |
|---|---|
| Choice | `Yarp.ReverseProxy` 2.3.0. |
| Licence | MIT. |
| Compatibility | The package targets .NET 6 and runs on .NET 10. It was still the latest stable on the check date. The package is older than the runtime. That is acceptable for an edge proxy that does not own business rules. Recheck before implementation in case a newer stable has shipped. |
| Why | The project standard is YARP. It is a library the gateway host owns, not a separate product with its own business language. |
| Alternative | A hand-written reverse proxy, or an external proxy such as Traefik or NGINX. Those are fine later. YARP keeps the edge in the same language as the services and makes correlation and JWT checks ordinary ASP.NET middleware. |
| Source | [Yarp.ReverseProxy 2.3.0](https://www.nuget.org/packages/Yarp.ReverseProxy). [Licence](https://github.com/dotnet/yarp/blob/master/LICENSE.txt). |

### Keycloak

| | |
|---|---|
| Choice | Keycloak 26.8.2. |
| Licence | Apache-2.0. |
| Support | 26.8.2 was released 5 November 2026. The project is a Linux Foundation / CNCF identity provider and is in active use. |
| Why | Shoppers and staff need OpenID Connect. Ordering must not become a password store. |
| Alternative | Authentik or Zitadel, both also open source. Keycloak is the one the project brief already named, and the licence check supports keeping it. A cloud identity product is out of scope for the local baseline. |
| Source | [Downloads](https://www.keycloak.org/downloads). [26.8.2 release](https://github.com/keycloak/keycloak/releases/tag/26.8.2). [Apache licence](https://github.com/keycloak/keycloak/blob/26.8.1/LICENSE.txt). |

### Observability libraries

| Piece | Pin | Licence | Source |
|---|---|---|---|
| OpenTelemetry .NET hosting and OTLP exporter | 1.22.0, same version on every OpenTelemetry package | Apache-2.0 | [1.22.0](https://www.nuget.org/packages/OpenTelemetry.Extensions.Hosting/1.22.0), published 14 December 2026. 1.21.0 is the fallback if 1.22.0 misbehaves; it is the same licence and was published 11 November 2026. |
| Serilog.AspNetCore | 10.0.0 | Apache-2.0 | The package's own policy is to match the application's major version. 11.0.1 exists and also lists `net10.0`, and it is aimed at the .NET 11 line. Stay on 10.0.0. [Package](https://www.nuget.org/packages/Serilog.AspNetCore/). |
| Prometheus | Official image, pin the current stable when Compose is written | Apache-2.0 | [prometheus/prometheus](https://github.com/prometheus/prometheus). |
| Grafana | Official image, unmodified | AGPL-3.0 | [grafana/grafana](https://github.com/grafana/grafana). Do not fork Grafana into this repository. Dashboard JSON in this repo is configuration. |
| Jaeger | Official all-in-one image for local traces | Apache-2.0 | [jaegertracing/jaeger](https://github.com/jaegertracing/jaeger). |

Grafana's AGPL applies to Grafana. Running the official image locally is acceptable. Copying Grafana's source into CommerceFlow is not part of this design.

### Tests

| Piece | Pin | Licence | Why |
|---|---|---|---|
| xUnit.net v3 | `xunit.v3` 4.0.4, the current patch on the 4.0 line when Milestone 0 was pinned. Core extensibility 4.0.3 was the build cited on the original check. | Apache-2.0 | The project standard. Supports .NET 8 and later, so it supports .NET 10. |
| AwesomeAssertions | 9.6.0, published 20 August 2026 | Apache-2.0 | FluentAssertions 8 and later is under a non-commercial community licence or a paid commercial licence. That is the wrong dependency. AwesomeAssertions is the community fork that kept Apache-2.0. |
| Testcontainers for .NET | Current stable when the test projects are created | MIT | Real PostgreSQL and RabbitMQ in integration tests. [Licence](https://github.com/testcontainers/testcontainers-dotnet/blob/main/LICENSE). |
| Architecture tests | Plain xUnit that loads assemblies and fails on forbidden references | Project code | Avoids a third-party rule engine until one is needed. |

FluentAssertions source for the licence change: [Xceed FAQ](https://xceed.com/fluent-assertions-faq/) and the [community licence text](https://github.com/fluentassertions/fluentassertions/blob/main/LICENSE). AwesomeAssertions: [repository](https://github.com/AwesomeAssertions/AwesomeAssertions) and [9.6.0](https://www.nuget.org/packages/AwesomeAssertions).

### Local runtime

| Piece | Role | Licence note |
|---|---|---|
| Docker Engine and Docker Compose | Run the local platform | Engine and Compose are open source. Docker Desktop's subscription is a separate commercial term for some organisations and is not required to use the engine. |
| GitHub Actions | Build and test | Included CI for the repository. No self-hosted paid runner in the first pipeline. |

## Explicitly not in the first slice

| Item | Reason |
|---|---|
| Redis | No measured read problem. A cache in front of price or stock adds a consistency problem the domain does not have. |
| Kubernetes | One instance of each service is enough until a scale or rollout problem exists. |
| Azure services | A later learning phase. The local platform must not depend on them. |
| A frontend | React and Angular are both MIT. The choice waits until the workflows exist. |
| MassTransit, MediatR 13+, FluentAssertions 8+ | Licence no longer matches an open baseline. MediatR is also unnecessary. Wolverine handlers are convention-based, and a use-case class is enough where a handler is not a message. |
| Marten | Wolverine can use Marten. CommerceFlow's write model is relational aggregates in PostgreSQL through EF Core. Adding a document store beside that is a second persistence model. |
| A distributed cache, a service mesh, and a central saga product | No failure in the domain model requires them. |

## How to re-check

Before the first project file is added, repeat the NuGet and release-page checks for .NET 10's latest patch, Wolverine 7.0.x, Npgsql EF Core 10.0.x, and Keycloak 26.x. If a licence line has changed, stop and update the ADR. Do not copy this table forward after a major release without looking.
