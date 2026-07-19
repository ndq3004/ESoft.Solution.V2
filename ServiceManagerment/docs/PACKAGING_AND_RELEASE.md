# Packaging and Release

## Targets

- MVP: Windows x64.
- Planned: Linux x64, macOS arm64, and macOS x64.

Do not claim a platform as supported until process shutdown, file locations, UI rendering, and packaging are tested on it.

## Publishing

- Use self-contained publishing for end users.
- Prefer a single architecture per package.
- Keep active configuration and logs outside the installation directory.
- Include licenses/notices required by dependencies.

## Application Data Locations

- Windows: `%AppData%/ESoft/HealthCheck`
- Linux: `~/.config/esoft-healthcheck`
- macOS: `~/Library/Application Support/ESoft/HealthCheck`

Use platform APIs to resolve these paths rather than hard-coded string expansion.

## Release Artifacts

- Versioned packaged binaries/installer.
- Release notes and known issues.
- Default configuration template.
- SHA-256 checksums.
- Dependency/license notices.

## Versioning

Use semantic versioning. Configuration has an independent integer schema version and explicit migration path. Builds expose product version in About and logs.

## Release Checklist

- Restore, build, format verification, and tests pass in a clean environment.
- Startup and corrupted-configuration recovery are smoke-tested.
- Health and Swagger work against local fixtures.
- Start/stop and application-exit cleanup leave no owned process running.
- Active configuration survives upgrade/uninstall as intended.
- Logs/configuration contain no packaged secrets.
- Package signing/notarization is applied when the distribution channel requires it.

Packaging and shutdown integration must not prevent child-process cleanup or log flushing.

