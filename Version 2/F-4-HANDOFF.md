# Continue Blueprint41 v2 transaction-event implementation (F-4)

Handoff prepared on 2026-12-04. Copy this prompt into the next chat, or ask the assistant to read this file and continue.

**Transfer the working tree too, including untracked test files. The implementation has not been committed.** Paths below are relative to the repository root; the root may differ on the other computer.

Please continue implementing and verifying **F-4: Transaction events are raised synchronously on async paths**, tracked in `Version 2\work-item-async-validation.md`. This is an explicit request to continue implementation, not just propose a plan.

## Scope and working rules

- Work **only inside `Version 2`**. Everything outside it is legacy v1; do not read, build or change it for context.
- Solution: `Version 2\Blueprint41 version 2.sln`.
- Read `Version 2\README.md`, `Version 2\ARCHITECTURE.md`, `Version 2\ROADMAP.md`, and the F-4 section/progress log in the work item before making substantial changes.
- The working tree contains substantial uncommitted implementation, generated-code changes and **untracked test files**. Preserve them. Check that they were transferred to this computer before proceeding.
- Follow existing patterns and preserve file encoding/line endings. Avoid unrelated fixes and commits unless requested.
- New production types require the developer's agreement. Briefly explain their purpose, existing-type alternatives and recommendation before adding one. Enums, generated types and ordinary test fixtures are exempt. `TransactionCompletedEventArgs` was explicitly approved already.
- Keep directly related documentation current. Do not mark F-4 complete while its generated-flavor matching requirement remains incomplete.

## Background and agreed decisions

The original implementation fired synchronous transaction events even on async paths. We brainstormed the lifecycle redesign extensively and agreed:

### Flavor-specific dispatch and matching

- Blocking transactions invoke only blocking handlers. Async transactions invoke only async handlers and **await them sequentially in subscription order**.
- Before-event senders must be flavor-specific so handlers can use the appropriate transaction API. Do not bridge blocking handlers into async transactions or introduce a shared handler that obscures flavor.
- If an event has any handler, by default it requires a corresponding handler for **every flavor generated for that model/entity**. Single-flavor generation must remain supported.
- Each event has an explicit `RequireMatching...Handlers` option, defaulting to true, to allow intentional asymmetry.
- **The current implementation only checks registered runtime flavors, not necessarily every generated flavor. This is a known incomplete requirement, not an accepted final design.**

### Transaction lifecycle

- `OnBegin` fires on the first actual use of a driver transaction, **after that transaction exists**, not in the logical transaction constructor.
- Its handler can run statements and schedule entity work in that same transaction. Nested statement execution must not invoke begin recursively.
- No database use means no `OnBegin`.
- `OnBeforeFlush` runs for every flush and receives a snapshot of **currently pending entities**, not all historical registered entities. Changes it makes must participate in that flush.
- Commit ordering is:
  1. `OnBeforeFlush` and normal flush.
  2. `OnBeforeCommit`.
  3. One additional normal flush, including its `OnBeforeFlush`, **only if that flavor's before-commit handler ran**.
  4. Apply functional IDs.
  5. Driver commit.
  6. Mark the transaction completed.
  7. `OnAfterCommit`.
- `OnBeforeCommit` may execute final statements and modify entities. It runs even for an unused logical transaction.
- `OnAfterRollback` runs after explicit rollback or disposal rollback, including for unused logical transactions. It must not be emitted for internal retry rollbacks.
- Closing an unused transaction must not open a driver transaction just to commit/roll back it.
- Completion events expose state, **not transaction/entity access**. The approved `TransactionCompletedEventArgs` is the type-safe boundary.
- Handler exceptions propagate. After-event errors must not cause another database rollback of an already completed transaction.

### Entity initialization

- `OnNew` is synchronous in **both** generated flavors, with flavor-specific entity senders.
- It applies to manual creation of a new entity, not loading persisted entities.
- Its purpose is in-memory initialization, especially defaults for newly added non-nullable properties.
- Async initialization is unsupported; applications can write their own async factory.
- Database access is forbidden inside `OnNew`; enforce this at the common execution path, not only public `Run` methods.

### Reentrancy and nesting

- Flush, commit and rollback are forbidden within transaction-event handlers and `OnNew`.
- Nested events must not bypass an outer `OnNew` database-access restriction.
- Guards must work with async execution contexts; current implementation uses `AsyncLocal`-based nesting/guards.

### Transaction state and retries

- A logical transaction owns one lazily created `ConcurrentDictionary<string, object>` called `TransactionData`, exposed by all transaction-event args.
- Do not allocate it until accessed.
- Snapshot its entries before the commit retry loop. On retry restore the original entry state. Current implementation restores entries into the same dictionary, preserving its identity.
- This is intentionally a **shallow** snapshot. Mutable stored objects are not cloned. Document the limitation rather than trying to protect every misuse.
- Handler work should be awaited before returning. Thread-safe dictionary operations do not make stored values or compound operations thread-safe.
- Handler failures should not be mistaken for retryable database lock failures.

