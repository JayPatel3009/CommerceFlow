# Resilience architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

Correctness beats a retry. A retry is allowed when repeating the call cannot reserve, authorize, capture, void, or refund a second time. An unknown payment result is reconciled. It is not sent again as a new operation.

Budgets are the recommendations in [quality attributes](quality-attributes.md). Replace the numbers there if they are wrong. Do not invent a second set here.

## Timeouts

| Call | Budget | On timeout |
|---|---|---|
| Catalogue offer read during confirm | 1 second | Refuse the checkout. No reservation. |
| Reserve one SKU | 1 second | If no definite response, reconcile that SKU before authorizing. Do not assume the reserve failed if the request may have landed. |
| Authorize or capture | 8 seconds | Pending. Do not send a second money request. |
| Whole confirm, at the gateway | 10 seconds | If the saga has a stored outcome, return it. If money was requested and the outcome is unfinished, return pending. |
| Void, release, refund, restock, mark dispatched | 2 seconds for one attempt | The saga retries the same identity. |
| Gateway to a service for browse or cart | 2 seconds | The shopper sees an error. Nothing was committed. |

A reserve timeout is the awkward case. Inventory's reserve is idempotent on checkout reference plus SKU, so Ordering may retry that same reserve. It may not start authorization until every line has a definite held or refused result.

## Retries

Retries use exponential backoff with a cap and a jitter, and they happen on the same operation identity.

| Operation | Retry | Do not retry as a new operation |
|---|---|---|
| Same confirmation key | Return the stored outcome | A new key after a definite failure is a new checkout, and that is the shopper's choice |
| Reserve for a known checkout and SKU | Yes | A new checkout reference |
| Authorize or capture after timeout | No, until reconciliation returns a definite result | A second provider call with a new idempotency identity |
| Void, release, refund, restock, dispatched quantity | Yes, same identity | A refund with a new reference for the same return |
| Outbox publish | Yes, until the broker confirms | Deleting the row because the socket write returned |
| Email | Yes, same tell-request | A second notification row |

Business refusals are terminal for that attempt: stock rejected, cancel refused, refund above the capture, return outside the window.

## Circuit breakers and bulkheads

The payment provider adapter has a circuit breaker. After repeated definite connection failures, the adapter fails fast with `unavailable` as a definite result only when the call never left the process. If the call might have reached the provider, the result is unknown, and the breaker does not convert unknown into declined.

Catalogue and Inventory do not share the provider's bulkhead. A stuck provider call uses the Payment service's outbound limit. It does not occupy Catalogue's request threads. Inside Payment, provider calls are isolated from the callback endpoint so a slow provider cannot stop Payment from accepting a duplicate callback it already knows.

Ordering limits concurrent checkout sagas so a provider stall cannot create an unbounded number of held reservations. The limit is an operational setting. When it is hit, new checkouts are refused before reserve, with a clear error.

## Rate limiting

The gateway limits anonymous confirm and guest lookup by client address and by session, tight enough to make reference guessing and checkout floods expensive, loose enough for a human shopper. The numbers are set when the gateway is built and recorded as operational settings, not as business rules.

Staff routes are limited more loosely and are authenticated.

## Idempotency

| Boundary | Key |
|---|---|
| Confirm | Client `Idempotency-Key`, stored as the confirmation key |
| Reserve and release | Checkout reference plus SKU |
| Provider operation | Commerce operation id Payment generates once and reuses on reconciliation |
| Provider callback | Provider result id |
| Refund and restock | Return or fault or inspection id |
| Notification | Source event id plus kind |
| Inbox | Message id, plus the business key above |

## Graceful degradation

| Dependency down | Behaviour |
|---|---|
| Catalogue down, shopper is browsing | Browse fails. Carts and existing orders stay readable. |
| Catalogue down at confirm | Checkout refused before reserve. |
| Inventory down at confirm | Checkout refused. No authorization. Holds that might have landed are reconciled and released if the checkout will not continue. |
| Payment down at confirm | If authorize was not sent, refuse and release. If it might have been sent, pending. |
| Payment down at dispatch | Do not hand over. Gate stays held while the result is unknown. |
| Fulfilment down | Confirmed orders stay. Picking does not start. Shoppers can still look up the order. |
| Broker down | Local commits stand. Outbox rows wait. Email and the story lag. Checkout that only needed HTTP still completes, and its events publish later. |
| Notification down | No rollback. The story is the shopper's source until email catches up. |
| Keycloak down | New logins fail. A guest session that is already established can still be presented until it expires, if Ordering validates the session locally. Staff who need a fresh token wait. |

## Health

Each service exposes:

- a liveness check that the process can answer
- a readiness check that its own database is reachable

Readiness includes the broker only for services that cannot do their job without publishing. A Catalogue instance can serve browse with the broker down, so broker health is a degraded signal there, not a reason to remove Catalogue from browse rotation. Ordering's readiness fails if its database is down. It does not fail merely because Notification is down.

The gateway routes only to ready instances.

## The failures that matter

| Situation | Behaviour |
|---|---|
| Downstream service unavailable on a synchronous wait | Refuse or stay pending as the table above says. Do not guess a stock or money result. |
| Broker unavailable | Outbox holds the facts. No second business transaction. |
| Payment request times out | Pending. Reconcile. One money movement. |
| Duplicate event | Inbox and the business key. One effect. |
| Crash after commit, before publish | Outbox relay on restart. |
| Two orders want the last unit | `StockItem` concurrency. One hold. The other is rejected before authorization. |
| Refund submitted twice | One refund, capped by the captured amount. |
| Capture succeeds, handover not recorded | Dispatch saga resumes at handover. |
| Void unfinished after cancel | Story shows the void outstanding. Cancellation saga retries void. Stock release retries on its own identity. |

## Recovery after an outage

When RabbitMQ returns, relays drain outboxes. Consumers may see a burst. Idempotency makes the burst safe. Prefetch is bounded so a restart does not stampede a database.

When a service returns, it does not replay its database into the broker. The outbox is the list of unpublished facts. Rebuilding a projection, if it is ever required, is a deliberate replay from the owners' events, not an automatic startup step.

Pending checkouts are resumed by the Ordering durability agent. A pending checkout older than an operational threshold raises the support alert. The threshold is operational. It is not an authorization expiry (OD-03) and it does not release stock by itself.
