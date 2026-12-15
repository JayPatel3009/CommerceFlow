# Implementation progress

| | |
|---|---|
| Updated | 2026-12-15 |

A row stays in progress until the acceptance criteria have been run. A command that was not run is not recorded as a pass.

| Milestone | Status | Acceptance criteria | Completed | Outstanding |
|---|---|---|---|---|
| M0 Foundation | Complete | Three solutions test clean. No Compose file, no database, no second service, no commerce type in Building Blocks. Wolverine 7.0.2 remains the pin. | Solution shape, health host, architecture tests, CI workflow. Local Release test run on 15 December 2026: Building Blocks 3 passed; Catalogue 3 passed; architecture tests 7 passed and 1 skipped (gateway project absent). | GitHub Actions has not been executed. Milestone 1 needs its own plan. |
| M1 Catalogue offer | Not started | FR-01, FR-02, FR-03, BR-01. Outbox commits with the product. | — | Separate plan and approval. |
| M2 Stock | Not started | BR-06, BR-10, AC-02. One hold under concurrent reserve. | — | OD-01 `ReceiveStock` before this milestone. |
| M3 Checkout | Not started | AC-01, AC-03, AC-04, RD-13. | — | M1 and M2. |
| M4 Payment | Not started | Duplicate callback applies once. Unknown result stays pending. | — | M3. |
| M5 Dispatch | Not started | AC-05 through AC-08. | — | M3 and M4. |
| M6 Story and mail | Not started | AC-12. Mail failure does not undo the order. | — | Published events from earlier milestones. |
| M7 Returns | Not started | AC-09 through AC-11. | — | Delivery facts and refund. |
| M8 Identity | Not started | Shopper token rejected on a warehouse route. | — | Keycloak. Does not block M1. |
| M9 Observe and prove | Not started | AC-01 through AC-12, including crash after commit. | — | The journeys it claims. |

## M0 notes

Readiness does not check a database. Catalogue has no database until Milestone 1.

Wolverine 7.1.1 is on NuGet. The pin in `Directory.Packages.props` is 7.0.2, and no project references it. The central package list is visible to every project as version metadata. It is not a compile reference.

The architecture solution lists the production projects it inspects. Catalogue's own solution does not include Building Blocks, because Catalogue does not reference it yet.

Commands:

```bash
dotnet test src/BuildingBlocks/CommerceFlow.BuildingBlocks.sln --configuration Release
dotnet test src/Catalogue/CommerceFlow.Catalogue.sln --configuration Release
dotnet test tests/CommerceFlow.ArchitectureTests/CommerceFlow.ArchitectureTests.sln --configuration Release
```
