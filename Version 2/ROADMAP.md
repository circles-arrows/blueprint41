# Blueprint41 version 2 – Roadmap

Planned and open work for Blueprint41 version 2. For the current design see [ARCHITECTURE.md](ARCHITECTURE.md).

## Priority key

- 🟠 **ORANGE — Must be in the first release.** Core correctness, compatibility, or a feature already promised as central to v2.
- 🟡 **AMBER — Really good if included.** Important quality and polish, but can ship later with a clear decision or limitation.
- 🟢 **SAGE GREEN — Nice to have.** Useful improvements that are not needed to make the current solution practical.
- 🟦 **TEAL — Not important for the first release.** Low-priority or optional extensions.

## 🟠 Must be in the first release

### No blocking database calls from Async flavored code (in progress)

Validate that no code path leads from the Async flavor API surface to a blocking database call. Async support is the headline goal of v2, so the contract needs to hold before release. Tracked in its own work item: [work-item-async-validation.md](work-item-async-validation.md).

### Opt-in type conversions, registered in upgrade scripts

**Today:** some types are always converted to a different stored type (e.g. `DateTime` to `long`, `decimal` to `long`, `Guid` to `string`). The converters live in `Blueprint41.Schema\TypeConversion`. They are registered process-wide through `[assembly: Conversion(...)]` attributes, both the built-in ones in `Blueprint41.Schema\Properties\AssemblyInfo.cs` and user-defined ones. `Conversion.GetAssemblies()` discovers them by scanning the entry assembly and its references.

**Goal:** conversions are explicit, opt-in parts of the model, switched on in an upgrade script. For example, `DateTime` is only stored as `long` when the model opts in because it targets a Neo4j version that does not support the native datetime type. This changes persisted-data behavior and should be settled before the public contract is released.

- **Storage conversions** (`DateTime`, `decimal`, `Guid`, and user-defined conversions) still ship as converter classes, but are off by default. A script switches them on explicitly, e.g. `Refactor.ApplyConversion<DateTimeToLong>()` or `RegisterConversion<TFrom, TTo>(to, from)` for a lightweight user conversion; the exact API is still to be decided. It belongs on the refactor API because it changes how data is stored.
- **Built-in plumbing conversions** (the generated List/Dictionary converters in `ListAndDictConverters.cs`) stay automatic and internal.
- **Assembly scanning goes away.** No more `[assembly: Conversion]` discovery, so results no longer depend on the entry assembly (e.g. test hosts), startup gets cheaper, and trimming/AOT is no longer blocked.
- **Conversions become per model** instead of process-wide static state (`registeredConverters` and the converter cache). Call sites that use the static `Conversion.Convert(...)` (persistence providers, `QueryTranslator`, query parameters) need access to the model's conversion registry. This is the bulk of the work.

Because the conversion is registered in a script, the model knows from which version on a type is stored differently, and the generator sees it automatically.

**Later:** a model-wide refactor action that switches a conversion off again and data-migrates every stored value of that type to the native type. Switching a conversion on in a later script against an existing database must likewise either migrate the existing values or be refused.

**Migration from v1:** v1 databases store `DateTime` as `long`. Migrated models must switch the v1 conversions on in their first script, possibly through a one-liner such as `UseV1Conversions()`. Provide and test a clear migration recipe.

### Separate data and schema migration scripts

Replace `DataMigrationScope` and its `DataMigration.Run` blocks with a `DataMigrationAttribute` on versioned upgrade scripts. A marked script is a data migration; an unmarked script is a schema migration. This separates dependent data migrations and refactors into ordered scripts instead of mixing independently committed refactor batches with uncommitted data changes in one script.

- Preserve version ordering and construct the in-memory model from schema scripts. Data scripts run only when a database is attached and their version has not yet been applied.
- Decide how data scripts access raw Cypher and dynamic entities after removing `DataMigrationScope`, and prevent model changes in data scripts. Migrate existing scripts and tests to the new API.
- Redesign script transaction boundaries and recovery: data changes and the version record should commit together where practical, while schema refactor batches must remain independently committed and restartable. Resolve visibility and ordering between scripts for Neo4j and Memgraph, including Memgraph snapshot isolation.
- Define how large custom data migrations can be batched without exhausting transaction memory, including their retry and partial-progress semantics. Verify crash recovery, idempotence, constraint handling, and both databases with focused tests.

