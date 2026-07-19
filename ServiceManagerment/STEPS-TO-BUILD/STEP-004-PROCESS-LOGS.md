# Step 004 - Live Process Logs

## Requested behavior

- Add Logs beside Settings in the sidebar.
- Show what happens when Start or Stop is clicked.

## Implementation

- Added typed process log entries with timestamp, service ID, level, source, message, and optional process ID.
- Extended the process manager with a live `LogReceived` event and current-session log snapshot.
- Captured process lifecycle stages, standard output, and standard error.
- Added explanatory logs for validation failures, duplicate Start, unowned Stop, startup timeout, graceful termination, force-kill fallback, and process exit.
- Bounded the in-memory stream to the latest 2,000 entries.
- Added a live Avalonia Logs window with service filter, colored severity/source display, auto-scroll, and safe subscription cleanup.
- Positioned Logs beside Settings and retained About on the next row.
- Added regression checks for ignored Stop and invalid Start log entries.

## Documentation updated

- `UI_GUIDELINES.md`
- `PROCESS_MANAGEMENT.md`
- `LOGGING_AND_OBSERVABILITY.md`
- `FUNCTIONAL_REQUIREMENTS.md`

## Verification

- Full five-project build succeeded with 0 warnings and 0 errors.
- Regression suite succeeded: 7/7 tests passed.
- Added checks confirm that ignored Stop and invalid Start requests produce explanatory log entries.
- Updated desktop executable remained running during a five-second startup smoke test and the exact test process was then shut down successfully.
