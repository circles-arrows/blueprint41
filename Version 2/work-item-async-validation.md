# Work item: validate that Async flavored code never ends up in blocking database calls

## 1. Goal

The main goal of Blueprint41 version 2 is async support (see [ARCHITECTURE.md](ARCHITECTURE.md), design goals). Code that uses the **Async flavor** of the generated classes must never end up, directly or indirectly, in a **blocking database call**. Such a hidden blocking call defeats async (thread-pool starvation and poor scalability) and can deadlock in environments with a synchronization context.

This work item verifies that no code path exists from the Async API surface to a blocking database call, and documents every path that does exist, together with possible solutions.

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

- [ ] Generated Async entity classes and their templates: `Load*`, `Get*`, `Search*`, `Delete*`, `Save`, property getters/setters, relationship properties and methods, static data, functional ids, events.
- [ ] Base classes and runtime types of the Async flavor in `Blueprint41.OGM` (`OGM<TWrapper,TData,TKey>`, `OgmClass`, `Data`, async relationship collections, `UnidentifiedPropertyCollection`), including members that are shared with the Blocking flavor.
- [ ] Implicit or framework-driven calls on async objects: enumeration (`foreach`, LINQ), `ToString`, `Equals`/`GetHashCode`, comparison and conversion operators, debugger display, serialization.
- [ ] Session and transaction lifecycle: `BeginSessionAsync`/`BeginTransactionAsync`, `FlushAsync`, `CommitAsync`, `RollbackAsync`, `DisposeAsync` vs `Dispose` (e.g. `using` instead of `await using`), retry logic, `ApplyFunctionalIdsAsync`, the identity map and `RunningTransaction` access.
- [ ] Events fired during async operations (`OnNew`, `OnBegin`, `OnCommit`): are handlers invoked synchronously, and can they or the code around them block?
- [ ] Persistence providers (`NodePersistenceProvider`, `RelationshipPersistenceProvider` and their `.Async` parts): do async entry points ever fall back to blocking members?
- [ ] Query builder: `Compile()`, `GetExecutionContext()`, `ExecuteAsync()`, mapping results to Async flavored entities, `QueryTranslator` and the schema/version lookups it may do.
- [ ] Model access from runtime code: `DatastoreModel<TSelf>.Model` / `GetMainInstance()`, lazy `PersistenceProvider` initialization, `SchemaInfo` and database-version detection.
- [ ] Driver facade (`Blueprint41.Driver`): every caller of `Driver.RunBlocking` and of other synchronous I/O members, and whether such callers are reachable from the async paths above.
- [ ] Sync-over-async patterns anywhere in `Version 2` library code (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`).

**Out of scope**: the upgrade mechanism (`DatastoreModel.Execute`, refactoring, data migration and `DynamicEntity`), which is blocking by design. Report it only where Async flavored runtime code can trigger it implicitly, for example by touching the model for the first time.

**Possible complementary technique (to discuss, not part of the analysis by default):** an instrumented test run in which `Driver.RunBlocking` throws while Async flavored code is executing (for example via an `AsyncLocal` flag set by `BeginTransactionAsync`). Running the Async unit tests that way would reveal blocking paths at run time.

## 5. Surface inventory

| ID | Surface (member / pattern) | Location | Status | Finding | Notes |
|---|---|---|---|---|---|
| | | | | | |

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

_No findings yet._

## 7. Progress log

| Date | Steps | Summary |
|---|---|---|
| 2026-12-01 | – | Work item created; scanning not started. |
