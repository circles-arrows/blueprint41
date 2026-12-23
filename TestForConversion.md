# Tests added since 7de9d88fe50251db9f973c8f8985dfdd1802537a

## Scope and reading guide

This inventory records the 153 NUnit test methods identified as added since the specified commit, including tests unrelated to conversion. Counts describe the original inventory. Unstruck red entries are proposed removals; struck-through red entries have already been removed. Yellow entries have a proposed change on the following dash line. This document proposes review actions; it does not itself remove unstruck tests. It does not list pre-existing test methods merely because their bodies changed. Parameterized methods appear once, with their cases described. Tests are described by their actual assertions; those assertions show what the test checks, not necessarily what the product must require or what is proven for all inputs.

Several live fixtures use `TestBase`, whose setup and teardown clear the configured database. The descriptions do not imply that tests were run for this inventory. Reflection, fabricated state, generated-source string checks, and provider-specific skips are identified where relevant.

## `TestDataMigrationModelGuards` — `Blueprint41.UnitTest/Tests/TestDataMigrationModelGuards.cs`

🟢**FluentAndRefactorMutationsAreRejectedBeforeChangingModel** — Sets the private data-migration flag using reflection, checks that a matrix of model mutations throws, and checks representative model state remains unchanged. This asserts the current guard behavior, not an independently established requirement for every operation.  
🟢**MigrationCanCreateDynamicDataButCannotEditTrackedStaticData** — With a reflected migration flag, checks static-node edits, deletion and dictionary clearing are rejected, but a newly created dynamic node is editable.  
🔴~~**StaticCollectionValuesRemainAliasedAcrossMigrationReads** — Checks that static list/dictionary values retain their original references and that mutation through those aliases is visible afterward; it enshrines aliasing rather than preventing mutation.~~  

## `TestGeneratedSetterNormalization` — `Blueprint41.UnitTest/Tests/TestGeneratedSetterNormalization.cs`

🟢**AttributeSettersNormalizeBeforeChangeTracking** — For blocking and async generated entity source, checks for a normalization call before `LazySet` and the absence of the direct-value form; this is a source-string check.  
🟢**AttributeValuesRemainInModelFormWhenNormalizationIsDisabled** — Checks a configured date property retains its model value on assignment while storage conversion produces a string, and checks generated data objects retain sample string/date values.  
🟢**RowVersionSettersApplyFrameworkNormalization** — For both generated flavors, checks generated row-version source contains normalization and storage mapping calls, and that model normalization truncates the sample timestamp to milliseconds.  
🟢**GeneratedRowVersionSetterNormalizesBeforeComparingAndChangingState** — For both flavors, uses constructed wrappers and a simulated transaction to check sub-millisecond differences do not change tracked state, while a one-millisecond difference does.  
🟢**KeyAndEnumStringSettersNormalizeBeforeAssignment** — For blocking and async generated source, checks key and required/optional enum setters call normalization before assignment; does not execute those generated setters.  

## `TestQueryPropertyMappings` — `Blueprint41.UnitTest/Tests/TestQueryPropertyMappings.cs`

🟢**PropertyPoliciesDoNotChangeTypeMappingsOrEachOthersGroups** — In both property declaration orders, checks distinct date property mappings preserve the global mapping, accept compatible query comparisons and reject two incompatible comparisons.  
🟢**PropertyOnlyCustomValuesAndCollectionParametersUsePropertyConversion** — Compiles URI equality, `IN` and `NOT IN` expressions and invokes parameter conversion via reflection; checks scalar and array values use the property's URI-to-string policy.  
🟢**NegatedStringMembershipUsesPropertyConversion** — Checks compiled `NOT IN` and, via reflection, conversion of two strings using the property's prefix policy.  
🟢**PropertyOnlyValuesWorkThroughQueryCompilationAndDisplay** — With a simulated current transaction, compiles a URI property comparison and checks the execution parameter and query displays contain the converted value.  
🟢**ComputedExpressionsDoNotInheritPropertyComparisonGroup** — Public query compilation confirms a computed date expression compared with a string raises a visible `QueryException`, despite the underlying property's string storage representation.  

## `TestSchemaCacheRecovery` — `Blueprint41.UnitTest/Tests/TestSchemaCacheRecovery.cs`

🔴~~**FailedReconciliationInvalidatesSchemaSnapshot** — Installs an artificially uninitialized schema snapshot, invokes reconciliation through reflection, and checks its failure clears the cache.~~  
🔴~~**FailedMemgraphReconciliationInvalidatesSchemaSnapshot** — Repeats that simulated failure with the Memgraph schema-info type and checks that it uses the shared reconciliation method and clears the cache.~~  
🔴~~**Neo4jKeyConstraintMetadataIdentifiesKeys** — Uses fabricated node-key and relationship-key metadata records to check key classification, entity type and field parsing.~~  
🔴~~**FailedConstraintRemovalInvalidatesSchemaSnapshot** — Invokes removal on an artificial snapshot, expects failure, then checks cache invalidation and unchanged in-memory key, nullability and index metadata. (this is already checked in tested RenamePreservesKeyDefinition)~~
- Review the schema reconciliation and snapshot-invalidation implementation when SchemaInfo is redesigned; avoid retaining test-driven duplicate schema concepts without a requirement.

