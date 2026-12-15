# Coding standards

Read before writing code and again during review. The architecture rules below are **hard rules**: a change that breaks
one is refused in review unless an ADR and a decision-log entry that change the rule land first (the divergence guard
in `docs/agents/workflow.md`). The layering follows [ADR-0005](docs/adr/0005-layered-api-generic-services.md).
Anything a linter or CI check can enforce belongs there instead: the `Guardrails` step in `.github/workflows/api.yml`
checks script modes and keeps test code out of `apps/` and `libs/`, and the architecture tests enforce the mechanical
rules marked in section 7.

**Consistency beats preference.** Before writing a class, open the nearest existing one of the same kind and copy its
shape, naming, folder and registration. Each kind's reference class is named in
[`docs/architecture/code-glossary.md`](docs/architecture/code-glossary.md).

## Architecture

### 1. Where code lives

| Project | Owns | Never contains |
|---|---|---|
| `apps/lantern-api/Lantern.Api` | Controllers, API models, `ApiProfile` (API ↔ service mapping), `HttpIdentityResolver`, `ProblemExceptionHandler`, rate limits, the host's `Program.cs` | Business rules, storage, Azure SDK clients, service models built by hand |
| `apps/lantern-api/Lantern.Functions` | One Function per subscriber (`ActionFunction<T>` and a `{Verb}{Noun}Function` per `ActionType`), `FunctionsModule` | HTTP, business rules a service owns |
| `libs/Lantern.Base` | Services (`I{Model}Service`), validators, normalizers, `BaseModule` | Azure SDK types, row keys, ciphertext, HTTP types, Functions |
| `libs/Lantern.Core` | Service models, every contract (`IServiceBase<T>`, `IRepositoryBase<T>`, `I{Model}Repository`, `I{Thing}Store`, `IActionLedger`), `ServiceBase<T>`, exceptions, `{Section}Options`, `IIdentityResolver`, crypto, generic external services (`IPublishingService`), action types, payloads and publisher, `CoreModule` | Implementations of storage contracts, entities, anything app-specific |
| `libs/Lantern.Repository` | Entities (internal), `LanternContext`, `UnitOfWork<TEntity>`, `BaseDataFilter<TEntity>`, `BaseRepository<TModel, TEntity>`, repositories, stores, `RepositoryModule` | Business rules, HTTP, service orchestration |
| `tests/<app>/` | Every test project and every local stand-in (seeder, Docker host) | Production code |

`apps/` and `libs/` hold production code only. Test projects mirror the app they test (`tests/lantern-api/` ↔
`apps/lantern-api/`), and their folders mirror the production folders.

### 2. Dependency direction

- `Lantern.Api` → `Lantern.Base` → `Lantern.Repository` → `Lantern.Core`. `Lantern.Functions` → `Lantern.Base`.
- `Lantern.Core` references no project of ours. `Lantern.Base` uses `Lantern.Repository` only through Core's
  interfaces; the reference exists so `BaseModule` can call `AddLanternRepository`.
- App code never uses a `Lantern.Repository` type. `Lantern.Functions` never references `Lantern.Api`, and the reverse.
- A contract (interface) lives in Core; its implementation lives in the layer that owns the concern.

### 3. One model per layer, never crossing

- **API models** (`Lantern.Api/Models`) are what the app sees. They never leave `Lantern.Api`; a service never takes or
  returns one. What the app may see is decided here alone.
- **Service models** (`Lantern.Core/Models`) are what services and repositories exchange. They implement
  `IFamilyModel` when they belong to a Family and carry no storage detail: no key column, no row version, no
  ciphertext.
- **Entities** (`Lantern.Repository/Entities`) are `internal` and never returned from a repository.
- Mapping is Mapster only, through one `IRegister` per boundary: `ApiProfile` (API ↔ service); service ↔ entity maps by name, so the
  repository layer needs none. It is merged into the one `IMapper`. Never write `ToX`/`FromX` mapping methods or copy properties by
  hand. `*Profile` is reserved for these Mapster classes.

### 4. Reuse before you write

The kinds of class and their meanings are in [`docs/architecture/code-glossary.md`](docs/architecture/code-glossary.md),
and the steps for each kind of change are in [`docs/architecture/recipes.md`](docs/architecture/recipes.md), including
its "Reuse or create" table. Review a change against the recipe it should have followed:

- A model with no rule beyond Family scoping has no service class; it uses the open generic `IServiceBase<T>`.
- A repository supplies only `NotFoundCode` and `WithId` unless a storage rule differs; a service overrides
  only the operations whose rules differ, and uses the base's members instead of re-injecting them.
