# ADR 0001 — Monorepo and one solution per service

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

CommerceFlow is one learner's platform and a realistic set of deployable services. The repository has to make a wrong project reference visible, and it has to stay easy to build.

## Decision

One git repository. One .NET solution per deployable service, plus building blocks, contracts, the gateway, and the simulators. `Directory.Packages.props` pins versions. There is no shared domain library.

## Alternatives

| Option | Why it was not taken |
|---|---|
| One solution for every service | A reference from Payment to Ordering's domain compiles because it is convenient. The failure modes the platform exists to show disappear into one process graph. |
| A repository per service | Correct for a large organisation. The cost is several pipelines and a slower loop before the first saga exists. |
| A shared `CommerceFlow.Domain` project | That is a shared kernel. A change to stock rules would ship with the order. The context map already rejected it. |

## Consequences

Architecture tests enforce the reference rules. A contract project is the only shared source a consumer references. Building blocks stay free of business types, including a shared `Money` type.
