# Implementation roadmap

| | |
|---|---|
| Phase | 4 — first implementation slices, planned in Phase 3 |
| Status | Recommended order |
| Updated | 2026-12-15 |

Phase 4 builds the platform in slices that each prove a business rule. The first slice includes a real distributed failure. It does not start with a frontend, and it does not start by scaffolding every service empty.

OD-01 is decided before Inventory is asked to sell a unit. The recommendation remains a `ReceiveStock` command added to the business model, with miscount-outside-cancellation still unresolved. A seed that inserts quantity around the aggregate is not the decision.

## Slice 0 — template

Building blocks, the contracts solution, `Directory.Packages.props`, one service template taken from Catalogue's shape, architecture tests for the dependency rules, and CI that builds and runs unit tests. No business behaviour beyond a health check.

Proves: the solution boundary holds. Failure simulated: none yet.

## Slice 1 — offer

Catalogue publishes a product and a SKU, sets a price and the shipping charge, and answers browse and the offer read. Unpublished or unpriced SKUs are not orderable.

Proves: FR-01, FR-02, FR-03, BR-01. Failure simulated: the offer read times out, so a later checkout can refuse.

## Slice 2 — stock

Inventory opens a zero bucket on `SkuPublished`. After `ReceiveStock` is accepted, a receipt increases available quantity. Reserve is all or nothing for one SKU, idempotent on checkout reference plus SKU, and concurrent reserves of the last unit produce one hold.

Proves: BR-06, BR-10, NFR-03, FS-01, AC-02. Failure simulated: two concurrent reserves.

## Slice 3 — checkout saga

Ordering carts, guest session, and confirm. Confirm reads Catalogue and Inventory, reserves every line, and calls a fake payment port that can authorize, decline, or stay silent. The order and the payment attempt are real. The cart clears only on confirmation. The idempotency key is real.

Proves: FR-04 through FR-14, BR-02 through BR-07, BR-11, BR-12, FS-02, FS-06, AC-01, AC-03, AC-04, RD-13. Failure simulated: provider silence, and a duplicate confirm.

This is the first slice that is the core promise. Slices 0 through 2 exist so this slice is not also inventing the repository.

## Slice 4 — payment service

Payment replaces the fake port with the simulator behind the anti-corruption adapter. Outbox and inbox are in place. Duplicate callbacks apply once. Unknown results reconcile.

Proves: BR-08, BR-15, BR-26, FS-05. Failure simulated: the same callback twice, and a timeout after the simulator has accepted the call.

## Slice 5 — dispatch

Fulfilment shipment, the picking gate on the order, capture, handover, and the crash resume after capture. Capture failure holds the parcel and alerts support. No shipped email on that path.

Proves: FR-16 through FR-20, BR-13, BR-14, FS-04, FS-10, AC-05 through AC-08. Failure simulated: capture failure, and a process kill after capture before handover.

## Slice 6 — notification and the story

Notification emails through the local sink. The order story projects commercial status, payment, stock, and shipment. Guest lookup and support lookup read the story. A missing fact is "not known yet".

Proves: FR-11, FR-28, FR-29, BR-25, NFR-01, NFR-04, NFR-08, AC-12. Failure simulated: Notification stopped, order still readable.

## Slice 7 — returns and faults

Return ledger, partial returns, resellable and unsellable inspection, support fault, refund and restock as separate commands.

Proves: FR-24 through FR-27, BR-19 through BR-24, FS-07, FS-08, AC-09 through AC-11. Failure simulated: refund fails after restock has succeeded, and the story shows the gap.

## Slice 8 — security hardening

Keycloak in the local stack, staff roles, service client credentials, and the guest lookup control. This can start earlier for registration if slice 3 needs a registered cart. The guest path in slice 3 does not wait for it.

Proves: D-03, NFR-05, the authorization policies. Failure simulated: a shopper token presented to a warehouse route.

## Slice 9 — observability and the end-to-end suite

Correlation from the gateway through the broker. The business metrics. The AC-01 through AC-12 journey, including the crash-after-commit test.

Proves: the quality-attribute scenarios that are testable locally. Failure simulated: broker stopped after a commit.

## Explicitly later

A React or Angular frontend, Redis, Kubernetes, Azure, promotions, and a real payment provider. Each needs the workflow it would sit on to exist first.

## Definition of done for a slice

The slice's rules have tests at the layer named in the testing architecture. The architecture tests still pass. The documents are updated if a decision changed. An open decision is not closed inside a slice without an edit to the domain overview.
