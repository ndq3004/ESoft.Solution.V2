# Feature 5 — Customer account and address book: implementation plan

**Status:** In progress — core implementation is complete; release hardening remains.

## Current implementation status (2026-08-23)

Implemented:

- CRM address API now supports update, delete and default selection, with customer ownership checks.
- Profile, preferences and address mutations use ETags/`If-Match` and return `409 Conflict` for stale writes.
- Checkout accepts saved shipping/billing address IDs, resolves them through CRM at submission time and stores the resolved immutable snapshot in Orders.
- Orders exposes customer-owned paged history at `GET /api/v1/orders/me`.
- CRM supports allow-listed saved preferences (`locale`, marketing email consent); the account UI displays preferences, order history and saved addresses.
- Checkout UI can select a saved shipping address.
- Core logging redacts email addresses and authorization/bearer-token values; a Feature 5 unit test covers redaction.
- CRM migration `20260823120000_Feature5PreferencesAndAddressConcurrency` adds preferences and address concurrency storage.

Verification completed:

- `dotnet build ESoft.CRM/ESoft.CRM.API/ESoft.CRM.API.csproj --no-restore` passed.
- `dotnet build ESoft.Orders/ESoft.Orders.API/ESoft.Orders.API.csproj --no-restore` passed.
- `dotnet test tests/ESoft.Feature5.Tests/ESoft.Feature5.Tests.csproj --no-restore` passed: 5/5.
- `npm run build` in `ESoft.Web` passed.

Remaining before Feature 5 is release-ready:

- Add CRM/Orders HTTP security integration tests for authorization, ownership, ETag conflicts, checkout saved-address resolution and PII-safe logs.
- Complete account UI for profile editing and address edit/delete/set-default, including stale-write conflict states.
- Execute and document clean/upgrade CRM migration verification against a real database.

## Scope and boundaries

Feature 5 completes the authenticated customer account experience across the existing service boundaries:

- Microsoft Entra External ID owns registration, sign-in, sign-out, MFA and account recovery.
- `ESoft.Identity` owns the stable `(issuer, subject)` to internal principal/customer mapping; it does not store passwords or issue tokens.
- `ESoft.CRM` owns customer profile data, saved shipping/billing addresses and saved customer preferences.
- `ESoft.Orders` remains the authority for order history. CRM and Identity must not read its database.
- `ESoft.Web` composes the customer-facing account area through versioned APIs behind `ESoft.Gateway`.

The feature does not add local credential storage, copy orders into CRM, or replace the authorization foundation delivered by P3/P3.1.

## Recommended decisions

- Provision the internal identity and CRM profile idempotently after the first successful external sign-in. Use the trusted `esoft_customer_id`; never use email as an identity key.
- Replace the current mutable `Customer` data bag with a CRM-owned aggregate. A customer has zero or more addresses and at most one default shipping address and one default billing address.
- Give every address a stable ID, customer ownership, label, recipient/contact fields, structured postal fields, type eligibility, lifecycle state, UTC timestamps and an optimistic concurrency version.
- Normalize and validate addresses at the API/application boundary. External address verification is an optional adapter; manual confirmation remains possible when the provider is unavailable.
- Checkout stores an immutable address snapshot. Editing or deleting a saved address never changes an accepted order.
- Return masked/minimal profile data and never serialize provider tokens, password material, secrets or internal security metadata.

## Task checklist

### 0. Remove security and configuration blockers

- Remove the checked-in CRM SQL credential and placeholder broker credentials; use `ConnectionStrings:CRM`, RabbitMQ configuration and environment/user-secret injection.
- Align CRM startup with shared Service Defaults, API foundation, security middleware, readiness checks and environment-safe Swagger behavior.
- Add log-redaction tests for email, address, authorization headers and tokens; replace interpolated PII logging with structured non-PII identifiers.
- **Proof:** repository secret scan finds no CRM credential, and CRM starts from environment-provided configuration.

### 1. Finalize account lifecycle through the external identity provider

- Document and configure Authorization Code + PKCE flows for sign-up/sign-in, sign-out redirect, account recovery and token renewal in `ESoft.Web`.
- Keep `/api/v1/accounts/me` and provisioning authenticated; make provisioning idempotent under retries and concurrent first-login requests.
- Define the trusted provisioning/synchronization step that writes `esoft_principal_id` and `esoft_customer_id` provider claims, followed by token renewal.
- Add explicit handling for disabled/deleted external accounts and define retention/anonymization behavior for the internal mapping.
- **Proof:** real-tenant test covers register, sign-in, sign-out, recovery, invalid/expired token rejection and stable customer ID after email change.

### 2. Rebuild the CRM customer profile model

- Model `CustomerProfile` with the Identity-assigned customer ID, display name, contact email/phone, locale, timestamps and concurrency token.
- Replace the current repository behavior that overwrites caller-supplied IDs; the trusted `esoft_customer_id` must remain the aggregate key.
- Add idempotent create-on-first-login plus get/update-self application use cases. Email changes are profile changes, not identity changes.
- Add an additive EF Core migration, unique constraints and UTC audit fields; retire the single free-form `Customer.Address` only after migrating existing values safely.
- **Proof:** profile survives restart, concurrent stale updates return `409`, and a customer cannot read or update another profile.