### Only one application instance upgrades the database

When several instances of an application start at the same time against the same database (e.g. web servers behind a round-robin load balancer after a deployment), only one of them should run the database upgrade. The others block until it is finished, then continue with the upgraded database. Treat this as a first-release requirement for multi-instance production use; if implementation is deferred, v2 must instead clearly state and enforce/document the single-upgrader deployment requirement.

This lock does not stop existing application traffic. The deployment contract separately requires the operator to stop application traffic for the entire upgrade; this is not enforced by Blueprint41.

**Today:** there is no cross-instance protection.
- `QueryTranslator.HasScript` reads the `RefactorVersion` node without a lock.
- Every script then runs in its own transaction and `CommitScript` writes the version afterwards, so two instances can both decide a script is new and both run it.
- `ApplyConstraints` and `ApplyFunctionalIds` can also run concurrently. On Memgraph the schema is even cleared before each script.

**Design points:**
- **Lock scope:** the upgrade spans several transactions (one per script, separate refactor transactions, and schema changes that cannot share a transaction with data changes). A plain write lock inside a single transaction therefore cannot cover the whole upgrade. Options:
  - a lease stored on the node (e.g. `LockedBy` = instance id, `LockedUntil` = timestamp), taken with an atomic conditional update;
  - a separate long-running transaction that holds a write lock on a dedicated lock node, not on `RefactorVersion` itself, to avoid deadlocking with `CommitScript`.
- **Waiting instances:** poll (or block on the lock) until the lease is released, then re-check `HasScript`. Scripts are always executed in memory, so the model is built either way.
- **Crash safety:** a lease must expire, or be renewed by a heartbeat, so that a crashed upgrading instance does not block every other instance forever. Scripts that already committed stay committed; the next instance continues from the last applied version.
- **Fast path:** if all scripts are already applied, the lock is only needed for work that still runs on start-up (`ApplyConstraints`, the periodic functional id refresh), or that work moves inside the lock as well.
- **First start on an empty database:** creating the lock node itself must be race-free (e.g. `MERGE` plus a uniqueness constraint).
- **Memgraph:** check which locking guarantees Memgraph offers for the chosen approach.
- **Configuration:** a lock timeout and logging/diagnostics, so instances waiting for the upgrade can report it.

### Documentation generation

Generate documentation of the model (entities, properties, relationships, static data, ...) as a main feature of v2. SubModels (named, ordered groups of entities with an explanation) are the main structuring mechanism for this documentation, so this also makes SubModels more useful. This is a first-release requirement while model documentation remains a stated main feature of v2; otherwise, move it out of the v2 promise and defer it.

### First-release verification

Run release-focused tests against the combinations v2 claims to support: target frameworks, Blocking and Async APIs, and Neo4j and Memgraph. Add a consumer smoke test that packs/installs the NuGet packages and builds a small application, verifying the package IDs, dependency chain, and generated README metadata from a consumer's perspective.

## 🟡 Really good if included

### Phase out `EventOptions.GraphEvents`

v2 supports entity `OnNew` and transaction `OnBegin`, `OnBeforeFlush`, `OnBeforeCommit`, `OnAfterCommit` and `OnAfterRollback` events. The old `OnCommit` event was replaced by `OnBeforeCommit` and `OnAfterCommit`; the v1 graph (property/relationship change) events were dropped on purpose. `EventOptions.GraphEvents` (and `AllEvents`, which includes it) and `Transaction.FireGraphEvents` are leftovers and should be removed before the public API is frozen. Note that `GraphEvents` is still the default parameter value of `Transaction.Execute(...)`, `Transaction.Execute<T>(...)` and `IEntityAdvancedFeatures.Activator(...)`; those defaults need a replacement (probably `EntityEvents`) without changing which events fire.

### Custom task scheduler