## `TestTypeConversion` — `Blueprint41.UnitTest/Tests/TestTypeConversion.cs`

🟢**ExplicitRegistrationWorksForGenericRuntimeAndNullableConversions** — Checks a registered integer-to-Guid converter through generic, runtime-type and nullable APIs, including null.  
🟢**RegistrationAfterConversionIsRejected** — Checks that registering the same conversion after it has been used throws with the expected message.  
🟢**BuiltInStorageConversionsRemainAvailable** — Checks selected date/long, decimal/long and Guid/string values in both directions.  
🟢**EveryBuiltInConverterIsRegisteredForRuntimeLookup** — Reflects over built-in converter classes, expects more than 700 and checks runtime lookup returns each class for its declared types; the numeric threshold is an implementation-specific assertion.  
🟢**GeneratedListAndDictionaryConversionsRemainAvailable** — Checks a nullable date list converts to/from stored values and a nullable decimal dictionary round-trips via a string.  

The fixture's one-time setup only registers the custom int-to-Guid converter required by its tests; built-in round trips and null/duplicate registration rejection are covered by named tests above.

## `TestRefactorProperty` — `Blueprint41.UnitTest/Tests/Blocking/TestRefactorProperty.cs`

🟢**RenamePreservesKeyDefinition** — Runs a live model's property rename and checks the renamed model property remains the entity key, nullable and uniquely indexed. It checks in-memory metadata, not the database constraint directly.  

## `TestEntityDebugging` — `Blueprint41.UnitTest/Tests/TestEntityDebugging.cs`

🟢**GeneratedMappingsUseRegisteredStorageConversion** — Checks blocking and async generated source includes property conversion calls for Guid, numeric and URI mappings while a mapping is temporarily removed; also checks an ordinary string mapping stays direct.  
🟢**GeneratedMappingsDoNotElideSameTypeConversions** — Temporarily adds a string conversion through reflection and checks both generated flavors call the property conversion rather than writing the string directly.  
🟢**GeneratedRelationshipMappingsUsePropertyMetadata** — Checks both generated source flavors use relationship property metadata for example relationship values; it does not execute the generated code.  

## `TestUpgradeLock` — `Blueprint41.UnitTest/Tests/Blocking/TestUpgradeLock.cs`

🟢**UncertainCommitPoisonsUpgradeLockFrameworkOperations** — Reflectively marks a lock's outcome uncertain and checks acquire, renew and begin-progress calls reject it.  
🟢**ConversionProgressRejectsMissingReplayAndClearsAfterVersionCommit** — In a live database, simulates a failure after recorded conversion progress, rejects a replay omitting the operation, then checks a matching replay commits the version and clears progress.  
🟢**CommittedConversionProgressIsReconciledOnNextAcquisition** — In a live database, simulates failure and manually advances the version, then checks a later acquisition clears completed conversion progress.  
🟢**Neo4jLockCycleIsRecognizedAsRetryableConflict** — Reflectively checks classification of one Neo4j lock-cycle message versus one unrelated lock error; it does not create an actual lock cycle.  
🟢**NewVersionNodeDoesNotMarkFirstScriptCompleted** — Checks the live first execution creates one version record at `0.0.0`.  
🟢**InvalidVersionRecordStopsUpgrade** — For a missing patch and a duplicate version node, checks execution rejects the malformed live database state and leaves the model unexecuted.  
🟢**ConversionBatchCannotSeeUncommittedScriptData** — Uses two live sessions to check an inserted node is invisible before the first transaction commits and visible afterward; it does not perform an actual conversion.  
🟢**LockMarkerProgressDoesNotConflictWithScriptVersionCommit** — Uses two live sessions to check a marker update and an independent version update can both commit in the exercised sequence.  
🟢**ProgressUpdateConflictsWithOpenReadCommittedScriptTransaction** — Memgraph-only: checks the particular sequence of a separate version-node progress update followed by an open read-committed transaction's version write reports a conflict.  

## `TestTransactionRetryState` — `Blueprint41.UnitTest/Tests/TestTransactionRetryState.cs`

