# Step 006 - Automatic dotnet run Configuration

## Diagnosis

The Start button correctly delegated to `ServiceProcessManager`, but the persisted Development services had empty `Executable`, `WorkingDirectory`, and `Arguments`. The process manager therefore rejected Start with `No executable is configured`; no `dotnet` command was launched.

## Fix

Extended launch-settings discovery to resolve:

- The selected `Project` launch profile and its HTTP URL.
- The `.csproj` next to `Properties/launchSettings.json`.
- The API project working directory.

When process fields are empty, configuration load now persists:

```text
Executable: dotnet
WorkingDirectory: {API project directory}
Arguments: run --project {API project file} --launch-profile {selected profile} -- --urls {HTTP URL}
```

`dotnet run` builds the project automatically before starting it. A separate `dotnet build` child process would duplicate work, complicate cancellation, and create ambiguous process ownership.

An initial real Cart launch proved that `dotnet run` was invoked, but its mixed HTTPS/HTTP profile failed because the machine had no valid ASP.NET Core developer certificate. The generated command now passes the selected HTTP URL to the application after `--`, forcing HTTP-only binding while retaining the launch profile's environment variables.

Explicit non-empty process configuration remains unchanged.

## Verification

- Full five-project build succeeded with 0 warnings and 0 errors.
- Regression suite succeeded: 9/9 tests passed.
- The real AppData configuration now contains generated `dotnet run` commands for Cart, Identity, and Orders.
- A first real Cart command confirmed that build/run was invoked, then exposed an HTTPS developer-certificate failure from the mixed-scheme launch profile.
- Added `-- --urls {HttpUrl}` to generated and previously generated commands.
- Re-ran the exact Cart command. The process remained active and logged `Now listening on: http://localhost:54626` and `Application started`.
- Sent an HTTP request to the listener and received a normal application 404 response, proving the endpoint was reachable.
- Terminated only the exact Cart verification process tree after the test; stderr was empty.