Review the custom task code in `Blueprint41.Driver\Core` (`CustomTaskScheduler`, `CustomThreadSafeTaskScheduler`, `CustomTask`, `CustomTaskQueue`, `CustomTaskRunner`, `CustomTaskQueueOptions`) against how .NET expects a `TaskScheduler` to be implemented. This scheduler drives `Driver.RunBlocking`, which the whole Blocking flavor runs on. It seems to work correctly, but it was originally written for another project without good documentation, by reverse engineering, so it probably doesn't follow the intended `TaskScheduler` patterns everywhere. Points to check include `QueueTask`, `TryExecuteTaskInline`, `GetScheduledTasks`, the sync-over-async blocking, deadlock safety and disposal.

### Decide and document transaction retry semantics

`TransactionData` is shallow-snapshotted before commit retries, so mutations to objects stored as values are not rolled back with the dictionary entries. The README describes this behavior; decide whether it is the intended public contract and ensure the retry/handler behavior is clear before release. Deep-clone support remains optional (see **Deep-cloneable transaction state** below).

### Broader test coverage

Expand unit tests for both Blocking and Async flavors and both Neo4j and Memgraph. The `Blueprint41.Driver` facade also needs tests for more of its surface (`Driver`, `DriverConfig`, `ResultCursor`, `ResultSummary`, `Counters`, `Notification`, `INode`, `IRelationship`, ...); see `Blueprint41.Driver\_read-me.txt` for the detailed list and types not fully wrapped yet (`ConfigBuilder`, `Category`, `Severity`, `CertificateTrustRule`, `ServerAddress`, `TrustManager`).

### Remove the remaining blocking test helper

`Blueprint41.UnitTest\Tests\Async\TestRelationships.TestData.cs` still has a blocking method (`//TODO: REMOVE BLOCKING METHOD`).

## 🟢 Nice to have

### Type-safe queries in sessions

**Goal:** allow type-safe Cypher queries to be constructed, compiled and executed in a blocking or async `Session` without requiring an ambient `Transaction`. Keep the existing transaction behavior, including OGM entity mapping and transaction lifecycle events.

**Today:** `Session` executes raw Cypher through the driver session, but the query builder, compilation and execution use `TransactionBase.RunningTransaction`. `Cypher.Query` / `SubQuery`, `CompiledQueryInfo` / `FieldInfo`, `QueryExecutionContext` and query string rendering all depend on the transaction for the persistence provider, conversions or execution. OGM node mapping also needs the transaction's identity map, even for read-only entities. The default query result mapping is `AsReadOnlyEntity`.

**Design and verification:**

