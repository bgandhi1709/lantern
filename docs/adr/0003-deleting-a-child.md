# Deleting a Child is a hard, asynchronous delete

**Amended by [ADR-0021](0021-family-data-in-azure-sql.md) (D140).** The ledger row and the Child row are in Azure SQL. Deleting the Child row takes its progress with it by cascade, so the Function no longer sweeps progress.

A Child's data belongs to the Parent. Deleting a Child removes its Child row, its whole Workspace (every blob under `family/{familyId}/{childId}/`) and, once it exists, the Child's History partition. Nothing is kept as a tombstone, a soft-deleted copy or a "just in case" backup. The Answer library (anonymous Scrubbed Questions and tagged Answers, D23) is never touched: nothing in it links to a Child, so a delete code path keyed by `familyId/childId` cannot reach it, now or when later features add data to it.

A delete can be long, and it must not fail halfway. So the API only records the Parent's intent: it writes a row in the action ledger (table `actions`, partition `RemoveWorkspace`, row `{familyId}_{childId}`, carrying the `familyId` taken from the caller's token), marks the Child row `Status=deleting`, puts a `remove-workspace` message on the `workspace-events` queue and returns `202` ([ADR-0004](0004-actions-through-service-bus-and-functions.md)). `Lantern.Functions` receives the message, sweeps the Blob prefix, sweeps the History partition, deletes the Child row and deletes the ledger row last. Every step is idempotent, so a crash at any point resumes cleanly, and a message that is not finished comes back when its lock expires. A `deleting` Child is hidden from `/me`, cannot be edited, cannot be re-added under the same id, and a Class start must refuse it.

The Parent's intent is the commit point, not the cleanup: once the ledger row exists the delete will finish even if the request that wrote it failed afterwards, because a message lost before the queue is sent again when the API next starts. A message with no ledger row (a repeat after the delete finished, or one that was never recorded) does nothing, so it can never delete a Child that was added again under the same id.

Every Child operation takes the Family from the caller's token, never from the request. A Child id that is not in the caller's Family returns 404, the same as an unknown id, and writes nothing.

Anything that later stores data under a Child adds its cleanup to the handler's step list. Blob soft delete and versioning stay off on the `family` container, since either would keep deleted content.

Considered and rejected: Quartz (a second async mechanism whose in-memory store breaks the stateless rule), a `BackgroundService` polling on a `PeriodicTimer` (the first version of this PR; replaced by ADR-0004 because the architecture is event driven and a timer cannot run while the app is scaled to zero), a synchronous delete (a long sweep would fail the request and leave a partial delete), and Parent-pair approval (any Parent maintains the Children, as in the glossary).
