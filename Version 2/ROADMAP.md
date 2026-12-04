# Blueprint41 version 2 – Roadmap

Planned and open work for Blueprint41 version 2. For the current design see [ARCHITECTURE.md](ARCHITECTURE.md).

## Decisions to make

### NuGet package ids for version 2

All version 2 projects need clearly defined v2 package ids. Today `Blueprint41.Schema` is published as `Blueprint41`, which is probably a leftover from the conversion. The other projects use their project name as package id.

To decide:

- the naming scheme (e.g. `Blueprint41.v2.Schema`, or keep `Blueprint41.*` with major version 2);
- whether there is an umbrella/meta package that references Schema + OGM + Query;
- how v1 users are guided to (or protected from accidentally upgrading to) v2.

## Planned features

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

### Documentation generation

Generate documentation of the model (entities, properties, relationships, static data, ...) as a main feature of v2. SubModels (named, ordered groups of entities with an explanation) are the main structuring mechanism for this documentation, so this also makes SubModels more useful.

### Opt-in type conversions, registered in upgrade scripts

**Today:** some types are always converted to a different stored type (e.g. `DateTime` to `long`, `decimal` to `long`, `Guid` to `string`). The converters live in `Blueprint41.Schema\TypeConversion`. They are registered process-wide through `[assembly: Conversion(...)]` attributes, both the built-in ones in `Blueprint41.Schema\Properties\AssemblyInfo.cs` and user-defined ones. `Conversion.GetAssemblies()` discovers them by scanning the entry assembly and its references.

**Goal:** conversions are explicit, opt-in parts of the model, switched on in an upgrade script. For example, `DateTime` is only stored as `long` when the model opts in because it targets a Neo4j version that does not support the native datetime type.

- **Storage conversions** (`DateTime`, `decimal`, `Guid`, and user-defined conversions) still ship as converter classes, but are off by default. A script switches them on explicitly, e.g. `Refactor.ApplyConversion<DateTimeToLong>()` or `RegisterConversion<TFrom, TTo>(to, from)` for a lightweight user conversion; the exact API is still to be decided. It belongs on the refactor API because it changes how data is stored.
- **Built-in plumbing conversions** (the generated List/Dictionary converters in `ListAndDictConverters.cs`) stay automatic and internal.
- **Assembly scanning goes away.** No more `[assembly: Conversion]` discovery, so results no longer depend on the entry assembly (e.g. test hosts), startup gets cheaper, and trimming/AOT is no longer blocked.
- **Conversions become per model** instead of process-wide static state (`registeredConverters` and the converter cache). Call sites that use the static `Conversion.Convert(...)` (persistence providers, `QueryTranslator`, query parameters) need access to the model's conversion registry. This is the bulk of the work.

Because the conversion is registered in a script, the model knows from which version on a type is stored differently, and the generator sees it automatically.

**Later:** a model-wide refactor action that switches a conversion off again and data-migrates every stored value of that type to the native type. Switching a conversion on in a later script against an existing database must likewise either migrate the existing values or be refused.

**Migration from v1:** v1 databases store `DateTime` as `long`. Migrated models must switch the v1 conversions on in their first script, possibly through a one-liner such as `UseV1Conversions()`. This needs to be documented clearly.

### Only one application instance upgrades the database

When several instances of an application start at the same time against the same database (e.g. web servers behind a round-robin load balancer after a deployment), only one of them should run the database upgrade. The others block until it is finished, then continue with the upgraded database. This needs a database-level lock, probably on (or next to) the `RefactorVersion` node.

**Today:** there is no cross-instance protection.
- `QueryTranslator.HasScript` reads the `RefactorVersion` node without a lock.
- Every script then runs in its own transaction and `CommitScript` writes the version afterwards, so two instances can both decide a script is new and both run it.
- `ApplyConstraints` and `ApplyFunctionalIds` can also run concurrently. On Memgraph the schema is even cleared before each script.

**Design points:**
- **Lock scope:** the upgrade spans several transactions (one per script, separate data migration transactions, and schema changes that cannot share a transaction with data changes). A plain write lock inside a single transaction therefore cannot cover the whole upgrade. Options:
  - a lease stored on the node (e.g. `LockedBy` = instance id, `LockedUntil` = timestamp), taken with an atomic conditional update;
  - a separate long-running transaction that holds a write lock on a dedicated lock node, not on `RefactorVersion` itself, to avoid deadlocking with `CommitScript`.
