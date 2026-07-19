# Swagger Viewer Specification

## Source

Load JSON from `{BaseUrl}{EffectiveSwaggerPath}` using the service override when present, otherwise the global path.

## Supported Documents

- OpenAPI 3.x is required.
- Swagger 2.0 is supported only when the selected parser can safely normalize it.
- External references are disabled by default; local component references must resolve.

## Display

Group operations by tag, with an `Untagged` group when needed. Each operation displays:

- HTTP method and route
- Summary and description
- Operation ID and tags
- Path, query, header, and cookie parameters
- Request body content types and schemas
- Response codes, descriptions, content types, headers, and schemas
- Security requirements

Groups and operations are collapsible. Schemas render recursively with cycle detection and a maximum depth. Try It Out and arbitrary API execution are out of scope.

## Loading and Performance

- Fetch and parse away from the UI thread.
- Apply cancellation when navigating, changing environment, or closing the app.
- Render large documents incrementally or with virtualization.
- Limit raw document size and show a clear error when exceeded.

## Cache

Cache the normalized document per environment, service ID, base URL, and effective Swagger path. Invalidate when:

- The user refreshes Swagger.
- Base URL or path changes.
- Active environment changes.
- Configuration import replaces the service.

Do not persist Swagger documents for the MVP.

## Error States

- Endpoint unavailable or timeout
- Unauthorized/forbidden response
- Invalid JSON
- Unsupported version
- Unresolved or cyclic reference beyond limits
- Parsing error

Show a user-safe message and retry action. Log technical details with a correlation ID. Do not silently render a partial document unless it is explicitly labeled with warnings.

