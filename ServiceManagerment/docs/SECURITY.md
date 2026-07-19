# Security

## Process Execution

- Execute an explicit executable with a separate argument list.
- Set `UseShellExecute` to false.
- Validate the working directory before enabling Start.
- Do not invoke user-provided command strings through a shell.
- Terminate only child processes started and tracked by the current application session.
- Treat imported executable paths and arguments as untrusted configuration.

## Secrets

- Do not store passwords, access tokens, API keys, or client secrets in plain-text configuration.
- Do not log authorization headers, cookies, secret environment values, or sensitive bodies.
- Future secret support must use the operating-system credential store and reference secrets by identifier.

## HTTP

- Keep TLS certificate validation enabled by default.
- A development-only certificate bypass requires explicit per-environment configuration, a persistent UI warning, and must be disabled for Production.
- Apply timeouts, response-size limits, and cancellation.
- Swagger is read-only and must not issue documented API requests.

## Configuration and Files

- Store writable files only in the user application-data directory.
- Validate imported JSON before replacing active configuration.
- Use atomic replacement and least-privilege file permissions available on the platform.
- Never trust file extensions; validate content and schema version.
- Prevent path traversal when resolving application-owned files.

## UI and Logs

- Escape or render external content as text; do not interpret health/Swagger descriptions as HTML or commands.
- Error dialogs must not expose stack traces, local secret values, or sensitive paths unnecessarily.
- Correlation IDs are safe to share; raw diagnostic bundles require user review before export.

## Production Profile

Starting local processes, certificate bypass, and secret environment configuration should be disabled by default for Production and require explicit opt-in if later supported.

