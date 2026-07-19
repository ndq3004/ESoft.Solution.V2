# UI Guidelines

## Visual Direction

- Modern dark desktop dashboard using Avalonia and FluentAvalonia.
- Rounded cards, compact controls, consistent spacing, and low visual noise.
- Status must never be communicated by color alone; pair color with text and/or an icon.

## Window

- Default size: `1440 x 900`.
- Minimum size: `1200 x 720`.
- Support keyboard navigation, visible focus states, and at least WCAG AA contrast where practical.

## Layout

### Sidebar

- Fixed width: 220 px.
- Overview at the top, configured services in the middle, Settings and About at the bottom.
- Service entries are generated from the active environment and ordered by `SortOrder`.
- The selected item has a visible background, accent edge, and accessible selected state.
- Settings and Logs are displayed together in the bottom utility row, with About below them.

### Logs Window

- Opens from the Logs button beside Settings.
- Displays process lifecycle events, standard output, and standard error in timestamp order.
- Supports filtering by service and automatically follows new entries.
- Standard error and failed lifecycle actions use the error color; warnings use amber.
- The view retains at most the latest 2,000 entries for the current application session.
- Opening or closing the Logs window must not affect running services.

### Top Toolbar

- Environment selector.
- Refresh button with busy state.
- Auto-refresh selector: Off, 10 seconds, 30 seconds, 1 minute, 5 minutes.
- Do not allow repeated clicks to start overlapping operations.

## Status Tokens

| State | Color intent | Display text |
|---|---|---|
| Healthy | Green | Healthy |
| Degraded | Amber | Degraded |
| Unhealthy | Red | Unhealthy |
| Unknown | Gray | Unknown |
| Starting | Blue | Starting |
| Running | Green/neutral | Running |
| Stopping | Orange | Stopping |
| Failed | Red | Failed |
| Not running | Gray | Not running |

## Overview Page

Summary cards show Healthy, Degraded, Unhealthy, Total, and Average Response Time. The service table contains:

- Service
- Health
- Process State
- Response Time
- Last Checked
- Session Uptime
- Actions

Actions are context-aware: Details is always available; Start requires a valid local command and an idle state; Stop requires an owned active process. Destructive actions require clear confirmation when data or running work may be affected.

## Service Details

- Header: display name, base URL, environment, health badge, and lifecycle controls.
- Overview tab: current state, response time, last check, session uptime, URL, and environment.
- Health tab: overall result, duration, dependency rows, raw response, and refresh action.
- Swagger tab: tag groups, methods, routes, details, schemas, and explicit error/empty states.

## Settings

- General: paths, timeouts, concurrency, and refresh interval.
- Environments: select and manage profiles.
- Services: add, edit, delete, enable/disable, and reorder.
- Import/export actions must show validation results before applying imported data.
- Forms show inline validation near the relevant control and a summary for save failures.

## Dialogs and Notifications

- Add/Edit Service uses a modal dialog with Save and Cancel.
- Confirm stop/delete with the affected service name.
- Non-critical errors use toasts.
- Failures requiring a user decision use dialogs.
- Unexpected failures show a correlation ID but not stack traces.

## Loading and Empty States

- Use progress indicators or skeletons; never freeze the window.
- Disable only controls affected by the active operation.
- Show actionable empty states for no services, no health data, and unavailable Swagger.
- Preserve the last successful data while a refresh is in progress.

## Responsive Behavior

- At minimum width, allow the table to scroll horizontally rather than hiding required information.
- Long URLs, routes, and error messages truncate visually with tooltip/copy support.
- Large OpenAPI documents use incremental or virtualized rendering.