- A service never injects another model's repository; two or more services in a fixed order make an interactor.
- Slow or must-finish work is a new `ActionType` and a Function on its own queue bound in
  `infra/topology.json` (ADR-0018): never a dispatcher, a handler layer, a timer or a `BackgroundService`.
- An external resource has one generic gateway in Core that knows nothing of what it carries.
- Logic two classes share moves into their base class or an injected service, never into a copy or a static helper.
- An interactor is added only as `recipes.md` describes, never by default.

### 5. Separation of concerns

- **Controller**: binds and maps API models, calls one service method, returns the status code. No `try`/`catch`
  (`ProblemExceptionHandler` maps exceptions), no business checks, and never a Family id from the request.
- **Service**: business rules, `IValidator<T>` validation, normalization, the order of repository calls and of action
  recording. No Azure SDK or EF Core type, SQL, ciphertext or HTTP type.
- **Repository and store**: storage only: keys, transactions, row locks, encryption, entity mapping. The only business rule
  allowed is one that needs storage atomicity (the limit of six Children under a lock on the Family row). Only
  `UnitOfWork<TEntity>` holds `LanternContext` and sends SQL, every query on Family data starts from the Family filter
  (`Implicit`), and only a store (`WorkspaceStore`) sends Blob requests.
- **Function**: one per subscriber; its body finishes one action type with idempotent steps through repositories and
  stores. The `ActionFunction<T>` base checks the ledger and completes it; a Function never touches the ledger itself.
- **Family scope** comes only from `IIdentityResolver` through `ServiceBase.FamilyIdAsync`, and a model's `FamilyId`
  is overwritten from it on every write.
- **Locked values** are stored and returned as sent. The server never encrypts or decrypts a personal field and holds no
  Family key (ADR-0010). Crypto primitives are used only by `CryptoService` and the code generator (an architecture test enforces it): a feature calls `Hash`, `Seal` and `Open`. Nothing encrypts a personal field and no key opens one.

### 6. Registration (DI)

- Each project registers its own types in one `{Layer}Module.AddLantern{Layer}()` extension. Hosts call
  `AddLanternBase()` (plus `AddLanternFunctions()` in Functions) and add only host concerns in `Program.cs`.
- Library registrations use `TryAdd*`, so a host or test can replace one.
- Lifetimes: repositories, services, Functions are scoped; units of work, the ledger, stores, the publisher and Azure clients
  are singletons.
- Constructor injection with primary constructors. No service locator outside DI factory lambdas and the rate-limit
  policy.

### 7. Naming

- Every class takes a suffix from [`docs/architecture/code-glossary.md`](docs/architecture/code-glossary.md), with that
  suffix's folder, base class and registration. A new kind of class is added to the glossary in the same PR.
- Domain words come from `GLOSSARY.md` only: Family, Parent, Child, Class, Workspace. A new domain word goes into the
  glossary in the same PR.
- No `View`, `Record`, `Body`, `Dto`, `Helper`, `Manager` or `Utils` suffixes, and none of the suffixes CA1711 reserves
  (`Collection`, `Queue` and so on).
- One type per file, the file named after the type, the namespace matching the folder.
- Logging: one `static partial` `[LoggerMessage]` class per project; an event id is unique across the solution, and a
  log carries ids and counts only, never text a Parent entered.

The architecture tests in `tests/lantern-api/Lantern.Api.Tests/Architecture` and the `IDE0130` analyzer enforce the
mechanical parts of sections 1, 2, 3, 7 and 8 (layer references, Azure client owners, entity visibility, options without
defaults, suffixes, one type per file, namespaces). Review the rest.

### 8. Configuration

- **No environment value in code or `appsettings.json`.** Every name and tuning value is written once in
  `infra/params/lantern.<env>.bicepparam` (secrets in Key Vault), and Bicep passes it to the apps as an env var
  ([D36](docs/ideation/decision-log.md)). `appsettings.json` holds empty keys only; local values live in
  `appsettings.Development.json` and `deploy/local`, and the in-process tests' in `tests/lantern-api/Lantern.Api.Tests/appsettings.Testing.json` (D83).
- Every setting binds to a `{Section}Options` class with DataAnnotations, **no default value**, and `ValidateOnStart()`
  in the host that uses it, so a missing setting stops the app instead of falling back silently.
