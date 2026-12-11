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

**Today:** general directional `Conversion<TFrom, TTo>` converters remain process-wide, but storage representations are paired policies scoped to a model or property and registered in upgrade scripts. `DateTime`, `decimal` and `Guid` storage mappings are opt-in; `UseV1Conversions()` registers their former representations for migrated models. `PersistenceProvider.SupportedTypeMappings` lists active storage mappings, while `QueryTypeMappings` supplies the broader metadata required by query compilation.

**Goal:** storage conversions remain explicit, opt-in parts of the model, registered in upgrade scripts. General directional value conversion stays separate from the paired conversion that defines a property's database representation.

#### 1. Remove reflection-based conversion discovery (done)

Assembly scanning and `[assembly: Conversion(...)]` discovery have been removed. Built-in directional converters remain available for general value conversion, while custom converters must be registered explicitly before any conversion is used; duplicate and late registrations are rejected. General `Conversion<TFrom, TTo>.Convert(value)` remains directional and does not activate a storage policy. Removing assembly discovery does not remove all reflection or other trimming/AOT obstacles in conversion execution.

#### 2. Introduce paired, model-scoped storage conversions (in progress)

- `StorageConversion` and `StorageConversion<TModel, TStorage>` provide the paired contract, with built-in `DateTime`/`long`, `decimal`/`long` and `Guid`/`string` implementations. Here `TModel` is the property's CLR type, not the datastore model class. The object-based methods propagate null. Built-in paired converters call shared conversion algorithms directly, without consulting the process-wide conversion registry. A provider-local registry resolves paired converters by model type, including nullable values. `Refactor.RegisterStorageConversion` accepts built-in and custom pairs in upgrade scripts; storage targets are restricted to supported scalar database types. Semantic built-in storage policies are disabled by default, and `UseV1Conversions()` explicitly enables the v1 representations.
- [x] Resolve property-bound storage conversions through the property and its owning provider; paired model/property policies take precedence for persisted values. During model execution resolution uses the current policy; after successful execution the property caches the paired converter. General directional caches remain provider-owned for supported driver/numeric conversions; they do not activate semantic storage policies. The static generic provider caches have been removed, so generic methods use the selected provider's caches. Converters can opt into round-trip normalization on generated setter assignment; mutable values otherwise remain in model form until mapping.
- [x] Support property-specific conversions for entity and relationship scalar properties through both `AddProperty(..., storageConversion: ...)` and `property.Refactor.RegisterStorageConversion(...)`. Both forms configure the same validated policy; the `AddProperty` form preserves fluent chaining. Converter model types must match the property CLR type, and storage targets must be supported scalar database types. Existing property policies can be replaced or removed in upgrade scripts with a data migration. Framework-managed timestamps reject property overrides. Property-specific list/dictionary element policies remain out of scope.
- Resolve framework-managed timestamps using their fixed representation and reject property overrides for them; otherwise use an explicit property conversion, then the model-wide conversion, then supported native identity or automatic driver plumbing. An inherited property retains its defining policy. A property can bypass a model-wide conversion for a supported native type by registering an explicit identity `StorageConversion<T, T>`; no separate native-storage choice is needed. Property-specific list elements and dictionary keys/values remain a separate decision.
- [x] Carry the effective property policy through generated and reflective mapping, dynamic entities, keys, defaults, collections and query parameters/results, including same-type converters such as `string` to `string`. Generated query properties include custom CLR scalar types with supported property conversions, and direct-property query comparison groups derive from the effective stored type while preserving established model-type groups when storage types match. Direct assignments are generated only for genuine identity mappings without an effective conversion. Parameter reuse rejects differing effective policies, direct field comparisons reject incompatible policies, and mismatched values cannot bypass a registered policy. Provider and query tests cover model-wide and property-level mappings, per-property policy groups, model isolation, and replacement/removal behavior; query-expression conversion inheritance remains a separate decision.
- [x] Keep `PersistenceProvider.SupportedTypeMappings` aligned with active, saveable default and model-wide mappings, including automatic numeric and collection plumbing, while requiring explicit policies for semantic types. Property-only policies are resolved from property metadata; `QueryTypeMappings` retains broader metadata for query compilation. An implicit identity mapping is valid only for a directly supported storage type; unsupported types are rejected rather than silently passed through.
- [x] Make the `DateTime`, `decimal` and `Guid` storage policies opt-in by default. `UseV1Conversions()` enables the v1-compatible `DateTime`/`long`, `decimal`/`long` and `Guid`/`string` mappings for migrated models. Framework-managed timestamps remain fixed independently of this opt-in registration. Built-in class-based registration is available; lightweight delegate registration syntax remains a separate API decision. Generated, reflective and dynamic entity maps, direct query properties and their parameters preserve the framework's `DateTime`/`long` encoding for row versions and relationship creation and validity timestamps. Manual relationship fields can carry explicit property metadata. Computed query results currently return raw database values; consider explicit conversion inheritance for suitable functions such as min, max and coalesce. Verify expression behavior before accepting arbitrary converters. Do not claim native `DateTime` support without verifying driver and query behavior.
- [x] Generated Blocking/Async entity mappings and reflective accessors resolve types through the owning provider instead of relying solely on the static mapping list. Generated entity conversions and relationship materialization pass schema property metadata, including fixed relationship timestamp policies. Provider list and dictionary conversions use that provider for elements, keys and values while preserving existing list and JSON storage shapes. Tests cover custom `Uri`/`string` and same-type `string`/`string` mappings, collection round trips, model isolation, and property-specific flows through generated/reflective mappings, dynamic values, keys, defaults and direct query paths. Framework-managed timestamps remain independent of property policies; general directional conversion does not select model-specific storage policies. Mappings resolve by CLR model/property type, since different CLR types can share one stored type.
- [x] Make registered mappings visible during in-memory model construction and code generation without a database. Generate direct assignments for supported identity mappings with no conversion; use the provider for registered converters even when their model and storage types are identical. Paired conversions propagate null, but are not necessarily lossless: the current datetime representation normalizes to UTC and millisecond precision, and decimal storage rounds to a fixed scale.
- [x] Registering, replacing or removing a model-wide policy migrates affected entity and relationship properties while preserving explicit property overrides; built-in semantic types remain unsupported for ordinary storage until explicitly registered. Generated data keys remain in the model type while OGM persistence and identity-map keys use the stored type, resolving through the key property for generated and dynamic entities. Direct-property parameter values matching the property model type, including `IN` elements, use its metadata; other compatible types retain type-based conversion unless an effective conversion requires an exact model-type match. Reuse across distinct model types is rejected if either effective policy differs, direct field-to-field comparisons reject incompatible policies, and reuse as both a scalar and collection is rejected. Verify functional-ID generation and complete key/query integration for custom registrations. Verify model isolation, native identity mappings, unsupported-type rejection and both conversion directions across persistence and query paths.

