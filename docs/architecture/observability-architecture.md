# Observability architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

One order is traced by its order reference, which is the checkout reference. Logs, traces, and messages carry that reference and the correlation id of the request that started the work.

The libraries and licences are in the [technology stack](technology-stack.md). Services emit OpenTelemetry traces, metrics, and logs. Serilog is the logging pipeline and writes through the OpenTelemetry log bridge so one export path exists. Locally, an OpenTelemetry collector receives that export. Prometheus scrapes metrics. Jaeger stores traces. Grafana reads both. The first Compose file is specified in the infrastructure document and is not created in this phase.

## What a trace of one order looks like

1. The gateway starts a span for `POST /v1/checkout` and creates a correlation id if the client did not send one.
2. Ordering's confirm span is a child. It records the checkout reference as a span attribute.
3. HTTP calls to Catalogue, Inventory, and Payment propagate W3C `traceparent`. Their spans are children.
4. The outbox message carries the trace context and the checkout reference.
5. Notification and the order story continue the trace when they handle `OrderConfirmed`, or they link to it when the handling is far enough later that one trace would be unreadable. Delivery and returns start a new trace and set the order reference as the attribute a human searches for.

A support engineer searches Jaeger or the log store for the order reference and sees confirm, reserve, authorize, and later dispatch as linked traces. They do not need to know which container wrote the line.

## Logs

Structured logs, JSON in any deployed environment. Every line from a request includes the correlation id, the service name, and the checkout or order reference when the code has one.

Allowed: outcome codes, SKU identity, quantities, money amounts, provider result codes, provider reference, message id, exception type.

Excluded: card data of any kind, full ship-to address, purchaser email, authorization headers, and raw provider bodies. Email addresses are personal. The notification log records that a tell-request was sent to the snapshot recipient kind, not the address itself, except in a local debug level that is off by default.

A payment log line is reviewed when a field is added.

## Metrics

Business meters, labelled by outcome and service, not by shopper:

| Metric | What a bad number means |
|---|---|
| Checkout outcomes: confirmed, refused, payment attempt, pending | Pending climbing means reconciliation is stuck. Refused by stock is FS-01 or an empty bucket. |
| Reservation conflicts | Last-unit contention. A spike with a single SKU is expected. A spike on every SKU is a bug. |
| Capture failures | FS-04. Alert support is already a business rule. The metric tells the operator it is happening often. |
| Refund failures | A return or fault whose money movement is outstanding. |
| Consumer failures and dead-letter depth | Poison messages or a down database. |
| Time from `OrderConfirmed` to `OrderDispatched` | The fulfilment duration. No SLA is set. The histogram is how the warehouse sees the tail. |
| API latency by route | The catalogue and checkout budgets in the quality attributes. |
| Readiness | A service that is not ready is not receiving traffic. |

Technical metrics from the runtime and from ASP.NET Core's request instrumentation sit beside these. They do not replace them.

## Health

Liveness and readiness are defined in the resilience document. The gateway and the orchestrator, when one exists later, use readiness. A dashboard shows ready or not per service.

## Dashboards and alerts

One local Grafana dashboard, when Grafana is run, with the business meters above and the request latency. Alerts in the first slice are log lines and the support email the business already requires for capture failure and for compensation that stays unfinished. A paging product is deferred until there is an operator to page.

Recommended alert conditions, as operational defaults:

- dead-letter depth greater than zero for ten minutes
- checkout pending older than the operational threshold
- Payment readiness failing
- capture-failure count above zero, which also sends the business support email

## Sensitive data

Traces use the order reference, the SKU, and outcome codes as attributes. They do not use the purchaser name, email, or street address as attributes. Those values belong in the order database, behind the support policy, not in a trace backend that more people can query.

## Local versus later

Local collection has to be free and disposable. Jaeger and Prometheus match that. A paid application-performance product is out of scope. The export is OTLP, so a later collector can change without each service adopting a vendor SDK.