🔴~~**CommitDoesNotReplayLockConflictsDuringUpgrade** — For blocking and async simulated transactions, installs an ambient upgrade lock by reflection and checks the conflict is surfaced after one flush rather than retried.~~  
- Removed because the test fabricated private upgrade state and this fixture has no public way to induce a genuine commit lock conflict.
🔴~~**RollbackIsRejectedAfterAnUncertainUpgradeCommit** — For both transaction flavors, sets the uncertain-commit flag by reflection and checks rollback is rejected.~~  
- Removed as reflected-state coverage; live lost-acknowledgement recovery verifies the upgrade outcome is uncertain and rollback is disabled.
🔴~~**FurtherTransactionOperationsAreRejectedAfterAnUncertainUpgradeCommit** — For both flavors and a reflected uncertain state, checks commit, flush, transaction access, direct commit and retry are rejected.~~  
- Removed as a private-state operation matrix; live lost-acknowledgement recovery and upgrade-lock tests cover the observable fail-closed behavior.
🔴**UpgradeLockConflictsAreNotAutomaticallyRetried** — Checks representative exclusive/update-lock and unrelated error messages against the retry decision, with and without an active-upgrade flag.
- Remove as a standalone private-helper test; cover no-retry behavior in `CommitDoesNotReplayLockConflictsDuringUpgrade`.

## `TestDataModel` — `Blueprint41.UnitTest/Tests/Blocking/TestDataModel.cs`