#### 3. Refactor existing data when the storage representation changes (in progress)

- [x] Add model-wide and property-level refactor operations for replacing or removing an existing representation. Existing properties are migrated in batches by decoding with the old policy and encoding with the new policy; framework-managed timestamps remain fixed.
- [x] Page node and relationship migrations by stable record ID and update by ID, avoiding value-collision skips and accidental updates to duplicate-valued records.
- [x] Migrate scalar, list and dictionary values on nodes and relationships. Live Neo4j and Memgraph tests cover collection values, relationship scalars/lists, and batches with old/new value collisions.
- [x] Preserve explicit property overrides during model-wide changes, restore supported native identity mappings on removal, and reject unsupported CLR types explicitly.
- [x] Verify property-level enabling, replacing and removing conversions against existing data on Neo4j and Memgraph for scalar properties.
- Storage-policy migration pages now use the script transaction and roll back together on failure; live tests cover prior script writes and a failure after an earlier page. This can consume significant transaction memory. Independently committed restartable batches remain to implement as described below.
- Index/constraint reconciliation across representation changes remains to verify.

**Planned restartable conversion design:** use C# converters and temporary properties for both storage-policy migrations and `IRefactorProperty.Convert`, replacing the current Cypher conversion table and `Convert` template. This is planned work, not a current recovery guarantee.

**Implementation findings:** progress written separately to `RefactorVersion` conflicts with the already-open script transaction when it later writes the version on Memgraph, even with READ COMMITTED isolation and no earlier read of that node. The approved alternative is to store progress on the existing upgrade-lock node; live tests confirm that separate updates there do not conflict with committing the version on either database. Stale progress must be reconciled after a successful script-version commit and before a later script; cleanup cannot be assumed atomic with the script commit.

A separate issue affected both databases: independently committed conversion batches could not see data written earlier in the still-open script transaction. Storage-policy migration and refactor data statements now use the script transaction; tests verify visibility and rollback for conversion and property rename. Schema and functional-ID reconciliation retain separate provider-specific boundaries. The approved three-script design below and restartable batched execution remain unimplemented.

