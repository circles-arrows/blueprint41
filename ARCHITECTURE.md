# Blueprint41 version 2 – Architecture

This document gives a mental model of the Blueprint41 version 2 code base: what each project is for, the most important concepts, how they work together and which classes implement them. For a functional overview see [README.md](README.md), for planned work see [ROADMAP.md](ROADMAP.md).

## 0. Design goals of version 2

1. **Async support** (the main goal). Every entity is generated in a Blocking and an Async flavor, which can be used side by side. This required a considerable rewrite, which was used to also make the changes below.
2. **Modular packages**. The code is split so an application only takes what it needs:
   - version independent driver only (`Driver`);
   - schema version control only (`Driver` + `Schema`);
   - schema version control + entities (`+ OGM`);
   - schema version control + type-safe queries (`+ Query`);
   - schema version control + entities + type-safe queries (`+ OGM + Query`).
3. **Neo4j driver version independence**. Version 1 shipped a separate driver package per Neo4j driver version, which became hard to maintain as Neo4j released drivers and servers faster. Version 2 binds at runtime to whichever `Neo4j.Driver` the application references.
4. **Multiple databases / multiple models**. Emerged during the conversion from v1. Transactions are no longer started globally (`Transaction.Begin()` in v1), but per model (`Transaction.Begin<MyModel>()` or `AsyncTransaction.Begin<MyModel>()`). Within the transaction block (same thread or async context) all actions apply to the database of that model. An application can therefore use several models side by side, each connected to its own database. The consequence: one model targets exactly one database connection (`MyModel.Connect(...)` can only be called once per model type).
5. **Simplification**. Hard-to-get-right features with little use were dropped, most notably the fine-grained change events (see [3.10 Events](#310-events)).

## 1. Projects

Dependency direction: `Driver` ← `Schema` ← `OGM` / `Query` ← application (or unit tests).

```mermaid
flowchart LR
	App["Application / unit tests<br/>(+ generated code)"]
	Neo["Neo4j.Driver NuGet<br/>(any supported version)"]
	OGM["Blueprint41.OGM<br/>(planned NuGet id: Blueprint41.V2.OGM)"]
	Query["Blueprint41.Query<br/>(planned NuGet id: Blueprint41.V2.Query)"]
	Schema["Blueprint41.Schema<br/>(planned NuGet id: Blueprint41.V2.Schema)"]
	Driver["Blueprint41.Driver<br/>(planned NuGet id: Blueprint41.V2.Driver)"]

	App --> OGM
	App --> Query
	App --> Neo
	OGM --> Schema
	Query --> Schema
	Schema --> Driver
	Driver -. "bound at runtime via reflection" .-> Neo
```

| Project | Short description |
|---|---|
| **Blueprint41.Driver** | Version-independent facade over the Neo4j .NET driver. It has no compile-time reference to `Neo4j.Driver`; the application calls `Driver.Configure<Neo4j.Driver.IDriver>()` and the facade binds to that assembly by reflection (and runtime code generation for the callback interfaces `ILogger` and `IServerAddressResolver`). It also contains the custom task scheduler used to run the async driver from blocking code. |
| **Blueprint41.Schema** | The core. Model definition (`DatastoreModel`, `Entity`, `Relationship`, `Property`, ...), upgrade scripts and refactoring, schema (index/constraint) management per database version, the persistence layer (node/relationship persistence, Cypher translation, type conversion), the unit of work (`Session`, `Transaction`), relationship collections, events and the code generator infrastructure. |
| **Blueprint41.OGM** | Runtime base classes for generated entity classes (`OGM<TWrapper,TData,TKey>`, `OGMAbstractImpl<...>`, `Data`) and the precompiled T4 templates that generate the entity classes in the **Blocking** and **Async** flavors. |
| **Blueprint41.Query** | The type-safe Cypher query builder (`Cypher`, `Query`, typed result/alias classes, `Functions`), query compilation/execution (`CompiledQueryInfo`, `QueryExecutionContext`) and the T4 templates that generate the query classes (nodes, aliases, relationships). |
| **Blueprint41.UnitTest.Model** (`.Neo4j.Model` / `.Memgraph.Model`) | The test data model (`MockModel`) plus mocks. Same sources compiled twice, with `NEO4J` or `MEMGRAPH` defined. |
| **Blueprint41.UnitTest** (`.Neo4j` / `.Memgraph`) | NUnit tests plus the code generated from `MockModel` (`Manipulation\Sync`, `Manipulation\Async`, `Query`). Same sources compiled twice, one per database. Tests run against a real database. |
| **UnitTest.Generation** | Console app that runs `Generator.Execute<MockModel>(...)` and writes the generated code into `Blueprint41.UnitTest`. |
| **Laboratory version 2** | Playground console app, mainly to exercise the driver facade against a different `Neo4j.Driver` version (4.4) than the tests (5.x). |

All library projects target `net48` and `net10.0` and share the root namespace `Blueprint41`.

## 2. Big picture

```mermaid
flowchart TB
	subgraph DesignTime["Design time"]
		Scripts["Upgrade scripts<br/>[Version(x,y,z)] methods<br/>schema migration + [DataMigration] scripts"]
		Model["DatastoreModel&lt;TSelf&gt;<br/>Entities / Relations / Interfaces /<br/>Enumerations / FunctionalIds / StaticData"]
		Gen["Generator + T4 templates"]
		Code["Generated code<br/>Entities (Sync + Async)<br/>Query nodes / aliases"]
		Scripts -->|"schema migration<br/>executed in memory<br/>builds"| Model
		Model --> Gen --> Code
	end

	subgraph Runtime["Runtime"]
		Upgrade["Upgrade engine (blocking)<br/>Parser + RefactorTemplates + SchemaInfo<br/>DataMigration + DynamicEntity"]
		UoW["Session / Transaction<br/>(ambient, AsyncLocal)<br/>identity map + pending changes"]
		Entities["Generated entities<br/>OGM&lt;TWrapper,TData,TKey&gt;"]
		QB["Query builder<br/>Cypher.Match(...).Compile()"]
		PP["PersistenceProvider<br/>Node/RelationshipPersistenceProvider<br/>QueryTranslator (Neo4j v4/v5, Memgraph)"]
		Drv["Blueprint41.Driver facade"]
		DB[("Neo4j / Memgraph")]

		Entities --> UoW
		QB --> UoW
		UoW --> PP
		Upgrade --> PP
		PP --> Drv --> DB
	end

	Model --> Upgrade
	Code --> Entities
	Code --> QB
```

## 3. Concepts

### 3.1 Driver facade

**Mental model:** Blueprint41 talks to "a" Neo4j .NET driver, not to a specific version. At startup `Driver.Configure<IDriver>()` points the facade at the driver assembly of the application. Each driver type Blueprint41 needs is described by a `DriverTypeInfo` (type name(s) + the members used, with alternative names per driver version). `Configure` validates that every required member exists, so incompatibilities fail fast at startup instead of at first use.

The Neo4j driver is async only. Blocking APIs are implemented with `Driver.RunBlocking(...)`, which runs the async work on a dedicated `CustomTaskScheduler` (main + sub queue, self-tuning thread counts) to avoid thread-pool starvation and deadlocks of naive sync-over-async.

Wrapper objects (`DriverSession`, `DriverTransaction`, `AsyncResultCursor`, `Record`, ...) hold the real driver object in `_instance` and forward calls through the `DriverTypeInfo` members. Blocking `ResultCursor` wraps an `AsyncResultCursor` internally, but exposes only blocking operations; `AsyncResultCursor` exposes only async I/O operations.

| Class | Role |
|---|---|
| `Persistence.Driver` | Entry point (`Configure`, `Get`, `Session`), all `DriverTypeInfo` definitions, reflection binding, `RunBlocking`. |
| `Driver.DriverTypeInfo`, `Member`, `InstanceMethod`, `StaticProperty`, ... | Reflection metadata describing a driver type and its members. |
| `Driver.RuntimeCodeGen` | Emits proxy types implementing the driver's `ILogger` / `IServerAddressResolver` interfaces. |
| `DriverSession`, `DriverTransaction`, `IQueryRunner` | Session/transaction wrappers with sync and async `Run`. |
| `ResultCursor`, `AsyncResultCursor`, `Record`, `NodeResult`, `RelationshipResult`, `ResultSummary`, `Counters`, `Notification`, `QueryPlan`, `QueryProfile` | Result wrappers; `Run` returns a blocking cursor and `RunAsync` an async cursor. |
| `AuthToken`/`AuthTokens`, `Bookmarks`, `AccessMode`, `Config\ConfigBuilder`, `SessionConfigBuilder`, `TransactionConfigBuilder`, `ServerAddress`, `TrustManager`, `Logger` | Configuration wrappers. |
| `Core\CustomTaskScheduler`, `CustomThreadSafeTaskScheduler`, `CustomTaskQueue`, `CustomTaskQueueOptions`, `CustomTask` | Scheduler for sync-over-async. |
| `Core\DelegateHelper`, `Core\AtomicDictionary<TKey,TValue>` | Fast compiled delegates and lock-free caches used by the binding. |

### 3.2 Schema model

**Mental model:** The model is an in-memory description of the graph schema. It is not hand-built; it is the result of executing all upgrade scripts (`[Version]` methods) in order, in memory. Each script mutates the model through a fluent API (`Entities.New(...)`, `.AddProperty(...)`, `Relations.New(...)`, `.SetInProperty(...)`, `Refactor.Rename(...)`, ...). After the last script the model represents the latest version, and it is the single source of truth for code generation, Cypher generation and schema enforcement.

**Fluent property builders.** `Entity.AddProperty` returns an `EntityPropertyBuilder`, `Relationship.SetInProperty`/`SetOutProperty` return a `RelationshipEndBuilder` and `Relationship.AddProperty` returns a `RelationshipPropertyBuilder`. A builder wraps the property that was just declared. Its property modifiers (for example `.SetKey()`, `.SetNodeType()`, `.SetRowVersionField()`, `.SetFullTextProperty()` and, on value properties, `.WithStorageConversion(...)`) apply to that property and return the builder. It also passes every modifier of its host (entity or relationship) through: host modifiers return the host, and `AddProperty`/`SetInProperty`/`SetOutProperty` return a builder for the new property. Builders convert implicitly to their host, and explicitly (by cast) to the wrapped property, for example `(EntityProperty)Entities["X"].AddProperty(...)`. The property conversion is explicit so that a chain assigned to a variable never silently yields the property instead of the host. Property modifiers are implemented on the property itself (`EntityProperty.SetKey()`, `Property.SetFullTextProperty()`, ...), not on the host with a property name, so a property declared earlier is modified through `Entities["X"].Properties["Y"].SetKey()`. The exception is the storage conversion: `WithStorageConversion` only exists on the builders, because the property was just added and has no stored values yet; a property declared in an earlier script changes its conversion through `property.Refactor.RegisterStorageConversion(...)`, which also migrates the stored values. New property modifiers belong on the builder, not as extra `AddProperty` parameters.

There is one model instance per model type (`DatastoreModel<TSelf>.Model`, also in `DatastoreModel.RegisteredModels`).

**Evolving the model.** Existing scripts are never changed. To change the model you add a new script that refactors it:

- **Refactor methods upgrade both schema and data.** Methods such as `Refactor.Rename`, `Merge`, `Convert`, `SetDefaultValue`, `MakeMandatory`, `Deprecate` or `SetFunctionalId` change the in-memory model *and* emit the Cypher that brings the existing data in line with it. Most model changes need nothing else.
- **Data migration for tricky upgrades.** When upgrading existing data needs business rules that a refactor method cannot express, add a separate `[Version(...), DataMigration]` script. Inside it you can run Cypher directly (`DataMigration.ExecuteCypher`) or migrate data through dynamic entities (`Refactor.MatchNode`, `CreateNode`, `DeleteNode`). Data migrations only run against a real database; they never change the model.
- **Static data through dynamic entities, never through Cypher.** Static data is created and migrated with dynamic entities *outside* a data migration script (`Refactor.CreateNode`, `MatchNode`, `DeleteNode`). That way it is part of the model, follows later refactorings and is available to the generator. Static data cannot be migrated with Cypher directly: Cypher would only change the database, so the in-memory static data and the generated code would no longer match it.

See [3.3](#33-upgrade-engine-and-refactoring) for how scripts are executed and [3.4](#34-dynamic-entities-and-static-data) for dynamic entities.

Key ideas:
- **Entity**: a node label with properties, optional inheritance (`Inherits`), `Abstract`/`Virtual` flags, a key property, an optional row-version property, optional node-type property, full-text properties, optional **static data** (see [3.4](#34-dynamic-entities-and-static-data)) and optional **unidentified properties** (see [3.7](#37-entities-ogm-and-flavors)).
- **Relationship**: a relationship type between two entities (or interfaces), exposed on the entities as `In`/`Out` properties of kind `Lookup` (0..1) or `Collection` (0..n). Can have its own properties and can be **time dependent** (`StartDate`/`EndDate`).
- **Property**: either a value property (with system type, nullability, index type) or an entity/relationship property (lookup/collection).
- **Interface**: groups entities so relationships can point to "one of" several entities.
- **Enumeration**, **FunctionalId** (human readable key generators).
- **SubModel**: a named, ordered (`Chapter`) group of entities with an explanation. It does not influence persistence; it exists to structure generated documentation (documentation generation is planned, see [ROADMAP.md](ROADMAP.md)).
- **Flavors**: a model entity can be mapped to a Blocking, an Async and a Dynamic runtime type at the same time (`RuntimeRegistered<T>`, `ISetRuntimeType`).

| Class | Role |
|---|---|
| `DatastoreModel`, `DatastoreModel<TSelf>` | Model root, static access (`Model`, `Connect`), runs the upgrade scripts (`Execute`). |
| `VersionAttribute` | Marks an upgrade script and its version. |
| `Entity`, `EntityCollection` | Entity definition and collection. |
| `Relationship`, `RelationshipCollection`, `RelationshipType` | Relationship definition. |
| `Property` (`EntityProperty`, `RelationshipProperty`), `PropertyCollection`, `PropertyType`, `PropertyValueKind`, `IndexType` | Property definition. |
| `EntityPropertyBuilder` | Fluent API for a value property (scalar, enumeration or value collection) declared with `Entity.AddProperty`; passes entity modifiers through. |
| `RelationshipPropertyBuilder` | Fluent API for a value property declared with `Relationship.AddProperty`; it is stored on the relationship. Passes relationship modifiers through. |
| `RelationshipEndBuilder` | Fluent API for a relationship end: the lookup or collection property that `Relationship.SetInProperty`/`SetOutProperty` adds to the in- or out-entity. Passes relationship modifiers through. |
| `Interface`, `Enumeration`, `FunctionalId`, `SubModel` (+ collections) | Other model elements. |
| `EnumValueAttribute` | Sets the stored text of an enum member and its read-only aliases. |
| `GDMS` | Target database technology (`Neo4j`, `Memgraph`). |
| `Core\RuntimeRegistered<T>`, `Core\ISetRuntimeType`, `Core\EntityFlavor` | Per-flavor registration of generated runtime types. |
| `Model\Label`, `Model\RelationshipType` | Low-level labels / relationship types derived from the model. |

### 3.3 Upgrade engine and refactoring

**Mental model:** "Run all scripts in memory, but only execute in the database what has not run there yet."

Script discovery accepts synchronous versioned schema and data migration scripts, including supported `BatchedAttribute` scripts. Conflicting or unversioned markers are rejected before acquiring the upgrade lock.

`DatastoreModel.Execute(upgradeDatastore)` first applies the storage conversions selected by `InitialStorageConversions()`; when upgrading, it records them on the `RefactorVersion` node or, once a script has completed, checks them against the recorded value. It then iterates the scripts. For every script, `Parser.HasScript` checks the `RefactorVersion` node in the database. Already-applied schema scripts run with `Parser.ShouldExecute == false`: they only update the in-memory model. Data scripts are skipped when already applied or no database is attached. Ordinary refactor data statements and storage-policy conversion pages share the script transaction with the version record; data migrations likewise commit their writes and version together. Batched scripts instead commit replayable operations independently before the version. Database schema operations and functional-ID reconciliation can also commit separately, so the whole upgrade is not atomic. Transactional paging does not bound transaction memory. The whole upgrade mechanism is synchronous. Operators must stop application traffic and outstanding database work throughout upgrades, and scripts must not start concurrent upgrade work.

`UpgradeLock` coordinates all upgrading model instances against one database using a uniquely constrained `BP41DbUpgradeLock` marker. It holds ownership through script execution, separate batches, schema and functional ID reconciliation, and full-text work. `SessionBase` and `TransactionBase` renew before upgrade queries, and transactions renew immediately before committing. Completion clears ownership; errors leave the marker in place. Model-only execution does not acquire it. A write to the marker precedes the state check in the same transaction, serializing Neo4j updates; Memgraph marker transactions use snapshot isolation and retry write conflicts. Ambient transaction lock conflicts during an upgrade are surfaced without the generic transaction retry: that retry loop cannot replay the script statements and version write. If the driver reports an error after an upgrade commit is submitted, the outcome is treated as uncertain: further transaction and upgrade operations, including separate session statements and progress writes, retry and rollback are rejected, and disposal closes resources without issuing rollback against a transaction that may already have committed. A later upgrade reconciles the durable version and batched progress. The marker and its constraint are reserved for Blueprint41.

Waiters normally fail after expiry rather than taking ownership; the original owner may still renew. Optional expiry takeover is best effort, not a fencing mechanism for already-running implicit operations or commits. The lease is not a guarantee of query or commit duration, and no server timeout is inspected or enforced. See the README for configuration and recovery requirements.

`IdempotentBatchRecovery` registers batched scripts, conversion operations and label applications, tracks their sequences and phases, validates replay manifests and reconciles committed progress. Label-operation signatures identify the source and target labels. `UpgradeLock` owns the transactions that verify marker ownership and persist progress; schema definitions are inspected rather than serialized into recovery metadata.

Before upgrading, the operator must take a verified, restorable backup. If an upgrade fails or its outcome is uncertain, stop all instances and outstanding database work before deciding whether to restore it. Blueprint41 does not verify backups, and separately committed schema or functional-ID operations mean that rerunning a failed script is not necessarily safe.

After the scripts, `ApplyConstraints` reconciles indexes and constraints with the model, and `ApplyFunctionalIds` ensures the functional id generator nodes. The current schema is read through a database-specific `SchemaInfo`. Schema reconciliation and ordinary constraint removal invalidate the cached snapshot on success or failure, since separate schema statements can partially commit; the next lookup reloads it.

Public `[Batched]` scripts use committed copy and promotion batches with durable script and operation identities on the upgrade-lock node. Model-only and already-applied scripts reconstruct the model without repeating database work; unsupported new batched mutations, skipped-conversion type changes and model-wide conversions affecting no properties are rejected. Model-wide changes preflight every affected property before copying. Conversions use the same `SchemaInfo` property-schema removal as other refactors, refreshing the snapshot on retry; ordinary reconciliation reapplies the model's schema after successful commit. Version 2 currently assumes that database indexes and constraints are created by the model. Composite schema and reconciliation of externally added definitions are future work. The initial execution scope is Neo4j 5+ and Memgraph; Memgraph relationship uniqueness and Neo4j 4 batched scripts remain unsupported. Statement authorization remains short-lived and does not extend to converters, drivers, transaction callbacks or loggers.
Memgraph specifics: constraints cannot be changed inside a transaction, so the schema is cleared before each new transactional or batched schema script and re-applied after successful execution. Batched scripts persist their identity before clearing, including on retry. Model-only and already-applied reconstruction do not perform this global clear. The marker's uniqueness constraint is retained during clearing. Transactional storage is required.

#### Schema migration vs data migration

Upgrade scripts have two kinds:

| | Schema migration | Data migration |
|---|---|---|
| What | Changes the *shape* of the model: `Entities.New`, `AddProperty`, `Relations.New`, `Refactor.Rename/Merge/Convert/Deprecate/SetDefaultValue/MakeMandatory/SetFunctionalId/...`, `CreateNode` for static data. | Changes the *data* in the database: a separate `[Version(...), DataMigration]` method, typically using dynamic entities (`Refactor.CreateNode`, `Refactor.MatchNode`, `Refactor.DeleteNode`) or `DataMigration.ExecuteCypher(...)`. |
| In-memory run (no database, or script already applied) | Always executed: this is how the model is built. | **Not executed at all.** The data to migrate is only known when a real database is attached. |
| Upgrade run (new script, database attached) | Executed, and the refactor actions also emit Cypher, potentially in separate transactions. | Executed in the script transaction and committed with the version record. |
| Guard | Refactor methods call `EnsureSchemaMigration()` and throw inside a data migration script, and once the model has executed. The executed model is immutable, which keeps cached per-property state (such as the resolved storage conversion) valid; static data stays readable through `Refactor.MatchNode`. | The executing model's data-migration state rejects its normal model changes. |

Rule of thumb: anything that the model or the generated code depends on must be schema migration; anything that only touches existing data belongs in a separately versioned `[DataMigration]` script. The former `DataMigration.Run` API is removed. Guards are not a security boundary: retained mutable aliases, reflection, direct driver access, separately opened sessions or transactions, and external side effects can bypass guards or transaction atomicity. Scripts must remain synchronous and sequential.

| Class | Role |
|---|---|
| `DatastoreModel.Execute`, `UpgradeScript`, `DataMigrationScope` | Script discovery/ordering and execution. |
| `Refactoring\UpgradeLock` | Persistent upgrade ownership, expiry and recovery coordination. |
| `Refactoring\Parser` | Executes refactor Cypher, tracks applied scripts and the initial storage conversions (`RefactorVersion` node), logging. |
| `Refactoring\IRefactorGlobal`, `IRefactorEntity`, `IRefactorProperty`, `IRefactorRelationship`, `IRefactorInterface`, `IRefactorEnumeration` | Refactoring API exposed to scripts. |
| `Refactoring\RefactorTemplates` (+ `Neo4jV4`, `Neo4jV5`, `MemgraphV1` variants), `Templates\*` (T4) | Cypher templates per refactor action and database version. |
| `Refactoring\Schema\SchemaInfo`, `ConstraintInfo`, `IndexInfo`, `ApplyConstraintEntity`, `ApplyConstraintProperty`, `ApplyFunctionalId` (+ `Neo4jV4`, `Neo4jV5`, `MemgraphV1`) | Read and reconcile indexes/constraints/functional ids. |

### 3.4 Dynamic entities and static data

**Mental model:** A `DynamicEntity` is an entity *as it is at that point in the upgrade scripts*. Generated classes always reflect the latest model, so they cannot be used in an upgrade script that runs against an older shape. A dynamic entity is an untyped (`dynamic`) object whose properties are the properties the entity has at that moment. When a later script refactors the entity (add, rename, convert, reroute or remove a property), every existing dynamic entity of that entity changes shape with it (`RefactorActionProperty*`).

Dynamic entities are only meant for upgrade scripts. Using them after the model has been upgraded throws. Like the rest of the upgrade mechanism they are blocking only (`EntityFlavor.Dynamic`). Attribute assignment converts mismatched types with `Convert.ChangeType` and the invariant format provider; it does not use directional `Conversion` or change the current culture.

They are used in two ways:

- **Static data** (schema migration): `Entities["Rating"].Refactor.CreateNode(new { Uid = "PG", Code = "PG", Name = "Parental Guidance" })` outside a data migration script registers the node as static data of the entity (`Entity.StaticData`) and, on an upgrade run, creates it in the database. Static data is part of the model: it follows later refactorings and the generator emits type-safe key constants for it (a nested `StaticData` class per entity), so code can refer to well-known nodes without magic strings. Outside a data migration script, `MatchNode` and `DeleteNode` only accept static data. Static data is always created and migrated this way, never with `ExecuteCypher`, which would bypass the model.
- **Data migration**: inside a `[DataMigration]` script, `CreateNode`, `MatchNode` and `DeleteNode` work on real database data and are not registered as static data.

Static-data lookup uses model key values, so changing the storage representation does not invalidate it. A CLR key conversion updates tracked dynamic values, reindexes the static data and rejects duplicate converted keys. Database lookup uses the key property's stored representation. During a script, tracked key indexes are refreshed after key policy or CLR type changes; duplicate converted tracked keys are rejected.

For each unique non-key string property, both entity flavors generate `StaticData.<Property>.FromValue(string)` from `Entity.StaticData`. It performs an ordinal case-sensitive lookup without I/O, returns the default key for an unknown value, and throws for null input. It replaces the former `Get<Class>KeyBy<Property>` method. The lookup is generated even when constant identifiers collide; duplicate source values or a constant named `FromValue` produce a generation error. String, numeric, Boolean and Guid keys are supported; unsupported key types produce a generation error rather than silently omitting the lookup.

| Class | Role |
|---|---|
| `Dynamic\DynamicEntity` | The dynamic entity (`DynamicObject` + `OGM`), reshaped by refactor actions. |
| `Dynamic\DynamicEntityCollection` | Collection type used for relationship properties of dynamic entities. |
| `Entity.StaticData`, `Entity.HasStaticData`, `Entity.ContainsStaticData` | Static data registered on the model. |
| `IRefactorEntity.CreateNode`, `MatchNode`, `DeleteNode` | Creating/loading/deleting dynamic entities. |
| `DatastoreModel.DataMigrationScope` (`DataMigration.ExecuteCypher`) | Executes parameter-converted Cypher in a data migration script. |

### 3.5 Persistence provider

**Mental model:** One `PersistenceProvider` per connected model. It knows the database (technology, version, edition, available functions/procedures) and picks the matching dialect. All Cypher that Blueprint41 itself generates goes through a `QueryTranslator`, so dialect differences (Neo4j v4 vs v5 vs Memgraph) live in one place. Values use supported native representations by default; semantic representations such as `decimal` ↔ `long`, `DateTime` ↔ `long` and `Guid` ↔ `string` require an opted-in storage policy, except for framework-managed timestamps.

Directional `Conversion<TFrom, TTo>` conversions are a framework mechanism: the built-in converters, including the generated list and dictionary converters, are registered by explicit calls the first time a conversion is used, and there is no API to register other converters. Each type pair has at most one converter, so the type pair identifies it; this also holds for conversions built at runtime from a cast operator or `IConvertible`. Those generated delegates run with the invariant current culture, restored in a `finally` block; `IConvertible` also receives the invariant provider. Direct casts and custom refactor functions are outside this scope. There is no assembly-attribute discovery. These directional registrations do not activate storage mappings; custom conversions are paired `StorageConversion` classes.

`StorageConversion` and `StorageConversion<TModel, TStorage>` define the paired storage contract. Each model selects its initial `DateTime`, `decimal` and `Guid` representations through the abstract `DatastoreModel.InitialStorageConversions()`, which returns a `StorageOptions` struct of enums (`DateTimeStorage`, `DecimalStorage`, `GuidStorage`); value 0 is `NotSupported`. Each enum value maps to a built-in `StorageConversion` class, which is installed model-wide before the first script without migration; the six `GuidStorage` text forms (compact, canonical or braced, each lower or upper case) share one `GuidToStringStorageConversion`, constructed with the selected `GuidStorage` value so upgrade scripts name formats the same way. The four `DecimalStorage` scaled-long options share `DecimalToLongStorageConversion`, constructed with a scale of 2, 4, 6 or 8; the constructor accepts any scale from 0 to 18, and the scale is part of its replay identity. `StorageOptions.UseV1Conversions()` selects the representations used by v1. The selection is recorded as one readable value with fixed per-option identities on the `RefactorVersion` node; script version commits merge their properties into that node instead of replacing it. Framework-managed timestamps retain their fixed representation independently. A provider-local registry resolves model-wide policies by CLR type, including nullable and collection values. Which storage types a conversion may use is derived from the database's filtered `SupportedTypeMappings`: a type mapped to itself (`bool`, `long`, `double`, `string`, and `byte[]`, which Memgraph filters out), or a mapped `List<T>` of such a non-nullable type other than `byte[]`; `ValidateStorageConversion` rejects anything else when the conversion is registered. The database returns lists as `List<object>`, which `StorageConversion<TModel, TStorage>.FromStorageObject` copies into the declared `List<T>`. A collection without a conversion of its own stores its items through the item type's conversion; the provider rejects that, both when the collection's storage type is resolved and when such an item conversion is registered, if the item conversion doesn't store a single value, and asks for a conversion for the collection type itself. A dictionary key with a registered conversion must also be `Scalar` (`IsImmutable` and `IsDeterministic`). The built-in types are defined once, in `TypeConversion\SupportedTypes.ttinclude`, from which both `ListAndDictConverters.tt` templates render (the provider's `GetSupportedTypeMappings` and the collection converters of `Conversion`): the types the database stores as themselves, each with a `CollectionItem` flag that is false only for `byte[]`, and the CLR types stored as one of them. Nullable variants are derived. Only types stored as a collection item get `List<T>` and dictionary value mappings, and only their non-nullable forms get dictionary key mappings, so `byte[]` and `CompressedString` get neither. Entity and relationship properties can override the model policy through `AddProperty(...).WithStorageConversion(...)` or `property.Refactor.RegisterStorageConversion(...)`. Because `WithStorageConversion` is applied after `AddProperty` returns, `DatastoreModel.RunScriptChecked` checks the properties added by a script when the script finishes: a property without a supported storage mapping or storage conversion fails the script with an error naming the property. Replacing or removing model-wide and property-level policies migrates existing data in ID-paged batches, decoding with the old policy and encoding with the new one; explicit property overrides are excluded from model-wide changes. Node and relationship scalars, lists and dictionaries are covered. `SupportedTypeMappings` lists active default and model-wide storage mappings, while property-only mappings are resolved from property metadata and `QueryTypeMappings` supplies broader type metadata used by query compilation. Generated and reflective mapping, dynamic properties and keys, defaults, direct query properties and query parameters use the effective property policy. Generated entity mappings, reflective entity accessors, dynamic entity keys and typed query results use the owning provider; provider list and dictionary conversions use it for elements, keys and values. Query execution reuses parameter values converted on assignment. Ordinary storage-policy migration pages share the script transaction and roll back with it. Supported batched node and relationship-property paths use independent copy and promotion transactions, schema inspection and stable converter replay identities. Because the databases cannot store null, the copy phase marks each copied record with a separate `_copied` flag next to the temporary property, so a null result is copied and promoted as a removal; `MigratePropertyValues` accepts a null result only for a nullable property. Recovery progress uses format `v4`. Every `StorageConversion` declares an abstract `ReplayIdentity`; the provider rejects empty identities, identities claimed by a different conversion class in the same model and `bp41:` identities outside Blueprint41. Directional conversions are identified by their type pair, and type names in replay identities omit assembly names and versions. Copied values are checked for uniqueness on every affected concrete label or relationship type before unique schema is dropped. For globally unique relationship types, preflight also requires every relationship of that type to fall within the model's endpoint scope. Short-lived statement authorization returns before transaction events, drivers, loggers or converter callbacks run. Recovery validates replay before script-version commit and reconciles committed progress after commit and on acquisition.

CLR property type refactors share the provider's ID-paged migration loop: they decode with the property's current storage conversion (property-specific or model-wide), apply either a validated directional C# conversion or the script author's typed custom function, and encode using the given target storage conversion or else the target type's model-wide policy. The given target conversion becomes the property's explicit conversion; otherwise the explicit conversion is cleared. Static data is converted with the same function. Ordinary conversions share the script transaction. Virtual base properties and relationship endpoints match non-virtual descendant labels rather than absent virtual labels. In batched scripts the operation signature uses the conversion's replay identity: the type pair for built-in conversions, and for custom functions an identity derived from the delegate's module version ID and metadata token. `Property.ConvertTo` (built-in) and `Property.ConvertTo<TFrom, TTo>` (custom logic) validate their input and pass a convert function and a replay identity to `Property.ApplyTypeConversion`. Converting to `CompressedString` is an ordinary built-in conversion through its implicit operator. Runtime fallback conversions through `IConvertible` use the invariant culture.

A provider without a URI is a "void provider": it allows using the model (e.g. for code generation) without a database.

`Property.GetStoredType`, `ConvertToStoredType` and `ConvertFromStoredType` resolve property-bound conversion through the owning model. During model execution they resolve the current policy on each call; after successful execution the effective paired conversion is cached on the property. Generated setters round-trip values only when the effective converter opts into `NormalizeOnAssignment`, or for framework timestamps, before change tracking; generated data continues to hold model values and collections convert at mapping boundaries. Collection properties are not normalized by element conversions, so an assigned `List<T>` or `Dictionary<TKey, TValue>` keeps its reference and items; a conversion registered for the collection type itself (model-wide or property-specific) replaces item-by-item conversion and its own `NormalizeOnAssignment` choice is honored. Dynamic upgrade entities continue to map using the current policy. Property conversion errors preserve the original exception and value, so exception diagnostics may contain sensitive data.

`Property.ValueKind` (`PropertyValueKind`: `Scalar`, `List`, `Blob`) classifies how an attribute property's value is stored. It is computed, not declared: with an effective storage conversion it is `List` when the conversion stores a `List<T>`, `Blob` when it stores `byte[]`, and otherwise `Scalar` when the conversion's virtual `IsImmutable` and `IsDeterministic` are both true (both default to `false`; the included conversions set both) and `Blob` when they aren't. Without a conversion, `List<T>` is `List`, a string or value type (including enums) is `Scalar`, and anything else (dictionaries, `byte[]`, `CompressedString`) is `Blob`. `Scalar` means an immutable value with a deterministic stored form; `List` and `Blob` values can change in place. `DatastoreModel.EnsureIndexedPropertiesAreScalar` runs when each script finishes and rejects keys, indexes and unique constraints on properties that aren't `Scalar`. `GeneratorBase.GetResultType(Property)` chooses the query result type from the conversion's storage type for `List` properties, and `MiscResult` for a `List<T>` stored as a single value. `Property.UsesEnumTextList` checks its own conditions (a `List<TEnum>` without a conversion for the list or its items) rather than relying on `ValueKind`.

Enums are stored as text when no storage conversion applies; `Property.UsesEnumText` is true then, both for registered enumerations (a `string` property with `EnumValues`) and for enum-typed properties. The `Conversion.Enum` partial builds one map per enum type from member names and `EnumValueAttribute` (first text written, aliases only read) and rejects `[Flags]`, shared numeric values and empty or duplicate texts; `DatastoreModel.EnsureAddedPropertiesCanBeStored` reports these when the script finishes. The provider maps such enums to `string` storage (`GetStoredType`), encodes members to their written text and decodes strictly, but `ConvertToStoredType` passes text that is already a string through unchanged, so a value that was never read is written back as it was loaded. Generated code does not decode these properties when loading: it keeps the text through `Property.ReadStoredEnumText`, converts in the getter with `Property.ParseEnum<TEnum>` (throws `PersistenceException` for unknown text) and in the setter with `Property.FormatEnum<TEnum>` (throws `ArgumentException` for an undefined member). `Enumeration.Refactor.RemoveValue` and `RemoveValues` (also for property-level enumerations) rewrite stored values with `PersistenceProvider.ReplaceStoredEnumerationValue`, which runs the shared `MigratePropertyValues` loop (and its batched copy and promotion phases in batched scripts), and rewrite static data with the same replacement; unknown names throw, a removal without replacement is rejected when a mandatory property uses the enumeration, and `Property.ReplaceRemovedEnumerationDefault` moves a mandatory default to the replacement. Refactor actions that write a default (`MakeMandatory`, `SetDefaultValue`, the entity's `SetDefaultValue`) validate it with `Property.ValidateDefaultValue` before writing. `List<enum>` properties with text-stored items have `Property.UsesEnumTextList`; the provider stores them as a list of text. Registered names that are not C# identifiers get a sanitized `EnumerationValue.MemberName`, and the generator then emits `[EnumValue]` with the original name.

Generated data holds keys in the model CLR type; the OGM interface and transaction identity map use the provider's stored representation, and generated and dynamic keys resolve through the key property. Generated and reflective mapping resolve supported types through the owning provider, including registered mappings, rather than relying solely on the static type list. Newly generated entity conversions use property metadata, and relationship materialization passes it to the provider; existing generated source must be regenerated to pick up generator changes. Generated mappings directly assign identity-mapped values, but invoke the property conversion when a converter is registered even if its model and storage types are the same. Registered scalar conversions also enable their `List<T>` and `Dictionary<TKey, TValue>` forms without pre-generated directional collection converters, subject to supported scalar storage types. Generated, reflective and dynamic property mapping keep row versions in the framework's `DateTime`/`long` representation regardless of the model's DateTime converter. Relationship creation and validity timestamps use the same framework representation. Direct query properties and their scalar aliases carry the property's conversion; matching model values in direct-property parameters, including `IN` and `NOT IN` elements, use property metadata. When a paired property policy applies, mismatched model values are rejected; otherwise compatible CLR types use type-based conversion. Parameter reuse across distinct model types is rejected if either has a model-scoped conversion. Computed results and their aliases return raw database values, and their comparison parameters and expression operands are supplied in the database representation. Timestamp-valued function inputs based directly on a timestamp property still use that property's conversion, including min/max sentinel inputs. Reusing one parameter across raw computed and converted property contexts, or between framework and ordinary DateTime properties, is rejected. Manually constructed `RelationFieldResult` instances can use the metadata-aware constructor to carry a relationship property's policy; the name-only constructor cannot infer it. Model-wide and property-level representation changes migrate affected entity and relationship attributes, including collection components; explicit property overrides and framework-managed timestamps are excluded from model-wide changes.

Generated entity keys backed by functional IDs, including UUIDs, have no public setter. An abstract interface also exposes a read-only key when any concrete descendant has a functional ID; concrete descendants without one retain their setter. The runtime key guard remains for existing generated code. Dynamic entities may set functional-ID keys only while an upgrade script is executing; the blocking upgrade transaction advances the sequence for explicit sequence IDs. Async transactions do not process the upgrade sequence cache. Raw and type-safe Cypher bypass generated-entity key checks, so callers must preserve the generator's ownership themselves. Type-safe queries can use a `FunctionalId` as an assignment value for database-side generation on supported Neo4j configurations.

| Class | Role |
|---|---|
| `Persistence\PersistenceProvider` | Connection info, database capabilities, session/transaction factory, type conversion, access to the providers/translator/templates/schema info. |
| `Persistence\NodePersistenceProvider` | Load/insert/update/delete of nodes, `GetAll`, `LoadWhere`, `Search`, functional ids, row-version check. |
| `Persistence\RelationshipPersistenceProvider` (+ `.Async`) | Load/add/remove of relationships, including time-dependent and "unmanaged" ones. |
| `Persistence\Translator\QueryTranslator`, `Neo4jQueryTranslatorV4`, `Neo4jQueryTranslatorV5`, `MemgraphQueryTranslatorV1` | Dialect specific Cypher generation (also used by the query builder). |
| `TypeConversion\Conversion` (+ `Conversion.Enum` enum text mapping), `Conversion<TFrom,TTo>`, `ListAndDictConverters` (rendered from `SupportedTypes.ttinclude`), `Core\TypeMapping` | Type conversion. |
| `Persistence\AdvancedConfig`, `TransactionLogger`, `FeatureSupport`, `NodeMapping` | Configuration, Cypher logging, capability flags, result mapping mode. |

### 3.6 Unit of work: Session and Transaction

**Mental model:** All data access happens inside an *ambient* scope that is started for a specific model: `Session.Begin<MyModel>()` / `Transaction.Begin<MyModel>()` (namespace `Blueprint41.Blocking`) or `AsyncSession.Begin<MyModel>()` / `AsyncTransaction.Begin<MyModel>()` (namespace `Blueprint41.Async`) create the scope through that model's `PersistenceProvider` and push it onto an `AsyncLocal` stack (`DisposableScope<T>`). `TransactionBase.RunningTransaction` / `SessionBase.RunningSession` find it from anywhere, also across `await`, so all actions inside the block go to the database of that model. Disposing pops the scope (and rolls back an uncommitted transaction).

Sessions and transactions require sequential use: await each operation and consume its results before starting another. `AsyncLocal` carries the ambient scope but does not synchronize access, and child flows can inherit the same mutable scope stack. Parallel database work requires separate sessions or transactions in independent execution contexts started without an existing ambient scope.

**Flavors:** `TransactionBase` / `SessionBase` (namespace `Blueprint41`) hold the flavor-neutral state and members and keep the I/O members `protected internal`. The blocking `Transaction` / `Session` only implement `IDisposable` and expose `Flush`, `Commit`, `Rollback` and `Run`; the async `AsyncTransaction` / `AsyncSession` only implement `IAsyncDisposable` and expose `FlushAsync`, `CommitAsync`, `RollbackAsync` and `RunAsync`. So `using` on an async scope does not compile. The typed `RunningTransaction` / `RunningSession` of a flavor class throws when the ambient scope is of the other flavor, so calling `Transaction.Commit()` inside an `AsyncTransaction` (or the reverse) fails at run time instead of blocking. The namespaces keep the other flavor's classes out of sight once an application picks a style. Library internals are flavor-neutral and use `TransactionBase` directly.

A `Transaction` is the unit of work:
- **Identity map**: loaded entities are registered by `(entity name, flavor)` + key (`Register`, `GetEntityByKey`), so the same node is one object per transaction and flavor.
- **Pending changes**: entity changes live in the entity objects; relationship changes are recorded as `RelationshipAction`s. Each action is applied in memory to already-loaded collections (`ExecuteInMemory` / replay) and to the database on flush (`ExecuteInDatastore`).
- **Flush** (`Transaction.Flush` / `AsyncTransaction.FlushAsync`): validate and save changed entities (sorted by entity name and key), execute pending relationship actions, validate and execute deletes. **Commit** flushes, applies any blocking upgrade functional-ID adjustments and commits the driver transaction. When the commit fails because a lock could not be acquired (`can't acquire ExclusiveLock/UpdateLock`), the transaction is restarted and the recorded work is retried.
- Disposing a transaction that was not committed rolls it back.

A `Session` has no explicit database transaction. Both implement `IStatementRunner` / `IStatementRunnerAsync` to run raw Cypher; session statements use implicit auto-commit transactions rather than one atomic transaction for the whole scope. OGM and the type-safe query builder currently require a `Transaction`, even when the query returns plain values or raw nodes. Session support for type-safe queries and query-execution hooks are planned in [ROADMAP.md](ROADMAP.md). `OptimizeFor` and `ReadWriteMode` are passed to the driver session; bookmarks (`WithConsistency`) give causal consistency.

| Class | Role |
|---|---|
| `Core\DisposableScope<T>` | Ambient `AsyncLocal` scope stack. |
| `TransactionBase` | Unit of work, identity map, relationship action log, flush/commit/rollback/retry, events (flavor-neutral base). |
| `Blocking\Transaction`, `Async\AsyncTransaction` | Public blocking and async transaction API (`Begin<TModel>`, commit/flush/rollback/run). |
| `SessionBase`, `Blocking\Session`, `Async\AsyncSession` | Ambient non-transactional scope (flavor-neutral base, blocking and async API). |
| `IStatementRunner`, `IStatementRunnerAsync`, `ReadWriteMode`, `OptimizeFor`, `Bookmark` | Running raw Cypher and scope options. |
| `Persistence\RelationshipActions\*` (`AddRelationshipAction`, `RemoveRelationshipAction`, `ClearRelationshipsAction`, `LookupRelationshipAction` and their `TimeDependent*` variants) | Recorded relationship changes. |
| `Core\IReplayableCollection` | Collections that pending actions can be replayed on. |
| `Core\PersistenceException`, `DBConcurrencyException` | Persistence errors. |

### 3.7 Entities (OGM) and flavors

**Mental model:** A generated entity is a thin, typed wrapper (`Person`) around a data bag (`Person.PersonData : Data<Person.PersonData, TKey>`). The wrapper tracks a `PersistenceState` (New, HasUid, Loaded, LoadedAndChanged, Delete, ...). Property getters call `LazyGet()` (load when only the key is known) and setters call `LazySet(...)` (mark changed, record change). Saving is not done by the entity itself: the transaction calls `Save()` on flush. Each generated data type is unique to its entity and flavor; its static reflected-property cache belongs to that type and uses the entity's provider. Regenerate entity classes after updating the runtime to the self-typed data contract.

Every entity is generated in a **flavor**:
- **Blocking**: synchronous API. Lazy loading of properties and relationship collections on first access.
- **Async**: asynchronous API (`LoadAsync`, `SaveAsync`, `GetCityAsync()`, `AddRestaurantAsync()`, `RestaurantsAsync()`). Data must be loaded explicitly; sync methods that would hit the database throw `NotSupportedException` via `EnsureFlavor`. Async entities are registered in the identity map *after* they are loaded; operations on the same transaction must be awaited sequentially.
- **Dynamic**: `DynamicEntity`, untyped, only for upgrade scripts (see [3.4](#34-dynamic-entities-and-static-data)).

Both typed flavors can be generated side by side for the same model (different namespaces, e.g. `Datastore.Manipulation.Sync` and `.Async`).

Generated `ToString()` reads the key and `Entity.DisplayProperty` directly from the data bag, without invoking lazy getters. The display property is a non-key string attribute, selected per entity including inherited properties: unique indexes first, then indexed, then unindexed; within a tier prefer `Code`, `Name`, suffix `Code`, suffix `Name`, then other names, with ordinal tie-breaking. It is recalculated during upgrades and cached after upgrade. `HasUid` and `DoesntExist` show `<not loaded>` for the display value. The generated debugger proxy exposes the persistence state and raw data, and relationship proxies expose loaded state, in-memory items and relationship metadata without loading. Unloaded relationships can have pending transaction actions that are not in the snapshot. Time-dependent snapshots include all in-memory intervals, not a lookup at the transaction time.

Entities are transaction-bound persistence objects, not supported serialization targets. Applications should map explicitly loaded data to DTOs rather than depend on reflection serializers or an accidental lazy-loaded graph.

Abstract entities and interfaces are generated as an interface plus an `OGMAbstractImpl<TSelf,TInterface,TKey>` class with static load/query helpers. Concrete types implement the interface, not the abstract helper class. Both concrete and abstract generated classes expose only their own flavor's static loading and query methods; the shared implementations are protected and retain flavor checks. Raw-string `LoadWhere` overloads are internal. Abstract static `ForceDelete(key)` / `ForceDeleteAsync(key)` first load the object, then flag it for deletion on flush or commit.

Relationship properties are exposed as:
- Lookups: `person.City` / `await person.GetCityAsync()`, with time-dependent overloads that take a moment.
- Collections: `EntityCollection<T>` (blocking), `EntityCollectionAsync<T>` (async), and `EntityTimeCollection<T>` / `EntityTimeCollectionAsync<T>` for time-dependent relationships.
- Relationship classes (e.g. `ACTED_IN`) to read and filter relationships with their properties.

**Unidentified properties**: an entity can opt in with `AddUnidentifiedProperties("ExtraData")`. Node properties that are not part of the schema are then not lost: they are loaded into, and saved from, a dictionary (`UnidentifiedPropertyCollection`) on the entity. This supports semi-structured data next to the typed properties.

| Class | Role |
|---|---|
| `Core\OGM` (interface), `Core\OgmClass` | Contract every entity implements; flavor checks (`EnsureFlavor`). |
| `Core\OGMImpl`, `Core\OGM<TWrapper,TKey>`, `Core\OGM<TWrapper,TData,TKey>` | Base for concrete entities: static `Load[Async]`, `GetAll`, `LoadWhere`, `Search`, `Map`, `LazyGet/LazySet[Async]`. |
| `Core\OGMAbstractImpl<TSelf,TInterface,TKey>` | Base for abstract entities / interfaces. |
| `Core\Data`, `Core\Data<TSelf,TKey>`, `Core\UnidentifiedPropertyCollection` | Data bag, mapping to/from stored properties, dynamic extra properties. |
| `Core\PersistenceState`, `Core\EntityFlavor` | Entity lifecycle and flavor. |
| `Core\EntityCollectionBase`, `EntityCollectionBase<T>`, `EntityCollection<T>`, `EntityTimeCollection<T>` | Blocking relationship collections. |
| `Core\EntityCollectionAsyncBase`, `EntityCollectionAsyncBase<T>`, `EntityCollectionAsync<T>`, `EntityTimeCollectionAsync<T>` | Async relationship collections. |
| `Core\CollectionItem`, `Core\CollectionItem<T>` | Item in a relationship collection, incl. start/end date. |
| `Core\InnerEnumList<TEnum>` | Inner data of a `List<enum>` property: the stored text plus the enum list the property returns. |
| `Dynamic\DynamicEntity` | Dynamic flavor entity. |

### 3.8 Code generation

**Mental model:** `Generator.Execute<TModel>(settings)` loads the model, then for every entity, relationship and the model as a whole it asks `GeneratorBase.Get(flavor, templateName)` for a template and writes the result to the configured folders. Templates are precompiled T4 classes living in the `Blueprint41.OGM` (entity templates, per flavor) and `Blueprint41.Query` (query templates, flavor independent) assemblies; they are discovered by scanning `Blueprint41.*.dll` next to `Blueprint41.Schema.dll`. This keeps `Schema` independent of `OGM` and `Query`.

| Template | Output |
|---|---|
| `Domain_Data_Entity` (Blocking / Async) | Concrete entity class. |
| `Domain_Data_Entity_Abstract` (Blocking / Async) | Interface + abstract implementation for abstract entities. |
| `Domain_Data_Entity_Relation` (Blocking / Async) | Relationship class. |
| `Domain_Data_Register` (Blocking / Async) | `Register.Types()`: binds generated types to the model per flavor. |
| `Domain_Data_Node` (Query) | Query node, alias and list alias classes. |
| `Domain_Data_Relationship` (Query) | Query relationship classes. |

For properties with `Property.UsesEnumText`, the entity, abstract and relationship templates keep the stored text: `InnerData` holds a `string` for both registered enumerations and enum-typed properties, and relationship classes keep a private text field per such property. The property getter and setter convert with `ParseEnum` / `FormatEnum`, while the debugger display, static data and event arguments use the raw text, so an unknown stored value only fails when the property itself is read. A storage conversion on the property switches it back to the ordinary typed mapping. For `List<enum>` properties with `Property.UsesEnumTextList`, `InnerData` holds an `InnerEnumList<TEnum>`: a `List<string>` of the loaded text that also keeps the `List<TEnum>` the property returns (created on the first read, or the assigned list), and copies it back to text with `SyncText` when the data is mapped for saving. Generated method parameters come from `ToJsonNotation(forComparison, ...)`, and the bodies that use them apply the same filter: `Where` and `GetIf` methods use `Generator.IsComparableArgument` (attribute properties whose `ValueKind` is `Scalar`), while `Assign`, `Set` and `Add` use `Generator.IsAssignableArgument` (every attribute property). `Set` and `Add` pass each value through the relationship property's `ConvertToStoredType`.

| Class | Role |
|---|---|
| `DatastoreTemplates\Generator` | Orchestration and naming helpers. |
| `DatastoreTemplates\GeneratorSettings`, `GeneratorFlavorSettings`, `EntityGenerationFlavor` | Output folders/namespaces per flavor. |
| `DatastoreTemplates\GeneratorBase` (+ `.Template`) | Template base class and discovery. |
| `DatastoreTemplates\GeneratorResult<T>` | Generated content per flavor. |

### 3.9 Query builder

**Mental model:** A fluent builder that mirrors Cypher clauses, where every step returns an interface that only allows valid next clauses (`IMatchQuery` → `IWhereQuery` → `IReturnQuery` → ...). Patterns are built from generated nodes (`node.Person.Alias(out var p).Out.ACTED_IN.In.Movie`) and expressions from typed result classes (`StringResult`, `NumericResult`, `DateTimeResult`, `BooleanResult`, list variants), so operators such as `==`, `>`, `Contains` produce Cypher fragments. `Compile()` renders the Cypher text through the `QueryTranslator` of the running transaction and produces a `CompiledQueryInfo`; `GetExecutionContext()` sets parameters and `Execute()` / `ExecuteAsync()` runs it and maps the rows (to entities of the requested flavor, read-only or writable, or to raw values).

Compiled queries can also be used as a filter for entities (`LoadWhere(ICompiledQuery)`) or registered as stored queries.

Comparisons on a text-stored enum property whose enum has aliases are rewritten by `QueryExtensions.TryCompileEnumAliasCondition`: `==`, `!=` and `In` compile to `x IN $p` or `NOT(x IN $p)`, and `CompileState.EnumAliasParameterBindings` makes `CompiledQuery.ConvertParameter` expand the parameter to the value plus its aliases. Enum operands given as plain values are substituted with constant parameters so they take the same path. Enums without aliases keep a plain comparison.

| Class | Role |
|---|---|
| `Query\Cypher` | Static entry point (`Match`, `OptionalMatch`, `Search`, `CallSubQuery`, `Query`). |
| `Query\Query` + `IBlankQuery`, `IMatchQuery`, `IWhereQuery`, `IWithQuery`, `IReturnQuery`, `IOrderQuery`, `IPageQuery`, `IModifyQuery`, `ICompiled`, ... | Builder state machine. |
| `Query\Node`, `RELATIONSHIP`, `AliasResult`, `PathResult` | Pattern building blocks (generated subclasses per entity/relationship). |
| `Query\Result`, `FieldResult`, `StringResult`, `NumericResult`, `FloatResult`, `DateTimeResult`, `BooleanResult`, `ListResult<T,TList>`, `SpecificListResult`, `AsResult`, `QueryCondition`, `Operator`, `Literal`, `JsNotation` | Typed expressions and conditions. |
| `Query\Functions`, `QueryExtensions` | Cypher functions and helpers. |
| `Parameter` | Named query parameters. |
| `Query\CompileState`, `CompiledQueryInfo`, `ResultHelper` | Compilation and result typing. |
| `QueryExecutionContext` | Parameter binding, execution and result mapping. |

### 3.10 Events

Version 2 keeps focused entity initialization and transaction lifecycle events:

- **`OnNew`** initializes in-memory defaults for manually constructed entities.
- **`OnBegin`** runs at first driver-transaction use; nested statements use that same transaction.
- **`OnBeforeFlush`** sees a snapshot of pending entities before every flush. Mutations made by the handler are included in the work calculated afterward.
- **`OnBeforeCommit`** runs after the regular flush; if a handler runs, another flush precedes functional ID processing and driver commit.
- **`OnAfterCommit` / `OnAfterRollback`** run after completion, including for unused scopes, with state but without transaction or entity access.

Generated `OnNew` subscriptions use separate blocking and async-flavor proxies, registered with `IEntityEvents.OnNewBlocking` and `OnNewAsync` respectively. Both execute synchronously for in-memory defaults; transaction database access and flush/commit/rollback are rejected inside the handler. When either flavor has a handler, all generated flavors of the model must have one unless `IEntityEvents.RequireMatchingOnNewHandlers` is disabled. Generated flavors are known from runtime registration or from the `Blueprint41.GeneratedFlavor` assembly metadata that each generated `Register` class emits (`DatastoreModel.IsFlavorGenerated`; it inspects loaded assemblies, and the supported setup generates both flavors into a single assembly); transaction events use the same check. Internal materialization suppresses entity handlers. Regenerate entity classes to use the flavor-specific registrations.

Transaction handlers are flavor-specific and async handlers are awaited sequentially. `OnBegin` registrations are static; the other registrations are per transaction. Matching requirements are independently configurable for each event. Event handlers may not flush, commit or roll back; `OnNew` also cannot access the database, even inside a nested event. Transaction data is a lazily created concurrent dictionary; its entries are restored in place from a shallow snapshot for each commit retry, so referenced objects are not cloned. Retrying disposes the previous driver transaction and session before creating replacements. See [work-item-async-validation.md](work-item-async-validation.md) for remaining verification.

The fine-grained v1 change events (property and relationship changes) were dropped on purpose: tracking relationship changes correctly is tricky, few applications rely on them, and database triggers can cover those use cases. `EventOptions` controls entity/graph events; transaction lifecycle events are independent of it. `EventOptions.GraphEvents` is a leftover that is being phased out (see [ROADMAP.md](ROADMAP.md)). Entities keep an `EventHistory`.

| Class | Role |
|---|---|
| `Events\EntityEventArgs`, `EntityEventArgs<TSender>`, `TransactionEventArgs` | Event payloads. |
| `Events\EventOptions`, `EventTypeEnum`, `OperationEnum`, `IEntityEvents` | Event configuration and types. |
| `DatastoreTemplates\EventHandler<TSender,TArgs>` | Typed event handler used by generated code. |

## 4. Typical flows

**Startup**

1. `Driver.Configure<Neo4j.Driver.IDriver>()` binds the driver facade.
2. `MyModel.Connect(uri, authToken, database, advancedConfig)` stores the connection for this model type (once per model) and runs the upgrade scripts: schema migrations always in memory, and for scripts new to the database also their refactor Cypher and data migration scripts. Then it applies constraints and functional ids.
3. `MyModel.Model` returns the upgraded model instance. Without `Connect`, `MyModel.Model` executes the scripts in memory only, against a void provider (useful for code generation).

**Load, change, commit (blocking)**

1. `using (Transaction.Begin<MyModel>())` pushes a transaction.
2. `Person.Load(uid)` checks the identity map, else creates a wrapper with state `HasUid` and loads it through `NodePersistenceProvider`.
3. `person.Name = "x"` → `LazySet` marks the entity changed. `person.Restaurants.Add(r)` records an `AddRelationshipAction`.
4. `Transaction.Commit()` → flush (validate, save nodes, execute relationship actions, deletes) → commit the driver transaction.

**Query**

1. `Cypher.Match(...).Where(...).Return(...).Compile()` renders Cypher for the current database.
2. `compiled.GetExecutionContext().Execute()` runs it in the running transaction and maps the result.

## 5. Conventions worth knowing

- Generated `.cs` files next to `.tt` files are T4 output: change the `.tt` file and regenerate rather than editing the `.cs` file.
- The code generated for the unit tests is produced by `UnitTest.Generation`; regenerate after changing templates or `MockModel`.
- Database-version specific behavior lives in classes/folders suffixed with `Neo4jV4`, `Neo4jV5` or `MemgraphV1`.
- Each blocking API has an async counterpart with the `Async` suffix; keep both in sync when changing behavior.

## 6. Design decisions

- **Async first, Blocking kept.** Both flavors are generated. A transaction or session is either blocking (`Blueprint41.Blocking`) or async (`Blueprint41.Async`), so the wrong kind of call does not compile or throws instead of blocking; the upgrade mechanism (and therefore `DynamicEntity`) stays blocking.
- **Modular packages.** Driver, Schema, OGM and Query are separate so applications only reference what they need. The planned v2 NuGet ids are `Blueprint41.V2.Driver`, `Blueprint41.V2.Schema`, `Blueprint41.V2.OGM` and `Blueprint41.V2.Query`; OGM and Query depend on Schema, which depends on Driver. See [ROADMAP.md](ROADMAP.md) for the package decision.
- **Driver version independence** through runtime binding instead of one package per Neo4j driver version.
- **One database per model, multiple models per application.** Transactions are started for a model (`Transaction.Begin<MyModel>()`), so each model has its own connection and several models/databases can be used side by side.
- **Focused events.** Entity initialization and transaction lifecycle events replace fine-grained change events. `EventOptions.GraphEvents` will be phased out.
- **Sequential transaction use.** Sessions and transactions do not support overlapping operations; use separate scopes for parallel work.
- **Core features**: static data and unidentified properties are main features. SubModels mainly serve documentation; documentation generation is planned as a main feature.

Planned and open work is tracked in [ROADMAP.md](ROADMAP.md).
