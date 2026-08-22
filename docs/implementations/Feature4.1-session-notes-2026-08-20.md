# Feature 4.1 implementation session notes — 2026-08-20

## Final stopped state

- `esoft-rabbitmq` and `esoft-redis` are stopped.
- No Products, Orders, Inventory, Payments, or Shipping demo process remains running.
- The pre-existing stopped OpenSearch container was not modified.
- Local SQL databases created by the attempts were retained for inspection in SSMS. Nothing was deleted.

## Changes applied

- Added reliable workflow tests in `tests/ESoft.P4.Tests/WorkflowDemonstrationTests.cs`.
- Added the manual runbook in `docs/implementations/Feature4.1-demo.md`.
- Added the automated runner in `scripts/demo/Invoke-Feature41Demo.ps1`.
- Updated all five participating services to accept `RabbitMq:VirtualHost` instead of hard-coding `/`.
- Changed `docker-compose.saga.yml` to `masstransit/rabbitmq:4.3.1`.
- Removed broker-delayed timeout scheduling from the Orders Saga. Deadlines remain durable in `OrderWorkflows`; `OrderWorkflowReconciliationWorker` is the timeout/recovery authority.
- Updated Feature 4.1 status in `docs/implementations/Feature4.1-plan.md`.

## Issues found and how they were handled

### 1. Full solution build could not complete in the restricted environment

Symptoms:

- Aspire SDK resolution failed because the user NuGet configuration was inaccessible.
- Avalonia telemetry could not write under the user profile.

Handling:

- Used targeted builds/tests for the changed services and Web application.
- Feature 4 tests passed `2/2`; Web tests passed `2/2`; P4 reliability tests passed `15/15`; Web production build passed.

This is an environment/build-host issue, not a compilation error in the Feature 4.1 services.

### 2. Initial Docker SQL approach did not match the requested local setup

Symptoms:

- `ESoft_SQL_SA_PASSWORD` was not configured.
- The user requested the SSMS-managed local database instead.

Handling:

- Confirmed `QuanPro\SQLEXPRESS` is running.
- Confirmed Windows-authenticated `sqlcmd` access outside the restricted sandbox.
- Changed the runner to default to `.\SQLEXPRESS` with Integrated Security.

### 3. Standard RabbitMQ image lacked the delayed-message exchange

Symptoms:

- Saga creation rolled back with `PRECONDITION_FAILED - unknown exchange type 'x-delayed-message'`.
- The original image was `rabbitmq:3-management`.

Handling:

- Switched to `masstransit/rabbitmq:4.3.1`, which contains `rabbitmq_delayed_message_exchange`.
- Verified the plugin was enabled and a direct temporary `x-delayed-message` exchange declaration succeeded.
- Removed the Saga's duplicate broker scheduling path because the durable reconciliation worker already owns timeout recovery. This prevents broker scheduling failure from rolling back Saga state.

Reference: `ESoft.Orders/ESoft.Orders.Infrastructure/Sagas/OrderStateMachine.cs`, `ESoft.Orders/ESoft.Orders.Infrastructure/Sagas/OrderWorkflowRecoveryService.cs`, and `ESoft.Orders/ESoft.Orders.API/Program.cs`.

### 4. Runner null/syntax errors

Symptoms:

- Empty SQL results caused a null `.Trim()` call.
- The first null guard used invalid PowerShell expression syntax.

Handling:

- `Invoke-SqlScalar` now returns an empty string when no row exists.
- `Wait-WorkflowState` reports the last observed state instead of failing with an unrelated null exception.

Reference: `scripts/demo/Invoke-Feature41Demo.ps1`.

### 5. Existing service databases replayed old failed outbox messages

Symptoms:

- Orders contained undelivered outbox messages from earlier failed attempts.
- Restarting consumers replayed several orders concurrently.
- Inventory experienced SQL deadlocks; Orders Saga persistence experienced aborted batches.
- A new order reached `AwaitingInventory`, while its Inventory reservation existed but the returned event did not persist the next Saga transition.

Handling:

- Did not delete or reset existing SSMS data.
- Changed the runner to create fresh timestamped Products, Orders, Inventory, Payments, and Shipping databases for every run.
- Added a timestamped RabbitMQ virtual host per run to isolate queues and exchanges.

Reference evidence: `artifacts/feature41-demo/20260820-234003` and the existing `ESoft_Orders`/`ESoft_Inventory` outbox and reservation tables.

## Current unresolved issue

The isolated run `20260820-234433` applied every migration to fresh databases, but Products never became healthy.

Observed error:

```text
NOT_ALLOWED - vhost feature41_20260820234433 not found
```

The Products database health check passed; only `masstransit-bus` was unhealthy. The runner timed out waiting for `http://localhost:5204/health`.

Evidence:

- `artifacts/feature41-demo/20260820-234433/products.stdout.log`
- `artifacts/feature41-demo/20260820-234433/products.stderr.log`

Likely investigation path:

1. Start RabbitMQ: `docker compose -f docker-compose.saga.yml up -d`.
2. List virtual hosts: `docker exec esoft-rabbitmq rabbitmqctl list_vhosts`.
3. Create the intended host manually if absent:
   `docker exec esoft-rabbitmq rabbitmqctl add_vhost feature41_practice`.
4. Grant the guest account permissions:
   `docker exec esoft-rabbitmq rabbitmqctl set_permissions -p feature41_practice guest ".*" ".*" ".*"`.
5. In the same terminal used to start each service, set:
   `$env:RabbitMq__VirtualHost = "feature41_practice"`.
6. Start Products first and confirm `/health` is `200` before starting Orders and workers.
7. If the runner-created host is still missing, inspect the two RabbitMQ management API `PUT` calls in `Invoke-Feature41Demo.ps1`, including the HTTP status and URL encoding, before continuing.

## Useful references

- Workflow runbook: `docs/implementations/Feature4.1-demo.md`
- Automated runner: `scripts/demo/Invoke-Feature41Demo.ps1`
- Workflow tests: `tests/ESoft.P4.Tests/WorkflowDemonstrationTests.cs`
- Feature plan: `docs/implementations/Feature4.1-plan.md`
- Latest failed run: `artifacts/feature41-demo/20260820-234433`
- Earlier outbox/deadlock run: `artifacts/feature41-demo/20260820-234003`