48 distinct NUnit test methods were added since the baseline (two methods are parameterized; 50 test-case registrations). These descriptions report assertions, not product requirements or test execution results. Green means a candidate to keep as written; yellow entries have a proposed change on the following dash line; red entries are proposed removals, and struck-through red entries have already been removed.  
🟢**ModelOnlyExecutionSkipsDataScriptsAndBuildsSchemaInOrder** — Checks model-only execution skips an injected data script and preserves the declared entity inheritance.  
🔴~~**InternalDataScriptScopeResetsAfterFailure** — Invokes a marked script through reflection; checks the wrapped failure message and that `IsDataMigration` resets to false.~~  
🔴~~**InternalDataScriptIsSkippedDuringModelReconstruction** — Invokes reconstruction through reflection with a matching script predicate; checks no exception and `IsDataMigration` remains false. (Skip behavior covered by `ModelOnlyExecutionSkipsDataScriptsAndBuildsSchemaInOrder`.)~~  
🟢**AsyncUpgradeScriptsAreRejectedBeforeExecution** — Checks model and injected async scripts throw `NotSupportedException` with a “synchronous” message.  
🟢**IdempotentFrameworkOperationsHaveStableStackFrames** — Reflects marked framework methods; checks at least one exists and each has `NoInlining`.  
🔴~~**BatchedVersionCommitRejectsTransactionCallbackQueries** — Checks begin, before-commit and after-commit callbacks cannot issue the forbidden queries; each callback is counted once, no forbidden node is created, and patch is 2.~~  
- Upgrade event handlers currently run; disable them during script upgrades in a future change, as discussed.
🔴~~**BatchedFunctionalIdReconciliationRejectsTransactionCallbackQueries** — NEO4J only; checks infrastructure begin callbacks' transaction and session queries throw, at least one callback is observed, and no forbidden node is created.~~  
🟢**InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays** — A script failure leaves the committed labels with patch 1; replay leaves one correctly labeled node, commits patch 2, and creates no forbidden node.  
🔴**InjectedUnusedBatchedStorageConversionIsRejectedButReconstructsTheModel** — Checks an unused conversion is rejected with the expected message, patch remains 1, and reconstruction without execution does not throw.
- Remove the test; rejecting a registered but unused converter is an implementation restriction without an established requirement.
🔴~~**InjectedBatchedSkippedConversionIsRejectedButReconstructsTheModel** — Checks skipped conversion is rejected; before reconstruction, the property remains string, 105 non-null values remain, and patch is 1; reconstruction changes its system return type to `long`.~~  
- Review the batched `skipConversionLogic` rejection in `Property.Convert`; its necessity was not established.
🔴**InjectedBatchedRenameFailsBeforeDataChangesButReconstructsTheModel** — Checks unsupported rename is rejected with 105 original values and patch 1; provider-specific index assertion; reconstruction exposes `RenamedValue` instead of `Value`.
- Remove the unsupported-rename restriction test; cover rename only if its support or rejection is agreed as a product requirement.
🟢**InjectedBatchedConversionCallbackCannotIssueDatabaseStatements** — Checks the converter's query attempt is rejected; no forbidden node appears, 105 values remain, and patch is 1.  
🔴~~**BatchedSchemaWorkDoesNotAuthorizeTransactionCallbacks** — Checks a begin callback during batched schema work is rejected, at least one rejection is counted, and no forbidden node appears.~~  
🟢**InjectedAppliedBatchedScriptReconstructsModelWithoutDatabaseMutation** — After setting patch to 2, checks reconstruction applies the model rename while database values remain under the original property; MEMGRAPH branch checks an external index remains.  
🔴**InjectedBatchedUnindexedRenameFailsBeforeDatabaseChanges** — With `ChangeSchema = true`, checks unsupported rename rejection, `Value` remains unindexed/present, `RenamedValue` is absent, 105 values remain and patch is 1.
- Remove as a second unsupported-rename variant; it repeats the same unagreed restriction with index setup differences.
🟢**BatchedUniqueConversionRejectsCollisionsBeforeDroppingSchema** — A converter that maps distinct values to the same value fails visibly; the three original logical values and patch 1 remain unchanged.  
🔴**BatchedConversionRetriesPartiallyDroppedModeledSchema** — NEO4J only; interrupts after one of two constraints is removed, checks one remains and model metadata is still unique/non-nullable; after lock release/retry checks two constraints, three converted values, and patch 2.
- Remove for now; this is provider-specific partial-schema bookkeeping tied to the SchemaInfo/reconciliation implementation that is being reconsidered.
🔴**BatchedKeyConversionFailsClosedBeforePromotion** — Checks a colliding key conversion is rejected; NEO4J expects no staging fields, MEMGRAPH expects three, and both check original keys and patch 1.
- Remove the provider-dependent staging/rejection test; first decide whether key conversion is supported and specify the desired collision behavior.
🟢**BatchedTypeConversionMigratesAcrossCommittedPages** — Checks system return type is `Guid`, 105 converted values, no staging fields, patch 2, and cleared conversion progress.  
🟢**BatchedRelationshipConversionRecoversAndRestoresSchema** — On supported providers, converter interruption leaves patch 1; retry verifies all 105 final relationship values, the required index, and patch 2. Neo4j 4 is skipped rather than asserting its rejection as a product requirement.  
🟢**BatchedRelationshipUniqueConversionRejectsCollisionsBeforeDroppingSchema** — On providers supporting relationship uniqueness, a converter collision fails visibly while all 105 logical relationship values and patch 1 remain unchanged; unsupported providers skip the case.  
🔴~~**BatchedUniqueRelationshipConversionRejectsOutOfModelRelationshipsBeforeCopy** — Adds an out-of-model relationship. If uniqueness is unsupported, checks the test's unsupported-feature assumption, unchanged sample data, no staging and patch 1; otherwise checks the expected constraint-restoration error, no staging, retained constraint and patch 1.~~  
- Review the preemptive rejection of out-of-model relationships; their mere presence does not establish a constraint conflict.
🟢**BatchedUniqueConversionPreservesDistinctValuesAndRestoresSchema** — Verifies all three distinct converted values, patch 2, and that the restored unique constraint rejects a duplicate value.  
🟢**InjectedRepeatedBatchedConversionResumesSecondOperation** — Interrupts the second same-property conversion; retry verifies the nested converted value across 105 records and commits patch 2.  
🟢**InjectedBatchedConversionRecoversAfterVersionCommitFailureOrLostAcknowledgement** — Cases: `failBeforeCommit = true` and `false`. Injects a before-commit failure or after-commit lost acknowledgement, checks the resulting version and retained progress, then retries with zero converter calls and checks the expected nested prefix and cleared conversion version.
🟢**InjectedBatchedConversionRecoversAfterCommitAcknowledgementIsLost** — NEO4J or MEMGRAPH and .NET 10+; checks simulated acknowledgement-loss/uncertain-outcome messages, patch 2 and progress count 1, then retry with zero converter calls, expected nested prefix and cleared conversion version.  
🔴~~**InjectedBatchedConversionResumesAfterPartialPromotion** — Used a transaction begin handler to inject failure after staging, then checked recovery.~~  
- Removed because partial-promotion failure injection required transaction-event callbacks; no suitable public injection path exists, and no production hook was added solely for this test.
🟢**InjectedBatchedStorageConversionResumesAndCommitsVersion** — Converter interruption leaves patch 1; retry verifies all 105 converted values, the special nested value, and patch 2.  
🔴~~**ModelWideBatchedConversionRemovalRejectsUnsafeNodeKeyBeforeAnyConversion** — Ignores non-Neo4j-5+ providers; checks key-rejection, converter-call and staging assumptions.~~
- Remove the unagreed key-conversion prohibition; decide supported behavior separately and test actual converted values if this feature is required.
🔴~~**Neo4j4BatchedConversionRejectsUnindexedPropertiesBeforeCopy** — Ignores providers other than Neo4j 4; checks the current test's Neo4j 4 rejection assumption, zero converter calls, no staging, and patch 1.~~
- Remove this per-property provider restriction test; do not make current provider limitations a requirement without an explicit decision.
🔴~~**Neo4j4BatchedConversionRejectsIndexedPropertiesBeforeCopy** — Ignores providers other than Neo4j 4; checks the current test's Neo4j 4 rejection assumption, zero converter calls, no staging, unchanged indexed value, and patch 1.~~
- Remove as a duplicate Neo4j 4 property restriction; if Neo4j 4 batched scripts are explicitly unsupported, cover that once at script entry.
🟢**ModelWideBatchedConversionResumesRelationshipConversion** — Converter interruption during model-wide relationship conversion leaves patch 1; retry verifies decoded node collections/maps, all 104 decoded relationship values, the Memgraph index where applicable, and patch 2. Neo4j 4 is skipped.  
🟢**ModelWideBatchedConversionResumesAfterEarlierPropertyCompleted** — After interruption during a later property conversion, retry verifies decoded list/map values including empty and null collections, and commits patch 2.  
🔴~~**InjectedBatchedModelWideCollectionConversionResumesAfterInterruption** — Covered collection interruption/recovery with staging and converter-call assertions.~~  
- Removed as duplicate coverage; decoded list/map, empty, and null collection recovery is now included in `ModelWideBatchedConversionResumesAfterEarlierPropertyCompleted`.
🔴~~**ApplyLabelsCanBeReplayed** — Checks one node has child and base labels and no forbidden-query node exists. (Label replay covered by `InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays`; this test fabricates batched state.)~~  
🔴~~**InterruptedIdempotentBatchCommitsAndCanBeReplayed** — Checks injected failure, labels present and patch 1; retry leaves one labeled node and advances patch to 2. (Interruption and retry covered by `InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays`; this test fabricates batched state.)~~  
🟢**UpgradeScriptMarkerRulesAreEnforced** — Checks valid marker combinations do not throw; combined batched/data markers and either unversioned marker throw `InvalidOperationException` with expected message fragments.  
🟢**VersionedBatchedConversionIsDiscoveredAndCommits** — Checks reconstruction makes zero conversion calls, both sample values are prefixed, patch is 2 and conversion version is cleared.  
🟢**DynamicAndStaticLookupsUseConvertedKeysAndDynamicDeleteDoesNotChangeStaticData** — Checks converted static-key lookup, static-data count 1, no remaining dynamic node, and stored static key `stored:static`.  
🟢**StaticKeysRemainFindableAfterStorageAndTypeRefactors** — Cases: `upgrade = false` and `true`. Both check lookups by logical string/numeric keys; the upgrade case also checks stored values `stored:key` and `42L`.  
🟢**PropertyTypeConversionUsesCSharpAndRollsBackOnLaterPageFailure** — Checks converted date/string values, then an invalid number causes an expected error; earlier and failing `Number` values remain strings and patch is 1.  
🟢**LivePropertyStorageConversionMigratesExistingNodeData** — Checks existing and newly added node secrets are stored as `stored:value` and decode to `value`.  
🟢**FailedStorageMigrationRollsBackConvertedValuesAndVersion** — Checks injected failure leaves both secrets as `stored:value` and patch 1.  
🟢**FailedRefactorRollsBackRenamedValuesAndVersion** — Checks the failed rename leaves two nodes with `Secret` values, null `RenamedSecret`, and patch 1.  
🟢**LivePropertyStorageReplacementAndRemovalMigrateExistingData** — Checks replacement stores `replacement:value` and decodes to `value`, removed conversion stores raw `value`, and both properties have mandatory unique indexes.  
🔴~~**ReconciliationRestoresUniqueConstraintAndExistingIndex** — MEMGRAPH only; drops the constraint, checks the index, invokes reconciliation twice, and checks the unique constraint after each invocation.~~  
🟢**FailedLaterStorageMigrationPageRollsBackEarlierPages** — Checks the injected failure message identifies property/value; earlier and failing records retain `stored:` values and patch remains 1.  
🟢**LiveStorageMigrationPagesByRecordAndConvertsCollectionsAndRelationships** — Verifies decoded text, GUID list, and GUID-map values for all 205 source nodes and decoded scalar/list GUID values on the relationship.  

