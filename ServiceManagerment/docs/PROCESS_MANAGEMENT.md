# Process Management

## Safety Invariant

The application may terminate only processes it started and currently tracks as owned. It must never discover or kill a process by name, port, executable path, or health endpoint alone.

## Tracked Process Record

- `ServiceId`
- `ProcessId`
- `StartTimeUtc`
- Live process handle
- Current process state
- Bounded standard output and error buffers
- Startup/shutdown cancellation sources
- Last exit code and exit timestamp

Process records are in memory for the MVP and are not reattached after application restart.

## States and Transitions

```text
NotRunning -> Starting -> Running -> Stopping -> Exited -> NotRunning
                   |          |          |
                   v          v          v
                 Failed     Exited     Failed
```

- Commands are serialized per service.
- Start is allowed from NotRunning, Exited, or Failed after cleanup.
- Stop is allowed only for Starting or Running owned processes.
- Process exit events are authoritative for process state; health availability is not.

## Start Flow

1. Acquire the per-service operation lock.
2. Validate enabled state, working directory, executable, and arguments.
3. Confirm no owned process is active.
4. Build `ProcessStartInfo` with `UseShellExecute = false`, redirected stdout/stderr, no window, and the configured environment.
5. Start the process and immediately register its handle and PID.
6. Begin asynchronous output capture and subscribe to exit notification.
7. Poll the health endpoint with cancellation and bounded delay.
8. Mark Running when health is Healthy or Degraded.
9. Mark Failed if the process exits before readiness or startup times out.
10. On failed startup, offer/perform cleanup only against the registered owned process.

For solution services discovered from `launchSettings.json`, the generated command is `dotnet run --project {ProjectFile} --launch-profile {ProfileName} -- --urls {HttpUrl}` with the API project directory as `WorkingDirectory`. `dotnet run` builds the service before launch by default. The explicit application `--urls` argument binds only the selected HTTP endpoint, preventing an HTTPS developer-certificate failure when a profile contains both schemes. Build and runtime output are captured through stdout/stderr and shown in Logs.

Readiness indicates that the service can respond; it does not establish process ownership. Ownership comes only from the successful `Process.Start` result held by the registry.

## Stop Flow

1. Acquire the per-service operation lock.
2. Resolve the live tracked record and verify ownership.
3. Mark Stopping and cancel readiness polling.
4. Attempt graceful termination using a platform adapter when supported.
5. Wait up to the effective shutdown timeout.
6. If still alive, kill the entire owned process tree.
7. Await exit, record the exit code when available, detach handlers, dispose the handle, and remove it from the registry.
8. Mark Exited/NotRunning and report whether force-kill was required.

## Graceful Termination

- Graceful behavior is platform-specific and must be behind an interface.
- Do not assume closing stdin or a window works for every service.
- If no reliable graceful mechanism exists, wait only when the process already began exiting, then use the owned-tree kill fallback.

## Application Exit

1. Reject new lifecycle operations.
2. Stop refresh timers.
3. Cancel health, Swagger, and startup operations.
4. Snapshot all owned tracked processes.
5. Stop them concurrently with a bounded global timeout.
6. Force-kill only remaining owned process trees.
7. Dispose handles, persist settings, flush logs, and exit.

Shutdown is idempotent and must continue cleaning other services when one cleanup fails.

## Output Capture

- Read stdout and stderr asynchronously to avoid deadlocks.
- Publish stdout, stderr, and lifecycle events to the in-app Logs window.
- Store a bounded application-session buffer of the latest 2,000 entries.
- Prefix structured log events with `ServiceId` and `ProcessId`.
- Redact configured secret values.
- High-volume output must not block or flood the UI thread.

## Lifecycle Log Events

Start records the request, validation result, executable launch, assigned process ID, readiness/stability result, timeout, and exit code. Stop records the request, ownership check, graceful termination attempt, force-kill fallback, exit, and handle cleanup. Requests that cannot run, such as Start without an executable or Stop without an owned process, must still produce an explanatory log entry.

## Failure Cases

- Missing executable or working directory: validation failure; do not start.
- Duplicate Start: ignore/reject with current state.
- Immediate exit: Failed with exit code and recent output.
- Startup timeout: Failed, followed by owned-process cleanup.
- Stop on unowned process: reject and log a security warning.
- Process exits independently: update state from the exit event and dispose tracking resources.
- Application crashes: the MVP cannot guarantee child cleanup; do not reattach or kill guessed processes on restart.

## Explicit Restrictions

- Never use `taskkill`/`pkill` by process name.
- Never execute arbitrary shell strings.
- Never infer stopped state only because health is unavailable.
- Never persist process handles as reusable ownership proof.
- Never block the UI thread while waiting for exit.
