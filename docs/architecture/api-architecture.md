# API architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

External clients talk HTTP to the YARP gateway. The gateway routes to a service. Services talk HTTP to each other only for the waits listed below. Everything else is a message, described in the messaging and workflow documents.

No controller or DTO is created in this phase. The names below are the resources and the facts, taken from the ubiquitous language.

## When a call waits

| Crossing | Transport | Why it waits |
|---|---|---|
| Shopper browses the catalogue | HTTP, gateway to Catalogue | One service can answer. |
| Shopper edits a cart | HTTP, gateway to Ordering | One aggregate. |
| Confirm reads Catalogue | HTTP, Ordering to Catalogue | The snapshot is that read. If Catalogue cannot answer, refuse before any reservation. |
| Confirm reads the cart | In process, Order module to Cart module | Same service, separate schema and aggregate. The lines are the reservation request. |
| Confirm reserves | HTTP, Ordering to Inventory | Authorization is illegal without the holds. |
| Confirm authorizes | HTTP, Ordering to Payment | The shopper must hear confirmed, refused, a payment attempt, or pending. |
| Start picking | HTTP, Fulfilment to Ordering | A shopper cancellation and the start of picking meet on the order. |
| Dispatch captures | HTTP, Fulfilment to Payment | Handover before capture breaks BR-13. |
| Cancel decision | HTTP, gateway to Ordering | The gate is the commercial rule. |
| Void and release after cancel is accepted | HTTP, retried by the cancellation saga | They finish the cancellation. The shopper is already told the order is cancelled. An unfinished void stays visible on the story. |
| Email, projection, zero bucket, dispatched quantity, return ledger | RabbitMQ | The shopper does not have to watch them, and a failure must not undo the fact. |

A synchronous call from Ordering to Notification is forbidden. Mail is not part of checkout success.

Service-to-service HTTP uses a short timeout from the resilience budget. The caller treats a timeout on authorize or capture as an unknown result, not as a decline.

## Gateway

YARP terminates the external connection, validates the shopper or staff token, forwards the correlation id, and routes by path prefix.

| Prefix | Service |
|---|---|
| `/v1/catalogue` | Catalogue |
| `/v1/carts` and `/v1/checkout` and `/v1/orders` and `/v1/customers` | Ordering |
| `/v1/warehouse` and `/v1/returns` | Fulfilment |

Inventory, Payment, and Notification are not on the public path, except Payment's provider callback, which is a dedicated route with its own authentication. Warehouse and support clients are staff. Shoppers do not call Inventory to reserve stock for themselves. Ordering does that during confirm.

The gateway does not aggregate a checkout. It does not call Inventory or Payment on the shopper's behalf.

## External resources

These are responsibilities, not a generated OpenAPI file.

| Actor | Action | Owner |
|---|---|---|
| Shopper | Browse published products and SKUs with the current tax-inclusive price | Catalogue |
| Merchandiser | Publish a product, publish a SKU, set a list price, set the standard shipping charge | Catalogue |
| Shopper | Add, change, and remove cart quantities | Ordering, Cart module |
| Shopper | Register | Keycloak for the credential, then Ordering for the Customer reference |
| Guest or registered shopper | Confirm checkout with purchaser name, purchaser email, and one ship-to address | Ordering |
| Shopper | Cancel before picking | Ordering |
| Guest | Look up by purchaser email and order reference | Ordering story |
| Registered shopper | List orders stamped with the customer reference | Ordering story |
| Support | Look up any order or payment attempt | Ordering story |
| Warehouse | Start picking, pack, dispatch, record tracking | Fulfilment |
| Shopper | Request a return | Fulfilment, Returns module |
| Warehouse | Accept or reject returned goods, mark resellable | Fulfilment, Returns module |
| Support | Cancel before dispatch, record a fault | Ordering for cancel, Fulfilment for the fault |

## Confirm response

Confirm is idempotent. The client sends an `Idempotency-Key`. Ordering stores it as the confirmation key. A repeat returns the stored outcome and does not reserve or authorize again.

The outcome is one of:

- confirmed, with the order reference
- refused, with the SKU that was unavailable or the reason the offer could not be confirmed, and no order
- payment attempt, with the checkout reference, so the shopper can retry with a new key
- pending, when money was requested and no definite result exists yet

A shopper retry after a definite failure uses a new idempotency key and a new checkout reference.

## Validation, errors, and versioning

Requests are validated at the edge of the application use case. A negative quantity, an empty cart, and a missing ship-to never reach an aggregate method that assumes they are present. The aggregate still enforces the invariant, so a bypassed validator cannot break it.

Errors use `application/problem+json`: status, a stable `code`, a human `detail`, and the correlation id. Codes include `sku_unavailable`, `offer_unavailable`, `checkout_pending`, `cancel_refused`, `return_window_closed`, and `not_found`. Stack traces and provider payloads are not in the body.

The external surface is `/v1`. A breaking change adds `/v2` and keeps `/v1` until clients have moved. Adding a field a client can ignore is not a breaking change.

## Pagination and filtering

Catalogue browse and registered order history use cursor pagination. The client sends a page size up to a server maximum and an opaque cursor. Offset paging is not the default, because a merchandiser publishing a SKU during an offset walk skips or repeats rows.

Filters on browse are publication, product, and a simple text match owned by Catalogue. There is no filter that reaches into stock or price history.

## Internal HTTP

Service-to-service calls are authenticated with a service token. The callee checks the audience and the calling service's role. Ordering may call reserve. A shopper token forwarded blindly to Inventory is not the design. The user token stops at the gateway and at Ordering. Ordering calls Inventory with its own service identity, and the body contains the checkout reference and the lines, not the shopper's credential.

Internal routes are not published through the gateway. They live on the service's cluster network.

## Provider and carrier callbacks

Payment exposes one callback for the simulator, and later for a real provider. The callback carries the commerce reference and the provider result identity. Payment applies it once. The callback is authenticated with a shared secret or a signature the simulator and the later provider can both produce. It is not an anonymous URL.

The carrier callback is the same shape on Fulfilment: a signed progress, delivery, or loss report, applied once.

## Correlation

The gateway creates a correlation id when the caller did not send one, and forwards `traceparent` and the correlation id. Ordering puts the checkout reference on every downstream call and on every message. Support can start from the order reference and find the trace. The correlation id is not a substitute for the business reference.
