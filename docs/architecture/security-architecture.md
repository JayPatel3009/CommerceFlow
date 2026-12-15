# Security architecture

| | |
|---|---|
| Phase | 3 — Solution architecture |
| Status | Accepted with the Phase 3 execution plan |
| Updated | 2026-12-15 |

Authentication answers who is calling. Authorization answers what that caller may do. Keycloak does the first. Each service does the second, on its own data.

## Identity

Keycloak is the OpenID Connect provider. One realm. Separate clients for the shopper application, the staff tools, and each service. Two realms would be justified later if staff credentials had to be administered by a different organisation. They do not, in this model.

```mermaid
sequenceDiagram
  participant User
  participant Gateway
  participant Keycloak
  participant Ordering
  User->>Keycloak: Authorize
  Keycloak-->>User: AccessToken
  User->>Gateway: Request with bearer token
  Gateway->>Gateway: Validate signature audience expiry
  Gateway->>Ordering: Forward token and correlation
  Ordering->>Ordering: Check role and resource ownership
```

| Caller | How they authenticate | What they are not |
|---|---|---|
| Registered shopper | Authorization code with PKCE against the shopper client. Access token is a JWT. Refresh tokens stay on the client and are rotated by Keycloak. | A row in the Customer aggregate is not a password store. |
| Guest | A server-side session cookie, `Secure`, `HttpOnly`, `SameSite=Lax`, issued by Ordering. No account. | Not a Keycloak user. The cart is keyed by the session. |
| Merchandiser, warehouse, support | Authorization code against the staff client. Role claims: `merchandiser`, `warehouse`, `support`. | Not shoppers with extra flags on the same token by accident. Staff and shopper clients are distinct so a shopper token cannot be replayed at a staff route. |
| Service | Client credentials. One client per service. The token audience is the callee. | Not the end user's token forwarded downstream. |

Access tokens are short-lived. The recommendation is 15 minutes, with refresh for interactive clients. That number is an operational default.

Guest session lifetime is the OD-06 default: 24 hours of inactivity. The session id is opaque. The cart row stores it. When the session expires, the cart is deleted. The session is not an order and it holds no stock.

Registration creates the Keycloak user and then the Customer aggregate with the subject identifier. Purchase does not require that step. An order stores the purchaser snapshot and, when the shopper was registered, the customer reference. A later account change does not rewrite the snapshot.

## Authorization

Policies, not scattered role checks.

| Policy | Who passes |
|---|---|
| Browse catalogue | Anonymous and any authenticated shopper |
| Edit own cart | The guest session that owns it, or the registered subject that owns it |
| Confirm checkout | That same shopper |
| Read own orders | The registered subject stamped on those orders |
| Guest order lookup | Possession of purchaser email plus order reference. This is a capability URL in two factors the shopper was given. It is not a staff view. |
| Publish and reprice | `merchandiser` |
| Warehouse commands | `warehouse` |
| Support lookup and support cancel and record fault | `support` |
| Reserve stock, capture, void, refund | The calling service identity, not a shopper |

Support sees purchaser name, purchaser email, and ship-to address because those are required to answer where the order is. Support does not see card data. There is no card data to see. A support response from the story returns the minimum address fields that role needs and omits nothing the story does not store.

A shopper who knows another shopper's order reference still needs the purchaser email for guest lookup, and a registered history query filters on the subject. Ordering enforces that filter in the query. Hiding a button is not the control.

## Service trust

Services sit on a private network in deployment. The gateway is the only public HTTP entry, plus the provider and carrier callbacks.

Each service validates JWTs against Keycloak's signing keys. It checks issuer, audience, and expiry. It does not accept a token whose audience is another service.

Callback endpoints use a signature or a dedicated credential for that simulator or provider. They do not accept a shopper token as proof of a payment result.

## Secrets

Local development uses .NET user secrets or a Compose env file that is gitignored. The sample file committed to the repository contains names and empty or obvious local-only values, never a real provider secret.

Production secrets live in the platform's secret store when that platform exists. They are injected as environment variables. They are not baked into images.

