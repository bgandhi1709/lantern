# Code glossary

Every kind of class in Lantern's .NET code, named by its **suffix**. The suffix is a contract: it says what the class
does, where it lives, what it may depend on, and how it is registered. Pick the suffix first; the folder, base class and
registration follow from it. The meanings follow the layered architecture of [ADR-0005](../adr/0005-layered-api-generic-services.md). Domain words (Family, Child, Workspace and so on) are in [`GLOSSARY.md`](../../GLOSSARY.md);
the steps for each kind of change are in [`recipes.md`](recipes.md).

The architecture tests in `tests/lantern-api/Lantern.Api.Tests/Architecture` enforce the naming and placement rules that
are marked **(tested)**.

## Request path

The order a request travels, and the one place each concern lives:

```text
HTTP ─▶ Controller ─▶ (Interactor) ─▶ Service ─▶ Repository / Store ─▶ Filter, UnitOfWork ─▶ Context ─▶ SQL / Blob
          │ maps Model ⇄ service model      │ records Action ─▶ Publisher ─▶ RabbitMqPublishingService ─▶ exchange
          ▼                                  ▼
   ProblemExceptionHandler            Validator, Normalizer
                                                       queue ─▶ {Verb}{Noun}Function ─▶ Repository / Store
```

## API layer: `apps/lantern-api/Lantern.Api`

**Controller** (`{Nouns}Controller`, `Controllers/V{n}/`) **(tested)**
- Meaning: the HTTP surface of one resource. It binds an API model, maps it to a service model, calls one service (or
  interactor) method, maps the result back and picks the status code.
- Base: `ResourceControllerBase<TModel, TServiceModel>`.
- Never: business rules, `try`/`catch`, storage, a Family id read from the request.
- Example: `ChildrenController`. A resource the caller has exactly one of is singular: `FamilyController`.
- A read-only view with no service model of its own (`SubjectsController`) derives `ControllerBase` directly with the same
  attributes (`[ApiController]`, `[Authorize]`, `[ApiVersion]`, the rate limit) and maps through `IMapper`. It calls its own service.
- A capability that is not a stored resource (`SecurityController`: ask for a One-time code, check it) derives `ControllerBase` the same way, is named for the capability, and calls one service. It builds a response model from the one value the service returns; a model copied property by property goes through `IMapper`.

**Model** (`Models/`) **(tested: only in `Lantern.Api.Models`)**
- Meaning: the shape the app sees or sends. Every API model lives here and nowhere else.
- Variants: `{Noun}Model` is a response; `{Noun}AddModel`, `{Noun}UpdateModel` and `{Noun}SaveModel` are inputs (add with a
  client id, edit, nested save); `{Noun}{Verb}Request` is a command that is not a resource (`FamilyRegisterRequest`).
- Holds DataAnnotations for shape (`[Required]`, `[StringLength]`, `[RegularExpression]` with `TextPatterns`), never rules
  that need other data.
- Example: `ChildAddModel`, `ChildModel`.

**Profile** (`ApiProfile`, `Mapping/`)
- Meaning: the one Mapster `IRegister` for API model ⇄ service model. Only a mapping that is not by name goes here.
  `*Profile` names only these classes.

**Resolver** (`HttpIdentityResolver`, `Auth/`)
- Meaning: resolves a value from the ambient context, here the caller from the token, behind a Core interface
  (`IIdentityResolver`).

**ExceptionHandler** (`ProblemExceptionHandler`, `Exceptions/`)
- Meaning: the one place a `LanternException` becomes an HTTP problem code. A new
  `LanternErrorCode` adds one line here.

**Options** (`{Section}Options`, `Configuration/`) **(tested)**: see the Core layer. API-only settings
(`FirebaseOptions`, `RateLimitOptions`) live in `Lantern.Api/Configuration`.

**Log** (`Log`, `Logging/`): one `static partial` `[LoggerMessage]` class per project. It logs ids and counts only.

## Function layer: `apps/lantern-api/Lantern.Functions`

**Function** (`{Verb}{Noun}Function`) **(tested: one per `ActionType`, named after it)**
- Meaning: one subscriber, and its business logic. It reads its own queue (`%Actions:{Verb}{Noun}Queue%`) through a
  `[RabbitMQTrigger]` method that calls `ExecuteAsync(body, context)` and returns what it returns (a `[RabbitMQOutput]` to the parking queue), and finishes the action in `HandleAsync(payload)`, with steps
  that are safe to repeat. The broker, not code, decides which Function gets a message. There is no dispatcher and no
  separate handler class (D123).
