# Batched refactor cleanup and remaining work

Cleanup and a working first version come before broader improvements. Version 2 has not been released or installed by others, so do not add backward-compatibility code for its experimental database formats. When a format change breaks existing development or test databases, mention the breaking change and ask the user to delete and recreate the affected databases. The first implementation is limited; not every provider and operation is supported.

## Cleanup work

Test references below are relative to `Blueprint41.UnitTest\Tests`. Live tests use the configured provider unless a provider restriction is noted. They demonstrate the stated scenarios, not every possible failure boundary; architectural separation and documentation claims also require source inspection.

- [x] **Fix and reuse `RemoveIndexesAndContraints` for property refactors.** Use the shared removal for rename, deprecation and conversions without changing the model definition. Preserve replay after partial schema drops, lock protection, and ordinary schema reconciliation; test rename, conversion, constraints, indexes and retry on supported providers. For now, assume database schema is created by the model. Composite support is part of the `SchemaInfo` reconciliation work below.  
  **Functional value:** one schema-removal implementation serves property refactors, rather than maintaining a second implementation for conversions.    
  **Progress:** nullable, index and key settings are restored even after failure. Conversions use the shared removal with a fresh schema snapshot, and the separate inspection and drop implementation has been removed. Focused provider tests cover rename, conversion, interrupted promotion and reconciliation; Neo4j tests also interrupt a partially completed modeled-schema drop.  
  **Tests:** `Blocking\TestRefactorProperty.cs` — `IRefactorPropertyRename`, `RenamePreservesKeyDefinition`; `Blocking\TestDataModel.cs` — `LivePropertyStorageReplacementAndRemovalMigrateExistingData`, `BatchedConversionRetriesPartiallyDroppedModeledSchema` (Neo4j 5+), `InjectedBatchedConversionResumesAfterPartialPromotion`; `TestSchemaCacheRecovery.cs` — `FailedConstraintRemovalInvalidatesSchemaSnapshot`. Deprecation and restoration of all three property settings after an exception are not directly asserted by these tests.  

- [x] **Separate idempotent batched execution and recovery (`BatchedAttribute` and `IdempotentBatchRecovery`) from schema inspection and reconciliation (`SchemaInfo`).**
  **Functional value:** `SchemaInfo` remains responsible for understanding and reconciling database schema, while a separate recovery concept decides how interrupted refactor actions resume. This prevents schema handling from becoming coupled to a particular conversion protocol.  
  **Progress:** recovery progress and replay validation are in `IdempotentBatchRecovery`; conversions use shared `SchemaInfo` removal.  
  **Evidence:** `Blueprint41.Schema\Refactoring\IdempotentBatchRecovery.cs` and `Blueprint41.Schema\Refactoring\Schema\SchemaInfo.cs` have separate responsibilities. Related tests: `TestConversionReplayState.cs` — `PhaseTransitionsAreMonotonicAndReplayable`; `TestSchemaCacheRecovery.cs` — `FailedConstraintRemovalInvalidatesSchemaSnapshot`. These test behavior, not the architectural separation itself.  

- [x] **Implement `IdempotentBatchRecovery` to register each batched script and operation, persist their identities and progress, validate their order and phase on replay, and reconcile completed progress after the script version commits.**
  **Functional value:** an interrupted batch can resume without silently accepting changed, missing or reordered work, and completed progress is cleared only when the committed version confirms it is safe.  
  **Progress:** script, conversion-operation and label-application recovery have been extracted. The change to interrupted label-batch metadata requires affected development/test databases to be deleted and recreated.  
  **Tests:** `TestConversionReplayState.cs` — `ReplayUsesStableVersionAndSequenceAndRejectsChangedScriptAndReordering`, `InterruptedReplayRetainsUncommittedProgress`, `CommitCleanupRequiresValidCompleteManifestAndReplayCount`, `BatchedScriptWithoutConversionsRetainsIdentityUntilCommit`, `PhaseTransitionsAreMonotonicAndReplayable`; `TestConversionProgressRecoveryLive.cs` — `OperationProgressSurvivesLockReacquisition`.  

- [x] **Move conversion progress and replay-manifest interpretation out of `UpgradeLock`; retain lock acquisition, renewal and ownership-checked transactions that read and write progress on `BP41DbUpgradeLock`.**
  **Functional value:** independently committed batches retain durable progress without conflicting with the script's version transaction, while lock management and refactor recovery have distinct responsibilities.  
  **Evidence:** `Blueprint41.Schema\Refactoring\IdempotentBatchRecovery.cs` interprets progress; `UpgradeLock` owns the progress transactions. Related tests: `Blocking\TestUpgradeLock.cs` — `ConversionProgressRejectsMissingReplayAndClearsAfterVersionCommit`, `CommittedConversionProgressIsReconciledOnNextAcquisition`, `LockMarkerProgressDoesNotConflictWithScriptVersionCommit`. The separation itself is verified by source inspection.  

