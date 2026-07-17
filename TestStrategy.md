# ESoft Load and Performance Test Strategy

## 1. Purpose

This document defines how ESoft should prepare, execute, and evaluate load and performance tests. It covers the current .NET 8 order-saga implementation and the wider e-commerce platform described in `Requirements.md`.

The strategy is intended to answer four questions:

1. Can the platform meet agreed response-time, throughput, and reliability targets at normal and peak traffic?
2. Where does capacity run out across APIs, workers, RabbitMQ, Redis, databases, and external dependencies?
3. Does the asynchronous order workflow remain correct during overload, retries, failures, and recovery?
4. What capacity and scaling configuration is required before release?

Performance testing is not only an API response-time exercise. For ESoft, a `202 Accepted` from `POST /api/orders` measures only admission latency. The primary business measure is the time from submission until the saga reaches its terminal successful or compensated state.

## 2. Current System Context and Constraints

The current order path is:

`POST /api/orders` -> `OrderSubmitted` -> reserve inventory -> charge payment -> ship order -> notify

On shipping failure, the compensation path is:

`ShipmentFailed` -> refund payment -> release inventory -> cancel order

Relevant components are:

- .NET 8 Orders API and order saga orchestrator.
- Inventory, Payments, and Shipping consumers/workers.
- RabbitMQ as the message transport.
- Redis as the order saga state store.
- React storefront, with other APIs and commerce features planned.

Important current limitations must be recorded with every result:

- Orders, inventory reservations, payments, and shipments use in-memory repositories. Results do not represent production database behavior or durable recovery.
- The order status endpoint currently returns a placeholder rather than the actual terminal state.
- Local Docker Compose provides only RabbitMQ and Redis and is suitable for script development, not authoritative capacity results.
- Production observability, health checks, idempotency, outbox/inbox, retries, dead-letter handling, authentication, and rate limiting are prerequisites in `Requirements.md` but may not yet be implemented.
- The failure path is currently induced by a shipping address containing `fail`; this is useful for functional load only and should eventually be replaced by controlled fault injection.

Therefore, early tests should establish a baseline and expose bottlenecks, but release capacity decisions must be made only against production-equivalent durable storage and deployment topology.

## 3. Performance Objectives and Service-Level Targets

Business and engineering owners must approve targets before the release test. Until real production forecasts exist, the following are **provisional starting targets**, not contractual SLOs.

| Measure | Provisional target | Notes |
|---|---:|---|
| Public read APIs | p95 <= 300 ms; p99 <= 750 ms | Product/search/cart reads at expected load |
| Synchronous write APIs | p95 <= 500 ms; p99 <= 1 s | Excludes asynchronous downstream completion |
| `POST /api/orders` admission | p95 <= 500 ms; p99 <= 1 s | Successful `202` only |
| Successful order end-to-end | p95 <= 5 s; p99 <= 10 s | Submission to terminal success |
| Compensated order end-to-end | p95 <= 10 s; p99 <= 30 s | Submission to cancellation after compensation |
| Error rate | < 0.5% unexpected errors | Exclude intentional validation and injected failures |
| Saga correctness | 100% reach a valid terminal state within timeout | No lost, duplicated, or impossible transitions |
| Duplicate financial/inventory effects | 0 | Verify by business identifiers, not HTTP status alone |
| Queue recovery | Backlog drains within 15 minutes after peak/fault ends | Must not grow under sustained target load |
| Resource headroom | <= 70% sustained CPU and <= 80% memory | At expected peak, leaving failure/traffic headroom |

Targets should be revised from business forecasts using:

- Average and peak orders per minute, catalog searches per second, concurrent sessions, and seasonal multiplier.
- Geographic distribution and client/network latency.
- Expected order line count, payload sizes, cache hit ratio, and success/failure mix.
- Growth horizon (normally 12-18 months) and required headroom.

Use percentiles and distributions. Averages alone hide tail latency and stalled workflows.