## Conversion and replay fixtures

The following fixtures originally contained 66 added NUnit test methods (75 test-case registrations after expanding parameterized methods). Descriptions report what these test bodies asserted; they do not establish broader guarantees or requirements. No tests were run for the original inventory.

### `TestStorageConversion.cs` — 42 methods / 48 cases

🟢**BuiltInStorageConversionsAreOptInAndUseV1Helper** — Public conversion APIs show DateTime/decimal/Guid conversion is unsupported by default and `UseV1Conversions` enables the documented millisecond, scaled-decimal, and brace-Guid representations.  
🟢**PropertyConversionResolvesCurrentUpgradePolicyAndNormalizesOptedInValues** — In a simulated model, asserts `GetStoredType()` is null initially, then equals `typeof(long?)` after model-wide DateTime conversion registration; checks assignment normalization truncates sub-millisecond ticks, then property-level DateTime-to-string registration changes the stored type and restores the original value on assignment; checks round-trip. The `long?` is the exact asserted stored type, not a claim about property nullability.  
🔴~~**PropertyConversionCacheIsPublishedOnlyAfterSuccessfulModelExecution** — Helper observes null conversion caches during simulated model execution; afterward, 32 parallel conversions succeed, cache identity remains stable, and the other property’s mapping is cached.~~  
🟢**PropertyConversionFailuresIncludePropertyValueAndOriginalException** — Asserts an invalid stored value throws `PersistenceException` containing property/value/context, with the value in `Data` and `FormatException` as inner exception.  
🟢**MigrationRejectsNullResultsAndReportsSourceProperty** — Null source remains null; a non-null source whose converter returns null raises a wrapped `PersistenceException` with property/value/context and `InvalidOperationException` inner exception.  
🟢**DynamicMappingReportsConversionFailuresWithPropertyContext** — Asserts dynamic entity assignment of an invalid value produces contextual `PersistenceException`, preserving the value and `FormatException`.  
🟢**DateTimeConverterUsesExistingMillisecondRepresentation** — Checks converter model/storage types and round-trip of the fixed millisecond value.  
🟢**DecimalConverterPreservesExistingScaleAndRounding** — Checks the exact scaled integer and rounded decimal output.  
🟢**GuidConverterPreservesBraceFormattedRepresentation** — Checks conversion to and from the brace-formatted Guid string.  
🟢**PairedConversionsAreProviderScopedAndHandleNullableCollections** — Registers DateTime conversion on one simulated provider; checks the other rejects it, nullable scalar/list/dictionary round-trips, repeat registration, and null registration rejection.  
🔴**RegisteredCollectionMappingsDoNotRequireDirectionalCollectionConverters** — Checks registered Guid conversion in nullable lists and dictionaries, their stored types/round-trips, and that nested lists remain unmapped.
- Remove as an implementation-shaped duplicate of the provider-scoped list/dictionary conversion tests; do not encode the current nested-list limitation unless specified.
🟢**CustomPairedConversionsAreProviderScopedAndRoundTripCollections** — Public registration/conversion APIs verify provider isolation, scalar/list/map round-trips, null entries, and invalid input rejection.  
🔴~~**ExistingEntityPropertiesCanMigrateToGuidStorageConversion(`Type propertyType`)** — Five cases: `Guid`, `Guid?`, `List<Guid?>`, `Dictionary<Guid,string>`, `Dictionary<string,Guid?>`. Each checks registration and a non-null stored type; scalar cases also assert brace-form output.~~  
🔴~~**RegistrationRejectsExistingRelationshipPropertiesButNotFrameworkTimestamps** — Despite the method name, the body does not assert that registration is rejected: it registers DateTime and decimal conversions and asserts decimal registration does not throw. It then checks the relationship property’s stored type and conversion/null behavior for row-version and framework relationship timestamps.~~  
🟢**NonTemporalRelationshipStartDateIsAnOrdinaryProperty** — Checks an unregistered Guid `StartDate` fails conversion, then succeeds as string-mapped after Guid registration.  
🔴~~**GenericConversionsUseTheSelectedProvidersCaches** — Checks simulated provider-specific int conversion and stored-type results (`int` versus `long`).~~  
🟢**ListElementsUseTheOwningProvidersScalarMapping** — Checks that only the provider with DateTime conversion handles nullable DateTime lists; also checks null and int-list conversions.  
🟢**DictionaryKeysUseTheOwningProvidersScalarMapping** — Checks only the Guid-enabled provider converts dictionary keys, matches directional conversion output, and round-trips.  
🟢**DictionaryEntriesUseTheOwningProvidersScalarMapping** — Checks provider-specific DateTime and decimal dictionary-entry conversion, nulls, and round-trips.  
🟢**DictionaryStorageRemainsCompatibleWithDirectionalConverters** — For four dictionaries with varied key/value types and nulls, compares storage output to directional conversion and checks round-trips.  
🔴~~**ReflectionMappingUsesTheSelectedProvider** — Creates reflected property details for two providers, sets each with a stored timestamp, and asserts both getters return that stored long.~~  
🔴~~**ReflectedPropertyUsesRegisteredMappingWithoutStaticTypeEntry** — Removes the DateTime static mapping after registration; asserts reflected set converts stored milliseconds to DateTime and get returns milliseconds.~~  
🟢**ReflectedPropertyUsesPropertyOnlyStorageConversion** — Checks property-only DateTime-to-string mapping through reflected set/get, while the provider has no DateTime model-wide stored type.  
🔴~~**ReflectedPropertyDetailsAreSharedOnlyWithinEachGeneratedDataType** — Asserts sync Person instances share details, async Person and sync City do not; checks omitted fields and representative property values, including timestamp storage.~~  
🟢**GeneratedEntityMappingUsesItsModelsProvider(`bool asyncFlavor`)** — Two sync/async cases; checks generated data maps DateTime milliseconds to storage, including after clearing provider DateTime caches.  
🔴~~**GeneratedOgmKeysUseStorageRepresentationOnlyAtTheBoundary(`bool asyncFlavor`)** — Two sync/async cases; checks inner data keeps a brace-Guid string while wrapper key is Guid; async case also checks `SetKey` round-trip.~~  
🟢**DynamicRowVersionUsesFrameworkTimestampConversion** — In a simulated model with cleared caches, checks dynamic row version is DateTime while retrieved data retains stored milliseconds.  
🔴~~**DynamicStaticDataKeyUsesItsModelsProvider** — Checks normal key retrieval, then corrupts the provider cache and asserts a `PersistenceException` with `InvalidCastException` inner exception.~~  
🟢**TypedQueryResultsUseTheirModelsProvider** — Checks registered DateTime conversion works for one model’s result field, the other provider throws `NotSupportedException`, and both inspected caches remain null.  
🟢**RowVersionQueryResultsUseFrameworkTimestampConversion** — Checks framework row-version result conversion from milliseconds and null propagation.  
🟢**QueryParametersRetainTheirStoredValuesForExecutionAndDisplay** — Checks execution parameters retain long/null values and query display substitutes constants while leaving missing parameters intact.  
🟢**PropertyStorageConversionsOverrideModelDefaultsForEntityAndRelationshipProperties** — Competing model-wide and property-level DateTime conversions verify entity/relationship override precedence and round-trips, while unconfigured values retain identity behavior.  
🟢**QueryTypeMappingsUsePropertyStorageTypesForCustomClrTypes** — Checks Uri has no static mapping, property stored type is string, and its query conversion group matches string.  
🟢**PropertyStorageConversionDoesNotOverrideDefaultQueryMapping** — Checks a DateTime property stores as string while default query mapping remains long.  
🟢**PropertyRefactorStorageConversionSupportsNewAndExistingProperties** — Checks registration/re-registration on new and existing properties, rejects row-version and mismatched converters, and verifies the configured conversion remains after the mismatch error.  
🟢**StorageConversionsCanBeRemovedFromPropertiesAndNativeModelTypes** — Checks property and model-wide string conversion removal restores identity conversion; unsupported Guid removal is wrapped with `NotSupportedException`.  
🟢**CustomModelWideConversionsCanBeRegisteredInUpgradeScripts** — In a simulated upgrade script, checks provider-local Uri mapping, conversion, list round-trip, and query mapping.  
🟢**UpgradeScriptRegistrationEnforcesOrderingAndModelIsolation** — Checks registration outside scripts fails; inside scripts it is provider-local and repeatable, affects an existing property, and is rejected during data migration.  
🟢**SameTypeCustomConversionAppliesToQueryParametersAndStoredValues** — Public query compilation verifies scalar/list parameter conversion, reassignment, and display; public stored-value conversion verifies scalar/list decoding and conflicting conversion policies fail visibly.  
🟢**FrameworkTimestampQueryParametersUseFixedRepresentation** — Public query compilation verifies timestamp scalar/list parameter encoding, reassignment, and null handling without fabricated transaction state.  
🟢**FrameworkTimestampQueryResultsDecodeFixedRepresentation** — Public row-version property conversion decodes the fixed millisecond representation and propagates null.  
🟢**NonGenericContractConvertsValuesAndPropagatesNull** — The non-generic converter API converts values, propagates null inputs, rejects incompatible types, and rejects null outputs for non-null values in both directions.  
🟢**StorageConversionsPropagateNullInputsAndRejectNullOutputsForValues** — The generic converter contract propagates null inputs and rejects null outputs for non-null model or stored values in both directions.  

