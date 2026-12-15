# ADR 0010 — Observability stack

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

A confirmed order crosses Ordering, Inventory, Payment, Fulfilment, and Notification. An operator has to follow one order reference without collecting card data or street addresses in the telemetry backend.

## Decision

Services emit OpenTelemetry traces, metrics, and logs. Serilog is the log pipeline. Locally, a collector receives OTLP, Jaeger stores traces, Prometheus stores metrics, and unmodified Grafana reads both. The order reference is the business correlation key. Purchaser email, street address, and any card field are not span attributes and are not routine log fields.

## Alternatives

| Option | Why it was not taken |
|---|---|
| A vendor APM as the baseline | A paid dependency, and the export would be harder to move. OTLP keeps that option open later. |
| Logs only | A log line cannot show the reserve call as a child of confirm once several services are involved. |
| Grafana Loki as a required local log store | Useful, and AGPL, and another container. Structured console logs plus the collector are enough until a search requirement appears. Grafana itself is AGPL and is used as an unmodified image. Its source is not vendored. |

## Consequences

Paging is deferred. The business support email remains the alert for capture failure. Dead-letter depth and stuck pending checkouts are the first operational alerts. Versions are in the technology stack.
