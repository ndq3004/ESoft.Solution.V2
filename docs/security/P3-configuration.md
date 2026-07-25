# P3 authentication configuration

Inject these environment-specific values through the deployment platform:

```text
Authentication__Authority=https://<external-tenant-authority>
Authentication__Issuer=https://<exact-token-issuer>
Authentication__Audience=api://<esoft-api-client-id>
Authentication__RequireHttpsMetadata=true
Authentication__ClockSkewSeconds=60
ConnectionStrings__Identity=<identity-sql-connection>
Authorization__Mode=Local
Authorization__PolicyVersion=p3.1-local-v1
Authorization__CacheDurationSeconds=0
```

The source fallback uses non-existent placeholders. Local public endpoints and
build tooling can start, but no real token can validate accidentally.

## Claim provisioning

After `POST /api/v1/accounts/me/provision`, a trusted provisioning component must
synchronize these returned IDs to protected provider extension claims:

- `esoft_principal_id`
- `esoft_customer_id`

The public client must never write these claims. Until synchronization and a new
token are available, customer-owned APIs correctly return 403.

## Approved anonymous surface

- Product list and detail
- Product search read
- Promotion evaluation
- Health checks

All other endpoints require authentication by fallback policy.

## Authorization runtime

`Local` là mode duy nhất được cài hiện tại. `Remote` là configuration contract cho
OPA/OpenFGA/Cedar/custom adapter về sau và sẽ fail startup cho đến khi adapter thật
được cài; hệ thống không tự fallback sang local.

Decision cache mặc định tắt. Nếu bật, giá trị bị clamp trong khoảng 0–60 giây.
Resource decisions chỉ cache khi có `authorizationResourceVersion`. Distributed
cache, invalidation events, availability và production telemetry thuộc P6.
