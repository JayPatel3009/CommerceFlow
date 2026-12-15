# ADR 0009 — Keycloak for identity

| | |
|---|---|
| Status | Accepted |
| Date | 2026-12-15 |
| Decided by | Phase 3 execution plan |

## Context

Registered shoppers, merchandisers, warehouse operators, and support need OpenID Connect. Services need their own credentials. The Customer aggregate is a commerce reference. Passwords do not belong beside orders. Guests can buy without an account.

## Decision

Keycloak 26.8.2, Apache-2.0, one realm, separate clients for shoppers, staff, and each service. Interactive users use authorization code with PKCE. Services use client credentials and audience checks. Guest carts use a server-side session in Ordering with a recommended 24 hour idle timeout (OD-06, a technical default). Guest order lookup is purchaser email plus order reference.

## Alternatives

| Option | Why it was not taken |
|---|---|
| Passwords in the Customer aggregate | Ordering becomes an identity provider. A later replacement is harder, and a password leak is an order-database leak. |
| Two realms | Justified when a different organisation administers staff. This model is one business. |
| A cloud identity service | A paid dependency the local platform is not allowed to require. |
| Authentik or Zitadel | Also open source. Keycloak is the provider the project brief named, and the licence check supports it. |

## Consequences

The Customer row stores the Keycloak subject. Registration is two steps: the credential, then the reference. Staff and shopper tokens are not interchangeable. Callback endpoints do not trust a shopper token as a payment result.