- Base: `ActionFunction<{Verb}{Noun}Payload>`; the base decodes the body, skips an action whose ledger row is gone or already lists
  this Function, and records the Function's done marker after `HandleAsync`. The marker is the class name without
  `Function` in kebab-case (`RemoveWorkspaceFunction` is `remove-workspace`), so each subscriber of a key needs a distinct class name. A delivery that has already been retried `Actions:RetryLimit` times (counted from `x-death`) is returned to be parked, and the action stays on the ledger for the API's resend. Any other body that is not an action throws, so the broker retries it, and parks it at the limit.
- Calls repositories and stores (or services); never the ledger, never HTTP. The trigger attribute is the only broker
  type, and an architecture test confines it to `*Function` classes.
- Registered in `FunctionsModule` with `TryAddScoped` so the in-process tests can resolve it.
- Example: `RemoveWorkspaceFunction`, `RemoveFamilyFunction`.

**Delivery shape** (`DeliveryProperties`, `DeliveryHeaders`, `DeliveryDeath`, `Lantern.Functions`) **(not suffixed, like `ActionMessage`)**
- Meaning: the broker headers a delivery carries, only as far as `ActionFunction` reads them: the `x-death` list and each entry's `count`, from which it counts the retry cycles. Internal; deserialized with `IJsonService` from the trigger's `BasicProperties` binding value.

## Service layer: `libs/Lantern.Base`

**Service** (`I{Noun}Service` / `{Noun}Service`, `Services/`) **(tested)**
- Meaning: the business operations on one service model, always inside the caller's Family. It owns validation,
  normalization and the order of storage calls and event recording.
- Base: `ServiceBase<{Noun}, I{Noun}Repository>`; the interface derives `IServiceBase<{Noun}>`. Override only what
  differs; use the base's `Repository`, `Families`, `Identity` and `FamilyIdAsync`.
