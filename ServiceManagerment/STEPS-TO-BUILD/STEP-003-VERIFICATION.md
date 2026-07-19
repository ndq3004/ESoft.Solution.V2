# Step 003 - Verification

## Final build checkpoint

Command:

```powershell
dotnet build ESoft.HealthCheck.slnx --configuration Debug --no-restore
```

Result:

- 5 projects built.
- 0 warnings.
- 0 errors.

## Regression checks

Command:

```powershell
dotnet run --project ESoft.HealthCheck.Tests/ESoft.HealthCheck.Tests.csproj --configuration Debug --no-build
```

Result: 5/5 passed.

- Invalid service URLs are rejected.
- Standard Healthy payload and dependencies are parsed.
- Slow successful responses become Degraded.
- HTTP failures become Unhealthy.
- Stop against an unowned process is refused safely.

## Desktop startup smoke test

- Started the compiled desktop executable in a hidden test process.
- Verified that it remained alive for six seconds while loading configuration and initiating health checks.
- Stopped only the exact process created by the smoke test.
- Startup result: passed.

## Build notes

- Avalonia's build telemetry task writes under the current user's local application data, so sandboxed builds may require permission for that standard framework path.
- The first package download is slow; subsequent builds use the local NuGet cache.
- Writable runtime configuration is created at `%AppData%/ESoft/HealthCheck/services.json` on first launch.