- [x] **Remove provider-specific conversion schema-intent formats and their lock-node serialization and validation; use schema inspection to drop interfering definitions and `ApplyConstraints` to reconcile the model after script commit.**
  **Functional value:** conversions do not maintain a second representation of the schema that the model already describes. Model-defined constraints and indexes removed for a conversion are restored by normal reconciliation rather than a separate intent format.  
  **Progress:** conversion paths inspect current schema without writing intent, and obsolete `UpgradeLock` intent helpers were removed. The new progress format rejects old experimental manifests.  
  **Tests:** `TestConversionReplayState.cs` — `UnsupportedOrMissingProgressFormatFailsClosed`; `TestConversionManifestFields.cs` — `UnknownOperationFieldIsRejectedByCurrentManifest`, `FieldForUnknownOperationIsRejected`; `Blocking\TestDataModel.cs` — `LivePropertyStorageReplacementAndRemovalMigrateExistingData`, `BatchedConversionRetriesPartiallyDroppedModeledSchema` (Neo4j 5+), `BatchedRelationshipConversionRecoversAndRestoresSchemaOrFailsClosedByProvider`. Removal of the old serialization is verified by source inspection.  

- [x] **Remove compatibility branches for obsolete experimental recovery formats; communicate the breaking change and ask the user to delete and recreate affected development or test databases.**
  **Functional value:** the new recovery code stays free of unreleased compatibility machinery, and the user knows existing experimental data may need to be discarded.  
  **Tests:** `TestConversionReplayState.cs` — `UnsupportedOrMissingProgressFormatFailsClosed`. The recreation instruction is documented in `README.md`; removal of compatibility branches is verified by source inspection.  

- [x] **Rewire script execution and progress handling while preserving transactional data migrations, model reconstruction, short-lived statement guards and uncertain-commit handling.**
  **Functional value:** simplifying batching does not undo existing behavior or let callbacks inherit authorization to issue batched statements.  
  **Tests:** `Blocking\TestDataModel.cs` — `ModelOnlyExecutionSkipsDataScriptsAndBuildsSchemaInOrder`, `InjectedBatchedConversionRecoversAfterCommitAcknowledgementIsLost`; `TestConversionBoundaryLive.cs` — `SimulatedBatchesRejectCallbacksAndReplayCopyPromotionAndCollisionChecks`, `LabelBatchDoesNotAuthorizeTransactionEventQueries`; `Blocking\TestUpgradeLock.cs` — `UncertainCommitPoisonsUpgradeLockFrameworkOperations`; `TestDataMigrationModelGuards.cs` — `MigrationContextRejectsCrossModelChangesAndRestoresAfterFailure`. Broader transactional data-migration coverage remains future work below.  

## First working version

- [x] **Define and implement recovery transitions for committed copy pages, uniqueness checks, schema drops, promotion pages and `Done`, including replay after partial work and progress reconciliation after version commit.**
  **Functional value:** an interrupted supported conversion can resume without reconverting values or applying constraints to partially converted data; already-dropped schema is handled on retry.  
  **Tests:** `TestConversionReplayState.cs` — `PhaseTransitionsAreMonotonicAndReplayable`, `InterruptedReplayRetainsUncommittedProgress`, `CommitCleanupRequiresValidCompleteManifestAndReplayCount`; `Blocking\TestDataModel.cs` — `BatchedConversionRetriesPartiallyDroppedModeledSchema` (Neo4j 5+), `InjectedBatchedConversionResumesAfterPartialPromotion`, `BatchedRelationshipUniqueConversionRejectsCollisionsBeforeDroppingSchema`. The tests do not isolate every intermediate boundary on every provider.  

- [x] **Update `DatastoreModel` to clear Memgraph schema before a new batched schema script and restore model schema through reconciliation; preserve the `BP41DbUpgradeLock` constraint and exclude model-only and already-applied scripts.**
  **Functional value:** the batched path uses Memgraph's existing clear-and-reconcile approach without making reconstruction destructive.  
  **Tests:** `Blocking\TestDataModel.cs` — `InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays` (includes Memgraph-specific assertions for clearing an external index and retaining the lock constraint), `InjectedAppliedBatchedScriptReconstructsModelWithoutDatabaseMutation`, `InjectedUnusedBatchedStorageConversionIsRejectedButReconstructsTheModel`, `BatchedRelationshipConversionRecoversAndRestoresSchemaOrFailsClosedByProvider`.  

- [x] **Define the initially supported batched operations and provider cases; enable `[Batched]` discovery and `IDatastoreUnitTesting` injection, and reject unsupported operations before their data changes.**
  **Functional value:** the feature is accessible for supported work without requiring every refactor operation or database version to be finished first. Model-only and already-applied scripts still reconstruct the model without repeating database work. Memgraph may clear schema before an unsupported operation is rejected.  
  **Tests:** `Blocking\TestDataModel.cs` — `VersionedBatchedConversionIsDiscoveredAndCommits`, `InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays`, `InjectedBatchedRenameFailsBeforeDataChangesButReconstructsTheModel`, `InjectedBatchedUnindexedRenameFailsBeforeDatabaseChanges`, `Neo4j4BatchedConversionRejectsUnindexedPropertiesBeforeCopy`, `Neo4j4BatchedConversionRejectsIndexedPropertiesBeforeCopy`.  

