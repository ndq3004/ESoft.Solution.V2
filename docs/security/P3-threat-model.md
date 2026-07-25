# P3 identity and authorization threat model

| Threat | Control implemented in P3 |
|---|---|
| Forged, wrong-issuer or wrong-audience token | JWT signature, issuer, audience and lifetime validation in every HTTP service |
| Stolen/replayed access token | Short provider lifetime, HTTPS metadata and 60-second clock skew; tokens never enter messages/logs |
| IDOR across customers | Customer ID comes from trusted claims; cart/order/profile check ownership |
| Privilege escalation | Central role-to-permission mapping, named policies and deny-by-default |
| Confused deputy through Gateway | Downstream APIs validate and authorize independently |
| Email reassignment | `(Issuer, Subject)` is the identity key; email is mutable profile data |
| Self-provisioning a staff role | Provisioning creates customer mappings only; provider admins assign staff roles |
| Duplicate/account race | Unique indexes on external key and internal IDs |
| Stale identity update | Optimistic concurrency on identity mapping |

## Operational controls outside the repository

- Require MFA/Conditional Access for staff and privileged roles.
- Alert on repeated 401/403, role assignment changes and cross-customer attempts.
- Use managed/workload identity for service credentials.
- Redact authorization headers, cookies, tokens and sensitive PII from telemetry.
- Use the provider-recommended browser token cache; never store refresh tokens in
  unprotected application storage.