- **Waiting instances:** poll (or block on the lock) until the lease is released, then re-check `HasScript`. Scripts are always executed in memory, so the model is built either way.
- **Crash safety:** a lease must expire, or be renewed by a heartbeat, so that a crashed upgrading instance does not block every other instance forever. Scripts that already committed stay committed; the next instance continues from the last applied version.
- **Fast path:** if all scripts are already applied, the lock is only needed for work that still runs on start-up (`ApplyConstraints`, the periodic functional id refresh), or that work moves inside the lock as well.
- **First start on an empty database:** creating the lock node itself must be race-free (e.g. `MERGE` plus a uniqueness constraint).
- **Memgraph:** check which locking guarantees Memgraph offers for the chosen approach.
- **Configuration:** a lock timeout and logging/diagnostics, so instances waiting for the upgrade can report it.

## Clean-up

### Phase out `EventOptions.GraphEvents`

v2 supports entity `OnNew` and transaction `OnBegin`, `OnBeforeFlush`, `OnBeforeCommit`, `OnAfterCommit` and `OnAfterRollback` events. The old `OnCommit` event was replaced by `OnBeforeCommit` and `OnAfterCommit`; the v1 graph (property/relationship change) events were dropped on purpose. `EventOptions.GraphEvents` (and `AllEvents`, which includes it) and `Transaction.FireGraphEvents` are leftovers and should be removed. Note that `GraphEvents` is still the default parameter value of `Transaction.Execute(...)`, `Transaction.Execute<T>(...)` and `IEntityAdvancedFeatures.Activator(...)`; those defaults need a replacement (probably `EntityEvents`) without changing which events fire.

## To review

### No blocking database calls from Async flavored code (in progress, first priority)

Validate that no code path leads from the Async flavor API surface to a blocking database call. Tracked in its own work item: [work-item-async-validation.md](work-item-async-validation.md).

### Custom task scheduler

Review the custom task code in `Blueprint41.Driver\Core` (`CustomTaskScheduler`, `CustomThreadSafeTaskScheduler`, `CustomTask`, `CustomTaskQueue`, `CustomTaskRunner`, `CustomTaskQueueOptions`) against how .NET expects a `TaskScheduler` to be implemented. This scheduler drives `Driver.RunBlocking`, which the whole Blocking flavor runs on. It seems to work correctly, but it was originally written for another project without good documentation, by reverse engineering, so it probably doesn't follow the intended `TaskScheduler` patterns everywhere. Points to check include `QueueTask`, `TryExecuteTaskInline`, `GetScheduledTasks`, the sync-over-async blocking, deadlock safety and disposal.

### Concurrent async loads of the same item

When async code loads the same key twice at the same time (non-awaited) within one transaction, both loads complete without error, but the item registered last in the identity map wins (`Transaction.Register(..., noError: true)` replaces the earlier instance). Before the race condition protection was added, the first load won.

Options:

- restore "first load wins": when registering after an async load, return the already registered instance and discard the new one;
- keep the current behavior and document that loading the same item in parallel is a caller error.

### Lock in `Transaction.ApplyFunctionalIdAsync`

`ApplyFunctionalIdAsync` has the `lock (functionalId)` of the blocking version commented out (`//TODO: Fix Lock Issue`), because `lock` cannot contain `await`. An async-compatible lock (e.g. a `SemaphoreSlim` per functional id) is needed.

## Tests

- Improve the test coverage of the unit tests (`Blueprint41.UnitTest.*`) in general, for both the Blocking and the Async flavor and for both Neo4j and Memgraph.
- `Blueprint41.UnitTest\Tests\Async\TestRelationships.TestData.cs`: remove the remaining blocking method (`//TODO: REMOVE BLOCKING METHOD`).
- `Blueprint41.Driver`: the driver facade still misses tests for a large part of its surface (`Driver`, `DriverConfig`, `ResultCursor`, `ResultSummary`, `Counters`, `Notification`, `INode`, `IRelationship`, ...). See `Blueprint41.Driver\_read-me.txt` for the detailed list, together with the driver types that are not (fully) wrapped yet (`ConfigBuilder`, `Category`, `Severity`, `CertificateTrustRule`, `ServerAddress`, `TrustManager`).
