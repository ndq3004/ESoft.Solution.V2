# ADR-003: Microsoft Entra External ID as the external CIAM

- Status: Accepted
- Date: 2026-07-24

## Decision

Use Microsoft Entra External ID for customer authentication. Browser clients use
Authorization Code with PKCE. ESoft APIs are OAuth resource servers and validate
JWT access tokens; ESoft does not issue tokens, store passwords, implement MFA, or
implement password recovery.

The integration remains provider-neutral below the API/Infrastructure boundary:

- Domain and Application code depend on internal principal/customer identifiers.
- API composition uses standard JWT/OIDC `Authority` and `Audience` settings.
- Provider app roles are mapped to granular ESoft permissions in one policy layer.
- `ESoft.Identity` persists `(Issuer, Subject)` to stable internal identity mappings.

This means a later move to Amazon Cognito changes provider configuration and claim
normalization, not the business Domain/Application model.

## Identity contract

- External stable key: normalized `(iss, sub)`.
- Email is profile data and must never be an identity key.
- Trusted internal claims: `esoft_principal_id`, `esoft_customer_id`.
- Provider roles claim: `roles`.
- Optional direct capability claim: `permissions`.
- Customer and staff roles are provisioned separately.

## External deployment gate

Before a deployed environment can accept real tokens, platform operations must:

1. Create the External ID tenant, SPA app registration, and protected API.
2. Configure redirect URIs and Authorization Code + PKCE.
3. Define app roles and assignment controls.
4. Configure token claims and synchronize ESoft internal IDs after provisioning.
5. Supply Authority, exact Issuer, and Audience through environment configuration.
6. Run real-tenant invalid/expired/wrong-audience token tests.

No tenant ID, client ID, client secret, certificate, or token is committed.

## Consequences

Credential and login lifecycle risks are delegated to the provider. Every
downstream API still validates and authorizes independently; Gateway authentication
is an additional edge boundary, not a replacement.
