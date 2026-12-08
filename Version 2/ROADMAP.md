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

**Today:** some types are always converted to a different stored type (e.g. `DateTime` to `long`, `decimal` to `long`, `Guid` to `string`). The converters live in `Blueprint41.Schema\TypeConversion` and are registered process-wide. Built-ins and generated List/Dictionary converters are registered directly; applications register custom directional converters at startup using `Conversion.Register`. `PersistenceProvider` already provides the storage-conversion entry points through `ConvertToStoredTypeCache`, `ConvertFromStoredTypeCache`, `ConvertToStoredType` and `ConvertFromStoredType`, but uses separate directional converters.

**Goal:** storage conversions are explicit, opt-in parts of the model, registered in upgrade scripts. Separate general directional value conversion from the paired conversion that defines a property's database representation. The three ordered work items below define the path to the public contract.

#### 1. Remove reflection-based conversion discovery (done)

Assembly scanning and `[assembly: Conversion(...)]` discovery have been removed. Built-ins keep their current storage behavior, while custom converters must be registered explicitly before any conversion is used; duplicate and late registrations are rejected. General `Conversion<TFrom, TTo>.Convert(value)` remains directional. Removing assembly discovery does not remove all reflection or other trimming/AOT obstacles in conversion execution.

#### 2. Introduce paired, model-scoped storage conversions (in progress)

- `StorageConversion` and `StorageConversion<TModel, TStorage>` now provide the paired contract, with built-in `DateTime`/`long`, `decimal`/`long` and `Guid`/`string` implementations. Here `TModel` is the property's CLR type, not the datastore model class. The object-based methods propagate null. The built-in paired converters call the shared conversion algorithms directly, without consulting the process-wide conversion registry. A provider-local registry resolves paired converters by model type, including nullable values. `Refactor.RegisterStorageConversion` accepts built-in and custom pairs in the schema portion of an upgrade script, before defining properties of the registered model type; storage targets are restricted to supported scalar database types. Built-in conversions remain automatic for now.
- Keep `PersistenceProvider` as the storage-conversion entry point; the paired converter supplies the implementation behind it. The static generic provider caches have been removed, so generic methods now use their own provider's directional caches. The paired registry takes precedence when populated, but existing mappings still use the directional caches. Replace the directional caches with paired mappings scoped to the owning datastore model, then remove process-wide storage registrations/caches.
- [x] Support property-specific conversions for entity and relationship scalar attributes through both `AddProperty(..., storageConversion: ...)` and `property.Refactor.RegisterStorageConversion(...)`. Both forms configure the same validated policy; the `AddProperty` form preserves fluent chaining. Converter model types must match the property CLR type, and storage targets must be supported scalar database types. The refactor form is restricted to a property added in the current upgrade script, including during replay; existing properties are rejected until migration support exists. Framework-managed timestamps reject property overrides. Property-specific list/dictionary element policies remain out of scope.
- Resolve framework-managed timestamps using their fixed representation and reject property overrides for them; otherwise use an explicit property conversion, then the model-wide conversion, then supported native identity or automatic driver plumbing. Provide an explicit property-level native-storage choice to bypass a model-wide conversion only for directly supported native types. An inherited property retains its defining policy. Initially scope explicit property conversions to whole scalar properties; decide separately how property-specific list elements and dictionary keys/values should be configured.
- Continue carrying the effective property policy through generated and reflective mapping, dynamic entities, keys, defaults, collections and query parameters/results, including same-type converters such as `string` to `string`. Generated and reflective mapping now use property metadata, as do dynamic entity values and keys, property defaults, direct-property query values and results. Generated query properties now include custom CLR scalar types with a supported property conversion, and query comparison groups for direct properties derive from the effective stored type while preserving established model-type groups when their storage type matches. Generate direct assignments only for genuine identity mappings without an effective conversion. Parameter reuse rejects differing effective policies, direct field comparisons reject incompatible policies, and mismatched values cannot bypass a registered policy. Verify these paths across model-wide and property-level custom-type query generation, per-property policy groups, inheritance, indexes and equality semantics before declaring this work item complete.
- `PersistenceProvider.SupportedTypeMappings` currently contains model-to-stored mappings, including automatic numeric and collection plumbing, not solely native storage types. Distinguish directly supported storage types from these mappings; keep driver plumbing automatic. An implicit identity mapping is valid only for a directly supported storage type. Require explicit semantic storage conversions for other CLR types and validate their target storage types; reject unsupported types rather than silently passing them through.
- Add a dedicated opt-in built-in storage pass for `DateTime`, `decimal`, `Guid` and any supported semantic representations, leaving them off by default. `UseV1Conversions()` provides the v1 compatibility registration helper; final native-property rejection and generated-mapping behavior still need a separate conformance pass. Use `Refactor.UseV1Conversions()` in the first upgrade script to enable the v1-compatible `DateTime`/`long`, `decimal`/`long` and `Guid`/`string` mappings. Framework-managed timestamps remain fixed independently of this opt-in registration. Built-in class-based registration is available; lightweight delegate registration syntax remains to be decided. Generated, reflective and dynamic entity maps, direct query properties and their parameters preserve the framework's `DateTime`/`long` encoding for row versions and relationship creation and validity timestamps. Manual relationship fields can carry explicit property metadata. Computed query results currently return raw database values; consider explicit conversion inheritance for suitable functions such as min, max and coalesce. Verify expression behavior before accepting arbitrary converters. Do not claim native `DateTime` support without verifying driver and query behavior.
- Generated Blocking/Async entity mappings and reflective accessors resolve types via the owning provider instead of the static mapping list. Newly generated entity conversions and relationship materialization pass schema property metadata to the provider, including fixed relationship timestamp policies; generated sources are kept in sync with their templates. Provider list and dictionary conversions use that provider for elements, keys and values while preserving the existing list and JSON storage shapes. Provider-level tests exercise custom `Uri`/`string` and same-type `string`/`string` mappings, including collection round trips and model isolation. Public model-wide custom registration is available through upgrade scripts and is tested for property conversion, collections, query type mapping and model isolation. Property-specific scalar conversions flow through generated and reflective mappings, dynamic values, keys, defaults and direct query paths. Full opt-in semantics and cross-path property-policy verification remain pending. Keep framework-managed timestamps independent of property policy. Static general value conversion must not select model-specific storage conversions. Resolve mappings by the CLR model/property type, not the storage type alone: multiple CLR types can share the same stored type.
- Record when a mapping becomes active in script order and make it visible to code generation without a database. Generate direct assignments for supported identity mappings with no conversion; use the provider for registered converters even when their model and storage types are identical. Define null handling and round-trip semantics explicitly; paired conversion does not guarantee losslessness (the current datetime representation normalizes to UTC and millisecond precision, and decimal storage rounds to a fixed scale).
- The registry refuses new mappings affecting defined entity and relationship attributes, including nullable, list and dictionary components, except framework timestamps. Verify this guard during full upgrade-script replay; until work item 3 is implemented, refuse storage-representation changes rather than interpreting old data with a new converter. Generated data keys remain in the model type while OGM persistence and identity-map keys use the stored type, resolving through the key property for generated and dynamic entities. Direct-property parameter values matching the property model type, including `IN` elements, use its metadata; other compatible types retain type-based conversion unless an effective conversion requires an exact model-type match. Reuse across distinct model types is rejected if either effective policy differs, direct field-to-field comparisons reject incompatible policies, and reuse as both a scalar and collection is rejected. Verify functional-ID generation and complete key/query integration for custom registrations. Verify model isolation, native identity mappings, unsupported-type rejection and both conversion directions across persistence and query paths.