- GitHub Actions carries only per-run values (image tags, port) and its own sign-in.
- **Never configurable**, by design: storage formats (row keys such as `profile`, `class.json`), the wire contract (action wire names, problem codes, routes, the
  `x-api-version` header) and product rules (six Children, ages 3 to 18, body and text limits). These are enums
  (every enum lives in `Lantern.Core.Constants`), or, for the Workspace and Board file and folder names and the manifest schema ids,
  the injected `ContentLayout` (D105); changing one is a code change with tests or a migration.

### 9. Errors

- A failure the caller must see is a `LanternException` carrying a `LanternErrorCode`, mapped to a problem code in
  `ProblemExceptionHandler`. A new condition is a new code, not a new exception class. Never a `bool`, a `null` or a status code from a service or repository.
- Catch only a specific, expected condition, and name it in the `when` filter (`when (IsLostRace(ex))`, `when (IsMissing(ex))`),
  never in a comment. The only broad catches are the documented boundaries: the publisher's send, the resender, the
  Functions trigger.

### 10. State and concurrency

- Every write is safe to repeat: adds take a client id, actions are recorded in the ledger first, deletes ignore a
  missing row.
- Concurrency is SQL transactions, row locks (`UPDLOCK`) and unique keys, never in-memory state.
- No shared mutable flags for one-time setup (`volatile bool` check-then-set): `volatile` gives visibility, not
  atomicity. Make the call idempotent, or use `Lazy<T>` or a `SemaphoreSlim`.
- No `foreach` that awaits one I/O call per item. Rows go in one `SaveChanges` or one set-based
  `ExecuteUpdate`/`ExecuteDelete`; independent calls run together with `Task.WhenAll` over a small, known set;
  a set that grows with the data (blobs under a prefix) streams through `Parallel.ForEachAsync` with a fixed
  `MaxDegreeOfParallelism`. Reference: `FamilyRepository.EraseAsync`, `WorkspaceStore`.

### 11. Performance and resource use (strict)

These are hard rules, checked in every code review (`/code-review`). The reference device is the 32-bit Redmi 8A on
UAT: what is slow or leaks there is a defect, whatever an emulator shows.

- **No dead or repeated code.** A change deletes what it makes unused (members, exports, files, parameters only a
  test passes, error codes, mappings). The same logic, query fragment or path written twice is extracted once. The
  code smells in the `/code-review` baseline are reported on every review and fixed unless the founder waives one.
- **No redundant API calls.** A screen makes one request per thing it shows and asks only for what it reads (a
  `limit`, not a whole page, to learn one flag). A write returns what the screen shows next, so no GET follows it.
  On the server one request reads each entity once: pass what a method already loaded to the next, never load the
  same Plan, Child or row again in the same call. No query per row (N+1).
- **No leaks.** Every effect undoes what it starts: listeners, subscriptions, timers and in-flight requests are
  cancelled in its cleanup, and no state is set after unmount. A native resource (video or audio player, camera)
  is created once per owner and released when the owner unmounts; it is never re-created by a re-render or a page
  turn. On the server every `IDisposable` is in a `using`, and no static collection grows with the data.
- **No needless re-rendering or remounting.** Never use a changing `key` to reset a subtree that holds a native
  resource or heavy content: reset what needs resetting (scroll position, a field) with a ref or state. A pure
  computation over props runs in `useMemo` on its inputs; a list that can pass about 20 rows is a `FlatList`, not a
  `map` inside a `ScrollView`. Nothing slow runs during render.
- **Never block navigation.** The Parent can always leave a screen: Back, close and the system back button work in
  every state, loading and error included. A guard that holds Back while a write is in flight is bounded by the
  request timeout and released on success, failure and unmount. No navigation waits on a promise without a
  timeout.

## C#

- Write less code. Use a small, safe, well-known package before hand-writing boilerplate.
- A fixed set of values is an enum, not a static class of string constants. A static class is only for constants and
  pure framework extension methods, never for logic: logic sits behind an injected interface.
- Keep classes short and single-purpose.
- No comments, in any language (`scripts/check-no-new-comments.sh` fails a commit that adds one). A comment means the code is too complicated: rename, extract or simplify until a senior
  engineer reads it without one. The reason for a decision goes in the ADR or the decision log, not in the code.
- Do not add checks that the platform already enforces (for example, what JwtBearer validates).

## TypeScript app (`client/`)

The rules are in `.claude/skills/expo-app-standards/SKILL.md` (the cycle is `docs/agents/app-workflow.md`) and review applies every one of them: structure, clean code, the API boundary and local storage. The ones that decide a review: no `any`, no `!`, no personal data on the device, one storage module, storage wiped on sign out, Android backup off.

