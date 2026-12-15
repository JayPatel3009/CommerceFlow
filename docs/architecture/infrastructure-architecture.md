# Infrastructure architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

The local platform runs on Docker Compose on a developer machine. It uses no paid cloud service. This document specifies the containers and the configuration. It does not add a Compose file. That file is created with the first implementation slice that needs it.

## Containers

| Container | Image line | Why it is here |
|---|---|---|
| `postgres` | PostgreSQL 18 | One server, six databases: `catalogue`, `ordering`, `inventory`, `payment`, `fulfilment`, `notification`. |
| `rabbitmq` | RabbitMQ 4.4 with management | Broker for integration events and retried commands. |
| `keycloak` | Keycloak 26 | Shopper and staff tokens, and service clients. |
| `catalogue`, `ordering`, `inventory`, `payment`, `fulfilment`, `notification` | The service images, once they exist | The six services. |
| `gateway` | The YARP host | The only public HTTP entry for shoppers and staff. |
| `payment-simulator` | A small ASP.NET host | Authorize, capture, void, refund, decline, silence, and duplicate callbacks. Stores no card number. |
| `carrier-simulator` | A small ASP.NET host | Accepts one parcel and emits tracking, delivery, or loss. |
| `otel-collector` | OpenTelemetry collector | Receives OTLP from every service. |
| `jaeger` | Jaeger all-in-one | Traces. |
| `prometheus` | Prometheus | Metrics. |
| `grafana` | Official Grafana image, unmodified | Dashboards. AGPL applies to Grafana. Do not copy its source into the repo. |

Redis is not in this list. Catalogue reads go to PostgreSQL until a measurement says otherwise. A cache in front of stock or payment is rejected.

Mail in local development is a capture sink: Notification writes the tell-request and the simulator records that an email would have been sent. No external mailbox is required. The support alert uses the same sink, addressed to the configured support recipient.

## How a developer runs it

1. Install Docker Engine and Compose. No Azure subscription.
2. Copy the sample environment file to a gitignored local file and leave the local-only passwords as local-only.
3. Start infrastructure: Postgres, RabbitMQ, Keycloak, the collector, Jaeger, Prometheus, Grafana.
4. Wait until those health checks pass.
5. Apply each service's migrations to its own database.
6. Start the simulators and the six services. Each service waits on its own database readiness.
7. Start the gateway.
8. Open the gateway. Browse goes to Catalogue. Confirm goes to Ordering and then, inside the platform, to Inventory and Payment.

A later Compose file can start the whole set with `depends_on` conditions on health. The dependency order above is the one that file must encode. Keycloak's realm import runs before any service tries to validate a token.

## Configuration

Configuration is environment variables, bound through the standard .NET configuration stack. The sample names:

| Name | Purpose |
|---|---|
| `ConnectionStrings__Database` | That service's database only |
| `RabbitMq__Host` | Broker host |
| `Keycloak__Authority` | Issuer |
| `Keycloak__Audience` | This service's audience |
| `Keycloak__ClientSecret` | This service's client, from user secrets or the gitignored env file |
| `Market__Currency` | The single business currency |
| `Market__Country` | The single selling country |
| `GuestSession__IdleTimeout` | Default `24:00:00`, OD-06 |
| `Notifications__SupportAddress` | The OD-07 recipient, local sink |
| `PaymentSimulator__BaseUrl` | Payment's provider port |
| `CarrierSimulator__BaseUrl` | Fulfilment's carrier port |
| `Otel__Endpoint` | The collector |

No connection string in the repository points at a service's neighbour database.

## Secrets

The committed sample file uses obvious local passwords and empty secret slots. Real local secrets stay in user secrets or the gitignored env file. Images do not contain secrets. The payment simulator has no card vault to protect. Its only secret is the callback signing key, shared with Payment.

## Databases

Postgres initialisation creates the six databases and the roles, one role per database, with no grant across databases. Migrations are the service's EF Core migrations, run by a one-shot command for that service, not by a central migrator that knows every schema.

## Health and startup

Infrastructure containers publish health. Service containers expose readiness as defined in the resilience document. The gateway starts last among the HTTP hosts. A developer can run a single service against the shared Postgres and RabbitMQ without starting the others, and the confirm path will then fail honestly when Inventory or Payment is absent.

## Environments

| Environment | What it is |
|---|---|
| Development | Compose on the developer machine. Simulators. Local secrets. |
| Test | Testcontainers inside CI. No shared developer database. |
| Later deployed environments | The same images, with TLS, a secret store, and no simulators unless a test environment still wants them. |

## What is intentionally absent

Kubernetes, a cloud database, a paid mail gateway, Redis, and a second Postgres instance. One Postgres server with six databases is the local cost saving. It is not permission for a service to connect to a database it does not own. Production can split servers later without a model change, because the connection strings were already separate.
