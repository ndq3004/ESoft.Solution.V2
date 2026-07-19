# Coding Standards

## C# and .NET

- Target .NET 10 and enable nullable reference types and implicit usings.
- Treat warnings as errors in CI.
- Use file-scoped namespaces and one primary type per file.
- Prefer records for immutable DTOs and explicit enums for states.
- Use async APIs for I/O; async methods end in `Async` and accept `CancellationToken` where applicable.
- Do not use `.Result`, `.Wait()`, `async void` except event handlers, or fire-and-forget tasks without supervised error handling.

## Naming

- Interfaces use `I`; ViewModels end with `ViewModel`; Views end with `View`.
- Commands use verb phrases; booleans use `Is`, `Has`, or `Can` prefixes.
- Tests use `MethodName_Scenario_ExpectedResult`.

## MVVM

- Code-behind contains only UI-specific behavior that cannot reasonably be expressed through binding.
- Business, process, HTTP, and persistence logic belongs outside Views and ViewModels.
- Use `ObservableObject`, generated properties, and `AsyncRelayCommand` where appropriate.
- ViewModels receive abstractions through constructor injection and expose user-safe state.

## Dependency Injection and HTTP

- Use constructor injection; avoid service locators and static mutable services.
- Register clients with `IHttpClientFactory`.
- Do not create a new `HttpClient` per request.
- Keep platform-specific code behind interfaces.

## Error and Cancellation

- Catch `Exception` only at boundaries or when adding meaningful context.
- Never swallow exceptions.
- Expected `OperationCanceledException` is not logged as an error.
- Do not use exceptions for normal process state transitions or validation results.

## Collections and Concurrency

- Use `ObservableCollection` only for UI-bound mutable data.
- Prefer immutable/read-only results outside the UI layer.
- Protect shared runtime state explicitly; do not rely on incidental UI-thread access.
- Serialize lifecycle commands per service and prevent overlapping refresh cycles.

## Formatting and Documentation

- Apply `dotnet format` and repository `.editorconfig` rules.
- Public abstractions and non-obvious safety invariants require XML or nearby documentation.
- Comments explain why, especially process ownership and shutdown rules, not what obvious code does.