## 4. Environment Preparation

### 4.1 Environment tiers

Use three distinct tiers:

| Tier | Purpose | Result usage |
|---|---|---|
| Developer/local | Validate scripts, data generation, assertions, and failure controls | Not for capacity claims |
| Integration | Frequent baseline and regression tests on shared infrastructure | Trend detection only |
| Performance | Isolated, production-equivalent release and capacity tests | Release decisions and sizing |

The performance environment should match production in:

- Deployment model, operating system/container runtime, CPU architecture, runtime version, instance sizes, replica counts, autoscaling rules, and network topology.
- RabbitMQ topology and policies; Redis mode, persistence, memory limit and eviction policy; production database engines, schemas, indexes, connection limits, and storage class.
- TLS, ingress/API gateway, authentication, serialization, compression, rate limiting, logging, tracing, and security middleware.
- Configuration values including worker concurrency, prefetch, HTTP and database connection pools, timeouts, retry policies, and cache TTLs.

Any unavoidable difference must appear in the test report with its likely impact. Do not host the load generator on application, broker, cache, or database nodes.

### 4.2 Reproducibility and isolation

- Provision the environment from version-controlled infrastructure and configuration.
- Deploy the exact release candidate artifact; record commit SHA, image digests, configuration revision, and schema version.
- Reserve the environment for the test window and disable unrelated jobs, deployments, and shared traffic.
- Synchronize clocks using NTP so API, trace, queue, and resource timelines correlate.
- Freeze autoscaling during fixed-capacity baseline tests. Enable it only in explicit scalability tests.
- Define reset scripts for queues, Redis saga keys, databases, caches, and generated test identities.
- Capture a configuration snapshot before each run and retain results under a unique run ID.

### 4.3 Test data

Create deterministic, production-shaped synthetic data:

- Catalog size and distribution: categories, products, variants, prices, attributes, active/inactive products, and low-stock items.
- Customer population with isolated credentials/tokens and multiple addresses.
- Historical orders sufficient to reproduce realistic table sizes and index selectivity.
- Order payloads with a weighted line-count distribution (for example 1, 2-3, 4-10, and maximum allowed lines).
- Unique order, idempotency, payment, reservation, and shipment identifiers.
- Separate data pools for successful checkout, insufficient inventory, payment failure, and shipping/compensation.

Avoid repeatedly accessing the same few records unless a hot-key test is intentional. Never use real customer or payment data. Masked production data requires security and privacy approval.

Define a cleanup strategy before testing. For long endurance runs, ensure generated data does not exhaust disk or distort later measurements.

### 4.4 Load generators and network

- Use a scriptable tool that supports distributed load, thresholds, correlation, and machine-readable results (for example k6, NBomber, or JMeter).
- Run generators from the same network locations expected for clients, or introduce a documented latency profile.
- Size generators so their CPU remains below 70%, they do not exhaust sockets, and achieved request rate is stable.
- Use at least two generators for high-volume tests and compare their results to detect generator saturation.
- Prefer an open workload model for public traffic (arrival rate independent of response time) to avoid coordinated omission. Use closed/concurrent-user models for user journeys where think time matters.
- Make TCP/TLS connection reuse realistic. Include a separate connection-churn test if required.

### 4.5 Observability prerequisites

Do not begin authoritative testing until the following are available on a synchronized timeline:

- Per-route request rate, status code, and p50/p90/p95/p99 latency.
- .NET process CPU, working set, allocation rate, heap size, GC pause/duration, thread-pool queue length, exception rate, and restarts.
- Distributed traces and correlation identifiers from order submission through every saga step.
- RabbitMQ publish/deliver/ack rates, ready and unacknowledged messages by queue, consumer count/utilization, redeliveries, connection/channel count, memory/disk alarms, and dead-letter/error queues.
- Redis operation latency/rate, connections, CPU, memory, fragmentation, evictions, key count, network throughput, and persistence latency.
- Database query latency/rate, slow queries, locks/deadlocks, pool usage, CPU, memory, I/O latency/IOPS, storage growth, and replica lag where applicable.
- Worker consumer duration, active concurrency, retry counts, failure counts, and event age (time since originally published).
- Business metrics: orders submitted, completed, compensated, timed out, stuck, duplicated, and completion time.

