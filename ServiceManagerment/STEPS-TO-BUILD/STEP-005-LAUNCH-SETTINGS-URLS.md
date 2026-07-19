# Step 005 - Development URLs from launchSettings

## Requested behavior

Replace hard-coded Development service URLs with the HTTP URLs declared by the corresponding service projects in `Properties/launchSettings.json`.

## Resolution rules

1. Locate the E-Soft solution root by walking upward to `ESoft.Solution.sln`.
2. Match a service to a top-level project folder using `DisplayName`, `ESoft.{Name}`, then `Name`.
3. Locate the project's `Properties/launchSettings.json`.
4. Consider profiles with `commandName: Project`.
5. Select the first valid `http://` value from the semicolon-separated `applicationUrl`.
6. Update and atomically persist only the Development environment.
7. Preserve the existing URL when resolution fails.

## Current resolved values

- ESoft.Cart: `http://localhost:54626`
- ESoft.Identity: `http://localhost:54618`
- ESoft.Orders: `http://localhost:5057`

## Additional correction

Marked `DisplayLabel` and `ActiveProfile` as runtime-only JSON properties so future saves remove the duplicate computed data that appeared in the existing user configuration.

## Verification

- Full five-project build succeeded with 0 warnings and 0 errors.
- Regression suite succeeded: 9/9 tests passed.
- Launched the rebuilt app to perform a real configuration load and atomic save.
- Verified `%AppData%/ESoft/HealthCheck/services.json` contains Cart `http://localhost:54626`, Identity `http://localhost:54618`, and Orders `http://localhost:5057`.
- Verified obsolete computed JSON fields `activeProfile` and `displayLabel` were removed from the persisted configuration.
