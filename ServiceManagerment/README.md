# E-Soft Health Check Desktop

A native Avalonia desktop dashboard for monitoring E-Soft services, inspecting health dependencies and OpenAPI endpoints, editing environment/service configuration, and safely managing child services started by the application.

## Prerequisites

- .NET SDK 9.0 or later.

The product specification targets .NET 10. This implementation currently targets .NET 9 because that is the installed SDK in the development environment; the codebase is structured for a later target framework update.

## Build

```powershell
cd ServiceManagerment
dotnet restore ESoft.HealthCheck.slnx
dotnet build ESoft.HealthCheck.slnx --configuration Debug
```

## Run

```powershell
dotnet run --project ESoft.HealthCheck.Desktop/ESoft.HealthCheck.Desktop.csproj
```

## Test

```powershell
dotnet run --project ESoft.HealthCheck.Tests/ESoft.HealthCheck.Tests.csproj
```

## Runtime configuration

The application creates and updates:

```text
%AppData%/ESoft/HealthCheck/services.json
```

Use Settings to change health/Swagger paths, timeouts, refresh interval, and service definitions. Configure `Executable`, one argument per line, and `WorkingDirectory` to enable local process start/stop.

## Safety

The app stops only process handles that it started and still owns in the current session. It never searches for or terminates processes by name, port, URL, or executable path.