Use normal production telemetry sampling and logging levels. Excessive debug logging changes performance; test that separately if incident diagnostics require it. Dashboards and alerts should be exercised before the first measured run.

### 4.6 Dependency control and safety

- Replace external payment, tax, shipping, email, and identity systems with representative stubs unless the provider has approved the load test.
- Stubs must model latency distributions, throttling, timeouts, error rates, and idempotency—not return instant success for every call.
- Whitelist test accounts and prevent real charges, shipments, emails, or customer notifications.
- Agree on abort thresholds such as data corruption, unexpected external calls, sustained resource exhaustion, or runaway cost.
- Notify operations and security teams of test source addresses and schedule. Define a test commander and stop authority.

## 5. Workload Model

Build the workload from analytics or forecasts. Document source, date, assumptions, and conversion to requests per second.

For each user journey specify:

- Percentage of sessions and peak arrival rate.
- Sequence of calls, think time, abandonment, and session duration.
- Payload and response size distributions.
- Authentication state, cacheability, and data uniqueness.
- Expected business outcome and validation rules.

An initial commerce mix, to be replaced by measured data, could be:

| Journey | Initial mix |
|---|---:|
| Browse product/category | 40% |
| Search/filter/sort | 25% |
| Product detail and availability | 15% |
| Cart reads/updates | 10% |
| Checkout/order submission | 5% |
| Account/order history/tracking | 5% |

Within order submissions, test a realistic mix such as 90% success, 5% validation/inventory rejection, 2% payment failure, and 3% shipping failure with compensation. Keep a separate 100% success capacity test to make results easier to interpret.

Until the wider commerce APIs exist, focus executable tests on `POST /api/orders` plus the asynchronous saga; mark catalog, search, cart, identity, and reporting scenarios as planned.

## 6. Test Plan

Each test has a warm-up, steady measurement window, and cool-down/drain period. Do not mix warm-up results with measured results. Run a low-load smoke test before every scenario and repeat key scenarios at least three times; investigate material variance.

### 6.1 Scenario matrix

| Test | Load profile | Typical duration | Primary question |
|---|---|---:|---|
| Baseline | 1 user / low constant rate | 10-15 min | What is the best-case latency and resource cost per transaction? |
| Expected load | Forecast normal rate | 30-60 min | Are SLOs met in normal operation? |
| Peak load | Forecast peak plus growth factor | 30-60 min | Are SLOs met with required headroom? |
| Stress / breakpoint | Step up 10-25% until failure | 10-15 min per step | Which component saturates first and how does failure present? |
| Spike | Jump from idle/normal to 2-5x peak, then return | 15-30 min | Does the system absorb bursts and recover without loss? |
| Endurance / soak | Expected or peak load | 8-24 hours | Are there leaks, degradation, unbounded queues, or storage growth? |
| Scalability | Repeat fixed workload at different replica/resource counts | 30 min each | Is throughput scaling efficient and what are scaling limits? |
| Volume | Production-sized and beyond-sized data | 1-2 hours | Do large tables, queues, and histories degrade queries/workflows? |
| Resilience under load | Peak load plus controlled faults | Fault-specific | Does the system preserve correctness and recover? |
| Regression | Stable representative workload | 15-30 min | Did a code/config change materially degrade performance? |

### 6.2 Order-saga scenarios

Test these independently and as a realistic mix:

1. Successful orders with varied line counts and amounts.
2. Shipping failures that execute refund, inventory release, and cancellation.
3. Inventory and payment rejection paths once controllable fault cases exist.
4. Duplicate submissions and redelivered messages using the same idempotency/business keys.
5. A hot SKU receiving concurrent reservations, verifying no oversell.
6. Large but valid order payloads and maximum line count.
7. Worker stopped while submissions continue, followed by restart and backlog drain.
8. RabbitMQ or Redis restart/failover during peak traffic.
9. Slow, timing-out, and intermittently failing payment/shipping dependencies.
10. Retry and dead-letter storms, ensuring retries do not amplify overload.
11. Rolling application deployment under sustained traffic.
12. Autoscale-out and scale-in, verifying consumer distribution and no duplicate effects.

Measure two separate latency clocks:

- **Admission latency:** client send to `202 Accepted`.
- **Business completion latency:** client send to terminal saga state, including queue time and every compensation step.

Completion measurement requires a real status/read model, test-only event sink, or trace-derived terminal event. Watching logs manually is not sufficient for automated correctness or latency assertions.

### 6.3 Resilience experiment expectations

For each fault, record pre-fault steady state, fault start/end time, behavior during fault, recovery time, maximum backlog, and final reconciliation result. Examples include:

- Stop one consumer instance, then all instances.
- Add 500 ms, 2 s, and timeout-level latency to a dependency.
- Reject a controlled percentage of calls.
- Exhaust a database or Redis connection pool in a controlled environment.
- Restart broker/cache nodes or simulate network interruption.
- Constrain CPU or memory to validate throttling and alerts.

Pass only if the system degrades predictably, rejects work clearly when necessary, produces no duplicate business effects, drains backlog within target, and returns to steady state without manual data repair.

## 7. Execution Procedure

### Before each run

1. Approve the test hypothesis, workload, targets, abort criteria, and owners.
2. Confirm release artifact, topology, configuration, schemas, and test data version.
3. Reset or snapshot state and verify no stale queues, saga keys, or previous test records remain unless intentionally retained.
4. Verify service readiness, dashboards, alerts, traces, generator capacity, dependency stubs, and clock synchronization.
5. Run functional smoke tests for success and compensation; confirm business-state assertions.
6. Record environmental background utilization for at least five minutes.

### During each run

1. Warm caches and JIT/runtime paths with a defined warm-up.
2. Apply the exact load stages and annotate deployment, fault, and scaling events.
3. Watch client metrics, application resources, queues, Redis, databases, and business completion simultaneously.
4. Stop when an abort threshold is met; retain diagnostics rather than continuing into uncontrolled failure.
5. Allow the asynchronous workflow and queues to drain before declaring the run complete.

### After each run

1. Reconcile every submitted order by correlation/order ID.
2. Verify exactly one valid terminal state and no duplicate payment, refund, reservation, release, or shipment.
3. Export raw generator results, dashboard snapshots, traces, logs, configurations, and data-reconciliation output.
4. Compare achieved load with requested load. A test that failed to generate its target is invalid.
5. Identify the first saturated resource and causal chain; do not infer the bottleneck from API latency alone.
6. Reset the environment and document anomalies before the next run.

## 8. Pass/Fail and Analysis Rules

A release-level test passes only when all of the following are true:

- Required request rate and concurrency were achieved for the complete measurement window.
- All approved latency, error, throughput, backlog, recovery, and resource targets passed.
- All submitted work was reconciled, including requests whose clients timed out.
- No business invariant was violated and no unexpected message remained in an error/dead-letter queue.
- There was no progressive degradation, leak, or unbounded backlog.
- Results are repeatable and no unexplained infrastructure event affected the run.

Analyze:

- Latency percentiles over time, not only aggregate percentiles.
- Throughput against CPU, memory, GC, connection pools, queue depth/age, Redis and database latency.
- Service time versus queue time for each saga step.
- Scaling efficiency: `(throughput gain / resource gain) x 100%`.
- Error categories and retry amplification rather than a single error percentage.
- Cost per 1,000 browse requests, checkouts, and completed orders when infrastructure cost is available.