### `TestConverterReplayIdentity.cs` — 9 methods / 9 cases

These tests inspect the current identity and fingerprint mechanism rather than proving interrupted conversions resume correctly. Prefer a feature-level interruption and retry test, including multiple conversions. The current script fingerprint includes a module version ID; tying replay to assembly version metadata is not desired.

🔴~~**OptInTracksConfigurationAndRejectsBlankOrUnregisteredInstances** — Checks identity follows the registered converter’s version; unregistered, blank, and null identities are null; conversion still returns the expected value.~~
🔴~~**NullableWrappersUseActualRegisteredDependencyAndTrackItsIdentity** — Checks nullable wrapper identity tracks its registered converter and differs for one-sided wrappers; null dependency identity yields null; checks nullable conversion and null propagation.~~
🔴~~**GeneratedConversionsAndUnknownDependenciesFailClosed** — Checks generated, unknown, built-in int/string, collection, and operator conversions have null replay identity; verifies representative conversions still work.~~
🔴~~**StorageIdentityIsExplicitAndIncludesConverterType** — Checks default storage identity is null, configured identity changes with version and rejects blank version, and selected built-in identities are present or absent as asserted.~~
🔴~~**BatchedScriptBodyFingerprintIncludesExceptionHandlingMetadata** — Checks plain/catch/filter/finally method metadata and fingerprints; repeated fingerprint is stable and each exception-handling variant differs from plain.~~
🔴~~**BatchedScriptFingerprintTracksExecutionModeAndSignature** — Checks schema versus batched, data-migration, and changed method signature produce different fingerprints (schema and batched retain the same version).~~
- Remove the module version ID from `PersistenceProvider.GetConversionScriptIdentity` in a separate replay-design change; rebuilding can invalidate interrupted progress.
🔴~~**BatchedMigrationSignatureTracksCollectionPolicyAndRejectsMissingIdentity** — Helper checks stable collection signature, changed converter version changes it, and missing identity throws `NotSupportedException`.~~
- Review whether requiring explicit stable converter identities is necessary for batched replay; current code rejects conversions without them.
🔴~~**BatchedMigrationSignatureTracksSchemaAndAffectedLabels** — Helper checks signature changes with child entity/schema state and provider uniqueness feature, and returns to the prior signature when the child is un-abstracted.~~
🔴~~**SupportedBuiltInsAndNullableWrappersHaveStableIdentities** — Checks decimal-to-long and Guid-to-string identities, nullable wrapper inclusion of scalar identity, and null DateTime identities.~~

