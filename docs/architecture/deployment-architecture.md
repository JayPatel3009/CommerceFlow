# Deployment architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

The path is local Compose, then a CI pipeline, then container images, then a single-instance deployment, and only then Kubernetes if more than one instance of a service is actually required. Kubernetes is not introduced to make the platform look like a platform.

```mermaid
flowchart LR
  local[LocalCompose]
  ci[GitHubActions]
  images[ContainerImages]
  single[SingleInstanceDeploy]
  k8s[KubernetesWhenNeeded]
  local --> ci --> images --> single --> k8s
```

## What is established early

| Practice | When | Why it cannot wait |
|---|---|---|
| One Dockerfile per service, once the service exists | First slice that runs in Compose | The local platform and CI should build the same image. |
| GitHub Actions on pull request: restore, build, test | First solution | A broken invariant should fail before it is merged. |
| Architecture tests in that pipeline | As soon as a second service exists | The forbidden references are the thing a monorepo makes easy to violate. |
| Migrations owned by the service | First database | A central migrator becomes a hidden shared schema. |
| Image tags are the git commit, not `latest` | First registry push | A rollback needs a previous digest. |
| Health checks | First Compose of a service | Startup order and a later rollout both depend on them. |
| No secrets in the image or the git history | From the first env file | A leaked local password is still a habit. |

## What waits

| Practice | Wait until |
|---|---|
| Container registry and a deployed environment | A second machine needs to run the platform. |
| Security scanning of images | The first image is built. Use a free scanner in Actions. |
| Blue-green or rolling deploy | More than one instance, or a host that can start the new container before stopping the old one. |
| Kubernetes | A scale, rollout, or scheduling problem that Compose and a single host cannot answer. |
| Azure | The learning phase that is explicitly about cloud deployment. The design does not depend on an Azure service. |
| Infrastructure as code beyond Compose | The first non-local environment. Compose remains the local source of truth. |
| Centralised configuration product | When environment variables across hosts become the outage. Until then, configuration is env vars. |

## Pipeline shape

On a pull request:

1. Build every solution that the change affects. A contract change builds the producers and the consumers of that contract.
2. Run domain and application tests.
3. Run Testcontainers integration tests. CI provides Docker. It does not provide a shared database.
4. Run architecture tests.
5. Fail on a vulnerable or disallowed package licence if a scanner is added. The first pipeline at least restores from the pinned `Directory.Packages.props`.

On the main branch, after the tests pass, build images and tag them with the commit SHA. Push only when a registry exists. Until then, the main branch is still the tested source, and local Compose builds from source.

## Migrations and rollback

A migration ships with the service image that understands it. The deploy step runs that service's migrator before the new process is marked ready. The migrator uses that service's connection string only.

Expand-then-contract keeps a rollback possible: the old process can still read the database after an additive migration. A destructive migration is a separate change, after the old process is gone. Rolling back an image without rolling back a destructive migration is not a plan. Do not ship that pair.

If the new process fails readiness, the previous image stays in service and the additive migration is left in place. The next attempt continues from it.

## Configuration by environment

The same image runs in development, test, and a later deployment. Environment variables change the connection strings, the Keycloak authority, the simulator URLs, and the log level. They do not change business rules. Currency and country are configuration for the single market. They are not a second catalogue.

## Failure of a deploy

A failed migration aborts that service's rollout. Other services stay on their current version. Because messages are versioned, an old consumer can still read the previous event version. A deploy that requires every service to move in one lockstep is a design smell to be rejected in review.

## Kubernetes, when it is justified

Justify it with a concrete need: two instances of Inventory because reserve latency requires it, or a rollout that must keep one instance serving. Until then, the operational cost of a cluster hides the business failures under cluster failures. The service boundaries, health checks, and stateless processes are what make a later move possible. They are not a reason to run a cluster now.