- A model with no logic beyond Family scoping has **no** service class: the open generic `IServiceBase<T>` serves it.
- Never: Azure SDK types, row keys, ciphertext, HTTP types.
- Registered scoped in `BaseModule`.
- Example: `ChildService`, `FamilyService`.
- A service over no stored model has no repository and no `ServiceBase` either: `OneTimeCodeService` keeps nothing and knows no operation. It signs and checks a challenge and a proof with `ICryptoService` (a keyed HMAC per purpose); `SecurityController` serves it, and a service such as `ChildService` asks it for the proof of its own operation and target before it acts.
- A read-only view over shared content has no repository of its own and so no `ServiceBase`: `SubjectService` looks the Child up
  through `IServiceBase<Child>` (which scopes it to the caller's Family), reads the Family's Board through `IServiceBase<Family>`
  and reads the class document of that Board and Class through `IContentRepository` (D138). One document serves the Child's
  Subjects, a Subject's Chapters and the place of a Chapter in its Subject, so the three share one guard and one service. It also
  reads the Chapters' progress (`IPlanProgressRepository`) for the Chapters list, and takes each Chapter's Concept count from
  the class document, never from its Plan (D155).
- A service over progress rows has no `ServiceBase` either: `PlanProgressService` (an `IPlanProgressService`, which is an `IProgressService<PlanProgress>` plus the Concept write `ConceptOpenedAsync`, keyed by `ProgressKind.Plan`) tracks the progress of a Plan only, Attempts, Concept stages and history included, and is served by `PlansController`; it writes the Plan cycle through
  `IPlanProgressRepository`. It asks `ISubjectService` for the Child's Plan, so the Child, Class and Plan guards live in one place.

**Interactor** (`I{UseCase}Interactor` / `{UseCase}Interactor`, `Lantern.Base/Interactors/`)
- Meaning: one use case that orchestrates several services, when putting it in one service would make that service
  depend on its peers or grow past one responsibility, for example one use case over several services, called by its
  controller.
- Depends on services (and resolvers), never on repositories directly.
- Example: `EraseFamilyInteractor` erases the Family through `IFamilyService`, then has `ISubjectService` forget the content
  kept for it (D143). See [`recipes.md`](recipes.md#interactor) for when to add another.
- Not this: validation strategies are named `*Validator`, never `*Interactor`.

**Validator** (`{Noun}Validator : IValidator<{Noun}>`, `Validation/`) **(tested)**
- Meaning: checks one service model against the product rules and throws a `LanternException` (`InvalidRequest`, or the specific code) on the first failure.
  One validator per model; a composite model's validator calls its parts' validators (`RegistrationValidator` uses the
  Child rules).
- Registered as a singleton `IValidator<T>` in `BaseModule`.

**Normalizer** (`I{Noun}TextNormalizer` / `{Noun}TextNormalizer`, `Validation/`)
- Meaning: puts input into its stored form (trim, collapse whitespace, empty to null) before validation and storage.
- Example: `ChildTextNormalizer`.

## Core: `libs/Lantern.Core` (framework and contracts)

**Service model** (`{Noun}`, `Models/`)
- Meaning: what services and repositories exchange. Plaintext, no storage detail. Implements `IFamilyModel` when it
  belongs to a Family. Examples: `Child`, `Family`, `Parent`, `Registration`.
- A read-only view that is never a stored row (`Subject`, `Chapter`, `Page<T>`) is a sealed class with get-only properties and does not implement
  `IFamilyModel`; the manifest that carries it is `ClassManifest`, deriving `Manifest` (the schema check), and made of
  `ClassSubject` (a Subject with its Chapters, as the build writes it).

**Base** (`ServiceBase<T>`, `IServiceBase<T>`, `IRepositoryBase<T>`)
- Meaning: the generic behaviour every resource gets for free. `*Base` marks a class meant only to
  be derived or a contract every type of its kind shares.

**Repository contract** (`I{Noun}Repository`, `Repository/`)
- Meaning: the storage operations a service may ask for, beyond `IRepositoryBase<T>`. The contract lives in Core; the
  class lives in `Lantern.Repository`.

**Store contract** (`I{Noun}Store`, `Repository/`): the same for Blob storage (`IWorkspaceStore`, `IBoardMediaStore`).

**Check repository contract** (`ICheckRepository`, `Repository/`): a Check through its four steps. `GetAsync(childId, checkId)` returns the `CheckPaper`; `CreateAsync`, `AnswerAsync`, `AssessAsync` and `LockAsync` each write one step's section and return the `CheckPaper`, and a repeat changes nothing (D156).

**Content repository contract** (`IContentRepository`, `Repository/`): the reads of a Board's shared content in Cosmos DB. `ClassAsync(familyId, board, classLevel)` returns the Class manifest of the class document, and throws `ContentNotReady` when the Class is not loaded. `PlanAsync(familyId, board, classLevel, chapterId)` joins the `plan:` and `chapter:` documents into the Plan's Concepts (`IReadOnlyList<ChapterPlan.PlanConcept>`), and throws `PlanNotFound` when the Chapter has no Plan (D141, D143). `ForgetFamily(familyId)` drops everything kept for the Family, on Family erase.

**Calculator** (`I{Noun}Calculator` / `{Noun}Calculator`, `Service/`)
- Meaning: pure computation that more than one service shares, behind an interface. No storage, no
  state, no I/O. It is how shared logic stays out of static helpers (CODING_STANDARDS.md).
- Example: `PageCalculator` cuts a list into a page and issues and reads its cursor; `SubjectService` uses it for Subjects and
  Chapters. Registered as a singleton in `CoreModule`.

**Json service** (`IJsonService` / `JsonService`, `Service/`) **(tested: the only code that calls the JSON serializer)**
- Meaning: the one place that turns JSON text into a class and back, with one set of options (camelCase, any case on read,
  compact; `SerializeIndented` for files people read). Null or empty text reads as null; bad JSON throws. Registered as a
  singleton in `CoreModule`.
- JSON is data: read it into the class that has its shape, change that object, and write it back. Never walk a `JsonNode`
  to copy values into a class.
- Example: `ContentRepository` reads the class document through it; the publisher, the publishing service and the
  Functions use it for the message.

**Generator** (`I{Noun}Generator` / `{Noun}Generator`, `Service/`) **(tested through the endpoints that use it)**
- Meaning: the one source of values that must be random, behind an interface, so a test can fix them. No storage, no I/O besides the random source. It is how a service gets a One-time code or a nonce without calling the random API itself.
- Example: `OneTimeCodeGenerator` makes the 6-digit code and the nonce. Registered as a singleton in `CoreModule`.
- Not a Calculator (that is pure) and not a Factory (it builds no object graph).

**Layout** (`ContentLayout`, `Lantern.Core/Storage/`) **(tested: pinned; the only code that names Workspace and master paths)**
- Meaning: the Workspace prefixes (`{familyId}/`, `{familyId}/{childId}/`), the Board master names the local stack reads
  (`refined/`, `manifest/class-N.json`), the Class manifest schema id, and the class key and id of a class document in Cosmos
  DB (`cbse-3`, `class:cbse-3`), and the id of a Check document (`check:{CheckId}`). They are
  a contract with the content in the Board containers and with what is already stored, so they are not settings (D36). They live in
  `content-layout.json` beside the class, embedded in `Lantern.Core` and read once by `ContentLayout.Load(IJsonService)`, which refuses a
  missing or empty name (D144), instead of as literals in the store.
- The loaded instance registered as a singleton in `CoreModule`, injected into `WorkspaceStore` and `ContentRepository`; a model that needs a schema id is
  handed it (`EnsureValid(layout.ClassManifestSchema)`). Tests that pin the real names write them as literals on purpose.
- Not for environment values (those are Options) and not for fixed sets of values (those are enums).

**Ledger** (`IActionLedger`): the record of accepted events. A subscriber records its done marker on the row; a row with a marker expires after `Actions:DoneExpiry`. A row without one is resent when the API starts: after `Actions:ResendAfter` if the broker never confirmed it (`ConfirmedAt` is empty), after `Actions:ResendConfirmedAfter` if it did (D132, D133).

**Action types** (`Actions/`)
- `ActionType`: the enum of events, each with a kebab-case wire name (`remove-workspace`). **(tested: pinned)**
- `{Verb}{Noun}Payload`: the record an event carries. **(tested: one per `ActionType`)**
- `ActionMessage`: the envelope (id, type, JSON payload, trace parent). Its type is the routing key.
- `IActionPublisher` / `ActionPublisher`: `RecordAsync` writes the ledger row (the commit point); `SendAsync` publishes it to
  the exchange under the wire name and logs, never throws, on failure.

**Generic external service** (`I{Resource}Service` / `{Resource}Service`, or `I{Resource}Client`)
- Meaning: the one gateway to an external resource, knowing nothing of what it carries. `RabbitMqPublishingService` publishes any model to any exchange under a key; `AcsEmailService` (`IEmailService`) sends one plain-text email through Azure Communication Services and turns a refusal into `EmailNotSent`;
  `CryptoService` holds the uid hash and seals and opens signed, short-lived tokens bound to a Parent (Lantern holds no Family key, ADR-0010; D126). **(tested: each Azure client has one owner)**

**Resolver contract** (`IIdentityResolver`): the caller, resolved per request by the host.

**Exception** (`LanternException`, `Exceptions/`)
- Meaning: the one exception for a failure the caller must see. A `LanternErrorCode` (in `Constants/`) says which
  condition; `ProblemExceptionHandler` maps each code to a status and a problem code. Name the condition
  (`ChildLimitReached`), not the status code. A new condition is a new `LanternErrorCode` member and one line in the
  handler, never a new exception class.

**Options** (`{Section}Options` with `const string SectionName`, `Configuration/`) **(tested: no defaults)**
- Meaning: one configuration section, bound and validated with DataAnnotations; the host calls `ValidateOnStart`.
  Values come from the bicepparam ([D36](../ideation/decision-log.md)).

**Module** (`{Layer}Module.AddLantern{Layer}()`): the one DI registration per project. `CoreModule`, `RepositoryModule`, `BaseModule`, `FunctionsModule`.

**Enum** (`{Noun}Type`, `{Noun}Status` or `{Noun}Code`, `Constants/`, namespace `Lantern.Core.Constants`): a fixed set of
values. `ActionType`, `ChildStatus`, `BoardType`, `LanternErrorCode`. Every enum is a
constant, so every enum lives in `Lantern.Core.Constants`. Never a static class of string constants.

**Manifest** (`{Noun}Manifest`, `Models/`)
- Meaning: a derived, versioned JSON document that is read back as a model: `ClassManifest` (the Subjects and Chapters of one
  Board and Class, made by the build and held in the class document in Cosmos DB). It checks its `schema` and refuses one it
  does not know.

## Repository layer: `libs/Lantern.Repository` (storage only)

**Repository** (`{Noun}Repository`, the root folder) **(tested: named after its model and entity)**
- Meaning: stores one service model. Maps it to its entity and back (locked values pass through untouched), and applies the storage rules
  that need atomicity (a transaction, a row lock, a unique key).
- Base: `BaseRepository<{Noun}, {Noun}Entity>`; supply `NotFoundCode` and `WithId(rows, id)`, and override
  only operations whose storage rules differ. Every query starts from `Implicit(familyId)`, the Family filter.
- Registered scoped in `RepositoryModule`, plus a forward from `IRepositoryBase<{Noun}>`.
- Example: `ChildRepository` (the limit of six under a lock on the Family row), `FamilyRepository` (registration in one transaction).

**Content repository** (`ContentRepository`, no base class) **(tested: the only `CosmosClient` holder; it and the Check repository are the only `Container` holders)**
- Meaning: reads the `content` container by id and partition, never by query, with the stream API, and deserializes through
  `IJsonService`. It refuses a document with no manifest, an unknown schema or counts that do not match. It keeps each Class manifest
  and Plan it found per Family in its own size-limited `MemoryCache` (D143): half the Class's Chapters per Family, most
  recently opened first (`FamilyCache`), dropped after the keep time unused (`Cosmos:ContentKeptMinutes`) or when the Family is erased, at most `Cosmos:ContentKeptEntries` entries in all; content not found is read again next time. Registered scoped in
  `RepositoryModule` over the singleton `CosmosClient`, which signs in with the managed identity, or with the emulator key when `Cosmos:Key` is set.

**Check repository** (`CheckRepository`, no base class) **(tested: the only holder of the `checks` container)**
- Meaning: stores a Check through its four steps (D156). It holds the `checks` `Container`, partitioned on `/childId`, and
  reads a `check:{CheckId}` document (`ContentLayout.CheckDocumentId`) by id within its Child's partition, never by query.
  `CreateAsync` creates the document with its `created` section; `AnswerAsync`, `AssessAsync` and `LockAsync` each add their
  section when the document is at the step before, replacing it with its ETag. Every write returns the `CheckPaper`, mapped
  by `IMapper`. A repeat of the step the document is already at changes nothing and returns it as stored; an earlier step,
  a later one, or a write that loses on its ETag throws `CheckOutOfStep`; an id not in the Child's partition throws
  `CheckNotFound`. The step is read from the sections present (`CheckPaper.Step`). Registered scoped in `RepositoryModule`
  over the singleton `CosmosClient`, with the container named by `Cosmos:ChecksContainer`. #243 adds the SQL stamps to this
  class, so the order "Cosmos DB first, then SQL" lives in one place.

**Cosmos document reader** (`CosmosDocumentReader.ReadDocumentAsync<T>`, internal static) and **Stored document**
(`StoredDocument<T>`): the one point read both Cosmos DB repositories use. It reads a document by id and partition with the
stream API, deserializes it through `IJsonService`, and returns it with its ETag, or null when it is not there; each
repository decides what a missing document means.

**Document** (`{Kind}Document`, `Documents/`, internal)
- Meaning: the stored shape of a Cosmos DB document, the counterpart of an Entity. It holds only the fields the repository
  reads (`ClassDocument.Manifest`). Example: `ClassDocument`, `PlanDocument`, `ChapterDocument`, and `CheckDocument`, the one the apps write. A part of a document is a
  `{Noun}File` class nested inside its document, named for the content file it was loaded from
  (`PlanDocument.PlanConceptFile`, `ChapterDocument.RefinedConceptFile`, `ChapterDocument.QaFile`), so each document is one file.
  A model or API model made only of parts of one Plan nests them the same way (`ChapterPlan.PlanConcept`,
  `ChapterPlan.RecallQuestion`, `ChapterPlanModel.PlanConceptModel`).

**Entity** (`{Noun}Entity`, `Entities/`) **(tested: internal)**
- Meaning: the stored row shape of one SQL table. A row with a Family id implements `IFamilyEntity`, a progress row that
  reaches its Family through its Child implements `IChildEntity`; personal text is the string the phone locked. Internal,
  never returned.

**Context** (`LanternContext`, the root folder, internal) **(tested: held only by `UnitOfWork<TEntity>`)**
- Meaning: the EF Core `DbContext`: tables, keys and which strings are `varchar`; names follow EF Core's PascalCase. Scoped. No query is written here.

**UnitOfWork** (`UnitOfWork<TEntity>`, `UnitOfWork/`)
- Meaning: the only class that holds the Context and sends SQL. One open generic, registered scoped in `RepositoryModule`.
  It offers untracked queries (`EmptyQueryable`), adds, set-based updates and deletes, `TryAddAsync` (false on a
  duplicate key), `TransactionAsync`, and `LockAsync(rows, column)`, which locks rows until the transaction ends by
  writing a column to itself, so concurrent writers wait (refused outside a transaction).

**Filter** (`BaseDataFilter<TEntity>`, `Filter/`) **(tested: every Family query goes through it)**
- Meaning: the implicit Family filter. `Implicit(rows, familyId)` filters on `FamilyId` and refuses an empty id.
  One open generic, singleton. The Family id is passed in, never read from the request, because Functions have no caller.
  `ChildDataFilter<TEntity>` is the same rule for progress rows: it keeps the rows of the Family's Children.

**Store** (`{Noun}Store`) **(tested: the only Blob client holder)**
- Meaning: the Blob counterpart of a repository. `WorkspaceStore` sweeps a Child's or a Family's Workspace prefix.
  `BoardMediaStore` streams a Concept's `video.mp4` or `poster.webp` from the Board's container (`ncert`, `ssc`), named by
  a `ConceptMediaRef`, and throws `MediaNotFound` on 404. The architecture test lets any class whose name ends in `Store` hold a Blob client (D141).

**Ledger** (`ActionLedger`): the `ActionLedger` and `ActionDone` tables. A subscriber that finished adds its own `ActionDone` row, so markers never race; `ConfirmedAt` is set with `LastSentAt` when the broker confirms a publish. Belongs to no Family, so it uses no filter.

**Progress repository** (`IProgressRepository<TProgress>` is generic over the kind of progress, with a target id, the entity the progress is bound to, and a content id, what is being worked through: for a Plan the Chapter and the Plan. `PlanProgressRepository` is the Plan's, no base class): a Child's Attempts at a set of Chapters, read as one EF Core projection over the progress tables (ADR-0021): `AttemptsAsync` with each Attempt's answers, `AttemptSummariesAsync` with only the count of checked Concepts, worked out in SQL, for lists. Purpose-built, like `ActionLedger`. Progress rows carry no Family id, so they go through `ChildDataFilter<TEntity>`, which joins `Child`; `Plan` rows are shared by every Family.

**Profile** (`RepositoryProfile`): the one Mapster `IRegister` for service model ⇄ entity. Only what is not by name goes
here (the Board, stored as text).

**Attribute** (`{Meaning}Attribute`)
- Meaning: declarative metadata a framework class reads by reflection, so the rule sits on the thing it describes
  (for example a role check on endpoints, or translation and audit markers on models). Lantern has none
  today. A new attribute lives beside the code that reads it.

## Kinds Lantern does not use

These are decided, not missing. Use the Lantern alternative.

| Kind | What it would do | Lantern instead |
|---|---|---|
| `*Security : ServiceAccessControlBase<T>` | Per-model access checks before a save or remove | Family scope in `ServiceBase`. Add a `{Noun}Security` only when a rule goes beyond "same Family" (for example, Parent roles) |
| `*Job` (Quartz) | Runs scheduled work | An event and a Function; no timers (D31) |
| `*Middleware` | Handles HTTP pipeline concerns | ASP.NET's built-ins plus `ProblemExceptionHandler` |
| `*Helper`, `*Utils` | Collects static helpers | An injected interface (CODING_STANDARDS.md: inversion of control) |

When another conventional kind becomes necessary (`*Transformer`, `*Generator`, `*Converter`, `*Result`, `*Factory`),
introduce it behind an interface, in the layer whose concern it is, and add it to this glossary in the same PR.