### `TestConversionReplayState.cs` — 9 methods / 12 cases

🔴~~**ReplayUsesStableVersionAndSequenceAndRejectsChangedScriptAndReordering** — Checks stable hashing for the same version/sequence, different hash for another sequence, and rejection of changed script identity, reordered operation, and missing prior operation.~~
🔴~~**InterruptedReplayRetainsUncommittedProgress(`string phase`)** — Three cases (`Phase1`, `Phase2`, `Done`); progress is empty before version commit; incomplete phases reject committed-progress lookup, while `Done` yields eight fields.~~
🔴~~**CommitCleanupRequiresValidCompleteManifestAndReplayCount** — Checks valid script/manifest and replay count, rejects changed version/fingerprint, missing manifest, wrong/zero count, incomplete progress, partial version fields, and missing conversion count.~~
🔴~~**BatchedScriptWithoutConversionsRetainsIdentityUntilCommit** — Checks zero-operation manifest validation, changed fingerprint rejection, empty pre-commit progress, and four committed fields afterward.~~
🔴~~**UnsupportedOrMissingProgressFormatFailsClosed** — Checks missing format raises an error mentioning deletion/recreation; unsupported `v2` rejects replay.~~
🔴~~**PhaseTransitionsAreMonotonicAndReplayable** — Allows forward or same-phase transitions; rejects skipping `Phase2` and moving backward from `Done`.~~
🔴~~**Neo4jIndexOwnershipUsesOwningConstraint(`string? owner`)** — Two cases (null and `"constraint_name"`); constructs Neo4j index metadata and asserts reflected owner value.~~
🔴~~**ConversionAuthorizationDoesNotAuthorizeLaterStatements** — Checks ordinary statements remain blocked; idempotent statement outcome depends on whether the mock provider URI is null; ordinary statement is blocked again afterward.~~
🔴~~**BatchedConversionFailsClosedWithoutAnAmbientTransaction** — Simulated model checks script identity changes with body, migration/copy methods lack the idempotent marker, and migration rejects without ambient lock/transaction; callback remains uncalled, including for a wrapped converter. Error is provider-dependent for Neo4j versions below 5.~~