Treat HTTP timeouts carefully: the workflow may still complete, creating a duplicate if the client retries without idempotency. Reconciliation must classify such outcomes.

## 9. Reporting

Create one report per measured test campaign containing:

- Executive outcome: pass/fail, supported peak, headroom, and release recommendation.
- Scope, excluded features, assumptions, and target SLOs.
- Artifact versions, topology diagram, infrastructure sizes, configuration, and data volumes.
- Workload model, scripts/version, load stages, achieved traffic, and test timestamps.
- Results for latency, throughput, errors, business completion, queues, resources, and cost.
- Bottlenecks supported by correlated telemetry and representative traces.
- Correctness/reconciliation totals: submitted, accepted, successful, compensated, rejected, timed out, stuck, and duplicated.
- Fault and recovery timeline for resilience tests.
- Comparison with the previous accepted baseline.
- Prioritized actions with owner, severity, due date, and retest criteria.

Store scripts, datasets/generators, dashboards, thresholds, raw results, and reports in version control or an immutable results store. Do not compare runs unless workload and environment differences are understood.

## 10. Automation and Release Gates

Use a layered approach:

- **Per pull request:** small performance smoke test or microbenchmark for critical changed paths; detect major regressions without claiming system capacity.
- **Nightly:** stable integration workload and comparison against a rolling accepted baseline.
- **Before release:** expected, peak, stress, and resilience tests in the isolated performance environment.
- **Periodically and before major campaigns:** endurance and capacity/scalability tests.

A practical regression rule is to fail or require review when p95 latency worsens by more than 10%, throughput falls by more than 10%, or resource cost per transaction rises by more than 15%, provided statistical variation and environment changes have been ruled out. Absolute SLO failure always overrides a relative comparison.

## 11. Readiness Checklist

Before authoritative performance testing, confirm:

- [ ] Business traffic forecasts and performance SLOs are approved.
- [ ] Production-equivalent durable repositories replace in-memory stores.
- [ ] Real order terminal status can be queried or captured automatically.
- [ ] Correlation IDs and distributed tracing cover the entire saga.
- [ ] Business correctness and duplicate-effect reconciliation are automated.
- [ ] Metrics exist for APIs, .NET runtime, consumers, RabbitMQ, Redis, and databases.
- [ ] Retry, timeout, idempotency, outbox/inbox, and dead-letter behavior is defined.
- [ ] Environment topology and configuration are reproducible and recorded.
- [ ] Synthetic data volumes and distributions represent production.
- [ ] External dependencies are approved or safely stubbed.
- [ ] Load generators have been calibrated and are outside the system under test.
- [ ] Smoke, baseline, expected, peak, stress, spike, endurance, and resilience scripts are versioned.
- [ ] Abort criteria, recovery procedure, test owner, and operational contacts are agreed.
- [ ] Raw evidence and a standard report location are prepared.

## 12. Recommended Implementation Sequence

1. Add a queryable terminal order state and correlation-aware business metrics.
2. Add durable production-like storage and the reliability controls required by `Requirements.md` (idempotency, outbox/inbox, retries, dead letters, and reconciliation).
3. Instrument the full saga plus RabbitMQ, Redis, databases, and .NET runtime.
4. Implement automated synthetic data generation and end-state reconciliation.
5. Build a low-rate order success/compensation script and validate it locally.
6. Establish a repeatable integration baseline.
7. Provision the isolated production-equivalent environment and calibrate distributed generators.
8. Run expected, peak, stress, spike, endurance, scalability, and fault tests in that order, fixing correctness issues before optimizing throughput.
9. Publish the accepted baseline and introduce automated regression gates.

This sequence prevents fast but incorrect behavior from being accepted as good performance and ensures that final capacity conclusions represent the intended production architecture.