Keycloak admin credentials, the service client secrets, and the callback signing keys are the secrets. Database passwords are per database.

## Data protection

Transport in any shared or deployed environment is TLS. Local Compose may use HTTP on the loopback network and must not be described as the production transport.

Personal information in this model is the purchaser snapshot, the ship-to snapshot, the account name and email, and the guest session. Prices and SKU quantities are not personal on their own. Joined to an order, the snapshot is personal.

New Zealand privacy obligations that shape the design, checked against the Privacy Act 2020 and the Privacy Commissioner's guidance:

| Principle | What CommerceFlow does |
|---|---|
| IPP 1, purpose and necessity | Collect name, email, and ship-to because the order, the lookup, and the carrier need them. Do not collect a card number. |
| IPP 4 and IPP 5, access and security | Staff see the snapshot their role needs. Tokens and service credentials are the access control. Snapshots are not written to routine logs. |
| IPP 9, retention | Orders are kept so support can explain them (NFR-08). Guest carts expire with the session. This document does not invent a deletion SLA the business has not set. |
| IPP 11, disclosure | The carrier receives the ship-to snapshot. The payment provider receives an amount and a commerce reference, not the catalogue. |

Sources: [Privacy Act 2020](https://legislation.govt.nz/act/public/2020/31/en/latest/) and the [Privacy Commissioner's obligations guidance](https://www.privacy.org.nz/responsibilities/your-obligations/). This is an architecture reading of those obligations for a simulated retailer. It is not legal advice.

Payment card data: CommerceFlow does not store, process, or transmit PAN, expiry, CVV, or a reusable card token. The simulator accepts a fake confirmation and returns authorized, declined, unavailable, or silence. A later real integration must keep the card entry on a PCI DSS validated provider's page. PCI DSS SAQ A describes card-not-present merchants that outsource all account-data functions and do not electronically store, process, or transmit account data. That is the target shape if a real provider is ever added. It is not claimed as a completed assessment. Source: [PCI SSC SAQ A](https://listings.pcisecuritystandards.org/documents/PCI-DSS-v4-0-SAQ-A.pdf).

## Input validation

Every command is validated before the aggregate: quantities are positive whole numbers, money is the business currency, strings that become snapshots have a length limit, and identifiers are the expected shape. Validation failures are problem responses. They are not domain exceptions for malformed input.

The provider adapter drops fields it does not understand. Provider codes do not enter the Order aggregate.

## Threats

| Threat | What makes it harder | Residual risk |
|---|---|---|
| Broken access control | Resource checks on cart, order history, and guest lookup. Staff routes require staff roles. | Guest lookup is only as strong as email plus reference. Those must be unguessable references, not small integers. |
| Privilege escalation | Separate clients and audiences. Service tokens cannot be minted by a shopper. | A stolen service client secret is a full caller of that service's peers. Secrets are rotatable. |
| Credential compromise | Passwords live in Keycloak. Refresh tokens are rotated. Access tokens are short. | A stolen access token works until it expires. |
| Insecure service communication | Service JWT audience checks. TLS off the loopback. Callbacks are signed. | Local Compose HTTP is a development exception and must stay on the loopback. |
| Sensitive data exposure | No card columns. Logs exclude the snapshot address and any provider body. Story responses are role-filtered. | The order database still holds the snapshot. Database access is an operator privilege. |
| Payment replay | Provider result identity and the confirmation key. | A new idempotency key is a new checkout, which is what a real retry is. |
| Duplicate refund | Refund identity is the return or fault reference. The captured total is a ceiling. | OD-05 can still name an amount the business did not intend, up to that ceiling. The ceiling is not a pro-rata rule. |
| Forged provider callback | Signature check before any state change. | The signing key is a secret and has to be rotated like one. |

## Audit

Security-relevant actions write a structured log without the snapshot body: who (subject or service client), what command, which order or checkout reference, and the outcome code. Payment logs the result code and the provider reference. They do not log a request body that might later be extended with card data. The log review rule is that a new field on a payment log is a security review.