- [x] **Connect the supported node and relationship conversion paths to ID-paged copy and promotion, retaining uniqueness and relationship-scope checks where applicable.**
  **Functional value:** supported storage-policy and CLR-type conversions can run in independently committed batches and resume after interruption. Cases not yet supported remain explicitly rejected rather than silently treated as safe.  
  **Tests:** `Blocking\TestDataModel.cs` — `BatchedTypeConversionMigratesAcrossCommittedPages`, `BatchedRelationshipConversionRecoversAndRestoresSchemaOrFailsClosedByProvider`, `BatchedRelationshipUniqueConversionRejectsCollisionsBeforeDroppingSchema`, `BatchedUniqueRelationshipConversionRejectsOutOfModelRelationshipsBeforeCopy`, `ModelWideBatchedConversionResumesAfterEarlierPropertyCompleted`. Provider feature checks limit the uniqueness cases.  

- [x] **Build the affected projects and run focused tests for successful public batched execution, an interrupted conversion and retry, version commit, schema restoration, and rejection of changed or unsupported work.**
  **Functional value:** the first working path is demonstrated end to end without waiting for the full provider and framework matrix. Run database fixtures sequentially; if a required database is unavailable, ask the developer to start it.  
  **Tests:** `Blocking\TestDataModel.cs` — `VersionedBatchedConversionIsDiscoveredAndCommits`, `InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays`, `BatchedRelationshipConversionRecoversAndRestoresSchemaOrFailsClosedByProvider`, `InjectedBatchedUnindexedRenameFailsBeforeDatabaseChanges`; `TestConversionReplayState.cs` — `ReplayUsesStableVersionAndSequenceAndRejectsChangedScriptAndReordering`. A successful build and test run is execution evidence, not something established by the existence of these tests alone.  

- [x] **Update `README.md`, `ARCHITECTURE.md` and `ROADMAP.md` with the supported first-version scope and upgrade operating requirements.**
  **Functional value:** developers know what works and what is not yet supported. Operators are told to stop traffic and outstanding work, take a verified backup, and treat lock expiry or takeover as non-fencing; direct driver access and external effects remain script-author responsibilities.  
  **Evidence:** `README.md` describes scope and deployment requirements; `ARCHITECTURE.md` describes execution, recovery and trust boundaries; `ROADMAP.md` records supported cases and remaining work. These documentation claims are not unit-testable guarantees that operators follow the requirements.  

## Future improvements

- [ ] **Complete `SchemaInfo` reconciliation and add composite schema support.** Make reconciliation remove every database index and constraint not declared by the model, with the same model-to-database assertion semantics as Memgraph schema reconciliation, while preserving the reserved `BP41DbUpgradeLock(key)` uniqueness constraint. Add model definitions for composite indexes and uniqueness/key constraints, and update schema inspection, diffing, creation, removal and refactoring to handle them on providers and versions that support them. Implement and live-test Neo4j 4 batched schema handling and shared batch queries as part of this work.
  **Functional value:** the database schema converges to the model instead of retaining unmodeled definitions, and models can declare supported multi-property indexes and constraints.  

- [ ] **Extend and test batched operations beyond the initial supported set, including deciding whether to support property rename.**
  **Functional value:** more model changes can use independently committed, restartable batches instead of requiring ordinary scripts or remaining unsupported.  

- [ ] **Expand node and relationship conversion coverage across scalar, list and dictionary values, model-wide and property-level storage-policy changes, and CLR-type conversions on supported providers.**
  **Functional value:** additional conversion scenarios can benefit from batching without assuming that unverified cases already work.  

- [ ] **Add provider-backed failure-injection tests for partial schema drops, partial promotion, lost commit acknowledgement, progress cleanup and reconciliation, including changed or missing operation identities.**
  **Functional value:** recovery confidence extends beyond the first successful interruption-and-retry scenario to less common failure boundaries.  

- [ ] **Expand ordinary schema and `[DataMigration]` tests for prior-write visibility, rollback, mutation and statement guards, version ordering, and model-only/already-applied reconstruction on both providers.**
  **Functional value:** broader regression coverage verifies that transactional and reconstruction behavior continues to work across provider-specific boundaries.  

- [ ] **Test custom storage conversions through functional-ID generation, generated and dynamic keys, identity-map lookup, query parameters/results, and conversion registration, replacement and removal with schema reconciliation.**
  **Functional value:** converted keys and values are verified across more persistence, query and representation-change paths.  

- [ ] **Write the v1 migration recipe using `Refactor.UseV1Conversions()` in the first script and add live Neo4j and Memgraph tests against data using the v1 representations.**
  **Functional value:** existing v1 databases can migrate without silently changing their established stored representations; this is separate from compatibility with unreleased version 2 recovery metadata.  

- [ ] **Run the broader blocking/async, framework and provider test matrix and add coverage for remaining schema and recovery cases.**
  **Functional value:** support claims can be expanded based on verified combinations. Continue running database fixtures sequentially.  
