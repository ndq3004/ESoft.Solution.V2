Be concise.
Do not explain unchanged code.
Do not repeat the task.

For EF Core migration commands, always use the connection string resolved from the startup project's `appsettings.json` configuration pipeline. Keep design-time `DbContext` creation aligned with the startup project configuration; do not use hard-coded or silent LocalDB fallbacks, and do not require a separately named environment variable unless the user explicitly requests it.

After implementation, only report:

- Implementation done or not
- files changed
- key decisions
- test result
- remaining issues
- what need to implement next