### `TestConversionBoundaryLive.cs` — 2 methods / 2 cases

🔴~~**SimulatedBatchesRejectCallbacksAndReplayCopyPromotionAndCollisionChecks** — Runs against a live database. Simulated copy phase rejects callback queries, interrupts after partial copy, then replay converts remaining rows without repeating completed work; repeated copy/promotion is checked, including one manually promoted row. Asserts temporary-property cleanup, three converted rows, one untouched null row, and no forbidden writes.~~  
🔴~~**LabelBatchDoesNotAuthorizeTransactionEventQueries** — Runs against a live database. A replayable label operation adds the parent label; begin and before-commit event handlers’ queries are rejected, and no forbidden node is created.~~  

### `TestConversionProgressRecoveryLive.cs` — 1 method / 1 case

🟢**OperationProgressSurvivesLockReacquisition** — Live recovery test; skips unless `BLUEPRINT41_RUN_LIVE_RECOVERY_TESTS=1` and skips if upgrade metadata already exists. Acquires a lock, records `Phase2` progress, releases/reacquires, then asserts progress is not new and remains `Phase2`; includes lock cleanup.

### `TestConversionManifestFields.cs` — 2 methods / 2 cases

🔴~~**UnknownOperationFieldIsRejectedByCurrentManifest** — Checks empty pre-commit progress, eight committed manifest fields, valid replay manifest, and rejection of an unknown operation field.~~
- Review whether rejecting unrecognized progress fields is necessary; the current manifest validation treats extra fields as an error.
🔴~~**FieldForUnknownOperationIsRejected** — Adds a `Done` phase field for an operation absent from the declared count and asserts committed-progress lookup throws `InvalidOperationException`.~~

### `TestConversionSchemaRecoveryLive.cs` — 1 method / 1 case

🔴~~**FailedReconciliationReloadsSnapshotAfterEarlierIndexCreation** — Live Neo4j 5+ test; lower versions are skipped. Duplicate values make unique-constraint reconciliation fail after index creation; asserts the reloaded schema snapshot is a different object and contains the created index. Cleans up schema and nodes.~~  

### Empty requested files — 0 methods / 0 cases each

🔴~~`TestAdoptedConversionIndexLive.cs` — empty.~~  
🔴~~`TestConversionSchemaIntent.cs` — empty.~~  
🔴~~`TestConversionSchemaIntentLive.cs` — empty.~~  
🔴~~`TestMemgraphConversionSchemaIntent.cs` — empty.~~  
🔴~~`TestMemgraphConversionSchemaRecoveryLive.cs` — empty.~~  
