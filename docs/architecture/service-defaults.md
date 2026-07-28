# ESoft Service Defaults

`ESoft.ServiceDefaults` provides Aspire-compatible hosting conventions without
requiring an Aspire AppHost. It is a normal class library and does not reference
`Aspire.Hosting`. The optional `ESoft.AppHost` project is developer tooling only.

## Startup model

Every executable service calls:

```csharp
builder.AddESoftServiceDefaults();
```

HTTP APIs additionally map the standard health endpoints:

```csharp
app.MapESoftDefaultEndpoints();
```

Each service remains independently runnable:

```powershell
dotnet run --project ESoft.Products/ESoft.Products.API
```

For coordinated local startup, developers may instead run:

```powershell
dotnet run --project ESoft.AppHost
```

The AppHost starts the Aspire Dashboard and the default Core profile. Set
`AppHost__Profile=Full` to include all services plus SQL Server, RabbitMQ, and
Redis. Docker Compose remains a supported local fallback. AppHost, Dashboard,
and DCP are not runtime or production dependencies.

## Ownership boundary

`ESoft.ServiceDefaults` owns:

- UTC JSON console logging.
- OpenTelemetry tracing and metrics.
- OTLP export.
- Health endpoint conventions.
- Configuration-based service discovery.
- Standard outgoing HTTP resilience.

`Esoft.Core` owns API behavior:

- Problem Details and exception handling.
- Correlation middleware.
- Security headers and request limits.
- Rate limiting.
- Audit abstractions.
- Security and authorization helpers.

Service projects still own their database/broker readiness checks, typed HTTP
clients, business audit events, and policy decisions.

## Service discovery

Direct endpoint configuration remains supported:

```json
{
  "Services": {
    "Products": "http://localhost:5101"
  }
}
```

When the scalar URL is absent, `GetESoftServiceUri("Products")` returns the
logical address `https+http://products`. The configuration-based resolver can
then use endpoint arrays:

```json
{
  "Services": {
    "products": {
      "https": ["products.internal:443"],
      "http": ["products.internal:8080"]
    }
  }
}
```

Configuration can come from appsettings, environment variables, Docker Compose,
Kubernetes, or another provider. No generated AppHost variables are required.

## HTTP resilience

All `IHttpClientFactory` clients receive:

- Service discovery.
- Total request timeout.
- Per-attempt timeout.
- Exponential retry with jitter.
- Circuit breaker.
- Connection/rate limiting from the standard resilience handler.
- OpenTelemetry instrumentation.

Unsafe HTTP methods (`POST`, `PUT`, `PATCH`, `DELETE`, and `CONNECT`) do not retry
by default. A service may opt into a separate policy only when the operation is
idempotent and sends a stable idempotency key.

Configuration keys:

- `Operational:HttpResilience:TotalTimeoutSeconds` (default `30`)
- `Operational:HttpResilience:AttemptTimeoutSeconds` (default `10`)
- `Operational:HttpResilience:RetryMaxAttempts` (default `3`)
- `Operational:HttpResilience:RetryDelayMilliseconds` (default `500`)

MassTransit retry remains separate. A workflow must not stack bus and HTTP retry
budgets without an explicit end-to-end retry budget.

## Rate-limiter pipeline

API middleware order is:

```csharp
app.UseEsoftApiFoundation();
app.UseAuthentication();
app.UseEsoftRateLimiting();
app.UseAuthorization();
```

Authenticated requests partition by ESoft customer/principal ID and then `sub`.
Anonymous requests partition by the connection IP. Forwarded IP headers must not
be trusted until trusted proxies/networks are configured explicitly.