### 3. Implement the address-book aggregate

- Add CRM-owned `CustomerAddress` entities with structured fields, shipping/billing eligibility, default flags, normalized values and optimistic concurrency.
- Enforce per-customer limits and exactly zero-or-one default per address type inside a transaction. Deleting a default selects an explicit replacement or leaves that type without a default.
- Implement create, list, get, update, delete and set-default application workflows. All mutations are idempotent where clients may retry.
- Publish versioned profile/address change events only for consumers that need projections; do not expose full address PII in events by default.
- **Proof:** one customer can maintain multiple addresses, default transitions remain consistent under concurrency, and cross-customer access is denied.

### 4. Expose versioned, customer-owned APIs

- Add `GET/PUT /api/v1/customers/me` and `/api/v1/customers/me/addresses` CRUD/default routes; derive ownership exclusively from `ICurrentPrincipal.CustomerId`.
- Apply customer ownership policies, validation limits, Problem Details, ETags/`If-Match`, rate limiting and audit events for profile/address changes.
- Return DTOs rather than domain/EF entities. Never accept a customer ID, default-state authority or audit fields from the browser.
- Update Gateway routing so account, CRM and order-history routes require the default authenticated policy.
- **Proof:** API tests cover `401`, `403`, `404`, `409`, validation failures, happy paths and absence of sensitive fields.

### 5. Integrate saved addresses with checkout

- Extend checkout input to accept a saved address ID or an explicitly entered address, while Orders resolves saved addresses through a versioned CRM service contract.
- Revalidate ownership and address state at submit time; copy the selected address into the immutable Orders checkout snapshot.
- Apply bounded HTTP resilience only to safe/idempotent CRM reads and fail checkout clearly when the selected address is missing or unavailable.
- **Proof:** checkout using a saved address persists the correct snapshot, and later CRM edits do not alter the order.

### 6. Add customer order history and saved preferences

- Add customer-owned paged order list/detail endpoints in `ESoft.Orders`, filtered by the authenticated customer ID and backed by the Orders database.
- Expose saved preferences from CRM only after defining a small allow-list (for example locale and communication preferences); do not create a generic key/value store.
- Keep notification consent semantics and audit requirements explicit; functional notification subscription management can remain a follow-on if its policy is not yet approved.
- **Proof:** the account area displays only the signed-in customer's orders and saved preferences.

### 7. Build the Web account experience

- Add guarded routes for profile, address book and order history plus loading, empty, validation, conflict and provider-error states.
- Integrate the Entra External ID client for sign-in, sign-out and recovery; keep tokens in the approved client library/cache rather than application storage.
- Let checkout select a saved shipping/billing default and allow one-time address entry without silently saving it.
- Meet keyboard, focus, accessible-label and responsive-layout requirements.
- **Proof:** browser flow covers sign-in → profile update → address/default management → checkout selection → order-history view → sign-out.

### 8. Verify security, persistence and operations

- Create `ESoft.Feature5.Tests` for domain invariants, EF persistence, API authorization, concurrency, idempotent provisioning, PII response/log checks and Orders integration.
- Run clean migrations against a new CRM database and an upgrade test from the current Customer schema; document rollback and data handling.
- Add integration tests with CRM/Identity/Orders APIs and a mocked OIDC authority, then run the external Entra tenant smoke suite as a release gate.
- Build affected services and Web; add health/readiness and trace assertions for Identity-to-CRM and Orders-to-CRM calls.
- **Proof:** automated suite passes, migration preserves existing customers, and the external-provider gate is recorded separately from offline tests.

## Suggested delivery slices

1. **5A — Security and durable profile:** configuration cleanup, CRM aggregate/migration, self-profile API and tests.
2. **5B — Address book:** address domain, persistence, CRUD/default API, authorization and concurrency tests.
3. **5C — Identity lifecycle:** Web OIDC flows, idempotent provisioning and real-tenant verification.
4. **5D — Commerce integration:** checkout address selection/snapshot and customer-owned Orders history.
5. **5E — Web and release hardening:** account UI, end-to-end tests, PII audit and operational documentation.

## Completion criteria

Feature 5 is complete when an externally authenticated customer can safely manage their own durable profile and multiple saved addresses, select shipping/billing defaults, use a saved address in checkout without weakening the immutable order snapshot, view only their own order history and complete sign-in/sign-out/recovery flows. No password, token, secret or unredacted personal data appears in API responses or logs, and offline plus real-provider release gates pass.

## External dependencies and remaining decisions

- Entra External ID tenant/app registrations, redirect URIs, role/claim assignments and recovery policy must be provisioned outside source control.
- Product ownership must approve the customer preference allow-list, address limits, deletion/default behavior and retention/anonymization rules.
- Address verification provider and countries supported can be deferred; structured validation and a provider-neutral port are required now.
