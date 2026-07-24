# Database migration runbook

## Delivery sequence

1. Back up the target database and verify the restore point.
2. Build signed/versioned migration bundles from the exact application commit.
3. Review generated SQL and classify locking/destructive operations.
4. Run the bundle as a single deployment job using the service's database credential.
5. Record bundle version, migration list, operator/pipeline identity, start/end time and result.
6. Run validation queries and application readiness checks.
7. Deploy application instances only after the compatible schema succeeds.

Application startup must not call `Database.Migrate()` in production.

## Data migrations

A backfill or transform is a new versioned job when it can be long-running, needs batching/checkpoints, changes business data, or cannot safely execute inside a short schema transaction. A job must be restartable, idempotent and observable. Store its version/checkpoint in the owning database and prevent concurrent runs with a database lock.

Use expand → backfill → switch → contract. Prefer forward-fix after application traffic has used the expanded schema. Do not remove old columns until all running versions and rollback windows no longer need them.

## Break glass

Manual SQL is allowed only for an incident where the normal bundle/job cannot restore service in time. The SQL must be peer-reviewed, backed up, tested on a restored copy when possible and attached to the incident audit. Convert any lasting schema change into an EF migration immediately afterward.