### Cleanup and deferred features

- Disposal must release both driver transaction and session even if rollback or an after-rollback handler throws.
- The implementation chose `finally`-style cleanup with propagated errors. Documentation warns a disposal exception can mask an existing exception from the scope body.
- Statistics are **out of scope now**, recorded in `ROADMAP.md`. Driver counters do not directly provide loaded/updated entity counts; consuming result summaries, raw Cypher, double counting, retries and rollback semantics complicate this.
- Deep-cloneable abstract `TransactionState` is a future roadmap item, **not approved for implementation now**.

## What is already implemented

Most lifecycle infrastructure is in `Version 2\Blueprint41.Schema\TransactionBase.cs`:

- First-use begin dispatch, before-flush, before-commit and after-completion events.
- Static `OnBegin`/`OnBeginAsync`; the other events are per transaction instance.
- Awaited async dispatch and per-event matching opt-outs.
- Begin serialization using `SemaphoreSlim`, nested begin statement support, cached begin-handler failures.
- Reentrancy/OnNew guards and rejection of statement execution after completion.
- Shared lazy transaction data, shallow retry restoration and retry resource cleanup.
- Unused transaction handling and robust disposal.

Other implementation surfaces (relative to `Version 2`):

- `Blueprint41.Schema\Events\EventArgs.cs`: `TransactionEventArgs` with `PendingEntities`/`TransactionData`, plus `TransactionCompletedEventArgs`.
- `Blueprint41.Schema\Events\EventTypeEnum.cs`: lifecycle enum additions. Old `OnCommit` enum value remains, but the old transaction event was replaced.
- `Blueprint41.Schema\Entity.cs`, `Blueprint41.Schema\Events\IEntityEvents.cs`, `Blueprint41.Schema\Core\OgmClass.cs`: separate synchronous OnNew flavor routing and validation before identity-map registration.
- `Blueprint41.OGM\DatastoreTemplates\Blocking\Domain_Data_Entity.tt` and Async equivalent, their preprocessed `.cs` files, and 18 generated concrete test entities: matching-flavor OnNew dispatch and both-flavor registration when generated together.
- README, architecture, roadmap and work item document this design and outstanding limitations.

### Recently fixed first-flush bug

A real-driver test demonstrated that an entity created by `OnBegin` during the first flush remained `NewAndChanged`: flush had already captured its work before begin fired.

The current fix in `TransactionBase.cs` adds `HasPendingFlushWork()` and `PendingSaveValidation()`. After `OnBeforeFlush`, when a matching begin handler exists and pending work will use the database, it validates existing pending saves and starts the driver transaction **before computing normal flush snapshots**. Begin-handler additions are then included.

This path can validate saves twice: before begin, and normally after begin so handler mutations are validated. Keep this in mind when extending it; validation can itself issue queries. Invalid in-memory entities are tested not to start a driver transaction or invoke begin. More action-only/deletion/relationship scenarios would strengthen verification.

## Tests added

Under `Version 2\Blueprint41.UnitTest\Tests`:

- `TestOnNewGuards.cs`
- `TestUnusedTransaction.cs`
- `TransactionCompletedEventArgsTests.cs`
- `TestTransactionBeginEvents.cs`
- `TestTransactionBeforeEvents.cs`
- `TestTransactionCompletionEvents.cs`
- `TestTransactionRetryState.cs`

Coverage includes dispatch, awaited ordering, pending snapshots, matching checks/opt-outs, guard behavior, cleanup failures, completion behavior and mocked retries.

Opt-in live tests use `BLUEPRINT41_RUN_LIVE_EVENT_TESTS=1`:

- Blocking/async real-driver lifecycle with read-only queries and commit/rollback.
- Blocking/async first-flush entities added by begin, plus invalid pending entity cases.
- An async before-commit update verified in the final flush, then deliberately aborted before driver commit and rolled back.

These bypass the normal destructive fixture using reflection, temporary provider configuration and ambient scope setup. They restore state and clean up in `finally`.

## Verification already performed

Before the latest assertion-only fix:

- Full solution build passed.
- **40 focused lifecycle cases passed in each of four configurations:** Neo4j/Memgraph x `net10.0`/`net48` - 160 executions total, with live tests enabled.
- Live entity tests were rollback-only; this is **not evidence of successful committed functional-ID handling**.
- Tests/builds were run sequentially because shared output paths previously caused file-lock/CS2012 failures.

## Latest user-reported failures and fix

The user restarted Neo4j and ran tests in Test Explorer. Blocking and async `AbstractStaticLoadersAndForceDelete` failed with expected keys `910001`, `910002`, but actual results also contained `2`, `3`, and an escaped key.

Cause was established directly:

- `Blueprint41.UnitTest.Model\DataStore\MockModel.cs` seeds three `StaticLookup` records in `Script_0_0_0`.
- `StaticLookup` inherits from `BaseEntity`.
- Therefore `BaseEntity.GetAll[Async]()` correctly includes those records as well as the picture/invoice. The test expectation was stale; the loader was not wrong.

