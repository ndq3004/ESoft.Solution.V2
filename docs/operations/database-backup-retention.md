# Database backup, restore and retention baseline

## Backup and restore

- Production databases require encrypted automated backups and point-in-time recovery appropriate to the hosting platform.
- Access to backups is separated from normal application credentials.
- Restore is tested at least quarterly into an isolated environment.
- A restore drill verifies migration history, record counts and service invariants before declaring success.
- Recovery point and recovery time objectives must be finalized with business owners before production.

## Retention

- Orders and order status history: retain according to commerce/legal policy; no application hard delete.
- Payments, refunds and their status history: retain according to financial/regulatory policy; never store raw card data.
- Inventory movements: retain as the stock audit trail; archive rather than silently delete.
- Shipments and status history: retain according to fulfillment/support policy.
- Migration execution logs and data-job checkpoints: retain long enough to cover audit and rollback investigation.

Exact periods are deployment/jurisdiction policy and must not be hard-coded in domain entities.

## Capacity and maintenance

Monitor database size, transaction-log growth, slow queries, index fragmentation and backup duration. Index changes are schema migrations owned by the service and follow the same review workflow.
