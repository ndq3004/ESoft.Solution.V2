# P3 implementation result

Completed in the repository on 2026-07-24:

- Microsoft Entra External ID selected in ADR-003, behind provider-neutral JWT/OIDC.
- Stable persisted `(Issuer, Subject)` identity mapping; local password code removed.
- Shared JWT validation, normalized claims and current-principal abstraction.
- Customer, Administrator, Support, Fulfillment and Reporting permission matrix.
- Deny-by-default API protection and explicit anonymous endpoint inventory.
- Customer scoping for cart, order and CRM profile flows.
- Gateway route authorization while downstream APIs remain authoritative.
- Identity EF migration and automated authorization/identity tests.
- Threat model, secrets/PII rules and deployment configuration contract.

External deployment gate: tenant/app registration, roles, protected extension
claims, secrets and live Entra token verification require an actual Entra tenant and
therefore cannot be completed from repository code alone.