The user explicitly asked to fix it. **Both assertions have now been changed** in:

- `Blueprint41.UnitTest\Tests\Blocking\TestGeneratedClasses.cs`
- `Blueprint41.UnitTest\Tests\Async\TestGeneratedClasses.cs`

Expected keys now include `910001`, `910002`, and generated constants:

- `StaticLookup.StaticData.Code.C001`
- `StaticLookup.StaticData.Code.C002`
- `StaticLookup.StaticData.Code.line`

Document-only assertions were left unchanged. The Neo4j test project build passed and the diff was checked. **These two database tests have not been rerun since the fix.**

### Database safety

`Version 2\Blueprint41.UnitTest\Tests\TestBase.cs` setup/teardown deletes **all nodes and schema** in the configured database. The user supplied failure output but has **not explicitly confirmed the configured database is disposable/isolated**.

Do not run those destructive fixtures against a possibly shared database. Obtain confirmation or use a properly isolated database. Do not transfer credentials into this prompt or source code. Also recheck endpoint availability/configuration on the new computer; prior test success does not establish current connectivity.

## Remaining work, in priority order

### 1. Enforce all-generated-flavor matching reliably

Current transaction matching (`ValidateCompletionHandlers` in `TransactionBase.cs`) and entity OnNew matching inspect runtime registration flags such as `Entity.RuntimeClassType.IsBlockingSet` and `IsAsyncSet`.

Before generated classes initialize, an unused or raw-query-only transaction may not know a generated flavor exists and therefore fail to reject a missing handler.

Investigate a deliberate generator/runtime contract that makes generated-flavor availability known at the appropriate time (paths relative to `Version 2`):

- `Blueprint41.Schema\DatastoreTemplates\Generator.cs`
- `Blueprint41.Schema\DatastoreTemplates\GeneratorSettings.cs`
- `Blueprint41.OGM\DatastoreTemplates\Blocking\Domain_Data_Register.tt`
- Async equivalent, preprocessed template files and generated `_Register.cs` outputs.
- `Blueprint41.UnitTest.Generation\Program.cs` generates both flavors.

`GeneratorSettings` supports Blocking, Async or Both. It exposes per-flavor settings, and each `GeneratorFlavorSettings` has its parent settings. Generation emits per-flavor register helpers, but the model is separately authored. Generated concrete entity static constructors can register both flavors when both are generated; that still does not solve transactions before any entity initializes.

Do not simply require both flavors unconditionally. Do not assume scanning loaded assemblies finds unloaded generated assemblies. Module initializers/reflection can introduce model initialization and target-framework complications; no final mechanism has been agreed. Propose any necessary new production type before adding it.

### 2. Close material integration gaps

- Committed entity changes introduced by `OnBeforeCommit`, including explicit/generated functional IDs.
- Real-driver transient retry behavior with handler-added work and transaction data.
- Additional action-only/deletion/relationship and first-use mutation cases as useful.
- Preserve explicit functional IDs across retry; do not overwrite assigned keys. Functional-ID bookkeeping must still run after the final flush.
- Use isolated databases where commits/schema cleanup are required, not unsafe broad cleanup.

### 3. Verify and finish documentation

- Rerun the two corrected abstract-loader tests once database isolation is confirmed.
- Run focused lifecycle regressions sequentially across both backends/frameworks after further code edits.
- Build the Version 2 solution.
- Update README/architecture/work-item status to describe the actual completed behavior. Some historical inventory/roadmap wording still refers to old OnCommit behavior; distinguish historical evidence from current documentation.
- Keep deferred statistics and deep-clone state deferred.
- Do not claim F-4 complete until generated-flavor enforcement and material validation are actually complete.

## Focused regression command

From the repository root in PowerShell, after checking database configuration:

```powershell
$env:BLUEPRINT41_RUN_LIVE_EVENT_TESTS='1'
$filter='FullyQualifiedName~TestTransactionBeginEvents|FullyQualifiedName~TestTransactionBeforeEvents|FullyQualifiedName~TestTransactionCompletionEvents|FullyQualifiedName~TestTransactionRetryState|FullyQualifiedName~TestOnNewGuards|FullyQualifiedName~TestUnusedTransaction|FullyQualifiedName~TransactionCompletedEventArgsTests'
foreach ($backend in @('Neo4j','Memgraph')) {
	foreach ($framework in @('net10.0','net48')) {
		dotnet test "Version 2\Blueprint41.UnitTest\Blueprint41.UnitTest.$backend.csproj" --no-restore --framework $framework --filter $filter --verbosity quiet
		if ($LASTEXITCODE -ne 0) { throw "Tests failed: $backend $framework" }
	}
}
```

The previous computer had dependencies available. On a new computer, handle missing SDKs/packages/configuration based on actual failures. Do not rerun unrelated/destructive integration suites merely to get a green count.

Please inspect the transferred state, continue the outstanding implementation, verify it, and report precisely what is complete versus still open.
