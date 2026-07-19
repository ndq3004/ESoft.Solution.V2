# Service Configuration

## Storage and Versioning

Configuration is stored as versioned JSON in the platform-specific user application-data directory. Installation files are read-only defaults and are never the active writable configuration.

## Root Schema

```json
{
  "schemaVersion": 1,
  "activeEnvironment": "Development",
  "globalSettings": {
    "healthPath": "/health",
    "swaggerPath": "/swagger/v1/swagger.json",
    "requestTimeoutSeconds": 5,
    "startupTimeoutSeconds": 60,
    "shutdownTimeoutSeconds": 10,
    "refreshIntervalSeconds": 30,
    "maxParallelHealthChecks": 8,
    "degradedResponseTimeMs": 500
  },
  "environments": [
    {
      "name": "Development",
      "services": [
        {
          "id": "cart",
          "name": "Cart",
          "displayName": "ESoft.Cart",
          "baseUrl": "http://localhost:5001",
          "enabled": true,
          "workingDirectory": "D:/Project/ESoft.Cart",
          "executable": "dotnet",
          "arguments": ["run", "--project", "src/ESoft.Cart.Api"],
          "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "Development" },
          "healthPathOverride": null,
          "swaggerPathOverride": null,
          "startupTimeoutSecondsOverride": null,
          "shutdownTimeoutSecondsOverride": null,
          "sortOrder": 10
        }
      ]
    }
  ]
}
```

## Effective Values

- A non-empty service override wins over the global setting.
- Paths must begin with `/` and are combined with `BaseUrl` without duplicate separators.
- Environment variables configured for a service are added only to its child process.
- A service is locally manageable only when `Executable` is configured.

## Development URL Synchronization

- Whenever configuration is loaded, each service in the `Development` environment resolves its matching project under the E-Soft solution root.
- The resolver reads `Properties/launchSettings.json`, considers profiles whose `commandName` is `Project`, and selects the first valid URL beginning with `http://` from `applicationUrl`.
- The resolved URL replaces `BaseUrl` and is persisted to `services.json` when it changed.
- When local process fields are empty, the same resolver configures `WorkingDirectory` as the service project directory, `Executable` as `dotnet`, and arguments as `run --project {ProjectFile} --launch-profile {ProfileName} -- --urls {HttpUrl}`.
- Passing `--urls {HttpUrl}` after `--` forces the service to bind only the selected HTTP endpoint and avoids a local HTTPS developer-certificate dependency.
- `dotnet run` performs the project build before starting the service unless a future explicit `--no-build` option is configured.
- Existing custom process fields are preserved. Previously generated `dotnet run` arguments are migrated when the inferred profile or HTTP URL changes.
- Service matching uses `DisplayName`, `ESoft.{Name}`, then `Name` against top-level solution folders.
- UAT and Production URLs are never changed from local launch settings.
- If the solution root, matching project, file, Project profile, or HTTP URL is unavailable, the existing configured URL remains unchanged.
- Computed properties such as `DisplayLabel` and `ActiveProfile` are runtime-only and must not be serialized.

## Validation

- `SchemaVersion` must be supported.
- Environment names, service IDs, and service names are required and unique within their scope; comparisons are case-insensitive.
- `BaseUrl` must be an absolute HTTP or HTTPS URL.
- Timeouts and refresh intervals must be positive and within documented UI limits.
- `MaxParallelHealthChecks` must be between 1 and 64.
- `DegradedResponseTimeMs` must be positive.
- `WorkingDirectory` must exist before Start is enabled.
- `Executable` and each argument are separate values; a shell command string is not accepted.
- Paths must not contain unresolved variables.
- Environment variable names cannot be empty; values identified as secrets must not be persisted in plain text.

## Import and Export

- Export includes schema version, settings, environments, and services but no runtime state or secrets.
- Import is parsed into a temporary model and fully validated before changing active state.
- Unsupported newer schema versions are rejected without data loss.
- A successful import is persisted atomically and creates a backup of the previous valid configuration.

## Migration

Migrations are sequential and non-destructive. Keep the original file until the migrated version is validated and written successfully. Log version transitions without logging sensitive values.
