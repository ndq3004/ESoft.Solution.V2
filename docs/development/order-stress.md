# Order stress testing

Start the local stack and its monitoring containers:

```powershell
dotnet run --project ESoft.AppHost --launch-profile order-stress
```

Use the Aspire Dashboard endpoints to open Grafana and copy the Gateway HTTP
address. Apply the five service migrations and seed Products/Inventory before
testing. Run a smoke test first:

```powershell
.\scripts\stress\Invoke-OrderStress.ps1 -Scenario smoke -BaseUrl <gateway-http-url>
```

Grafana provisions the `ESoft Order Stress` dashboard automatically. It shows
HTTP rate/P95, Order Saga instances by state, RabbitMQ ready/unacknowledged
messages, and runtime CPU. The `OrderStress` profile enables RabbitMQ's bundled
Prometheus plugin and routes `/api/v1/demo-checkout` through Gateway for
anonymous local load testing only.

The supplied scenarios submit 90% successful orders and 10% deterministic
shipping failures. The scripts report submit latency; use the Saga-state panel
to confirm the asynchronous workflows drain to `Completed` or `Compensated`.

## Stress-test guideline

### 1. Isolate the run

- Use the `OrderStress` Aspire profile only. Do not run `Full` in parallel.
- Use a dedicated RabbitMQ virtual host and fresh or explicitly reset service
  databases for each run. Never stress a shared development database.
- Record the Git commit, .NET version, machine CPU/RAM, Docker resource limits,
  SQL Server configuration, k6 version, scenario, and start/end timestamps.

### 2. Prepare data and dependencies

- Apply migrations for Products, Orders, Inventory, Payments, and Shipping.
- Start Products with the development catalog seed, then load Inventory with
  enough quantity for the planned requests plus compensation retries.
- Spread requests across multiple product variants when measuring throughput.
  One shared variant primarily measures stock-row contention and stock-out
  handling, not normal Order capacity.
- Confirm every workload service is healthy before starting k6. Confirm the
  Gateway endpoint is the value passed as `-BaseUrl`.
- Run only against the local demo checkout route. It is anonymous and must not
  be enabled for production load testing.

### 3. Execute in this order

1. Run `smoke` after every environment, migration, or configuration change.
2. Run `load` at the expected traffic level to establish a baseline.
3. Run `stress` only after a clean load result; increase the configured stages
   gradually when finding the breaking point.
4. Run `soak` after selecting an acceptable load level to detect resource leaks
   or slowly growing queues.
5. Wait for RabbitMQ queues and the Saga state counts to drain before ending a
   run or starting the next one.

Example commands:

```powershell
.\scripts\stress\Invoke-OrderStress.ps1 -Scenario smoke -BaseUrl <gateway-http-url>
.\scripts\stress\Invoke-OrderStress.ps1 -Scenario load -BaseUrl <gateway-http-url>
.\scripts\stress\Invoke-OrderStress.ps1 -Scenario stress -BaseUrl <gateway-http-url>
```

### 4. Observe during the run

- In Grafana, track request rate, HTTP P95, HTTP failure rate, Saga states,
  RabbitMQ ready messages, and unacknowledged messages.
- In Aspire, use the trace and logs filtered by an Order ID/correlation ID to
  investigate a slow or failed request.
- A healthy asynchronous run may have temporary `Awaiting*` states. At the end
  of a run, they must converge to `Completed` or `Compensated`.
- Inspect RabbitMQ `_error` and `_skipped` queues immediately. Any unexpected
  message there invalidates the capacity result until its cause is understood.

### 5. Pass, stop, and investigate criteria

Treat a run as a candidate baseline only when all of these hold:

- HTTP error rate is below 1% for load/soak, or below 5% while deliberately
  locating the stress limit.
- Submit HTTP P95 is below 500 ms and P99 is below 1 s.
- Queues drain after the load ramp-down; ready and unacknowledged messages do
  not grow continuously during the steady-state portion.
- No unexpected `_error` or `_skipped` messages exist.
- No workflow remains in an `Awaiting*` state beyond its configured deadline.
- Success orders end as `Completed`; shipping-failure orders end as
  `Compensated` with one payment refund and a released inventory reservation.

Stop a run when error rate rises continuously, queues do not drain, SQL Server
becomes unavailable, resource usage reaches the host limit, or data integrity
checks fail. Preserve artifacts and logs before restarting services.

### 6. Preserve the result

The runner writes the k6 summary to `artifacts/order-stress/<timestamp>/`.
For every reported result, retain that summary with screenshots or exports of
the Grafana panels, the Aspire service logs, RabbitMQ queue metrics, and the
SQL/Saga verification query results. Report both the submitted request rate and
the rate reaching terminal Saga states; they are different measures.

### 7. Limits of the current benchmark

- Payments and Shipping use deterministic local adapters. The result measures
  internal application, database, and broker capacity, not an external payment
  gateway or carrier SLA.
- The current dashboard does not yet expose SQL lock/query metrics or explicit
  inbox/outbox backlog gauges. Check those tables manually for baseline runs
  until their dedicated exporters are added.
