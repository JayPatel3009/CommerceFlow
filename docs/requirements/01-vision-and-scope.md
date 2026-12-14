# Vision and scope

| | |
|---|---|
| Phase | 1 — Business requirements |
| Status | Agreed business model |
| Updated | 2026-12-15 |

CommerceFlow is a single retailer. It sells its own physical goods from its own stock. A shopper discovers a published SKU, sees a tax-inclusive price, builds a cart, and places an order. CommerceFlow reserves stock, authorizes payment, picks and packs, captures payment, hands the parcel to a carrier, and tells the shopper what happened. When CommerceFlow cannot keep that promise, it voids an authorization or refunds a capture, and it returns stock to sale only when the goods are actually available.

This document is the scope boundary for later discovery. Service boundaries, data stores, and integration technology are intentionally absent. They belong to Phase 2 and Phase 3.

Related documents:

- [Actors and glossary](02-actors-and-glossary.md)
- [Functional requirements and workflows](03-functional-requirements-and-workflows.md)
- [Business rules and failures](04-business-rules-and-failures.md)
- [Non-functional requirements and acceptance criteria](05-non-functional-and-acceptance.md)

## Objectives

1. A shopper can complete a purchase from browse through a delivery update, with or without an account.
2. Catalogue, price, stock, money, and shipment remain separate facts. The shopper still sees one coherent order status.
3. The last unit is sold once. One checkout confirmation creates one order. The same payment result does not move money twice.
4. Support can answer where an order is, and what happened to the money.

## Locked decisions

These decisions are part of the business model. A later phase may slice the implementation. It does not reopen the model unless this document is updated first.

### D-01 Single retailer

CommerceFlow sells its own physical products from its own stock. One business owns the catalogue, the stock, and the promise to the customer.

### D-02 Full commercial lifecycle

Place, pay, fulfil, ship, track, notify, cancel, refund, and return are all business outcomes. Implementation will be sliced later. The rules and states exist now.

### D-03 Guest and registered shoppers

A guest or a registered shopper can place an order. The order keeps its own copy of purchaser and ship-to details. A registered account adds order history and a saved cart.

Purchase stays independent of account creation. The order still has a stable purchaser snapshot either way.

### D-04 Commitment point

A cart does not hold stock. Placing an order reserves every line, or the order is rejected. Payment is authorized after the reservation succeeds. Payment is captured as part of dispatch, before the carrier handover is confirmed. Cancellation before that handover voids the authorization. A refund applies only to money already captured.

Authorize-then-capture means a cancellation before dispatch releases a hold. The alternative, capture at checkout, takes the customer's money before the warehouse has shipped, and turns every early cancellation into a refund.

### D-05 All-or-nothing fulfilment

One order has one ship-to address and one shipment. Every line is reserved for the full quantity, or the order is not accepted. Partial shipment and backorder are outside this model.

A partial return is allowed later (return 1 of 3). That is a post-delivery outcome. It is separate from fulfilment.

### D-06 Unit of sale is a SKU

A product may group several SKUs, such as size or colour. Price, stock, and order lines refer to a SKU. The order snapshots SKU name, unit price, quantity, and currency.

The SKU is the stock bucket. A product that sold as a single stock record would break as soon as two variants existed.

## In scope

- Physical goods, one warehouse, one selling country, and one currency.
- Tax-inclusive prices.
- One standard shipping charge per order, set by the business and snapshotted on the order.
- Card payment through an external provider. CommerceFlow records the result and stores no card numbers.
- Email notification for the outcomes in [business rules](04-business-rules-and-failures.md).
- Guest order lookup with email plus order reference.
- Partial returns of delivered quantity. Fulfilment stays all-or-nothing.

## Out of scope

These stay out until a later business decision changes this document:

- Marketplace sellers, commissions, and seller payouts.
- B2B accounts, purchase orders, and payment terms.
- Digital goods, subscriptions, wishlists, reviews, coupons, gift cards, and any promotion beyond a list price.
- Multi-currency, multi-country tax, multiple warehouses, carrier-rate shopping, partial shipment, and backorder.
- Storing card data.
- Microservice boundaries, databases, and integration technology.

## Assumptions

- The specific country and currency are configuration for a single market. They do not create a second business model.
- The return window is 30 days from delivery.
- Email is the only notification channel in this model.
- There is one standard shipping charge per order, set by the business. Carrier-rate shopping is out of scope.
- The first price is the list price. Promotions are a later business decision.

## What this phase does not decide

Phase 2 will run Event Storming and propose bounded contexts. A bounded context is a business boundary. It is not automatically a deployable service. Phase 3 will turn approved boundaries into a technical plan. No application code belongs to Phase 1.
