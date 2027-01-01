# Blueprint41 version 2

Blueprint41 is a .NET Object Graph Mapper (OGM) for the graph databases **Neo4j** (v4 and v5) and **Memgraph**. It lets you work with a graph database through strongly typed C# objects and a strongly typed Cypher query builder, while the database schema evolves safely through versioned upgrade scripts written in C#.

This folder contains version 2 of Blueprint41. The solution is `Blueprint41 V2.sln`. But the content of folder 'Version 1' is the legacy version 1 code base.

## What is new in version 2

- **Async support** (the main goal): every entity is generated in a Blocking and an Async flavor, which can be used side by side.
- **Pick only what you need**: the code is split in separate packages, so an application can use
  - the version independent driver only,
  - schema version control only,
  - schema version control + entities (OGM),
  - schema version control + type-safe queries,
  - or schema version control + entities + type-safe queries.
- **One package for every Neo4j driver version**: version 1 needed a separate package per Neo4j driver version; version 2 binds at runtime to the driver the application references.
- **Multiple databases / models**: transactions are started for a model (`Transaction.Begin<MyModel>()` instead of v1's `Transaction.Begin()`), so an application can use several models, each connected to its own database.
- **Focused events**: entity initialization and transaction lifecycle events replace the fine-grained change events (see below).

Planned work is listed in [ROADMAP.md](ROADMAP.md).

## What it does

### 1. Define your graph model in C#

You describe the data model (entities, properties, relationships, interfaces, enumerations and functional ids) in a class that derives from `DatastoreModel<TSelf>`. The model is built from upgrade scripts: methods decorated with `[Version(major, minor, patch)]`. Each script describes the changes compared to the previous version, for example:

```csharp
[Version(0, 0, 0)]
public void Script_0_0_0()
{
    Entities.New("Person", Entities["BaseEntity"])
        .AddProperty("Name", typeof(string), false).SetFullTextProperty();

    Relations.New(Entities["Person"], Entities["Movie"], "ACTED_IN", "ACTORS")
        .SetInProperty("ActedInMovies", PropertyType.Collection)
        .SetOutProperty("Actors", PropertyType.Collection);
}
```

Modifiers placed directly after `AddProperty`, `SetInProperty` or `SetOutProperty` (such as `.SetKey()` or `.SetFullTextProperty()`) apply to the property that was just declared; entity and relationship modifiers can follow them in the same chain.

### 2. Automatic schema and data upgrades

When the application starts and calls `MyModel.Connect(...)`, Blueprint41 compares the scripts with the scripts already applied to the database. Scripts that were not applied yet are executed, including their refactoring actions (rename/merge/convert/remove properties, rename entities or relationships, set default values, ...). Afterwards the indexes, constraints and functional id generators in the database are brought in line with the model. A database of any older version is thereby upgraded to the latest model without hand-written migration Cypher.

Directional `Conversion<TFrom, TTo>` conversions are a framework mechanism. Built-in directional converters, including `DateTime` to `long`, `decimal` to `long`, `Guid` to `string` and the list and dictionary forms, are available process-wide through `Conversion<TFrom, TTo>.Convert(value)` and `Conversion.Convert(...)`, but applications cannot register their own: custom conversions are paired `StorageConversion` classes. When no built-in converter exists, a cast operator or `IConvertible` is used; both run with the invariant current culture, which is restored afterwards even on failure. `IConvertible` also receives the invariant format provider. Direct C# casts and custom conversion functions are unaffected; operators that use other culture sources or external state may still be nondeterministic. The old `[assembly: Conversion(...)]` attribute and assembly scanning have been removed. Directional converters do not enable storage mappings: paired storage conversions are model-scoped and registered in upgrade scripts, as described below.

A paired storage conversion converts in both directions and declares a `ReplayIdentity`: a stable, nonsecret name for the stored representation. Within a model, an identity belongs to one conversion class; registering a different class with the same identity throws. Identities starting with `bp41:` are reserved for Blueprint41's own conversions. Use a new identity whenever the stored representation changes, and never reuse a retired one:

```csharp
public sealed class SecretStringConversion : StorageConversion<string, string>
{
    public override string ReplayIdentity => "mycompany:secret-string";
    public override string ToStorage(string value) => Protect(value);
    public override string FromStorage(string value) => Unprotect(value);
}
```

A property can opt into a paired storage conversion directly when it is defined, or immediately afterward in the same upgrade script:

```csharp
Entities.New("Person")
    .AddProperty("Secret", typeof(string), nullable: true).WithStorageConversion(new SecretStringConversion());

// Or, for a property created earlier in this same script:
Entities["Person"].Properties["Secret"].Refactor.RegisterStorageConversion(new SecretStringConversion());
```

Every model states how `DateTime`, `decimal` and `Guid` values are stored by overriding `InitialStorageConversions()`. A field left at its default is `NotSupported`, so that type gets no storage representation. For migrated v1 databases, return `StorageOptions.UseV1Conversions()` to keep their existing `DateTime`/`long` (Unix milliseconds), `decimal`/`long` (scaled by 10^8) and braced lower-case `Guid`/`string` representations:

```csharp
protected override StorageOptions InitialStorageConversions() => StorageOptions.UseV1Conversions();

// Or select each representation:
protected override StorageOptions InitialStorageConversions() => new StorageOptions
{
    DateTime = DateTimeStorage.UnixMilliseconds,
    Decimal = DecimalStorage.String,
    Guid = GuidStorage.CanonicalLower,
};
```

`GuidStorage` offers compact (`c5d601e083124aa39c44c804720a950b`), canonical (`c5d601e0-8312-4aa3-9c44-c804720a950b`) and braced (`{c5d601e0-8312-4aa3-9c44-c804720a950b}`) text, each in lower or upper case. Reading accepts any format and case, but database comparisons of the stored text are case-sensitive, so pick the form other systems that query the same data use.

`DecimalStorage` offers a long scaled by 10^2, 10^4, 10^6 or 10^8 (`ScaledLong2` to `ScaledLong8`; scale 8 is the v1 representation), which compares and sorts numerically but rounds to that many decimals and limits the range to about ±9.2 × 10^(18 - scale), or lossless text (`String`), which compares and sorts as text. For another scale, construct `new DecimalToLongStorageConversion(scale)` with a scale from 0 to 18 and register it in an upgrade script.

These options are the initial state of the database only. They apply before the first upgrade script, are recorded on the `RefactorVersion` node during the first upgrade, and are checked on every later upgrade: once a script has completed, connecting with different options fails. A database without recorded options, such as a v1 database, adopts the model's options. To change a representation later, use `Refactor.RegisterStorageConversion(...)` in an upgrade script, which migrates the existing data. The options are not checked against the capabilities of the connected database.

A model-wide `Refactor.RegisterStorageConversion(...)` registers or replaces a paired converter such as `StorageConversion<Uri, string>` for all properties of that model type. Registering or replacing it in an upgrade script migrates existing scalar, list and dictionary values on nodes and relationships in ID-paged batches within the script transaction; explicit property overrides are not changed. `Refactor.RemoveStorageConversion(modelType)` restores a supported native identity mapping for that model type. Property-specific policies can replace or remove their override with `property.Refactor.RegisterStorageConversion(...)` and `property.Refactor.RemoveStorageConversion()`. Converters must store a type the database stores as itself (`bool`, `long`, `double`, `string`, and `byte[]` on Neo4j only) or a `List<T>` of `bool`, `long`, `double` or `string`, which is stored as a native list, for example a `Stack<string>` stored as `List<string>`; other storage types, including nullable types, arrays and nested lists, are rejected when the conversion is registered. A `List<T>` or `Dictionary<TKey, TValue>` without a conversion of its own converts its items one by one, so the item type's conversion must store a single value: with a `Stack<string>` conversion that stores a list, a `List<Stack<string>>` property needs its own conversion, for example to `List<string>` or to a JSON `string`. A dictionary key whose type has a registered conversion also needs a `Scalar` conversion, one that declares both `IsImmutable` and `IsDeterministic` (see below), so equal keys are always stored the same way; list items and dictionary values don't. `byte[]` and `CompressedString` can't be list items, dictionary keys or dictionary values; a collection of them needs a conversion for the collection type itself. Removal is rejected for CLR types that have no supported native identity representation. Framework-managed timestamp properties keep their fixed representation. A property added in an upgrade script whose type has no supported storage mapping, no model-wide storage conversion and no property-specific storage conversion fails when that script finishes, with an error naming the property; for example a property of an application type such as `Uri` needs a `StorageConversion`, while enums are stored as text (see below). `PersistenceProvider.SupportedTypeMappings` reports active default and model-wide storage mappings; property-scoped mappings are resolved from property metadata, and `QueryTypeMappings` retains broader type metadata used by query compilation.

Property-bound conversions are resolved through `Property.GetStoredType()`, `ConvertToStoredType(...)` and `ConvertFromStoredType(...)`. During upgrade scripts the effective policy is resolved each time; after successful model execution the property caches its paired policy. Generated data retains model values, so mutable collections are converted when mapped. Generic `StorageConversion<TModel, TStorage>` object conversion preserves null inputs and rejects null outputs for non-null inputs. A `StorageConversion` can opt in to round-trip normalization on generated property assignment by overriding `NormalizeOnAssignment`; it defaults to `false`. The included DateTime and scaled-long decimal policies (`UnixMilliseconds` and `ScaledLong2` to `ScaledLong8`) opt in, as do framework timestamps. Converter authors should only opt in when replacing the assigned value with its round trip is appropriate. A `StorageConversion` also declares two facts about its values, both `false` by default: `IsImmutable` (a model value can never change in place) and `IsDeterministic` (equal model values always produce equal stored values, so database comparisons are meaningful). The included conversions declare both. Each attribute property has a `ValueKind` computed from these: with a conversion it is `List` when the conversion stores a list, `Blob` when it stores `byte[]`, and otherwise `Scalar` when the conversion declares both and `Blob` when it doesn't; without one it is `List` for `List<T>`, `Scalar` for strings and value types (including enums) and `Blob` for anything else, such as dictionaries and `byte[]`. Only `Scalar` properties can have an index or a unique constraint or be a key; otherwise the script fails when it finishes. Generated `Where` and `GetIf` methods only have parameters for `Scalar` properties, because only those can be compared in the database; generated `Assign`, `Set` and `Add` methods have a parameter for every attribute property, and store the values through the property's conversion. Generated queries use a list result type (`StringListResult` or `ListResult`) for properties stored as a native list, also through a conversion, and `MiscResult` for a `List<T>` that a conversion stores as a single value. The included conversions never normalize `List<T>` or `Dictionary<TKey, TValue>` values on assignment: the caller keeps the same instance and items, and the items are converted one by one when saved and loaded. A custom conversion for a whole collection type can be registered model-wide or on a single property; it is applied as written, including its `NormalizeOnAssignment` choice. Regenerate entity classes to enable normalization. Property conversion failures include the owner, property, direction and value, retain the original value in exception data and preserve the original exception; treat these diagnostics as potentially sensitive.

**Enum properties** are stored as text unless a model-wide or property-specific `StorageConversion` applies. This covers both registered enumerations (`AddProperty("Status", new[] { "Active", "Inactive" })`, which generates an enum type) and properties of your own enum type. The stored text is the member name, or the first argument of `[EnumValue("value", "alias", ...)]` on the member. Aliases are accepted when reading but never written, so old texts can still be read after a member has been given a new value. A member with `[EnumValue]` is not matched by its member name, and numbers are only accepted when they are a value or alias text. Registered names that are not valid C# identifiers get a sanitized member name with `[EnumValue]` carrying the original name; names that would produce the same member are rejected. Generated entities and relationship items keep the stored text as loaded, so loading never fails and an untouched value is written back unchanged; the debugger display, static data and event arguments show that text. Reading a property whose text is not a value or alias throws a `PersistenceException`; assigning an undefined member, such as `(MyEnum)5`, throws an `ArgumentException`. Query comparisons `==`, `!=` and `In` against an enum with aliases also match rows that still hold an alias. `[Flags]` enums, enums whose members share a numeric value and enums with empty or duplicate values and aliases cannot be stored as text; such a property needs a `StorageConversion`, otherwise its script fails when it finishes. `List<enum>` properties follow the same rules per item: loading keeps the text, the first read maps it to a `List<MyEnum>` that is kept, so the property returns the same list instance and in-place changes are saved; an assigned list is kept as is. An unknown item throws a `PersistenceException` when the property is read, and an undefined member throws an `ArgumentException` when it is assigned or, for an in-place change, when the entity is saved. As for other lists, an in-place change on a loaded entity does not mark it as changed. `Enumeration.Refactor.RemoveValue(name, replaceWith)` removes a value and replaces it in the database and in static data for every property that uses the enumeration; without a replacement the value is removed (set to null), which is rejected when a mandatory property uses the enumeration. A mandatory property whose default is the removed value gets the replacement as its default. `RemoveValues(...)` removes several values without replacement, also for an enumeration declared with `AddProperty`. Both throw an `ArgumentException` for a name that is not a value of the enumeration, and both also work in `[Batched]` scripts. `MakeMandatory`, `SetDefaultValue` and the entity's `SetDefaultValue` reject a default that is not a value of the enumeration or a member, value or alias of the enum, so refactors only write valid values.


Upgrade scripts have two kinds:

- **Schema migration**: changes to the model itself. These always run, also without a database, because they build the in-memory model. Refactor data statements and storage-policy conversion pages run in the script transaction; schema and functional-ID reconciliation can still commit separately.
- **Data migration**: a separate method marked `[Version(...), DataMigration]` changes existing data. It runs only with a database attached and when its version is new. Dynamic entities and `DataMigration.ExecuteCypher(...)` use the script transaction; its writes and version record commit or roll back together. Normal model mutations are rejected.

Move each former `DataMigration.Run` block into a separately versioned `[DataMigration]` method, in the intended order relative to schema scripts; `Run` has been removed. Do not mix schema mutations into that method:

```csharp
[Version(0, 0, 1), DataMigration]
public void MigratePeople()
{
    DataMigration.ExecuteCypher("MATCH (p:Person) SET p.Migrated = true").Consume();
}
```

Ordinary refactor data statements and storage-policy migration pages can see earlier writes in the script and roll back with it. Paging limits each read but does not bound the database transaction's memory. Upgrade scripts must be synchronous; `async void` methods are rejected.

A schema script marked `[Version(...), Batched]` instead runs replayable operations in independently committed batches, then commits the version. The initial scope supports label application, supported storage-policy and CLR-type property conversions and enumeration value removal on Neo4j 5+ and Memgraph. Unsupported mutations, Neo4j 4, Memgraph relationship uniqueness and untracked model-only conversion changes are rejected for new batched scripts. Model-only and already-applied scripts still reconstruct the model. Batched scripts use conversion replay identities to resume an interrupted conversion; built-in directional conversions, including casts and `IConvertible` conversions, are identified by their type pair. Script authors must make converters deterministic and change their `ReplayIdentity` when their behavior changes. A batched conversion copies every row and marks each copied row, so a conversion may produce null; null is only accepted for a nullable property, in batched and ordinary scripts. Framework statement guards do not authorize arbitrary queries in a batched script.

Batched property conversions use the same schema removal as property refactors; ordinary reconciliation reapplies the model's indexes and constraints after the script. Version 2 currently assumes database schema is created by the model. Composite schema and reconciliation of externally added definitions are future work. Memgraph relationship uniqueness remains unsupported: ordinary schema reconciliation creates a non-unique relationship property index instead, without enforcing uniqueness. Memgraph clears schema before each new batched script, so schema can still be changed before an unsupported operation is rejected.

The experimental batched recovery format changed. Delete and recreate any development or test database containing an interrupted experimental batched upgrade before using this version; do not resume its old progress.

Migration guards are a script-author contract, not a security boundary: retained mutable static-data aliases, reflection, direct driver access, independently created sessions/transactions and external side effects can bypass them or the script transaction. Do not use them to change model state or perform untracked writes. Complete all work synchronously before returning; do not start concurrent or detached work.

`property.Refactor.Convert(target)` decodes stored values using the property's current storage conversion (property-specific, otherwise model-wide), applies the built-in directional C# conversion, and encodes using the target type's model-wide conversion. `Convert(target, targetStorageConversion)` encodes with the given conversion instead and makes it the property's conversion; without it, a property-specific conversion is dropped. `Convert<TFrom, TTo>(customConversionLogic)` and `Convert<TFrom, TTo>(targetStorageConversion, customConversionLogic)` replace the built-in conversion with your own function. `TFrom` must be the property's type (or its nullable form), the function receives decoded non-null values, must not return null, and must not issue database statements. The same conversion is applied to stored values and static data. Both sides need a storage conversion or a supported storage mapping; value-dependent failures abort the script. Framework timestamps cannot be converted. Custom logic also works in `[Batched]` scripts; its replay identity is derived from the function's method, so rebuilding the assembly changes it, just like the script fingerprint. Built-in conversions work in `[Batched]` scripts too.

To compress a string property, use `property.Refactor.Convert(typeof(CompressedString))`: stored values are decoded with the property's current storage conversion, compressed through `CompressedString`'s implicit conversion from `string`, and stored as byte arrays; a property-specific conversion is dropped. It also works in `[Batched]` scripts. It is not supported on Memgraph, which has no byte arrays.

Inside upgrade scripts, data is accessed with **dynamic entities**: untyped objects that have the shape of the entity at that point in the scripts (generated classes always have the latest shape, so they cannot be used there). When an assigned attribute value has a different type, `Convert.ChangeType` uses the invariant format provider; custom `IConvertible` implementations must honor it. Explicit functional-ID keys, including UUID keys, may be assigned to dynamic entities only inside an upgrade script.

**Deployment requirement:** stop all application traffic and outstanding database work before running upgrades and resume traffic only after the upgrade completes. Take a verified, restorable backup before upgrading. These are the operator's responsibilities; Blueprint41 does not enforce them or verify backups. Upgrade scripts run sequentially and must not start concurrent upgrade work.

Blueprint41 coordinates upgrading instances with a persistent database marker. Others wait, then recheck script versions. The reserved label `BP41DbUpgradeLock` and its uniqueness constraint on `key` must not be changed or removed by applications, scripts or external schema management. The database user needs permission to inspect and create the constraint and update the marker. Memgraph must use transactional storage; Blueprint41 checks its storage mode and uses snapshot isolation for marker updates. The database storage mode must not be changed during an upgrade.

`AdvancedConfig.UpgradeLockLeaseDuration` defaults to 30 minutes and `UpgradeLockWaitTimeout` to one hour. The latter bounds polling and conflicts while updating the upgrade marker, not a database call that itself blocks or general transaction retries. Choose a lease comfortably longer than the longest possible operation, lock wait and commit; Blueprint41 does not inspect or enforce server timeouts, and a disabled timeout is not a finite bound. The database clock must remain reliable. The lease is renewed before upgrade statements, before explicit commits and at completion; there is no background heartbeat.

By default, when a lease expires, waiting instances fail with an uncertain-upgrade error instead of taking over. The original owner can still renew and finish if it retains ownership. `AdvancedConfig.AllowExpiredUpgradeLockTakeover = true` enables **best-effort** automatic takeover. It is not a fencing guarantee: a displaced owner fails its next ownership check and rolls back an open explicit transaction, but an already-running operation or commit may still finish. This limitation applies especially to Memgraph schema operations, which use implicit transactions. Takeover may repeat partially committed batches or external side effects; use it only if the specific upgrade is safe to resume.

An upgrade can commit refactor operations separately from the script's version record. Ambient transaction lock conflicts during an upgrade are not automatically retried: the transaction retry loop cannot replay the script statements and version write. If the driver reports an error after an upgrade commit is submitted, Blueprint41 reports the outcome as uncertain and rejects further transaction and upgrade operations, including separate session statements and progress writes, explicit rollback and rollback during disposal because the transaction may already have committed; a later upgrade reconciles the persisted version and progress. If an upgrade fails or its outcome is uncertain, stop all instances and outstanding database work before deciding whether to restore the backup. Do not assume that restarting the upgrade will safely undo or repeat partially committed work. After stopping all work and restoring or otherwise verifying the database is safe to retry, an operator may clear a retained failed marker with `MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null`; never do this while an upgrader might still run.

### 3. Static data

Reference data that the application depends on (for example ratings, statuses or types) can be defined in the upgrade scripts with `Entities["Rating"].Refactor.CreateNode(new { ... })`. Static data is created in the database during the upgrade, follows later refactorings and gets type-safe constants in the generated code.

For a unique non-key string property, both generated flavors also provide a runtime lookup such as `Rating.StaticData.Code.FromValue(code)`. It uses the model's static values without a transaction or database call, matches case-sensitively, returns the key type's default for an unknown value, and throws for null input. The old `GetRatingKeyByCode(code)` method is replaced by this API; regenerate the entity classes and update callers. An entity's data should be treated as either static or dynamic, not mixed.

### 4. Unidentified properties

An entity can opt in to keep node properties that are not part of the schema (`AddUnidentifiedProperties("ExtraData")`). They are available as a dictionary on the entity, which allows semi-structured data next to the typed properties.

### 5. Generated, type-safe data access classes

A code generator turns the model into C# source code:

- **Entity classes** (CRUD) for every entity and relationship, with properties, lookups and collections that map to relationships. They are generated in two flavors:
  - **Blocking** (synchronous API, e.g. `Person.Load(uid)`, `person.Name`, `person.ActedInMovies.Add(movie)`).
  - **Async** (asynchronous API, e.g. `await Person.LoadAsync(uid)`, `await person.AddActedInMovieAsync(movie)`).
- **Query classes** (nodes, aliases and relationships) used by the type-safe Cypher query builder.

Because the code is generated from the model, the compiler tells you which code is affected when the model changes. Each flavor exposes only its own static loading and query methods. For an abstract entity such as `Document`, the separate generated `Document` class provides those static methods; concrete entities implement `IDocument` and the loaders return that interface. Regenerate entity classes when updating to the self-typed `Data<TSelf, TKey>` base class or the updated key and row-version mapping.

Generated entities have a concise `ToString()` showing their type, key and selected display property without loading data. The expanded debugger view shows persistence state, in-memory properties and relationship snapshots; an unloaded relationship is not an empty one. Entities are transaction-bound and are not supported serialization targets; use explicit DTOs when serializing data.

### 6. Unit of work with transactions

Data is read and changed inside an ambient session or transaction that is started for a model. Blocking code uses `Session` / `Transaction` from the `Blueprint41.Blocking` namespace (`using (Transaction.Begin<MyModel>()) { ... Transaction.Commit(); }`), async code uses `AsyncSession` / `AsyncTransaction` from the `Blueprint41.Async` namespace (`await using (AsyncTransaction.Begin<MyModel>()) { ... await AsyncTransaction.CommitAsync(); }`). The blocking classes only expose blocking members and the async classes only async members, and each throws when it is used inside a scope of the other flavor. Everything inside that block (same thread or async context) goes to the database of that model. Each model connects to one database, and an application can use several models, and therefore several databases, side by side. Loaded objects are tracked in the transaction, changes are kept in memory and written to the database on `Transaction.Flush()` / `Transaction.Commit()` (or `AsyncTransaction.FlushAsync()` / `AsyncTransaction.CommitAsync()`). Features include:

- Identity map: an object is loaded only once per transaction.
- Lazy loading of properties and relationship collections (blocking flavor).
- Time-dependent relationships (relationships with a start and end date, e.g. "a person lived in a city from ... till ...").
- Functional ids (human readable, generated keys such as `P123`) next to UUIDs. Generated entity keys backed by a functional ID, including UUIDs, are read-only; regenerate entity classes to expose this restriction at compile time. Keys without a functional ID remain assignable on concrete entities. A shared abstract interface has a read-only key if any concrete descendant has a functional ID. Raw and type-safe Cypher bypass these entity checks.
- Events: entity `OnNew` and transaction `OnBegin`, `OnBeforeFlush`, `OnBeforeCommit`, `OnAfterCommit` and `OnAfterRollback`. The fine-grained property/relationship change events of version 1 were removed on purpose; database triggers can cover those use cases.
- Optional row-version based optimistic concurrency (`DBConcurrencyException`) and locked loads.

Transactions and sessions are not safe for concurrent use. Complete each operation before starting the next, including awaiting asynchronous operations and consuming their results. Parallel database work requires separate sessions or transactions in independent execution contexts started without an existing ambient scope. The ambient async scope flows across `await` but does not serialize access or make shared state thread-safe; child flows can inherit the same mutable scope stack.

`OnNew` handlers are synchronous in both flavors and are for in-memory initialization: database operations and flush, commit or rollback on the transaction throw while a handler is running. Register handlers for all generated flavors of the model; otherwise creation throws. To allow intentionally flavor-specific handlers, set `entity.Events.RequireMatchingOnNewHandlers` to `false`. Generated entities expose their own `Events.OnNew`; direct model-level subscriptions use `entity.Events.OnNewBlocking` or `OnNewAsync`. The former model-level `OnNew` is removed; move blocking registrations to `OnNewBlocking`. Regenerate entity classes to route their handlers to the matching flavor.

`TransactionBase.OnBegin` and `OnBeginAsync` are static registrations; the other transaction events are registered on a transaction instance, with an `Async` suffix for async handlers. Async handlers are awaited in subscription order, and blocking handlers run only on blocking paths. By default each event with a handler requires a handler for every generated flavor of the model; its `RequireMatching...Handlers` option can disable this check. The generated `Register` class of each flavor declares that flavor as assembly metadata (`AssemblyMetadata` key `Blueprint41.GeneratedFlavor`), so the check also works for an unused or raw-query-only transaction before any generated entity initializes. The supported setup generates both flavors into one assembly. Generating one flavor per assembly is possible, but then the check only sees the flavors declared by the assemblies that are loaded, and a missing counterpart handler in the other assembly is not reported. Regenerate the code to emit the metadata. `OnBegin` runs when the driver transaction is first used and can execute statements in it. It does not fire for an unused scope. A failed begin handler is not rerun on that driver transaction; subsequent use and commit rethrow its exception, and rollback remains available. Every flush invokes `OnBeforeFlush` with a snapshot of pending entities; handler changes are included in that flush. Commit flushes, invokes `OnBeforeCommit`, flushes again if that flavor's handler ran, applies any blocking upgrade functional-ID adjustments, commits, marks the transaction complete, then invokes `OnAfterCommit`. The old `OnCommit` event is replaced by `OnBeforeCommit` and `OnAfterCommit`. Completion events also run for unused scopes and expose transaction data, not the transaction or entities. Flush, commit and rollback are forbidden within any transaction event handler.

All transaction event arguments expose the same lazily allocated `ConcurrentDictionary<string, object>` as `TransactionData`. Before the commit retry loop, its entries are shallow-snapshotted and restored in the same dictionary for each retry; mutable values are not cloned. Avoid concurrent mutations during retry and await handler work before returning. Dictionary operations are thread-safe, but stored objects and multi-operation sequences are not. A transient lock failure during commit rolls back the driver transaction, restores the entities to their pre-flush state and starts a new driver transaction, so `OnBegin` and `OnBeforeCommit` run again on the retry. Because `TransactionData` is restored, a before-commit handler cannot use it to detect that it already ran; entities it created during the failed attempt stay registered and are persisted again, so handlers must tolerate being invoked more than once.

Committing or rolling back an unused scope does not start a driver transaction solely to close it. Disposing an uncommitted transaction attempts a rollback and releases its driver resources even if rollback or an after-rollback handler fails. A rollback or disposal exception propagates from `using` / `await using` and can mask an exception already thrown by the scope body; after an uncertain commit under an active upgrade lock, cleanup skips rollback so it does not mask the commit failure with an attempted rollback of a possibly committed transaction. The remaining integration verification for transaction events is tracked in [work-item-async-validation.md](work-item-async-validation.md).

### 7. Type-safe Cypher query builder

Complex read queries are written with a fluent C# API that mirrors Cypher:

```csharp
var query = Cypher
    .Match(node.Movie.Alias(out var m).Out.PERSON_DIRECTED.In.Person.Alias(out var p))
    .Where(m.Title == "Wall Street")
    .Return(m.Title, p.Name)
    .Compile();

var result = query.GetExecutionContext().Execute();
```

The builder produces Cypher text for the connected database (Neo4j v4, Neo4j v5 or Memgraph), handles parameters and maps the results back to entities or plain values. Query and execution-context string displays substitute modern `$name` placeholders for diagnostics only; execution sends parameterized Cypher and values separately. Direct property results and their aliases use the property's storage conversion. Matching model values in direct-property parameters use the property's conversion; values of other compatible CLR types retain type-based conversion. Values in an `IN` parameter for a direct property are converted individually; a parameter cannot be reused as both a scalar and an `IN` collection. Reusing a parameter across distinct model types is rejected when a model-scoped conversion is registered for either type. For a manually constructed `RelationFieldResult`, pass the `RelationshipProperty` and relationship alias to its metadata-aware constructor to use that property's conversion; the name-only constructor does not infer a storage policy. Computed results, including arithmetic, aggregation and `Coalesce`, are returned in the database representation: the query author must interpret them and supply compatible comparison values and expression operands. Timestamp-valued function inputs based directly on a timestamp property still use that property's conversion (including the built-in min/max sentinel functions). Reusing a parameter for a computed expression and a direct property is rejected. It currently requires a transaction, even for plain-value or raw-node results; standalone sessions support raw Cypher. Type-safe queries in sessions and query-execution hooks are planned in [ROADMAP.md](ROADMAP.md).

### 8. Driver-version independent

Blueprint41 does not ship with a specific Neo4j .NET driver. The application references the `Neo4j.Driver` NuGet package of its choice and tells Blueprint41 which one to use with `Driver.Configure<Neo4j.Driver.IDriver>()`. Blueprint41 then binds to that driver at runtime.

## Getting started (high level)

```csharp
// 1. Choose the Neo4j driver assembly referenced by the application.
Driver.Configure<Neo4j.Driver.IDriver>();

// 2. Connect the model; this also upgrades the database to the latest model version.
MyModel.Connect(new Uri("bolt://localhost:7687"), AuthToken.Basic("neo4j", "password"));

// 3. Work with generated entities inside a transaction (using Blueprint41.Blocking;).
using (Transaction.Begin<MyModel>())
{
    Person person = new Person() { Name = "Keanu Reeves" };
    person.ActedInMovies.Add(Movie.Load(matrixUid));
    Transaction.Commit();
}
```

## Solution content

| Project | Purpose |
|---|---|
| `Blueprint41.Driver` | Thin, version-independent wrapper around the Neo4j .NET driver. Planned NuGet id: `Blueprint41.V2.Driver`. |
| `Blueprint41.Schema` | Core: model definition, upgrade/refactoring, persistence, transactions and the code generator. Currently published as NuGet id `Blueprint41`; planned v2 id: `Blueprint41.V2.Schema`. |
| `Blueprint41.OGM` | Runtime base classes and generator templates for the generated entity (CRUD) classes. Planned NuGet id: `Blueprint41.V2.OGM`; depends on Schema. |
| `Blueprint41.Query` | The type-safe Cypher query builder and the generator templates for the query classes. Planned NuGet id: `Blueprint41.V2.Query`; depends on Schema. |
| `Blueprint41.UnitTest.*` | Test model, generated test code and NUnit tests, compiled once for Neo4j and once for Memgraph. |
| `UnitTest.Generation` | Console app that regenerates the code used by the unit tests. |
| `Laboratory version 2` | Playground console app, mainly used to test the driver wrapper. |

See [ARCHITECTURE.md](ARCHITECTURE.md) for the technical design and [ROADMAP.md](ROADMAP.md) for planned work.

## Building and testing

- Target frameworks: `net48` and `net10.0`.
- The unit tests need a running database. Connection settings are in `Blueprint41.UnitTest\DatabaseConnectionSettings.cs`; the build defines `NEO4J` or `MEMGRAPH` (and the machine name) as compilation constants to pick the right settings.
- Memgraph can be started with:
  `docker run --name MEMGRAPH -p 7690:7687 memgraph/memgraph-mage:latest --storage-enable-schema-metadata=true`
- Neo4j tests require the APOC plugin (used to clear the schema between tests).