## Tests

- Tests live under `tests/<app>/`: `Lantern.Api.Tests` and `Lantern.Functions.Tests` for unit and in-process tests,
  `Lantern.Api.Test.Integration` for E2E, and `Lantern.Api.Test.Integration.Host` for the local Docker host and its
  stand-ins. Reach internals with `InternalsVisibleTo`.
- Storage behaviour is tested against real Azurite. Fakes are allowed only at the external seams: `IPublishingService`
  (`RecordingPublishingService`). API tests assert the messages the API published; the real Function of its key runs in
  `Lantern.Functions.Tests` over Azurite, through `FunctionsHost`.
- Every service override, repository override and Function has tests, and every wire name (action type, problem code)
  has a test that pins it.
- **A test helper that needs a new production member is a design smell.** Write the rows or call the internals from the
  helper instead.
- **Plug local code in from outside.** Run the API through `WebApplicationFactory` with `ConfigureTestServices`, which
  applies after the API's own registrations, so the production image never contains the stand-in. A plain ASP.NET
  hosting startup does not work: it registers before the API, so the API's services win.
- **Local and UAT run the same code.** Anything the Docker stack fakes (Auth Emulator, key file, seeded Family) is
  configured from outside; there is no `if (local)` branch and no `Development` branch in `Program.cs`.

## Security and endpoints

Every new endpoint follows these. `/security-review` checks them before the PR (step 6 of `docs/agents/workflow.md`).

- **Every controller says `[Authorize]` itself.** The attribute sits on the controller class, not only on a base class, and there is no fallback policy in `Program.cs`, so a controller that forgets the attribute fails the tests instead of being quietly protected. `AuthorizationTests` fails a controller with neither `[Authorize]` nor `[AllowAnonymous]` of its own, and `AuthenticationTests` calls every controller endpoint without a token and expects 401. An anonymous endpoint needs an ADR and a decision-log entry first.
- **No cross-family reads.** Every read and write is scoped to the caller's own Family, taken from the caller's identity and never from a request field. A caller who sends another Family's id gets nothing back (404, not 403). Never build a query, path or filter by concatenating request text; use typed parameters and the repository's fixed keys.
- **Stateless and idempotent.** No per-instance in-memory state, because the app can run more than one replica. A repeated call is safe, as creating a Workspace folder twice is.
- **Bounded.** Set a maximum body size, maximum lengths and counts on every input, and page every list response.
- **Rate limited per caller**, keyed by the caller's uid hash, never by raw uid or IP alone.
- **Cancellable.** Every I/O call takes the `CancellationToken`. No unbounded waits.
- **Abuse cases are walked, not just the happy path.** A change that touches sign-in, keys, a Family, a Child or a route that returns a Family's data lists who holds what and says what each may get, for each of these: a stranger's Google account holding the Parent's secret; the Parent's Google account without the secret; the secret without the account; both (a stolen inbox); an unlocked or shared phone; a second phone the Parent does not know of; two accounts on one phone; a deleted or re-registered Family; and the logs, errors, crash and analytics reports, URLs and backups. Each row either has a test that fails when the answer is wrong, or a recorded accepted cost in the ADR, and a Child's data never appears in a log, URL or error. The table lives in the ADR or the PR; a new exposure with no row blocks the PR.
- **Crypto ships with its tests.** Code that hashes or handles keys has tests for stability, a different key giving a different result, and isolation between Families; a locked value is tested as stored exactly as sent. Never invent a primitive; use the platform's.

## Changes that need more than code

An Azure role or resource the API needs lands and is confirmed before the API release that uses it. The infra workflow cannot grant roles, so the Owner runs the command by hand; the deploy preflight only catches storage roles. Name the command in the PR.

A shell script run by CI or Docker is committed `100755`. Editing on the Windows-mounted drive drops the mode; `git ls-files -s` shows it, and CI checks `deploy/` and `infra/`.

A change to the API, infra or data layout updates, in the same PR: the root `README.md` (one line in Status, and the whole file stays under 5,000 characters), the decision log, the ADR it touches, `GLOSSARY.md` for any new or renamed domain word, and any README or skill that describes it.

## Direct Anthropic API calls

One attempt per call with no retries, a hard budget ceiling checked before each call, the cheapest adequate model, minimal targeted prompts, and a guard so an empty reply never overwrites existing content. See `docs/agents/workflow.md`.
