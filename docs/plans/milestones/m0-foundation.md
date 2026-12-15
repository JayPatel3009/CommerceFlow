# Milestone 0 — Repository foundation

| | |
|---|---|
| Status | Complete |
| Updated | 2026-12-15 |
| Depends on | .NET SDK 10.0.405, or a later patch in that 10.0 feature band |

Milestone 0 makes the next slice reviewable. It does not prove a business rule.

## In scope

- `global.json` pins the .NET 10 SDK. `dotnet test` uses the Microsoft Testing Platform runner.
- `Directory.Build.props` sets `net10.0`, nullable reference types, implicit usings, and warnings as errors.
- `Directory.Packages.props` pins the accepted package versions. Wolverine stays at 7.0.2 and is not referenced. EF Core 10.0.16 and Npgsql EF Core 10.0.4 are pinned and not referenced.
- Building blocks expose `IClock` and a correlation-id accessor. They do not reference ASP.NET Core, EF Core, Wolverine, or a service. They do not contain `Money`, `Sku`, or `Order`.
- Catalogue is four projects with no product model: Domain, Application, Infrastructure, and Api. Infrastructure has no `DbContext`. The API exposes health only.
- Architecture tests load the built assemblies and read project files. They fail on a forbidden reference. The gateway rule runs when a gateway project exists.
- One host test starts the Catalogue API and calls `/health`.
- GitHub Actions restores, builds, and tests the three solutions. The workflow does not start Docker.
- `.gitignore` keeps user secrets, `.env` files, and build output out of git.

## Health

| Path | Meaning in this milestone |
|---|---|
| `/health` | The process can answer. This is the path the host test calls. |
| `/health/live` | The process can answer. |
| `/health/ready` | The process can answer. |

The resilience architecture says readiness includes the service's own database. Catalogue has no database yet, so readiness cannot open a connection. Both checks are process checks until Milestone 1 adds the `catalogue` database. A failing ready check with no database would report the wrong outage.

## Acceptance criteria

- `dotnet test` passes for the Building Blocks solution, the Catalogue solution, and the architecture-test solution.
- CI on a pull request runs those same tests.
- The repository has no Compose file, no database, no second service, and no commerce type in Building Blocks.
- The technology stack records that Wolverine 7.1.1 exists and that 7.0.2 remains the pin.

## Out of scope

PostgreSQL, RabbitMQ, Keycloak, YARP, Serilog, OpenTelemetry, the payment and carrier simulators, contract projects, and any catalogue command. Contract projects arrive in Milestone 1 with the first event schema, not as empty projects.

## Build

```bash
dotnet test src/BuildingBlocks/CommerceFlow.BuildingBlocks.sln
dotnet test src/Catalogue/CommerceFlow.Catalogue.sln
dotnet test tests/CommerceFlow.ArchitectureTests/CommerceFlow.ArchitectureTests.sln
```

## Result

Run locally on 15 December 2026 with the .NET SDK 10.0.405, Release configuration.

| Solution | Result |
|---|---|
| Building Blocks | 3 passed |
| Catalogue | 3 passed. `/health`, `/health/live`, and `/health/ready` returned Healthy. |
| Architecture tests | 7 passed, 1 skipped. The skipped test is the gateway rule, because the gateway project does not exist yet. |

The GitHub Actions workflow runs these same three commands. It has not been executed on GitHub.
