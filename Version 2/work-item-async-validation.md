# Work item: validate that Async flavored code never ends up in blocking database calls

## 1. Goal

The main goal of Blueprint41 version 2 is async support (see [ARCHITECTURE.md](ARCHITECTURE.md), design goals). Code that uses the **Async flavor** of the generated classes must never end up, directly or indirectly, in a **blocking database call**. Such a hidden blocking call defeats async (thread-pool starvation and poor scalability) and can deadlock in environments with a synchronization context.

This work item verifies that no code path exists from the Async API surface to a blocking database call, and documents every path that does exist, together with possible solutions.

## Status colors

| Color | Meaning |
|---|---|
| 🟢 Green | Finished or solved: the finding is resolved and, where applicable, implemented. |
| 🟡 Yellow | Worked on or discussed: code, a decision or a partial fix exists, but work remains. |
| 🔴 Red | Not started or not discussed yet: no decision or implementation work has been recorded. |

## 2. How to work on this item

This document is the single source of truth for the work and is updated as the work progresses, so it does not have to be finished in one session.

**Process**

| Step | Who | What |
|---|---|---|
| 1 | AI | Scan the code for API surfaces reachable from Async flavored code that could end up in a blocking call. Add each one to the [surface inventory](#5-surface-inventory) with status `To verify`. |
| 2 | AI | Keep the inventory up to date while scanning, so the work can be resumed later. |
| 3 | AI | Verify each surface: trace the call chain and determine whether it reaches a blocking call (see [definitions](#3-definitions)). Update its status. |
| 4 | AI | Document every surface that does not verify as `Async` in [findings](#6-findings): call chain, evidence and possible solutions. |
| 5 | Developer | Reviews and discusses the findings with the AI and records decisions in the finding. |
| 6 | Developer | Asks to repeat the process, to fix a specific finding, or to brainstorm further on a specific solution. |

**Rules for the AI executing this work item**

- Read this whole document first and continue where the [progress log](#7-progress-log) and the inventory statuses left off.
- Steps 1–4 are analysis only: **do not change production or test code**. Code changes only happen in step 6, on an explicit request for a specific finding.
- Update this document after each verified surface, or small group of surfaces, not only at the end, so no work is lost when a session ends.
- Every conclusion needs evidence: the call chain with file paths and member names (and line numbers where useful). "Probably fine" is a `To verify`, not an `Async`.
- Generated `.cs` files next to `.tt` templates are output: report findings against the template (`Blueprint41.OGM\DatastoreTemplates\Async\*.tt`, `Blueprint41.Query\DatastoreTemplates\*.tt`). The generated test code (`Blueprint41.UnitTest\Manipulation\Async`) can be used to read concrete examples.
- Stay inside the `Version 2` folder.
- At the end of each session, add an entry to the progress log and stop for review (step 5).

## 3. Definitions

**Async flavor API surface**: every public or protected member that a user of the Async flavor can reach. This includes:

- the members of generated Async entity, relationship and query classes;
- the base classes and interfaces those generated classes inherit or implement (including implicit uses such as `IEnumerable`, `ToString`, `Equals`, operators and `Dispose`);
- the runtime API used together with them (sessions, transactions, query execution, model access, events).

**Blocking database call**: any synchronous wait for database I/O, in particular:

- `Driver.RunBlocking(...)` / `CustomTaskScheduler.RunBlocking(...)` (the mechanism behind the Blocking flavor);
- synchronous driver facade members (non-`Async` members that perform I/O);
- sync-over-async: `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, `Task.WaitAll`, and similar;
- calls into Blocking flavor code paths (e.g. `Load`, lazy loading, `Commit`, `Flush`, blocking persistence provider methods).

**Related blocking (report separately)**: synchronous waits that are not database I/O but still block an async caller, such as `Thread.Sleep`, `lock`/`Monitor` around awaited work, `SemaphoreSlim.Wait()` and spin-waits.

**Verification result** (status in the inventory):

| Status | Meaning |
|---|---|
| `To verify` | Found in step 1, not yet analysed. |
| `Async` | Verified: no path to a blocking call. |
| `Guarded` | A path exists, but it throws before blocking (e.g. `OgmClass.EnsureFlavor` → `NotSupportedException`, or async `LazyGet` throwing when data is not loaded). The question for review is whether a run-time exception is acceptable or should become a compile-time error. |
| `Blocks` | Verified: reaches a blocking database call. Needs a finding. |
| `Related` | Reaches related blocking (see above). Needs a finding. |
| `Unclear` | Could not be decided by reading the code (e.g. depends on runtime state, reflection or user code). Needs a finding describing what is unclear. |

## 4. Scan guidance (step 1)

Areas to scan. This is a checklist of *where to look*, not a list of findings.

- [x] Generated Async entity classes and their templates: `Load*`, `Get*`, `Search*`, `Delete*`, `Save`, property getters/setters, relationship properties and methods, static data, functional ids, events.
- [x] Base classes and runtime types of the Async flavor in `Blueprint41.OGM` (`OGM<TWrapper,TData,TKey>`, `OgmClass`, `Data`, async relationship collections, `UnidentifiedPropertyCollection`), including members that are shared with the Blocking flavor.
- [x] Implicit or framework-driven calls on async objects: enumeration (`foreach`, LINQ), `ToString`, `Equals`/`GetHashCode`, comparison and conversion operators, debugger display, serialization.
- [x] Session and transaction lifecycle: `BeginSessionAsync`/`BeginTransactionAsync`, `FlushAsync`, `CommitAsync`, `RollbackAsync`, `DisposeAsync` vs `Dispose` (e.g. `using` instead of `await using`), retry logic, `ApplyFunctionalIdsAsync`, the identity map and `RunningTransaction` access.
- [x] Events fired during async operations (`OnNew`, `OnBegin`, `OnCommit`): are handlers invoked synchronously, and can they or the code around them block?
- [x] Persistence providers (`NodePersistenceProvider`, `RelationshipPersistenceProvider` and their `.Async` parts): do async entry points ever fall back to blocking members?
- [x] Query builder: `Compile()`, `GetExecutionContext()`, `ExecuteAsync()`, mapping results to Async flavored entities, `QueryTranslator` and the schema/version lookups it may do.
- [x] Model access from runtime code: `DatastoreModel<TSelf>.Model` / `GetMainInstance()`, lazy `PersistenceProvider` initialization, `SchemaInfo` and database-version detection.
- [x] Driver facade (`Blueprint41.Driver`): every caller of `Driver.RunBlocking` and of other synchronous I/O members, and whether such callers are reachable from the async paths above.
- [x] Sync-over-async patterns anywhere in `Version 2` library code (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`).

**Out of scope**: the upgrade mechanism (`DatastoreModel.Execute`, refactoring, data migration and `DynamicEntity`), which is blocking by design. Report it only where Async flavored runtime code can trigger it implicitly, for example by touching the model for the first time.

**Possible complementary technique (to discuss, not part of the analysis by default):** an instrumented test run in which `Driver.RunBlocking` throws while Async flavored code is executing (for example via an `AsyncLocal` flag set by `BeginTransactionAsync`). Running the Async unit tests that way would reveal blocking paths at run time.

## 5. Surface inventory

Paths are relative to `Version 2`. Line numbers are taken from the 2026-12-01 scan.

**Session and transaction lifecycle**

| ID | Surface (member / pattern) | Location | Status | Finding | Notes |
|---|---|---|---|---|---|
| S-01 | `DatastoreModel<TSelf>.BeginTransactionAsync(...)` / `BeginSessionAsync(...)` | `Blueprint41.Schema\DatastoreModel.cs` 739–752 → `PersistenceProvider.NewTransaction/NewSession` → `Session.Initialize` → `Driver.Session(...)` | Async | F-2, F-4 | Creates the scope synchronously but without I/O: `Driver.Session` only creates the Neo4j `AsyncSession` object. It goes through `Model` (S-02), and `Transaction` ctor fires `OnBegin` synchronously (S-11). |
| S-02 | `DatastoreModel<TSelf>.Model` / `GetMainInstance()` first touch | `Blueprint41.Schema\DatastoreModel.cs` 684–719 | Blocks | F-2 | Only when no model is registered yet (no `Connect`, or a race with `Connect`): `new TSelf()` + `PersistenceProvider.Initialize()` + `Execute(false)`. |
| S-03 | `PersistenceProvider.Initialize()` (DB version, functions, procedures) | `Blueprint41.Schema\Persistence\Provider\PersistenceProvider.cs` 126–145, 219–226; called from `DatastoreModel` ctor line 608 and `GetMainInstance` line 696 | Blocks | F-2 | `using (NewTransaction(...))` + `Transaction.Run(...).First()` / `.ToList(...)`, all sync. |
| S-04 | `Model` spin wait `while (!GetMainInstance().HasExecuted) Thread.Sleep(100)` | `Blueprint41.Schema\DatastoreModel.cs` 716–717 | Related | F-3 | Blocks the calling thread until upgrade scripts are done. |
| S-05 | `Transaction`/`Session` sync `Dispose()` (`using` instead of `await using`) and the `DisposableScope` finalizer | `Blueprint41.Schema\Transaction.cs` `Cleanup()` 783–794; `Blueprint41.Schema\Session.cs` `Cleanup()`; `Blueprint41.Schema\Core\DisposableScope.Of(T).cs` | Blocks | F-1 | `Rollback()` → `GetDriverTransaction()` → `DriverSession.BeginTransaction()` (`RunBlocking`) → `DriverTransaction.Rollback()` (`RunBlocking`), then sync driver `Dispose()`. |
| S-06 | `Transaction.CommitAsync()` / `FlushAsync()` / `RollbackAsync()` | `Blueprint41.Schema\Transaction.cs` 571–688, `CommitAsyncInternal` 741–750, `RollbackAsyncInternal` 762–769 | Async | – | Only awaits async members (`FlushAsyncInternal`, `ApplyFunctionalIdsAsync`, `GetDriverTransactionAsync`, `CommitAsync`/`RollbackAsync`). Relationship action and persistence-provider calls inside `FlushAsyncInternal` are covered by S-30/S-31. `RaiseOnCommit()` is sync (S-11). |
| S-07 | `DisposeAsync()` → `Transaction.CleanupAsync()` | `Blueprint41.Schema\Transaction.cs` 796–811 | Async | – | Awaits `RollbackAsyncInternal`, `GetDriverTransactionAsync`, `DisposeAsync`. Side note (not blocking): after commit `GetDriverTransactionAsync` returns `null`, so the committed `DriverTransaction` is not disposed. |
| S-08 | Retry on lock errors: `RetryAsyncInternal()` | `Blueprint41.Schema\Transaction.cs` 776–781 | Async | – | `Initialize()` creates a new `DriverSession` without I/O. Side note: the previous `DriverSession` is not disposed. |
| S-09 | `ApplyFunctionalIdsAsync()` / `ApplyFunctionalIdAsync()` | `Blueprint41.Schema\Transaction.cs` 297–342, 717–728 | Async | – | `PersistenceProvider.HasProcedure` is an in-memory `HashSet` lookup (filled by S-03). The lock is commented out (`//TODO: Fix Lock Issue`, line 326): no blocking, but a thread-safety note for review. |
| S-10 | Sync static `Transaction.Commit()` / `Flush()` / `Rollback()` called inside an async transaction | `Blueprint41.Schema\Transaction.cs` 559–676, `FlushInternal` 344–455, `CommitInternal` 731–740, `RollbackInternal` 753–760 | Blocks | F-5 | Entities are guarded (`ValidateSave`/`Save` → `EnsureFlavor`), but relationship actions, `GetDriverTransaction()` and `t.Commit()`/`t.Rollback()` block. |
| S-11 | Events `OnBegin` / `OnCommit` raised on async paths | `Blueprint41.Schema\Transaction.cs` ctor line 64 → `RaiseOnBegin` 1123; `CommitAsyncInternal` → `RaiseOnCommit` 1137 | Unclear | F-4 | Sync `EventHandler` invocation; blocking depends on user handlers. |
| S-12 | Sync statement runners: `Transaction.Run(...)`, `Session.Run(...)`, `IStatementRunner.Run` | `Blueprint41.Schema\Blocking\Transaction.cs`; `Blueprint41.Schema\Blocking\Session.cs` | Guarded | F-6 | Blocking transaction/session entry points reject async scopes; async statement runners return `AsyncResultCursor`. |
| S-13 | Driver facade sync members reachable from async code | `Blueprint41.Driver\Persistence\ResultCursor.cs`; `AsyncResultCursor.cs`; `DriverSession.cs`; `DriverTransaction.cs` | Blocks | F-6 | Async runs return `AsyncResultCursor`, which has no blocking consumption members. The low-level `DriverSession` and `DriverTransaction` still expose both sync and async operations; explicitly calling their sync operations can block. |
| S-14 | `Transaction.LoadAllAsync(...)` (`OptimizeFor.RecursiveSubGraphAccess`) | `Blueprint41.Schema\Transaction.cs` 1015–1058 | Async | – | Groups the parents and awaits `RelationshipPersistenceProvider.LoadAsync(parents, collection)` (S-29); no sync calls. |
| S-49 | `OnBeginAsync`, `OnBeforeFlushAsync`, `OnBeforeCommitAsync`, `OnAfterCommitAsync`, `OnAfterRollbackAsync` | `Blueprint41.Schema\TransactionBase.cs` 1268–1287, 1364–1389, 1430–1450 | Async | F-4 | Async transaction handlers are awaited one invocation at a time in subscription order. The paths set and clear an `AsyncLocal` event guard but do not call sync transaction, driver, cursor or blocking persistence members. User handlers still decide whether their own work is async. |
| S-50 | Async scope finalizer cleanup | `Blueprint41.Schema\Async\AsyncTransaction.cs` 92–96; `AsyncSession.cs` 89–92; `Blueprint41.Schema\Core\DisposableScope.Of(T).cs` 78–91 | Async | F-1 | Async scopes override `DisposeFromFinalizer()` and start `DisposeScopeAsync()` rather than calling sync `DisposeScope()`. Cleanup is awaited asynchronously and faults are observed on a faulted continuation; no sync database wait occurs on the finalizer thread. |
| S-51 | Async `OnNew` and synchronous event invocation guard | `Blueprint41.Schema\Entity.cs` 998–1007; `Blueprint41.Schema\TransactionBase.cs` 1224–1236 | Guarded | F-4 | `OnNewAsync` is registered as a synchronous `EventHandler`, not invoked asynchronously. `InvokeOnNew` increments `onNewDepth` and invokes it synchronously; async database operations, flush, commit and rollback are guarded and throw while `OnNew` is running. It is in-memory-only event plumbing, not a hidden database call. |
| S-52 | Commit retry cleanup and snapshot restoration | `Blueprint41.Schema\TransactionBase.cs` 650–690, 1424–1456 | Async | F-4 | The async commit loop awaits before-commit handlers and flush, rollbacks the driver transaction, restores `TransactionData` on a shallow snapshot, starts a new driver session/transaction and awaits the next attempt. No sync cursor or `Driver.RunBlocking` call is used on this path. |

**Generated entity members and base classes (`Domain_Data_Entity.tt`, `OGM<TWrapper,TData,TKey>`, `OGMImpl`, `OgmClass`, `Data`)**

| ID | Surface (member / pattern) | Location | Status | Finding | Notes |
|---|---|---|---|---|---|
| S-15 | Static `LoadAsync`, `GetAllAsync`, `LoadWhereAsync`, `SearchAsync`, `FromQueryAsync` | `Blueprint41.OGM\Core\OGM(Of TWrapper,TData,TKey).cs` 46–72, 211–245, 612–640 → `NodePersistenceProvider.*Async` | Async | – | Each starts with `EnsureStaticFlavor(true)` and only awaits `NodePersistenceProvider.*Async` (S-28). `FromQueryAsync` first runs `InitializeStoredQueries` (S-40, in-memory). |
| S-16 | Sync static `Load`, `GetAll`, `LoadWhere`, `Search`, `FromQuery` on an Async class | Entity templates; `Blueprint41.OGM\Core\OGM(Of TWrapper,TData,TKey).cs` | Guarded | F-7, F-10 | F-10 makes shared sync implementations protected and emits public static methods only for the matching flavor; the protected implementations retain flavor guards. |
| S-17 | Scalar property getters/setters (`LazyGet()` / `LazySet(...)`) | `Domain_Data_Entity.tt`; `OGM(Of TWrapper,TData,TKey).cs` `LazyGet`, `LazySet` | Guarded | F-7 | Async entity loading awaits the entity data before returning; the guard prevents blocking lazy loading if a not-loaded or locked state is encountered. This is intentional. |
| S-18 | `ToString()` override | `Domain_Data_Entity.tt` | Async | F-8 | Reads the key and selected display property from `InnerData`, without lazy getters or database I/O. |
| S-19 | `Equals`, `GetHashCode`, `==`, `!=` | `OGM(Of TWrapper,TData,TKey).cs` → `GetKey()` → `PersistenceProvider.ConvertFromStoredType` | Async | – | In-memory only. |
| S-20 | Key property getter/setter (`KeySet`) | `Domain_Data_Entity.tt` 666; `OGM(Of TWrapper,TData,TKey).cs` `KeySet` 580–596 | Async | – | The getter reads `InnerData` directly (no `LazyGet`). `KeySet` checks the state, sets the value and calls `RunningTransaction.Register(...)` (in-memory). |
| S-21 | `SaveAsync()` / sync `Save()` | `Blueprint41.OGM\Core\OGMImpl.cs` | Async | – | `SaveAsync` awaits `NodePersistenceProvider.InsertAsync/UpdateAsync/DeleteAsync/ForceDeleteAsync` (S-28). Sync `Save()` → `EnsureFlavor(false)` → Guarded (F-7). |
| S-22 | `ValidateSave()` / `ValidateSaveAsync()` | `Domain_Data_Entity.tt` 285–330; `Blueprint41.Schema\Core\OgmClass.cs` default `ValidateSaveAsync` → sync `ValidateSave()` | Async | – | The generated `ValidateSave` only uses `ILookupHelperAsync.IsNull(isUpdate)`, which is in-memory (`EntityCollectionAsync.IsNull`, `EntityTimeCollectionAsync.IsNull`). |
| S-23 | `ValidateDelete()` / `ValidateDeleteAsync()` | `Domain_Data_Entity.tt` 332–420; `OgmClass.cs` 73–77; `Transaction.cs` `FlushAsyncInternal` 456–540 | Async | – | The template computes `hasDeleteChecks` with the same conditions for both overrides; the async override uses `RelationshipExistsAsync` (399, 411). Without checks, the default `OgmClass.ValidateDeleteAsync` calls the empty sync override (no I/O). `FlushAsyncInternal` only calls `ValidateDeleteAsync`. Review note: the conditions are duplicated in the template; if they drift apart, the default would call a sync `ValidateDelete` that does I/O. |
| S-24 | `Delete()` / `ForceDelete()` (shared names) | `Blueprint41.OGM\Core\OGMImpl.cs` | Async | – | Only changes the state and registers a `ClearRelationshipsAction` (in-memory); the I/O happens in `FlushAsyncInternal` (S-31). The `Transaction is null` branch is dead code because `RunningTransaction` throws first; if it were reached, `Property.GetValue` returns `null` for async relationships, which would cause a `NullReferenceException`, not blocking. |
| S-25 | Static-data key lookups `StaticData.{Attr}.FromValue` | Blocking and Async `Domain_Data_Entity.tt` | Async | F-9 | Generated from model static data; no transaction or database access. |
| S-26 | Constructor → `GetEntity().RaiseOnNew(...)` (`OnNew` event) | `OGM(Of TWrapper,TData,TKey).cs` 515 → `Blueprint41.Schema\Entity.cs` `RaiseOnNew` 975–986 | Guarded | F-4 | For Async entities with subscribed handlers, `RaiseOnNew` throws `NotSupportedException("Entity events are not supported for async entities yet.")`. It is the only entity-event raise site. |
| S-27 | `Data.MapFrom/MapTo/GetValue/PropertyDetails` | `Blueprint41.OGM\Core\Data.cs` | Async | – | Reflection and in-memory dictionaries only; `PropertyDetails` reads `Transaction.RunningTransaction.PersistenceProvider` (no I/O). |

**Persistence providers and relationship actions**

| ID | Surface (member / pattern) | Location | Status | Finding | Notes |
|---|---|---|---|---|---|
| S-28 | `NodePersistenceProvider` `*Async` members (load, insert, update, delete, row-version check, search, `RelationshipExistsAsync`) | `Blueprint41.Schema\Persistence\Provider\NodePersistenceProvider.cs` `LoadAsync` 533, `DeleteAsync` 570, `ForceDeleteAsync` 601, `InsertAsync` 632, `UpdateAsync` 693, `NextFunctionIDAsync` 727, `LoadWhereAsync` 738/785, `LoadAsync<T>` 826, `SearchAsync` 888, `RelationshipExistsAsync` 966 | Async | – | Only `RunAsync`, `FirstOrDefaultAsync`, `ToListAsync`, `StatisticsAsync`. Other calls: `Activator(EntityFlavor.Async)` (S-26), `FunctionalId.SeenUid` (short `lock`, S-46), `GetExecutionContext()` (S-39). |
| S-29 | `RelationshipPersistenceProvider` `*Async` members (`LoadAsync`, `AddAsync`, `RemoveAsync`, `AddUnmanagedAsync`, `RemoveUnmanagedAsync`) | `Blueprint41.Schema\Persistence\Provider\RelationshipPersistenceProvider.cs` `LoadAsync` 119, 259; `RelationshipPersistenceProvider.Async.cs` (whole file) | Async | – | `Checks()` is in-memory. `MapRemoveKeys` (584–591) → `HasApocMapRemoveKeys` (`Lazy`) → `PersistenceProvider.HasFunction` is an in-memory `HashSet`. The sync `Peek` (`trans.Run`, line 570) exists only under `#if DEBUG_QUERY`. `ReadNode` (370–432) uses the identity map and `Activator(flavor, ...)`. |
| S-30 | `RelationshipAction.ExecuteInDatastoreAsync()` (all action types) | `Blueprint41.Schema\Core\RelationshipActions\RelationshipAction.cs` 82–98 and every `InDatastoreLogicAsync` override | Async | – | Overrides checked: Add, TimeDependentAdd, TimeDependentAddUnmanaged, Remove, TimeDependentRemove, TimeDependentRemoveUnmanaged, Lookup, TimeDependentLookup, Clear, TimeDependentClear. Each one awaits the S-29 members. `ExecuteInMemory` returns early when the target is not loaded. |
| S-31 | Persistence-provider calls in `FlushAsyncInternal` (entities `SaveAsync`, `ValidateDeleteAsync`) | `Blueprint41.Schema\Transaction.cs` 456–570 | Async | F-5 | Calls `ValidateSaveAsync`, `SaveAsync` (S-21), `ExecuteInDatastoreAsync` (S-30) and `ValidateDeleteAsync` (S-23). Side note: line 554 casts all registered collections to `EntityCollectionAsyncBase`, so a transaction with mixed flavors throws `InvalidCastException` (the reverse of F-5). |

**Async relationship collections and lookups**

| ID | Surface (member / pattern) | Location | Status | Finding | Notes |
|---|---|---|---|---|---|
| S-32 | `{Property}Async()` / `LoadAsync()`, `Get{Lookup}Async()`, `Get{Lookups}Async(from, till)`, `OriginalDataAsync()`, `GetOriginalItemAsync`, `SetItemAsync`, `ClearLookupAsync` | `Domain_Data_Entity.tt` 683–735; `Blueprint41.Schema\Core\EntityCollectionAsync(Of T).cs`, `EntityTimeCollectionAsync(Of T).cs`, `EntityCollectionAsyncBase.cs` `LazyLoadAsync` | Async | – | All go through `LazyLoadAsync` → `Transaction.LoadAllAsync` (S-14) or `RelationshipPersistenceProvider.LoadAsync` (S-29). Side notes (not blocking): `EntityCollectionAsync.GetItemsAsync` throws `NotImplementedException`, and `LazyLoadAsync` uses `ConfigureAwait(false)` inconsistently. |
| S-33 | Sync collection members that need loaded data: `Count`, indexer, `GetEnumerator` (`foreach`, LINQ), `Contains`, `OriginalData`, `OriginalDataLookup`, `CountAt`, `CountAll`, `Items`, `GetItems(moment)`, `Delete`, `DeleteDeep`; time collection `Add`/`AddRange`/`Remove`/`Clear` | `EntityCollectionAsync(Of T).cs`, `EntityTimeCollectionAsync(Of T).cs`, `EntityCollectionAsyncBase(Of T).cs` | Guarded | F-7 | `LazyLoad()` throws `InvalidOperationException` when not loaded (`EntityCollectionAsyncBase.cs`, `LazyLoad`). This intentionally requires awaiting relationship loading before synchronous in-memory access; no blocking I/O occurs. |
| S-34 | Sync collection members that only register actions: `Add`, `AddRange`, `Remove`, `RemoveRange`, `Clear` (non-time collection), `ILookupHelperAsync.AddItem`, `ClearLookup`, `IsNull` | `EntityCollectionAsync(Of T).cs`, `EntityCollectionAsyncBase(Of T).cs` | Async | – | `LazySet()` + `ExecuteAction` → `Transaction.Register(action)`; in-memory. Note: `EntityCollectionAsync.Clear` reads `InnerData.Count`, which throws "not initialized" when the collection is not loaded (not blocking). |
| S-35 | `Property.ClearLookup/ClearLookupAsync/GetValue/GetValueAsync/SetValue` (used by collections and actions) | `Blueprint41.Schema\Property.cs` 1271–1462 | Async | – | Reflection into generated `Clear{Name}` / `Clear{Name}Async` / `Get{Name}Async`; generated `Clear{Name}` only calls `ILookupHelperAsync.ClearLookup` (in-memory, S-34). `GetValue` returns `null` for async relationship properties. `lock (clearLookupAsyncCache)` only wraps reflection, nothing awaited inside. |
| S-36 | `AddUnmanagedAsync` / `RemoveUnmanagedAsync` (time collections) | `EntityTimeCollectionAsync(Of T).cs` | Async | – | Awaits `RelationshipPersistenceProvider.AddUnmanagedAsync/RemoveUnmanagedAsync` (S-29). |
| S-37 | Abstract collection filter `{Property}_{Concrete}Async()` | `Async\Domain_Data_Entity.tt` 732 | Async | F-12 | Awaits the collection's `LoadAsync()` before applying the same in-memory `Where`/`Cast` filter as the Blocking flavor. |

**Query, other templates and miscellaneous**

| ID | Surface (member / pattern) | Location | Status | Finding | Notes |
|---|---|---|---|---|---|
| S-38 | Query `Compile()`, `QueryTranslator`, schema/version lookups | `Blueprint41.Query\Query\Query.cs` `Compile()` 474–484; `Blueprint41.Schema\Persistence\Provider\PersistenceProvider.cs` `SupportedTypeMappings` 297, `Translator` 513–528 | Async | – | In-memory: `CompileState` uses the `Lazy` type mappings and the `Translator`, which is picked from `Major`/`IsNeo4j`/`IsMemgraph` (plain properties filled by S-03). `GetOrInit` takes a short static `lock` around a constructor only. No I/O in the query translator's compile path; its I/O members (`HasFullTextSearchIndexes`, `HasScript`, `CommitScript`, `ShouldRefreshFunctionalIds`, `SetLastRun`, `QueryTranslator.cs` 744–885) are only used by upgrades (S-45). |
| S-39 | `QueryExecutionContext.Execute` / `ExecuteAsync` and result mapping | `Blueprint41.Query\QueryExecutionContext.cs` | Guarded | F-6 | Both methods check `TransactionBase.RunningTransaction.Flavor` before executing and reject the other flavor. `ExecuteAsync` awaits `RunAsync` and `ToListAsync` and maps async entities. |
| S-40 | `InitializeStoredQueries` (`lock(typeof(TWrapper))` + `Compile()`) | `OGM(Of TWrapper,TData,TKey).cs` 645–660; `OGMAbstractImpl(Of TSelf,TInterface,TKey).cs` (`lock(typeof(TInterface))`) | Async | – | The lock only wraps `RegisterGeneratedStoredQueries`/`RegisterStoredQueries` → `RegisterQuery` → `Compile()` (S-38, in-memory). `Instance` is created with `GetUninitializedObject` (line 263), so no constructor or `OnNew` runs. |
| S-41 | Remaining Async templates (relationship classes, abstract entities, `Register`) and `OGMAbstractImpl` | `Async\Domain_Data_Entity_Relation.tt`; `Async\Domain_Data_Entity_Abstract.tt`; `Blueprint41.OGM\Core\OGMAbstractImpl(Of TSelf,TInterface,TKey).cs` | Async | F-7, F-10 | Relationship classes use `Compile()` → `GetExecutionContext()` → `ExecuteAsync` (S-38/S-39). Async abstract entities expose async static loaders and `ForceDeleteAsync`; their shared synchronous implementations are protected and guarded. `Async\Domain_Data_Register.tt`: `Register.Types()` reads `{Model}.Model` (F-2/F-3), and its lock only wraps in-memory `SetRuntimeTypes`. |
| S-42 | `UnidentifiedPropertyCollection` | `Blueprint41.OGM\Core\UnidentifiedPropertyCollection.cs` 57–168 | Guarded | F-7 | Members call `Parent.LazyGet()` or `Parent.LazySet()`; the same intentional entity-loading guard as S-17 prevents blocking if data is not loaded. Otherwise operations are in-memory. |
| S-43 | `AsyncHelper` sync-over-async | `Blueprint41.Driver\Core\AsyncHelper.cs`; `CustomTaskScheduler` | Blocks | F-6 | Used by blocking driver operations. The unused public `GetTaskResult` extension was removed. |
| S-44 | `ExtensionMethods.Continue(...)` (`ContinueWith` + `GetResult`) | `Blueprint41.Schema\Core\ExtensionMethods.cs` 421–436 | Async | – | `GetResult()` runs inside the `ContinueWith` callback, when the antecedent task has already completed; it does not block. |
| S-45 | `Refactor.HasFullTextSearchIndexes` / `SchemaInfo` (`Thread.Sleep` line 60) | `Blueprint41.Schema\DatastoreModel.cs` 313–314; `Persistence\Translator\QueryTranslator.cs` 744–751; `Refactoring\Schema\SchemaInfo.cs` `LoadData` 38–64 | Blocks | F-2 | Sync `runner.Run(...)` + `FirstOrDefault()`/`ToList()`, and `Thread.Sleep(500)` retries while indexes are populating. Only reachable from `DatastoreModel.Execute` (upgrade / startup), so from async runtime code only through the implicit first touch of S-02. |
| S-46 | `FunctionalId` lock, `TransactionLogger` lock | `FunctionalId.cs` 93; `Blueprint41.Schema\Persistence\TransactionLogger.cs` 75–148; `Transaction.cs` 203–235 | Async | – | `FunctionalId.SeenUid` `lock(this)` only wraps in-memory work. `TransactionLogger` does sync file I/O under `lock (FileLock)` when `SimpleLogging` is on, but `IStatementRunnerAsync.RunAsync` only logs for the void provider under `#if DEBUG`. Side note (not blocking): with a real database, async queries are not logged at all. |
| S-47 | Internal `OGMAbstractImpl.LoadWhere(string conditions, IParameter[] parameters)` | `Blueprint41.OGM\Core\OGMAbstractImpl(Of TSelf,TInterface,TKey).cs` | Guarded | F-10 | Raw-string overloads are internal and check the transaction flavor before calling the matching persistence provider. |
| S-48 | `FunctionalId.NextFunctionId()` / `NextFunctionIdAsync()` | `Blueprint41.Schema\FunctionalId.cs` → `NodePersistenceProvider.NextFunctionID` / `NextFunctionIDAsync` | Guarded | F-11 | Both provider methods check the running transaction flavor before issuing a query; the blocking method rejects an async transaction and vice versa. |

## 6. Findings

Use this template for every surface with status `Guarded`, `Blocks`, `Related` or `Unclear`.

```
### F-<nr>: <short title>

- Surfaces: <inventory IDs>
- Status: Guarded | Blocks | Related | Unclear
- Call chain: <entry point> → ... → <blocking call> (file paths and members)
- Impact: <when does a user hit this, how likely, what happens>
- Possible solutions: <options with trade-offs>
- Decision (developer, step 5): <open | chosen solution | won't fix + reason>
- Follow-up: <link to commit/roadmap item, or empty>
```

### 🟢 F-1: Sync `Dispose` of an async transaction or session blocks

- Surfaces: S-05
- Status: Blocks
- Call chain: `using (DatastoreModel.BeginTransactionAsync())` (sync `using`, or the `DisposableScope` finalizer) → `DisposableScope<T>.Dispose()` → `Transaction.Cleanup()` (`Blueprint41.Schema\Transaction.cs` 783) → `InTransaction` → static `Transaction.Rollback()` → `RollbackInternal()` (753) → `GetDriverTransaction()` (20) → `DriverSession.BeginTransaction()` (`Driver.RunBlocking`) → `DriverTransaction.Rollback()` (`Driver.RunBlocking`); then `DriverTransaction.Dispose()` and `DriverSession.Dispose()` (sync dispose of the Neo4j async objects). `Session.Cleanup()` does the same for sessions (`DriverSession.Dispose()`).
- Impact: Very easy to hit: `using` instead of `await using` compiles without warning, because the scope implements both `IDisposable` and `IAsyncDisposable`. Every scope that is not committed blocks on rollback, and every scope blocks on dispose. If no driver transaction was started yet, the rollback path even *begins* one (blocking) only to roll it back.
- Possible solutions:
  1. Make the scope returned by `BeginTransactionAsync`/`BeginSessionAsync` implement only `IAsyncDisposable` (a separate async scope type). `using` then fails to compile. Breaking, but it matches the "compile-time over run-time" goal.
  2. Keep `IDisposable`, but throw from `Dispose()` when the scope was created by `Begin*Async` (run-time guard, like `EnsureFlavor`).
  3. Ship an analyzer that flags `using` on these scopes.
  4. Small separate improvement: `Cleanup()` should not call `GetDriverTransaction()` just to roll back (use the existing `_driverTransaction` field only).
- Decision (developer, step 5): solution 1, as part of the transaction/session split (see F-5). `DisposableScope<T>` no longer implements `IDisposable`/`IAsyncDisposable`; the blocking `Transaction`/`Session` implement only `IDisposable` and `AsyncTransaction`/`AsyncSession` only `IAsyncDisposable`, so `using (AsyncTransaction.Begin<MyModel>())` does not compile. The finalizer of an async scope never blocks: it starts `DisposeScopeAsync()` in the background and only observes its exception. Deviation from the agreed design ("release without database I/O"): that background cleanup still rolls back an uncommitted driver transaction asynchronously, because the driver objects have no I/O-free release. Solution 4 not done.
- Follow-up: implemented in step 6 (2026-12-02).

### 🟢 F-2: First touch of the model can run blocking initialization and upgrade checks

- Surfaces: S-02, S-03, S-45 (S-01 and every generated member that touches `{Model}.Model` go through this)
- Status: Blocks
- Call chain: `DatastoreModel<TSelf>.Model` (`Blueprint41.Schema\DatastoreModel.cs` 712–719) → `GetMainInstance()` (684) → no registered model → `new TSelf()` (695) → ctor → `PersistenceProvider.Initialize()` (608) and again `model.PersistenceProvider.Initialize()` (696) → `using (NewTransaction(ReadOnly))` + `Transaction.Run("call dbms.components() ...").First()` + `LoadDbmsFunctions/LoadDbmsProcedures` → `Transaction.Run(...).ToList(...)` (`PersistenceProvider.cs` 126–145, 219–226) → `ResultCursor` → `Driver.RunBlocking`; then `Execute(false)` → `Refactor.HasFullTextSearchIndexes()` → `QueryTranslator.HasFullTextSearchIndexes` (`runner.Run(FtiList).FirstOrDefault()`, `QueryTranslator.cs` 744–751) / `ApplyFullTextSearchIndexes` (`DatastoreModel.cs` 313–314), plus the upgrade checks (`HasScript`, `ShouldRefreshFunctionalIds`, `SchemaInfo.LoadData` with `Thread.Sleep(500)` retries, `SchemaInfo.cs` 38–64).
- Impact: Only when the model is touched before `Connect(...)` has registered it, for example a missing or late `Connect`, `ConnectForUnitTest`, or a request arriving while startup is still running. Generated code touches the model in `Members`, `GetEntity()`, `FullTextMembers` and the static ctor (`Register.Types()`), so the first async call of any kind can trigger it. Upgrades themselves are out of scope; the implicit trigger from runtime code is not. In the normal startup flow (`Connect` first) this path is not taken.
- Possible solutions:
  1. Never initialize implicitly: `GetMainInstance()` throws "call `Connect`/`ConnectAsync` first" instead of creating and initializing a model.
  2. Offer `ConnectAsync` / `InitializeAsync` and make the implicit path use it only from async entry points (difficult, because `Model` is a property).
  3. Document that `Connect` must complete before any Async flavored code runs.
- Decision (developer, step 5): resolved, expected behavior (won't fix). Model initialization is blocking by design: connecting the model is expected to block, and touching the model before it is connected (which initializes it implicitly) is expected to block as well.
- Follow-up: none

### 🟢 F-3: `Model` spin-waits with `Thread.Sleep` until upgrades are done

- Surfaces: S-04
- Status: Related
- Call chain: `DatastoreModel<TSelf>.Model` → `while (!GetMainInstance().HasExecuted) Thread.Sleep(100);` (`Blueprint41.Schema\DatastoreModel.cs` 716–717)
- Impact: Every async call that touches `Model` while the upgrade is still running blocks a thread-pool thread in 100 ms steps. Only during startup or upgrade, but in a web server many requests can pile up and starve the pool.
- Possible solutions:
  1. Replace the spin wait with a `TaskCompletionSource` that async entry points (`BeginTransactionAsync`, `BeginSessionAsync`) can await; sync callers keep waiting synchronously.
  2. Throw "model not ready" instead of waiting, and let the application gate traffic until `Connect` completes.
- Decision (developer, step 5): resolved, expected behavior (won't fix). Same decision as F-2: waiting for model initialization or connection to finish is blocking by design.
- Follow-up: none

### 🟢 F-4: Transaction events are raised synchronously on async paths

- Surfaces: S-11 (transaction events); S-26 (entity `OnNew`, now flavor-specific and synchronous)
- Status: Resolved
- Original call chain: async scope construction invoked `RaiseOnBegin()` synchronously; async driver commit invoked the synchronous `RaiseOnCommit()`.
- Original impact: handlers requiring I/O could only block or run fire-and-forget on async paths.
- Possible solutions:
  1. Add async events (`Func<..., Task>` handlers) that are awaited on async paths.
  2. Document that handlers must not do I/O.
- Decision (developer, step 5): introduce flavor-specific transaction handlers, with awaited async handlers, plus synchronous flavor-specific `OnNew` handlers restricted to in-memory initialization. Run `OnBegin` on first database use, `OnBeforeFlush` before each flush, `OnBeforeCommit` before a final flush when a handler runs, and after-commit/rollback handlers after completion. Preserve transaction state across events with a shallow snapshot for retries.
- Follow-up: implemented and verified (2026-12-04). Flavor-specific `OnNew` and transaction lifecycle handlers, per-event matching opt-outs, event reentrancy guards, lazy shared transaction data, shallow retry restoration and retry resource cleanup are implemented. The legacy `OnCommit` was replaced by before- and after-commit events. Database-free tests cover dispatch, ordering, snapshots, retries and cleanup. Opt-in tests against Neo4j and Memgraph cover real driver lifecycle events, first-flush entities added by `OnBegin`, invalid pending entities, and a final-flush update that is verified before rolling back. Handler matching now uses `DatastoreModel.IsFlavorGenerated`: a flavor counts as generated when an entity class has registered it at runtime, or when the generated `Register` class of that flavor declared it through `AssemblyMetadata("Blueprint41.GeneratedFlavor", "<model type>|<flavor>")` in an already loaded assembly (templates, preprocessed templates and the generated unit-test registers were updated; covered by `TestGeneratedFlavors`). Design decision (developer): both flavors are generated into a single assembly, which is the supported setup. Generating one flavor per assembly is possible but not policed: the check sees whichever flavors the loaded assemblies declare, whether that is one or two. Committed integration tests (`TestTransactionCommitIntegration`, both flavors, run against the disposable `UnitTest` database) verify that entities and generated keys added by `OnBeforeCommit` are committed with explicit keys preserved, that `OnAfterCommit` sees the before-commit transaction data, and that a forced transient lock failure after the final flush rolls back, restores `TransactionData`, starts a new driver transaction (`OnBegin` fires again) and commits the work of the successful attempt. Retry semantics: handlers run again, entities created by a failed attempt are persisted again, so handlers must tolerate repeated invocation (documented in the README). Neo4j functional-ID bookkeeping after the final flush is verified by `CommittedExplicitKeyAdvancesTheFunctionalIdSequence` (Neo4j only; Memgraph uses UUIDs). Statistics and deep-clone transaction state remain deferred (see `ROADMAP.md`).

### 🟢 F-5: Sync `Transaction.Commit()` / `Flush()` / `Rollback()` work inside an async transaction and block

- Surfaces: S-10
- Status: Blocks
- Call chain:
  - `Transaction.Commit()` (`Blueprint41.Schema\Transaction.cs` 581) → `FlushInternal()` (344) → for changed entities `entity.ValidateSave()` / `entity.Save()` → `EnsureFlavor(false)` → `NotSupportedException` (guarded).
  - But when no async entity has state `*Changed` (for example only `Delete()` calls, or no changes at all), the guard is not hit: `action.ExecuteInDatastore()` (sync relationship actions, line 393) → blocking provider calls; then `foreach (EntityCollectionBase collection in registeredCollections...)` (442) throws `InvalidCastException` when async collections are registered; otherwise `ApplyFunctionalIds()` → `CommitInternal()` (731) → `GetDriverTransaction()` → `DriverTransaction.Commit()` (`Driver.RunBlocking`).
  - `Transaction.Rollback()` → `RollbackInternal()` (753) → `GetDriverTransaction()` + `t.Rollback()` (`RunBlocking`), not guarded at all.
- Impact: Calling `Transaction.Commit()` instead of `await Transaction.CommitAsync()` compiles and, depending on what was changed, either throws or blocks. Easy mistake, especially for `Rollback()`.
- Possible solutions:
  1. Record the flavor of the transaction (`BeginTransaction` vs `BeginTransactionAsync`) and let the sync static methods throw for async transactions, and the reverse.
  2. Separate static entry points per flavor so the wrong call does not compile (bigger API change).
- Decision (developer, step 5): both, as one design:
  - `Transaction` is renamed to the abstract, flavor-neutral `TransactionBase` (namespace `Blueprint41`). Its I/O members (`FlushCore[Async]`, `CommitCore[Async]`, `RollbackCore[Async]`, `RunStatement[Async]`, static `Run[Async]`) are `protected internal`; flavor-neutral members (`Current`, `RunningTransaction`, `TransactionDate`, `ReadWriteMode`, `OptimizeFor`, `PersistenceProvider`, `Execute`, events, consistency) stay public.
  - `Blueprint41.Blocking.Transaction` exposes the static `Flush`, `Commit`, `Rollback` and `Run`; `Blueprint41.Async.AsyncTransaction` exposes the static `FlushAsync`, `CommitAsync`, `RollbackAsync` and `RunAsync` (option A: static methods, ambient pattern kept). The namespaces hide the other flavor once an application picks a style; different class names avoid ambiguity when both namespaces are imported.
  - Run-time guard: the typed `Transaction.RunningTransaction` / `AsyncTransaction.RunningTransaction` throw `InvalidOperationException` when the ambient transaction is of the other flavor, so `Transaction.Commit()` inside an `AsyncTransaction` throws instead of blocking (and the reverse).
  - Scopes are started with `Transaction.Begin<TModel>()` / `AsyncTransaction.Begin<TModel>()` (option 3 of the review); `DatastoreModel.BeginTransaction[Async]` / `BeginSession[Async]` are removed without an `[Obsolete]` period (v2 is unreleased). net48 stays supported, so static extension members were not an option.
  - `Session` gets the same split (`SessionBase`, `Blueprint41.Blocking.Session`, `Blueprint41.Async.AsyncSession`).
  - Library internals stay flavor-neutral and use `TransactionBase`; code that opens its own blocking scope (upgrade scripts, `PersistenceProvider` initialization, refactoring, schema info) uses `Blueprint41.Blocking`.
  - Events (`Execute`, `OnBegin`, `OnCommit`) stay on the base for now; sync/async events are handled later (F-4).
- Follow-up: implemented in step 6 (2026-12-02).

### 🟢 F-6: Public sync statement runners and driver facade members are usable from async code

- Surfaces: S-12, S-13, S-39 (sync `Execute`), S-43
- Status: Resolved. Transaction/session, cursor and query execution paths have been addressed; direct use of synchronous low-level driver APIs is the driver's user's responsibility.
- Original call chain: user code → `Transaction.Run(...)` / `Session.Run(...)` → `DriverTransaction.Run` / `DriverSession.Run` (`Driver.RunBlocking` → `CustomTask.Wait` → `AsyncHelper.WaitEx`). The same went for `query.GetExecutionContext().Execute()` and the public extension `Task<T>.GetTaskResult()`. An async run returned a `ResultCursor` whose synchronous consumption members called `Driver.RunBlocking`.
- Original impact: Writing `(await Transaction.RunAsync(cypher)).ToList()` instead of `await ...ToListAsync()` blocked without noticing. The cursor split makes that mistake fail at compile time.
- Possible solutions:
  1. Split `ResultCursor` into a sync and an async cursor type, and return the async one from `RunAsync`.
  2. Run-time guard: sync cursor members throw when the owning transaction is async.
  3. Analyzer / documentation only.
- Decision (developer, step 5): split `ResultCursor` and `AsyncResultCursor` so each exposes only its own flavor's I/O operations; use `TransactionBase.Flavor` to guard query execution in both directions; remove the unused `GetTaskResult` extension. The blocking and async transaction/session `Run` entry points remain separately guarded. Low-level `DriverSession` and `DriverTransaction` remain dual-flavor: direct driver users are responsible for choosing synchronous or async methods.
- Follow-up: implemented 2026-12-02; no further changes required for the low-level driver APIs.

### 🟢 F-7: Sync members on Async flavored types throw at run time instead of failing at compile time

- Surfaces: S-16, S-17, S-33, S-41, S-42
- Status: Resolved (Guarded where appropriate)
- Original issue: Async types inherited public blocking static loaders, which rejected calls only at runtime. Scalar and collection access also used runtime guards when data was not loaded.
- Decision: F-10 resolves the static API problem by exposing only flavor-appropriate generated methods, with shared implementations protected. Async entity loading awaits the entity data before returning rather than leaving a key-only entity for blocking lazy loading. The scalar guard remains a safeguard against blocking if a not-loaded or locked state is encountered.
- Relationships can remain unloaded until their async accessor is awaited. Synchronous operations on a loaded collection are in-memory; the runtime guard for accessing an unloaded collection is intentional. Unidentified property access follows the same entity-loading guard as scalar properties. No further change is required for these guards.
- Verification: F-10's public API shape and loader tests passed on net48 and net10.0; see F-10 for details. The remaining guards are accepted design behavior, not compile-time flavor selection.

### 🟢 F-8: `ToString()` of an async entity can throw

- Surfaces: S-18
- Status: Resolved
- Original call chain: `{Entity}.ToString()` → property getters → `LazyGet()` → `NotSupportedException` when not loaded.
- Decision: Generate concise `ToString()` implementations for both flavors from the raw key and per-entity display property. Show `<not loaded>` for the display value in `HasUid` and `DoesntExist`. Expose persistence state, in-memory properties and non-loading relationship snapshots in debugger proxies instead of expanding lazy getters. Relationships not loaded can still have pending transaction actions; time-dependent snapshots include all in-memory intervals.
- Display-property selection excludes the key and node type, prioritizes unique, indexed and other string attributes, then `Code`, `Name`, suffix `Code`, suffix `Name`, and other names, with ordinal tie-breaking. It is recalculated during upgrades and cached after upgrade.
- Serialization decision: no built-in entity serialization contract or converter; applications should map explicitly loaded data to DTOs. Reflection serializers may still invoke lazy getters.
- Verification: the targeted debugger/display fixture passed 88 cases across Neo4j and Memgraph projects on net48 and net10.0, without a database connection.

### 🟢 F-9: Static-data `Get{Class}KeyBy{Attr}` template code uses sync APIs

- Surfaces: S-25
- Status: Resolved
- Original issue: the generated lookup loaded all entities in a blocking transaction; the Async template also emitted a stale `Transaction.Begin()` call and a blocking `GetAll()`.
- Decision: replace the old method in both flavors with `StaticData.{Attr}.FromValue(string)` for unique non-key string properties. Generate the mapping from model static data, without database access. Matching is case-sensitive, an unknown value returns the key type's default, and null throws. Static and dynamic rows are not mixed.
- Follow-up: regenerated both templates and the test model. Generated constants retain their existing naming rules; the lookup remains available even when sanitized names collide. Unsupported key types and duplicate lookup values are reported during generation.
- Verification: the solution builds. The debugger and generator fixture passed 100 cases for Neo4j and Memgraph projects on net48 and net10.0, including the eight targeted lookup tests, without a database connection.

### 🟢 F-10: Async abstract types have no async loaders, and one obsolete sync loader is not guarded

- Surfaces: S-47, S-41
- Status: Resolved
- Original issue: Async abstract entities had no async static loaders, while the obsolete raw-string `LoadWhere` could reach a blocking provider without a flavor guard.
- Decision: Keep shared static implementations protected and generate public methods only for the entity's flavor, for both concrete and abstract entities. Make raw-string `LoadWhere` overloads internal. Abstract key-based `ForceDeleteAsync` awaits its load and then marks the instance for deletion; persistence remains deferred to flush or commit.
- Follow-up: Added async abstract loaders and generated flavor-specific forwarders, including indexed and key-list loaders. Both flavors now match virtual abstract entities using their nonvirtual descendant labels. Async node loading also registers loaded instances in the transaction identity cache, matching blocking behavior. Existing generated entity code must be regenerated.
- Verification: the Version 2 solution builds. Nine targeted Memgraph tests passed on each of net48 and net10.0, covering public API shape, abstract and virtual loaders, paging, stored queries, identity, deferred force deletion, subtype filters and existing CRUD. Neo4j was unavailable.

### 🟢 F-11: `FunctionalId.NextFunctionId()` is public, sync and blocks

- Surfaces: S-48
- Status: Resolved (Guarded)
- Original call chain: `FunctionalId.NextFunctionId()` → `NodePersistenceProvider.NextFunctionID(...)` → `TransactionBase.Run(NextFunctionalIdQuery(...)).FirstOrDefault()` → `Driver.RunBlocking`, including inside an async transaction.
- Impact: Direct users could choose the blocking method in an async transaction. Generated OGM and query code do not use it; async commit applies functional ids separately (S-09).
- Decision (developer, step 5): Guard `NodePersistenceProvider.NextFunctionID` and `NextFunctionIDAsync` against a running transaction of the wrong flavor. The provider is an internal persistence component, not intended for normal application use; for low-level operations where flavor cannot reliably be determined, choosing the appropriate method is the caller's responsibility. Keep both `FunctionalId` methods public without obsoleting the blocking method.
- Follow-up: Both provider methods now validate `TransactionBase.RunningTransaction.Flavor` before building or running the query and direct callers to the matching `FunctionalId` method on mismatch. The shared query now ends in `RETURN key`: previously its `WITH`/`YIELD` fragment was not a complete query, so even correctly matched calls could fail.
- Verification: the Neo4j `TestCursorFlavor` fixture passed all six tests on both net48 and net10.0, including both mismatches, missing transactions and successful blocking/async UUID calls. Memgraph and the Neo4j functional-id plugin procedures were not available for execution tests.

### 🟢 F-12: Async template emits a call to a non-existent `WhereAsync` for abstract relationship targets

- Surfaces: S-37
- Status: Resolved
- Original call chain: `Async\Domain_Data_Entity.tt` emitted `InnerData.{Property}.WhereAsync(item => item is {Concrete}).Cast<{Concrete}>()`. Neither the async collection nor an extension method provides that `WhereAsync`.
- Impact: A latent compile error for collection or node properties targeting an abstract entity with subclasses; a synchronous load would instead block or hit a guard.
- Decision: Await the collection's `LoadAsync()` and use the Blocking flavor's existing `Where` and `Cast` filter. No collection helper or Blocking behavior change is needed.
- Follow-up: Added abstract `Document` with concrete `Picture` and `Invoice` and a `Person.Documents` collection to the test model, then regenerated both flavors and query types. Before the fix, the generated Async `Person` reproduced the two `WhereAsync` compilation errors. Blocking and Async integration tests check mixed subtypes, empty results and fresh-transaction loads.
- Verification: the solution builds. The two targeted tests passed on an isolated Memgraph instance for both net48 and net10.0 (four passes). Neo4j was unavailable; time-dependent collections and node-type properties were not exercised by these tests.

## 7. Progress log

| Date | Steps | Summary |
|---|---|---|
| 2026-12-01 | – | Work item created; scanning not started. |
| 2026-12-01 | 1–4 | Scanned the blocking primitives (driver facade `RunBlocking`, `AsyncHelper`, sync `Run`, `Thread.Sleep`, `.Result`/`.Wait()`/`GetResult()`) and traced every Async surface top-down. Inventory S-01…S-48 is complete; no `To verify` items remain. Result: the async core paths (begin/commit/rollback/dispose async, static async loaders, `SaveAsync`, flush, relationship actions, both persistence providers, async collections, query `Compile`/`ExecuteAsync`, relationship templates) never reach a blocking call. Blocking findings: F-1 (sync `Dispose`/`using` instead of `await using`, the most likely to hit), F-2/F-3 (implicit model initialization and spin wait before `Connect` completes), F-5 (sync `Commit`/`Flush`/`Rollback` inside an async transaction, partly unguarded), F-6 (public sync runners/cursor members/`Execute()`/`GetTaskResult`), F-10 (obsolete unguarded `OGMAbstractImpl.LoadWhere` and no async loaders for abstract types), F-11 (`FunctionalId.NextFunctionId`). Guarded/related: F-4, F-7, F-8, F-9, F-12. Side notes for review (not blocking): committed `DriverTransaction` not disposed in `CleanupAsync`, old session not disposed in `RetryAsyncInternal`, commented-out lock in `ApplyFunctionalIdAsync`, `EntityCollectionAsync.GetItemsAsync` not implemented, mixed-flavor `InvalidCastException` in both flush paths, async queries are not logged. Waiting for developer review (step 5). |
| 2026-12-02 | 5 | Developer review, first round. F-2 and F-3 resolved as expected behavior: model initialization and connecting are blocking by design. The developer proposed a fix for F-1/F-5/F-6: split `Transaction` into `TransactionBase` with a sync `Transaction` and an `AsyncTransaction`, returned by `BeginTransaction()` / `BeginTransactionAsync()`. Open design questions are being discussed before the change starts (step 6). |
| 2026-12-02 | 5–6 | Initial F-6 runtime guards were implemented; the subsequent review replaced them with a cursor type split. Design agreed and implemented for F-1, F-5 and the `Run` part of F-6 (see their decisions): `TransactionBase`/`SessionBase` plus `Blueprint41.Blocking.Transaction`/`Session` and `Blueprint41.Async.AsyncTransaction`/`AsyncSession`, started with `Begin<TModel>()`; `DatastoreModel.Begin*` removed. Migrated the library internals, both entity templates (`Transaction.Current` → `TransactionBase.Current`), the generated unit-test code, the mock provider (`MockNeo4jAsyncTransaction`), the unit tests, the Laboratory and `README.md`/`ARCHITECTURE.md`. The Async relationship tests no longer use sync helpers inside async transactions (would now throw). Added guard tests in both `TestNeo4jTransaction` fixtures. Verification: the whole solution builds for net48 and net10.0 with 0 errors and the baseline 59 warnings. Neo4j unit tests (net10.0 and net48): 57 passed, 45 failed; the same 45 fail on a clean `HEAD` worktree, all because the test server lacks the Blueprint41 server procedures (`blueprint41.functionalid.*`), so no regressions. Memgraph tests not run. Still open for the next review: F-4, the remaining low-level facade scope of F-6, F-7–F-12, and the pre-existing CS0114 in the mock provider (its `GetDriverTransaction` hides instead of overrides, so `MockTransaction` logging is never used). |
| 2026-12-02 | 5–6 | Replaced the initial F-6 cursor guard with separate `ResultCursor` and `AsyncResultCursor` types through the driver, statement runners and consumers. Added `TransactionBase.Flavor` and symmetric query execution guards; removed `GetTaskResult`. Added cursor API/driver tests and query-flavor integration tests. The solution builds, and five non-destructive Neo4j tests pass on net10.0 and net48. Low-level driver sessions and transactions remain dual-flavor. |
| 2026-12-02 | 5 | F-6 resolved: direct users of low-level driver APIs are responsible for choosing the appropriate synchronous or async method. |
| 2026-12-02 | 5–6 | F-8 resolved with concise non-loading entity strings, per-entity display-property selection and debugger snapshots for both flavors. Entity serialization remains unsupported; explicit display properties and sensitive-property handling are future roadmap items. The targeted fixture passed 88 cases across both test projects and target frameworks. |
| 2026-12-02 | 5–6 | F-11 resolved: both functional-id provider methods guard the running transaction flavor; callers remain responsible for choosing low-level methods where flavor cannot be checked. Fixed the shared query's missing `RETURN key`. The solution builds and the six Neo4j cursor/flavor tests pass on both target frameworks; Memgraph and functional-id plugin procedures were not tested. |
| 2026-12-03 | 5–6 | F-12 resolved: generated Async subtype filters await collection loading and use the Blocking filter. Added an abstract document relationship to the test model and regenerated code; both flavor tests passed on isolated Memgraph for net48 and net10.0. |
| 2026-12-03 | 5–6 | F-10 resolved: generated static APIs now expose only the matching flavor; raw-string loaders are internal. Added abstract async loaders and force deletion, virtual-abstract label matching and async identity-cache registration. Regenerated the test model; nine targeted tests passed on isolated Memgraph for each target framework. Neo4j was unavailable. |
| 2026-12-03 | 5 | F-7 resolved: F-10 addressed static flavor selection at compile time. Async entity loading and the guards on unloaded entity or relationship access reflect the intended load-first design. |
| 2026-12-04 | 5–6 | F-9 resolved: both flavors generate model-backed `StaticData.{Attr}.FromValue` lookups; the solution builds and eight targeted test cases pass across both test projects and target frameworks. |
| 2026-12-04 | 5–6 | F-4 implementation continued: added first-use, before-flush, before-commit and after-completion events with flavor-specific handlers and matching options; added retry-state restoration and resource cleanup. Targeted database-free tests passed across both backend configurations and frameworks. A read-only live Memgraph test verified nested async statement execution during `OnBegin`; Neo4j was unavailable. Full entity persistence, final-flush/functional-ID and retry integration verification remains open. |
| 2026-12-04 | 5–6 | F-4 generated-flavor matching: generated `Register` classes now emit `Blueprint41.GeneratedFlavor` assembly metadata and handler matching consults it, so unused and raw-query-only transactions are checked too. The solution builds; the 44 focused lifecycle cases (including live ones) pass on Neo4j and Memgraph for net10.0 and net48. F-4 stays open for committed functional-ID and real-driver retry integration tests on an isolated database. |
| 2026-12-04 | 5–6 | Fixed first-flush snapshots so entities added by `OnBegin` participate in that flush. The solution builds; 40 focused lifecycle cases passed for each Neo4j/Memgraph and net10.0/net48 combination, including opt-in read-only and rollback-only live tests. The rollback-only tests also verify an actual before-commit entity update in the final flush. Generated-flavor matching, committed functional-ID handling and real-driver retry coverage remain open. |
| 2026-12-04 | 5–6 | F-4 resolved. Added `TestTransactionCommitIntegration` (both flavors): committed before-commit entities with generated and explicit keys, and a forced transient lock failure with real rollback/new driver transaction. Reran the two corrected `AbstractStaticLoadersAndForceDelete` tests. With the disposable `UnitTest` database: 50 focused cases pass on Neo4j and Memgraph for net10.0 and net48; the full suite passes on net10.0 (Neo4j 177 passed, Memgraph 175 passed; 9 opt-in live tests skipped in that run). |
| 2026-12-04 | 5–6 | F-4 follow-up: reworded the generated-flavor note (single assembly with both flavors is the supported setup; one flavor per assembly is tolerated, not policed) and added Neo4j-only tests (blocking and async) asserting the `blueprint41.functionalid.current('Shared')` sequence advances after a committed explicit key created in `OnBeforeCommit`. |
| 2026-12-06 | 1–4 | Next-cycle delta scan started from the complete S-01...S-48 inventory. Re-searched `RunBlocking`, `.Result`, `.Wait`, `GetAwaiter().GetResult`, `Thread.Sleep`, async continuation, lock and await patterns across `Version 2`. Added S-49...S-52 for async transaction event dispatch, async scope finalizers, synchronous `OnNew` plumbing and commit retry cleanup. Verified S-49 and S-52 as async-only awaited paths, S-50 as a non-blocking finalizer path, and S-51 as guarded synchronous in-memory event plumbing. No new `To verify` entries or new blocking call chains were found. Step 5 review remains required for the next decision cycle. |

