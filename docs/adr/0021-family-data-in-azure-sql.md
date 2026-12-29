# Family data lives in Azure SQL, reached through EF Core, a UnitOfWork and a Family filter

**Amended by D156 (spec #241).** A Check's content is a Cosmos DB document; SQL keeps its keys and step times in `Check` (no status column: the step times are the state), its link to a Concept's progress in `ConceptCheck`, and once Locked one `CheckAnswer` row per answer with Claude's `AssessedAs` and `Confidence` and the Parent's `MarkedAs` only where it was overridden. The result is `COALESCE(MarkedAs, AssessedAs)`, worked out on read. Each Cosmos DB step goes first and is stamped in SQL right after, only while its column is empty. `ConceptProgress.TaughtAt` and its index are dropped (#243).

ADR-0020 put relational data in Azure SQL. This records how (D140, issues #210 to #217). Table Storage goes in the same
change: the repositories keep their names and contracts and now read and write SQL. Blob keeps files, and Cosmos DB keeps content.

## Decision

- **One database on the free offer** (`GP_S_Gen5`, `useFreeLimit`), which pauses when the month's free limit runs out
  instead of billing. Sign-in is Entra only: the deploy identity is the server's admin, and the app's managed identity is a
  contained user with read and write only. No password exists anywhere in Azure.
- **The schema is hand-written SQL**, applied by DbUp from numbered scripts in `Lantern.Migrator`. A released script is never
  edited; a change is a new script. The release runs the migrator (`infra/migrate-sql.sh`) as the deploy identity before the new
  images go live, so scripts only add and the running revision keeps working. The runner's address is let through the
  firewall only while it runs. The apps never change the schema. EF Core migrations are not used.
- **EF Core** (`Microsoft.EntityFrameworkCore.SqlServer`) does the data access, in three layers inside `Lantern.Repository`:
  `LanternContext` maps the tables, `UnitOfWork<TEntity>` is the only holder of the context and the only sender of SQL, and
  `BaseDataFilter<TEntity>.Implicit(rows, familyId)` adds the Family to every query and refuses an empty id. The Family id is
  passed in, never read from the request, because a Function has no caller. Architecture tests hold all three rules.
- **Every Family-owned table carries `family_id` in its key**, and one cascade line runs from `family` to `parent` and
  `child`, and from `child` to `chapter_attempt`, `attempt_concept_done` and `chapter_check`. Deleting the Family row
  deletes everything beneath it in one statement, and deleting a Child row takes its progress with it.
- **Progress** is stored as Attempts, Concepts done and Checks. A Chapter's summary is the `chapter_progress` view, not a
  stored row, so it can never drift. A Check's per-question marks stay as JSON in `chapter_check.results`.
  **Amended (Milestone 12, progress tracking):** the schema holds tables only, never views. `chapter_progress` is dropped,
  and every statistic is an EF Core projection over the progress tables, run as one SQL query and derived on every read,
  so it still can never drift. A view is SQL the review cannot test beside the repository, and it must be dropped and
  recreated with every table change.
  **Amended (Milestone 12, progress tracking):** the progress tables are in strict BCNF. `FamilyId` lives on `Child` only,
  because `ChildId → FamilyId`; a progress row reaches its Family through `ChildId`, and the Family filter joins `Child`.
  No column is derived from others (no counts, no scores, no per-question JSON): a Check is one `CheckAnswer` row per
  question, keyed by `ConceptId` and `QuestionNumber`, from which the content's question id is rebuilt. SQL copies no
  content: the only reference table is `Plan` (`PlanId`, the Cosmos DB document id, and its `ChapterId`), because a
  Chapter has many Plans and a Plan is shared by every Child on it. Names, wording and Concept counts are read from
  Cosmos DB by the keys SQL returns.
  **Amended (Milestone 12, progress tracking):** every table, column and constraint is PascalCase (`PlanProgress`,
  `StartedAt`, `PK_PlanProgress`, `FK_ConceptProgress_AttemptProgress`). The snake_case names came across from Table
  Storage, a different kind of store; SQL takes EF Core's own convention, so no column needs a mapped name. One script
  renames the existing tables in place and keeps their rows.
  **Amended (#229):** `Child` is keyed on `ChildId` alone. An added Child whose id another Family's Child already has is
  refused as `child-id-taken`, as `family-id-taken` is. That tells the caller the id exists; ids are random GUIDs, so
  this is an accepted cost.
- **Concurrency** comes from transactions, `UPDLOCK` row locks and unique keys. Registration is one transaction, and the
  limit of six Children locks the Family row. Progress writes lock the `PlanProgress` row (#230 to #233).
  Duplicate-key errors (2627, 2601) read as "already there", which keeps the ledger and registration idempotent.
- **Repeats change nothing, across Attempts too.** A Plan id starts at most one Attempt of a Chapter, and a Check id is
  recorded once per Chapter; unique keys on both hold under a race. The same Child id sent twice, at once or later,
  adds one Child and the repeat gets it back (200), so `family-changed` is gone. Marking a Concept on an unplanned
  Chapter is `chapter-not-planned`, and past the Plan's count is `concepts-all-done`.
- **The action ledger** is `action_ledger` with one `action_done` row per subscriber, so two subscribers finishing at once
  never race. It belongs to no Family. It does not yet commit in the same transaction as the change that caused it.
- **The network is open to Azure, the sign-in is not.** The firewall allows Azure services (`AllowAllWindowsAzureIps`),
  which is every Azure tenant at the network level, because Container Apps on the consumption plan have no fixed
  outbound address. Only Entra identities with a database user get in: the deploy identity and `id-lantern-uat`. A
  private endpoint closes the network side when the environment moves to a virtual network. Accepted cost.
- **The connection pool is SqlClient's default**: an idle connection is closed after four to eight minutes, so the
  database sees no connection soon after the last request and can pause after `autoPauseDelayMinutes`.
- **Wake from pause is retried by the migrator only.** A paused database takes longer than one connection allows (over 14 s
  on UAT). Before it applies anything, the migrator retries its first login, with a 60 s connection timeout, up to eight
  times 10 s apart, and prints how long the wake took. It retries only while the database is waking (SQL error 40613,
  not currently available, or a connection timeout); any other error, such as a failed login, fails at once. It prints the
  error number, never the message, because the message names the server. The apps have no retry policy; the pilot must show whether a Child's
  first request after an idle spell needs one.
- **Licences.** `Microsoft.Data.SqlClient.SNI.runtime` and `Microsoft.Identity.Client.NativeInterop` come with SqlClient
  under Microsoft's distributable licence, which was accepted. `System.Security.Cryptography.Pkcs` is pinned to 10.0.13,
  because earlier 10.0.x versions carry a high advisory. `Microsoft.Bcl.Cryptography`, which SqlClient pulls in through `Microsoft.IdentityModel.Tokens`, is pinned to
  10.0.16 for the same reason (CVE-2026-128145, a denial of service, high).

## Considered and rejected

- **Building the SQL repositories beside the Table ones, story by story** (D137): two stores and a switch for data that is
  not live yet. The founder chose a direct swap.
- **EF Core migrations**: they generate the schema from the model and hide the SQL that a review should read.
- **Dapper or raw ADO.NET**: more hand-written mapping, and set-based updates and deletes would have to be written by hand.
- **An EF global query filter** for the Family: it needs the Family id at context build time, which a Function does not have.
  It also hides the filter from the code that relies on it.
- **A `plan` table**: a Plan's content lives in Cosmos DB. An Attempt keeps the Plan id as a plain column.
- **`CREATE USER ... FROM EXTERNAL PROVIDER`** for the app identity: it needs the server to read the directory. The user is
  created from the identity's client id instead (`WITH SID ..., TYPE = E`).