- Consider a shared, potentially internal static `Session.StatementRunner` selector instead of requiring `Transaction.RunningTransaction` at query call sites. One candidate is `Transaction.Current ?? Session.Current ?? throw ...`, preferring an ambient transaction and falling back to a session. The existing blocking and async flavors implement different interfaces (`IStatementRunner` and `IStatementRunnerAsync`), and `SessionBase` already has an instance `StatementRunner` for the underlying driver, so choose names and return types accordingly. A runner alone does not provide the model or persistence provider needed for compilation and conversions.
- Use the selected scope's model and persistence provider consistently for translation, parameter and result conversions, compilation, rendering and execution. Decide how compiled queries and execution contexts bind to a model and what happens if they are reused under another scope or model.
- Define scope selection when a session and transaction are both ambient, including nested scopes for different models or flavors; do not silently run against the wrong database. In particular, validate whether transaction-first selection is appropriate for nested scopes rather than assuming it always is. Preserve blocking/async flavor checks and sequential-use requirements.
- Support scalar and other non-OGM results and `NodeMapping.AsRawResult` in sessions. Decide how to handle the default `AsReadOnlyEntity` and `AsWritableEntity` modes: OGM entities remain transaction-bound unless a separate detached-entity design is agreed. Reject unsupported mapping before issuing a mutating query, rather than silently changing its result type or failing only after execution.
- Session statements use implicit auto-commit transactions, not a single transaction covering the whole session. Verify commit, error and result-consumption behavior for Neo4j and Memgraph; do not raise explicit transaction lifecycle or entity initialization events for session statements. For Neo4j, consuming the result is necessary to ensure an implicit transaction has committed ([driver manual](https://neo4j.com/docs/dotnet-manual/current/query-advanced/#_implicit_or_auto_commit_transactions)).
- Test both flavors and databases, query construction, parameters and conversions, scalar/raw node and list results, unsupported entity mapping, scope/model selection, failure and auto-commit behavior, and existing transaction-based query and OGM paths. Explicitly decide how query execution respects `OnNew` and transaction-event guards if both kinds of scope are ambient.

### Transaction and flush statistics

Consider exposing statistics to transaction event handlers, including loaded, inserted, updated and deleted nodes and added or removed relationships. This is deferred from the transaction-event redesign because the meanings and collection mechanisms need more work.

- Distinguish OGM-tracked operations from driver-reported database counters; raw and type-safe Cypher can perform changes outside OGM, and combining both sources risks double-counting.
- Driver counters expose nodes and relationships created and deleted, and properties set, but not nodes loaded or numbers of updated nodes or relationships. A property count is not an updated-object count.
- Result statistics require consuming the cursor. Find a way to capture summaries without discarding rows or changing caller-visible cursor behavior, including when a caller does not consume a result.
- Decide whether counts represent distinct objects or operations. One option is per-flush operation counts, summed across the transaction, so an insert and a later update both count; decide how to account for queries outside flushes.
- Define what each event can observe: before-flush handlers cannot see the outcome of that flush; after-commit and after-rollback handlers must distinguish committed and rolled-back work. Define how failed attempts and retries affect totals.
- Verify counter availability and semantics for Neo4j and Memgraph, and represent unavailable information explicitly rather than reporting misleading zeroes.

### Deep-cloneable transaction state

Consider replacing the transaction event state dictionary with an abstract `TransactionState` type that lets the application supply a deep-clone operation. Retry snapshots of a dictionary are shallow: mutations to objects stored as values survive a retry even when dictionary entries are restored. Define the state lifetime, clone contract, retry behavior and migration from dictionary-based state before adopting this design.

### Explicit display and sensitive properties

Allow upgrade scripts to designate an entity's display property explicitly, with the current rule-based selection as a fallback. Consider marking properties as sensitive so diagnostic output can omit or redact them, and investigate optional database encryption for those properties. Encryption needs a separate design, including key management; marking a property sensitive alone would not guarantee encryption.

## 🟦 Not important for the first release

### Query-execution hooks

Investigate opt-in hooks for observing query execution across raw Cypher and type-safe queries, for both sessions and transactions. These are query-level observations, not substitutes for transaction lifecycle events or OGM change events: direct Cypher mutations bypass entity tracking and do not fire `OnNew`.

- Identify the correct shared execution boundary, including OGM-generated statements and internal schema/refactoring operations; decide which are in scope and avoid duplicate notifications when a type-safe query reaches the raw runner. Consider how hooks relate to existing `TransactionLogger` / `AdvancedConfig.CustomCypherLogging` rather than duplicating logging.
- Define events and payloads, registration scope (model, session or transaction), flavor-specific blocking and awaited async handlers, ordering, opt-in overhead, and whether handlers may issue nested queries. Specify how handler failures and reentrancy are handled.
- Distinguish statement submission from result completion and transaction commit. Raw results are streamed and may be partially consumed or abandoned; type-safe query execution materializes results. Do not consume a caller's cursor merely to notify a hook, or report a session statement as committed on `Run` returning a cursor. Define what happens on fetch failure, early disposal and unavailable summaries; preserve result behavior.
- Specify retry and correlation semantics: hooks may observe repeated database attempts, and completion of a statement in an explicit transaction does not imply that transaction commits. Coordinate optional counters with **Transaction and flush statistics** above.
- Treat query text, parameter values and results as potentially sensitive; decide what is exposed by default and how redaction or opt-in works. Cover both flavors, session/transaction paths, results and errors, retries and nested-query behavior with focused tests.

## Decision already made

### NuGet package ids for version 2

Use the `Blueprint41.V2` prefix for the four v2 packages:

- `Blueprint41.V2.Driver`
- `Blueprint41.V2.Schema`
- `Blueprint41.V2.OGM`
- `Blueprint41.V2.Query`

Keep the package versions aligned across these packages. `Schema` depends on `Driver`; `OGM` and `Query` each depend on `Schema`, so NuGet brings in the lower-level dependencies transitively. There is no umbrella/meta package.

The distinct package IDs make the v2 boundary explicit and prevent v1 packages from being upgraded in place by a v2 package. Applications must opt into v2 by referencing the new IDs; the existing v1 package IDs remain separate.