#### 3. Refactor existing data when the storage representation changes (done)

- [x] Add model-wide and property-level refactor operations for replacing or removing an existing representation. Existing scalar properties are migrated in batches by decoding with the old policy and encoding with the new policy; framework-managed timestamps remain fixed.
- [x] Migrate affected node properties through `old.FromStorage(value)` followed by `new.ToStorage(modelValue)`, preserve the old mapping during the refactor, and activate the new mapping afterward.
- [x] Restore supported native identity mappings for property-level and model-wide removal and reject unsupported CLR types explicitly.
- Live Neo4j and Memgraph tests verify native→converter, converter→replacement and converter→native scalar-property migrations.
- Collection migration, relationship-property migration, overridden-property behavior, index/constraint reconciliation and conversion-failure recovery remain to verify or harden.
- Validate replacement encodings with the same `TStorage` by their actual conversion semantics, not storage type equality alone.
- [x] Verify property-level enabling, replacing and removing conversions against existing data on Neo4j and Memgraph for scalar properties.

**Migration from v1:** v1 databases store semantic values using their existing representations. `UseV1Conversions()` registers the `DateTime`/`long`, `decimal`/`long` and `Guid`/`string` policies in the first script. Provide and test the full migration recipe, including live Neo4j/Memgraph verification.

### Separate data and schema migration scripts

Replace `DataMigrationScope` and its `DataMigration.Run` blocks with a `DataMigrationAttribute` on versioned upgrade scripts. A marked script is a data migration; an unmarked script is a schema migration. This separates dependent data migrations and refactors into ordered scripts instead of mixing independently committed refactor batches with uncommitted data changes in one script.

- Preserve version ordering and construct the in-memory model from schema scripts. Data scripts run only when a database is attached and their version has not yet been applied.
- Decide how data scripts access raw Cypher and dynamic entities after removing `DataMigrationScope`, and prevent model changes in data scripts. Migrate existing scripts and tests to the new API.
- Redesign script transaction boundaries and recovery: data changes and the version record should commit together where practical, while schema refactor batches must remain independently committed and restartable. Resolve visibility and ordering between scripts for Neo4j and Memgraph, including Memgraph snapshot isolation.
- Define how large custom data migrations can be batched without exhausting transaction memory, including their retry and partial-progress semantics. Verify crash recovery, idempotence, constraint handling, and both databases with focused tests.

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