1. Immediately after acquiring the upgrade lock, create `RefactorVersion` if it does not exist. A newly created node must mean **no script has completed**: absent version fields cannot be mistaken for a completed script. This initialization and validation are implemented; the progress engine is not yet implemented.
2. Before writing temporary values, durably store a unique prefix (for example a generated GUID) on the upgrade-lock node and reuse it on restart. Check the derived temporary property names against affected database data before first use; never overwrite existing properties. Preserve the supported upgrade protocol: stop clients, take a verified backup, upgrade, then restart clients. An expired upgrade lock remains an uncertain outcome requiring operator recovery, not an automatic fencing guarantee.
3. Track each conversion on the upgrade-lock node with an operation-specific phase such as `Conv_Person_Name = Phase1`, `Phase2` or `Done`. Assign deterministic operation identities and sequence numbers, so repeated conversions of a property, renames, inherited entities, relationships and model-wide conversions replay the same operations without collisions. Persist enough operation identity to detect a changed or mismatched script or conversion on resume and fail rather than apply the wrong conversion. Keep `Done` until the script version is committed; reconcile and remove the obsolete prefix and progress afterward or on the next upgrade. Completed conversions must not run again if a later operation or the script fails.
4. **Phase 1:** in committed batches, read each present source value without a temporary value, decode it with the old storage policy, run the C# model conversion when the CLR type changes, encode with the new storage policy, and write the temporary property. For storage-policy changes the model conversion is identity; `IRefactorProperty.Convert` uses a validated directional model conversion. Preserve and document the intended `skipConversionLogic` behavior separately. Validate conversions before changing data, and surface value-dependent failures with property, value and inner-exception context. Null input stays null; absent properties need no work, and a non-null input producing null must fail explicitly so a missing temporary property unambiguously means not copied.
5. After all phase-1 batches commit, persist `Phase2`. On Neo4j, remove affected constraints before promotion; on Memgraph use the existing pre-script schema removal. The upgrade script must explicitly remove a constraint from the model if it should remain removed; no special conversion-behavior enum is needed. Normal schema reconciliation recreates model-defined constraints after the script, and violations must fail visibly.
6. **Phase 2:** in committed batches, atomically replace the source value with the temporary value and remove the temporary property on each affected node or relationship. Only rows with temporary values need work, making interruption and replay safe. Once all are promoted, persist `Done`. Handle empty sets, nulls, collection values and same-storage-type conversions without treating a fully completed operation as a new one.
7. Verify both databases with interruptions and retries before and after each phase transition, batch commit and script-version commit, including uncertain commit outcomes, repeated conversions and renames, same-type/value-collision conversions, nullable values, lists/dictionaries, constraints and model-wide changes across multiple properties. Test first-run creation and existing version nodes, collision detection, and changed-operation rejection. Keep recovery limitations documented until these tests pass.

**Migration from v1:** v1 databases store semantic values using their existing representations. `UseV1Conversions()` registers the `DateTime`/`long`, `decimal`/`long` and `Guid`/`string` policies in the first script. Provide and test the full migration recipe, including live Neo4j/Memgraph verification.

### Separate data and schema migration scripts (in progress)

Keep `VersionAttribute` separate from two mutually exclusive markers, `BatchedAttribute` and `DataMigrationAttribute`. The approved design has three script kinds; the markers and mode restrictions are not implemented yet:

- An unmarked schema script builds the model and executes its data refactors in the script transaction with the version record. Refactor data statements now use that transaction, but the complete mode and its restrictions still need verification. This may consume substantial transaction memory; database schema and functional-ID reconciliation have separate provider-specific boundaries.
- A batched schema script builds the model and executes only explicitly supported, restartable operations in order. Each batch commits independently; progress is kept on the upgrade-lock node until its version commits and reconciled afterward. Reject unsupported actions and arbitrary data migration/Cypher rather than assuming they are idempotent.
- A data-migration script runs only when attached to a database and its version is new. It can access dynamic entities and Cypher, but cannot change the model; its data and version commit together. Replace `DataMigration.Run` with this script kind and migrate existing callers. Static data remains in schema scripts.

Enforce the mode on every relevant model, refactor and query entry point; preserve version ordering and in-memory model reconstruction. Validate marker combinations, conversion and constraint handling, rollback, replay and failures on both Neo4j and Memgraph, including Memgraph's schema and transaction restrictions. Large arbitrary data migrations remain a separate future design.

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
