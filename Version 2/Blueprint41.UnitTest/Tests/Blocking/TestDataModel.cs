using Blueprint41.Dynamic;
using Blueprint41.Refactoring;
using Blueprint41.UnitTest.DataStore;
using Blueprint41.UnitTest.Helper;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Blueprint41.Blocking;
using Blueprint41.Core;

namespace Blueprint41.UnitTest.Tests.Blocking
{
    [TestFixture]
    internal class TestDataModel : TestBase
    {
        private class BatchedMarkerModel : DatastoreModelEx<BatchedMarkerModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Version(0, 0, 0)]
            public void CreateModel() => Entities.New("PublicBatched").AddProperty("Value", typeof(string), true, IndexType.Indexed);
            [Version(0, 0, 1), DataMigration]
            public void CreateData() => Transaction.Run("CREATE (:PublicBatched {Value:'one'}), (:PublicBatched {Value:'two'})").Consume();
            [Version(0, 0, 2), Batched]
            public void Script() => Entities["PublicBatched"].Properties["Value"].Refactor.RegisterStorageConversion(new ReplayableStringConversion());
        }

        private class DataMarkerModel : DatastoreModelEx<DataMarkerModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Version(0, 0, 0), DataMigration]
            public void Script()
            {
                Assert.That(IsDataMigration, Is.True);
                Assert.Throws<InvalidOperationException>(() => Entities.New("Forbidden"));
                throw new Exception("Marked script must not execute.");
            }
        }

        private class OrderedDataModel : DatastoreModelEx<OrderedDataModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Version(0, 0, 0)]
            public void Before() => Entities.New("Before");
            [Version(0, 0, 1), DataMigration]
            public void Data() => throw new AssertionException("Data script ran without a database.");
            [Version(0, 0, 2)]
            public void After() => Entities.New("After", Entities["Before"]);
        }

        private class ConflictingMarkersModel : DatastoreModelEx<ConflictingMarkersModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Version(0, 0, 0), Batched, DataMigration]
            public void Script() { }
        }

        private class UnversionedMarkerModel : DatastoreModelEx<UnversionedMarkerModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Batched]
            public void Script() { }
        }

        private class AsyncScriptModel : DatastoreModelEx<AsyncScriptModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Version(0, 0, 0), DataMigration]
            public async void Script() => await System.Threading.Tasks.Task.Yield();
        }

        private class UnversionedDataMarkerModel : DatastoreModelEx<UnversionedDataMarkerModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [DataMigration]
            public void Script() { }
        }

        public static async void AsyncInjectedScript(DatastoreModel model) => await System.Threading.Tasks.Task.Yield();

        [DataMigration]
        public static void InjectedDataScript(DatastoreModel model) => throw new AssertionException("Injected data script ran without a database.");

        [Test]
        public void ModelOnlyExecutionSkipsDataScriptsAndBuildsSchemaInOrder()
        {
            var model = new OrderedDataModel();
            ((IDatastoreUnitTesting)model).Execute(false, typeof(TestDataModel).GetMethod(nameof(InjectedDataScript)));
            Assert.That(model.Entities["After"].Inherits, Is.SameAs(model.Entities["Before"]));
        }

        [Test]
        public void InternalDataScriptScopeResetsAfterFailure()
        {
            var model = new DataMarkerModel();
            var scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", System.Reflection.BindingFlags.NonPublic)!;
            object script = Activator.CreateInstance(scriptType, new object[] { new Action(model.Script), 0L, 0L, 0L, "Script" })!;
            var run = typeof(DatastoreModel).GetMethod("RunScriptChecked", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

            var failure = Assert.Throws<System.Reflection.TargetInvocationException>(() => run.Invoke(model, new[] { script }));
            Assert.That(failure!.InnerException!.Message, Does.Contain("Marked script must not execute"));
            Assert.That(model.IsDataMigration, Is.False);
            Assert.DoesNotThrow(() => model.Entities.New("Allowed"));
        }

        [Test]
        public void InternalDataScriptIsSkippedDuringModelReconstruction()
        {
            var model = new DataMarkerModel();
            var scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", System.Reflection.BindingFlags.NonPublic)!;
            object script = Activator.CreateInstance(scriptType, new object[] { new Action(model.Script), 0L, 0L, 0L, "Script" })!;
            var scripts = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(scriptType))!;
            scripts.Add(script);
            Type predicateType = typeof(Predicate<>).MakeGenericType(scriptType);
            var parameter = System.Linq.Expressions.Expression.Parameter(scriptType);
            Delegate predicate = System.Linq.Expressions.Expression.Lambda(predicateType, System.Linq.Expressions.Expression.Constant(true), parameter).Compile();
            var execute = typeof(DatastoreModel).GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Single(method => method.Name == "Execute" && method.GetParameters().Length == 5);

            Assert.DoesNotThrow(() => execute.Invoke(model, new object?[] { false, null, predicate, false, scripts }));
            Assert.That(model.IsDataMigration, Is.False);
        }

        [Test]
        public void AsyncUpgradeScriptsAreRejectedBeforeExecution()
        {
            Assert.That(Assert.Throws<NotSupportedException>(() => new AsyncScriptModel().Execute(false))!.Message, Does.Contain("synchronous"));
            var model = new DatastoreEntityRefactorConstraints();
            Assert.That(Assert.Throws<NotSupportedException>(() => ((IDatastoreUnitTesting)model).Execute(false, typeof(TestDataModel).GetMethod(nameof(AsyncInjectedScript))))!.Message, Does.Contain("synchronous"));
        }

        [Test]
        public void IdempotentFrameworkOperationsHaveStableStackFrames()
        {
            var assembly = typeof(DatastoreModel).Assembly;
            var marker = assembly.GetType("Blueprint41.IdempotentAttribute", throwOnError: true)!;
            var marked = assembly.GetTypes()
                .SelectMany(type => type.GetMethods(System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static))
                .Where(method => method.IsDefined(marker, false)).ToArray();
            Assert.That(marked, Is.Not.Empty);
            foreach (var method in marked)
                Assert.That(method.GetMethodImplementationFlags().HasFlag(System.Reflection.MethodImplAttributes.NoInlining), Is.True, method.ToString());
        }

        private class BatchedInjectionModel : DatastoreModelEx<BatchedInjectionModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("InjectedReplayBase").Abstract();
                Entities.New("InjectedReplayChild", Entities["InjectedReplayBase"])
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData() => Transaction.Run("CREATE (:InjectedReplayChild {Uid: 'one'})").Consume();
        }

        private static bool failInjectedBatch;
        private static bool watchInjectedVersionCommit;
        private static bool injectedVersionCommitReady;
        private static DatastoreModel? crossModel;

#if MEMGRAPH
        private static bool HasExternalBatchedIndex(Blueprint41.Persistence.DriverSession session) => session.Run("SHOW INDEX INFO").ToList().Any(row =>
        {
            if (row["label"]?.As<string>() != "BatchedExternalIndex" || row["index type"]?.As<string>() != "label+property") return false;
            object value = row["property"];
            string[] properties = value is string text ? new[] { text } : value.As<List<object>>().Cast<string>().ToArray();
            return properties.Length == 1 && properties[0] == "Other";
        });
#endif

        [Batched]
        public static void InjectedBatchedScript(DatastoreModel model)
        {
            Assert.That(TransactionBase.Current, Is.Null);
            using (model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                Assert.That(Assert.Throws<InvalidOperationException>(() => Session.Run("CREATE (:ForbiddenInjectedBatch)").Consume())!.Message, Does.Contain("idempotent"));
            model.Entities["InjectedReplayChild"].Refactor.ApplyLabels();
            if (failInjectedBatch)
                throw new InvalidOperationException("Failure after injected batch");
            model.Entities["InjectedReplayChild"].Refactor.ApplyLabels();
        }

        [Batched]
        public static void DifferentInjectedBatchedScript(DatastoreModel model) => throw new InvalidOperationException("Changed script must not execute.");

        [Batched]
        public static void InjectedCrossModelMutationScript(DatastoreModel model)
        {
            Assert.That(Assert.Throws<InvalidOperationException>(() => crossModel!.Execute(true))!.Message, Does.Contain("cannot execute another model"));
            using (crossModel!.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                Assert.That(Assert.Throws<InvalidOperationException>(() => Session.Run("CREATE (:ForbiddenCrossModelStatement)").Consume())!.Message, Does.Contain("against another model"));
            var asyncSession = crossModel.PersistenceProvider.NewAsyncSession(ReadWriteMode.ReadWrite);
            try
            {
                Assert.That(Assert.ThrowsAsync<InvalidOperationException>(async () => await Blueprint41.Async.AsyncSession.RunAsync("CREATE (:ForbiddenCrossModelStatement)"))!.Message, Does.Contain("against another model"));
            }
            finally
            {
                asyncSession.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            var asyncTransaction = crossModel.PersistenceProvider.NewAsyncTransaction(ReadWriteMode.ReadWrite);
            try
            {
                Assert.That(Assert.ThrowsAsync<InvalidOperationException>(async () => await Blueprint41.Async.AsyncTransaction.RunAsync("CREATE (:ForbiddenCrossModelStatement)"))!.Message, Does.Contain("against another model"));
            }
            finally
            {
                asyncTransaction.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            crossModel.Entities.New("ForbiddenCrossModelMutation");
        }

        [Test]
        public void InjectedBatchedScriptCannotMutateAnotherModel()
        {
            crossModel = Connect<BatchedInjectionModel>();
            var model = Connect<BatchedConversionInjectionModel>(teardown: false);
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedCrossModelMutationScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            try
            {
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.Message, Does.Contain("cannot modify another model"));
                Assert.That(crossModel!.Entities.Any(entity => entity.Name == "ForbiddenCrossModelMutation"), Is.False);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            }
            finally
            {
                crossModel = null;
            }
        }

        [Test]
        public void BatchedVersionCommitRejectsTransactionCallbackQueries()
        {
            var model = Connect<BatchedInjectionModel>();
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedBatchedScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var activeScript = typeof(DatastoreModel).GetProperty("IsRunningUpgradeScript", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var batched = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            int versionBeginCallbacks = 0;
            int versionCommitCallbacks = 0;
            int versionAfterCommitCallbacks = 0;
            Action<Transaction, Blueprint41.Events.TransactionEventArgs> onBegin = (transaction, _) =>
            {
                if ((bool)activeScript.GetValue(model)! || !(bool)batched.GetValue(model)!)
                    return;
                Assert.That(Assert.Throws<InvalidOperationException>(() => Transaction.Run("CREATE (:ForbiddenVersionCallback)").Consume())!.Message, Does.Contain("idempotent"));
                versionBeginCallbacks++;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.OnBeforeCommit += (__, ___) =>
                {
                    Assert.That(Assert.Throws<InvalidOperationException>(() => Transaction.Run("CREATE (:ForbiddenVersionCallback)").Consume())!.Message, Does.Contain("idempotent"));
                    versionCommitCallbacks++;
                };
                transaction.RequireMatchingAfterCommitHandlers = false;
                transaction.OnAfterCommit += __ =>
                {
                    using (model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                        Assert.That(Assert.Throws<InvalidOperationException>(() => Session.Run("CREATE (:ForbiddenVersionCallback)").Consume())!.Message, Does.Contain("idempotent"));
                    versionAfterCommitCallbacks++;
                };
            };
            try
            {
                failInjectedBatch = false;
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                execute.Invoke(model, new object?[] { true, method });
                Assert.That(versionBeginCallbacks, Is.EqualTo(1));
                Assert.That(versionCommitCallbacks, Is.EqualTo(1));
                Assert.That(versionAfterCommitCallbacks, Is.EqualTo(1));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:ForbiddenVersionCallback) RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
            }
        }

#if NEO4J
        [Test]
        public void BatchedFunctionalIdReconciliationRejectsTransactionCallbackQueries()
        {
            var model = Connect<BatchedInjectionModel>();
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedBatchedScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var infrastructure = typeof(DatastoreModel).GetProperty("IsRunningBatchedInfrastructure", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            int rejected = 0;
            Action<Transaction, Blueprint41.Events.TransactionEventArgs> onBegin = (_, __) =>
            {
                if (!(bool)infrastructure.GetValue(model)!)
                    return;
                Assert.That(Assert.Throws<InvalidOperationException>(() => Transaction.Run("CREATE (:ForbiddenInfrastructureCallback)").Consume())!.Message, Does.Contain("idempotent"));
                using (model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                    Assert.That(Assert.Throws<InvalidOperationException>(() => Session.Run("CREATE (:ForbiddenInfrastructureCallback)").Consume())!.Message, Does.Contain("idempotent"));
                rejected++;
            };
            try
            {
                failInjectedBatch = false;
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                execute.Invoke(model, new object?[] { true, method });
                Assert.That(rejected, Is.GreaterThan(0));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                    Assert.That(session.Run("MATCH (n:ForbiddenInfrastructureCallback) RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
            }
        }
#endif

        [Test]
        public void InjectedBatchedScriptCommitsBatchesBeforeVersionAndReplays()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedBatchedScript));
            failInjectedBatch = true;
            try
            {
                var model = Connect<BatchedInjectionModel>();
                var error = Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)model).Execute(true, method));
                Assert.That(error!.ToString(), Does.Contain("Failure after injected batch"));
                string signatureKey;
                string savedSignature;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedReplayChild:InjectedReplayBase) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    var progress = session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionVersion AS version, n.conversionFingerprint AS fingerprint, n.conversionCount AS count").First();
                    Assert.That(progress["version"].As<string>(), Is.EqualTo("0.0.2"));
                    Assert.That(progress["fingerprint"].As<string>(), Does.Contain(nameof(InjectedBatchedScript)));
                    Assert.That(progress["count"].As<long>(), Is.EqualTo(1));
                    var properties = session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN properties(n) AS properties").First()["properties"].As<Dictionary<string, object>>();
                    signatureKey = properties.Keys.Single(key => key.StartsWith("conversion_", StringComparison.Ordinal) && key.EndsWith("_signature", StringComparison.Ordinal));
                    savedSignature = properties[signatureKey].As<string>();
                    Assert.That(savedSignature, Does.Contain("InjectedReplayChild").And.Contain("InjectedReplayBase"));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
#if MEMGRAPH
                    session.Run("CREATE INDEX ON :BatchedExternalIndex(Other)").Consume();
                    Assert.That(HasExternalBatchedIndex(session), Is.True, "Index must exist before replay.");
#endif
                }
                var changed = Connect<BatchedInjectionModel>(teardown: false);
                var changedMethod = typeof(TestDataModel).GetMethod(nameof(DifferentInjectedBatchedScript));
                var changedError = Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)changed).Execute(true, changedMethod));
                Assert.That(changedError!.Message, Does.Contain("fingerprint"));
                using (var session = changed.PersistenceProvider.Driver.Session(config =>
                {
                    if (changed.PersistenceProvider.Database is not null)
                        config.WithDatabase(changed.PersistenceProvider.Database);
                }))
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n." + signatureKey + " = $signature, n.owner = null, n.expiresAt = null", new Dictionary<string, object?> { ["signature"] = "changed-label-operation" }).Consume();
                var changedOperation = Connect<BatchedInjectionModel>(teardown: false);
                var operationError = Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)changedOperation).Execute(true, method));
                Assert.That(operationError!.ToString(), Does.Contain("signature"));
                using (var session = changedOperation.PersistenceProvider.Driver.Session(config =>
                {
                    if (changedOperation.PersistenceProvider.Database is not null)
                        config.WithDatabase(changedOperation.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n." + signatureKey + " = $signature, n.owner = null, n.expiresAt = null", new Dictionary<string, object?> { ["signature"] = savedSignature }).Consume();
                }
                failInjectedBatch = false;
                var retry = Connect<BatchedInjectionModel>(teardown: false);
                try
                {
                    ((IDatastoreUnitTesting)retry).Execute(true, method);
                    using (var session = retry.PersistenceProvider.Driver.Session(config =>
                    {
                        if (retry.PersistenceProvider.Database is not null)
                            config.WithDatabase(retry.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH (n:InjectedReplayChild:InjectedReplayBase) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                        Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionVersion AS version").First()["version"], Is.Null);
                        Assert.That(session.Run("MATCH (n:ForbiddenInjectedBatch) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
#if MEMGRAPH
                        Assert.That(HasExternalBatchedIndex(session), Is.False);
                        Assert.That(session.Run("SHOW CONSTRAINT INFO").ToList().Any(row =>
                            row["label"].As<string>() == "BP41DbUpgradeLock" && row["constraint type"].As<string>() == "unique" &&
                            row["properties"].As<List<object>>().Cast<string>().SequenceEqual(new[] { "key" })), Is.True);
#endif
                    }
                }
                finally
                {
#if MEMGRAPH
                    using (var session = model.PersistenceProvider.Driver.Session(config =>
                    {
                        if (model.PersistenceProvider.Database is not null)
                            config.WithDatabase(model.PersistenceProvider.Database);
                    }))
                    {
                        if (HasExternalBatchedIndex(session))
                            session.Run("DROP INDEX ON :BatchedExternalIndex(Other)").Consume();
                    }
#endif
                }
            }
            finally
            {
                failInjectedBatch = false;
            }
        }

        private class BatchedConversionInjectionModel : DatastoreModelEx<BatchedConversionInjectionModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static bool ChangeSchema;
            public static bool IncludeGuidRelationship;
            public static bool IncludeIndexedGuidProperty;
            public static bool IncludeStringConversion;

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Refactor.RegisterStorageConversion(new Blueprint41.TypeConversion.GuidToStringStorageConversion());
                if (IncludeStringConversion)
                    Refactor.RegisterStorageConversion(new ReplayableStringConversion());
                Entity conversionEntity = Entities.New("InjectedConversion")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                    .AddProperty("Value", typeof(string), true, ChangeSchema ? IndexType.None : IndexType.Indexed)
                    .AddProperty("Guids", typeof(List<Guid>))
                    .AddProperty("GuidMap", typeof(Dictionary<string, Guid?>));
                if (IncludeIndexedGuidProperty)
                    conversionEntity.AddProperty("GuidValue", typeof(Guid), true, IndexType.Indexed);
                if (IncludeGuidRelationship)
                    Relations.New(Entities["InjectedConversion"], Entities["InjectedConversion"], "INJECTED_GUID", "INJECTED_GUID")
                        .SetOutProperty("Related", PropertyType.Collection).AddProperty("Guid", typeof(Guid), true, DatastoreTechnology == GDMS.Memgraph ? IndexType.Indexed : IndexType.None).AddProperty("Name", typeof(string));
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData()
            {
                const string guid = "{c5d601e0-8312-4aa3-9c44-c804720a950b}";
                string guidProperty = IncludeIndexedGuidProperty ? ", GuidValue: $guid" : string.Empty;
                Transaction.Run("UNWIND range(1,105) AS i CREATE (:InjectedConversion {Uid: toString(i), Value: CASE WHEN i = 2 THEN 'stored:1' ELSE toString(i) END, Guids: [$guid], GuidMap: $map" + guidProperty + "})",
                    new Dictionary<string, object?> { ["guid"] = guid, ["map"] = "{\"value\":\"" + guid + "\",\"missing\":null}" }).Consume();
                Transaction.Run("CREATE (:InjectedConversion {Uid: 'empty', Guids: [], GuidMap: '{}'}), (:InjectedConversion {Uid: 'null'})").Consume();
                if (IncludeGuidRelationship)
                    Transaction.Run("UNWIND range(1,104) AS i MATCH (a:InjectedConversion {Uid: toString(i)}), (b:InjectedConversion {Uid: toString(i + 1)}) CREATE (a)-[:INJECTED_GUID {Guid: $guid, Name: 'relationship'}]->(b)",
                        new Dictionary<string, object?> { ["guid"] = guid }).Consume();
            }

            public void RegisterReplayableGuidConversion() => Refactor.RegisterStorageConversion(new LiveGuidStorageConversion());
            public void RegisterUnusedDecimalConversion() => Refactor.RegisterStorageConversion(new Blueprint41.TypeConversion.DecimalToLongStorageConversion());
            public void RemoveReplayableStringConversion() => Refactor.RemoveStorageConversion(typeof(string));
        }

        private class ReplayableStringConversion : StorageConversion<string, string>
        {
            private readonly string prefix;
            public ReplayableStringConversion(string prefix = "stored:") => this.prefix = prefix;
            public static bool Interrupt;
            public static int InterruptAt = 101;
            public static int Calls;
            public static bool AttemptStatement;
            public static string Version = "injected-prefix-v1";
            public override string ReplayIdentity => Version + "|" + prefix;
            public override string ToStorage(string value)
            {
                if (++Calls == InterruptAt && Interrupt)
                    throw new InvalidOperationException("interrupt conversion");
                if (AttemptStatement)
                    Transaction.Run("CREATE (:ForbiddenConverterStatement)").Consume();
                return prefix + value;
            }
            public override string FromStorage(string value) => value.Substring(prefix.Length);
        }

        private class BatchedUniqueConversionModel : DatastoreModelEx<BatchedUniqueConversionModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("BatchedUniqueConversion")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                    .AddProperty("Value", typeof(string), false, IndexType.Unique);
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData() => Transaction.Run("CREATE (:BatchedUniqueConversion {Uid:'one', Value:'one'}), (:BatchedUniqueConversion {Uid:'two', Value:'two'}), (:BatchedUniqueConversion {Uid:'three', Value:'three'})").Consume();
        }

        private class BatchedTypeConversionModel : DatastoreModelEx<BatchedTypeConversionModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Refactor.RegisterStorageConversion(new Blueprint41.TypeConversion.GuidToStringStorageConversion());
                Entities.New("BatchedTypeConversion")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                    .AddProperty("Value", typeof(string));
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData() => Transaction.Run("UNWIND range(1,105) AS i CREATE (:BatchedTypeConversion {Uid: toString(i), Value: '{C5D601E0-8312-4AA3-9C44-C804720A950B}'})").Consume();
        }

        private class BatchedRelationshipConversionModel : DatastoreModelEx<BatchedRelationshipConversionModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static bool UseUniqueRelationshipIndex;
            public static bool IncludeOutOfModelRelationship;

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                var node = Entities.New("BatchedRelationshipNode").AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Relations.New(node, node, "BatchedRelationship", "BATCHED_RELATIONSHIP")
                    .SetOutProperty("Related", PropertyType.Collection)
                    .AddProperty("Value", typeof(string), true, UseUniqueRelationshipIndex ? IndexType.Unique : IndexType.Indexed);
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData()
            {
                Transaction.Run("UNWIND range(1,105) AS i CREATE (a:BatchedRelationshipNode {Uid: 'a' + toString(i)}), (b:BatchedRelationshipNode {Uid: 'b' + toString(i)}) CREATE (a)-[:BATCHED_RELATIONSHIP {Value: toString(i)}]->(b)").Consume();
                if (IncludeOutOfModelRelationship)
                    Transaction.Run("CREATE (:BatchedRelationshipExternal)-[:BATCHED_RELATIONSHIP {Value: 'external'}]->(:BatchedRelationshipExternal)").Consume();
            }
        }

        private sealed class ConstantStringStorageConversion : StorageConversion<string, string>
        {
            public override string ReplayIdentity => "test-constant-string-v1";
            public override string ToStorage(string value) => "same";
            public override string FromStorage(string value) => value;
        }

        private sealed class PrefixedStringStorageConversion : StorageConversion<string, string>
        {
            public override string ReplayIdentity => "test-prefixed-string-v1";
            public override string ToStorage(string value) => "stored:" + value;
            public override string FromStorage(string value) => value.Substring("stored:".Length);
        }

        private static int injectedConversionEntries;

        [Batched]
        public static void InjectedUniqueConversionScript(DatastoreModel model) =>
            model.Entities["BatchedUniqueConversion"].Properties["Value"].Refactor.RegisterStorageConversion(new ConstantStringStorageConversion());

        [Batched]
        public static void InjectedUniquePreservingConversionScript(DatastoreModel model) =>
            model.Entities["BatchedUniqueConversion"].Properties["Value"].Refactor.RegisterStorageConversion(new PrefixedStringStorageConversion());

        [Batched]
        public static void InjectedUniqueKeyConversionScript(DatastoreModel model) =>
            model.Entities["BatchedUniqueConversion"].Properties["Uid"].Refactor.RegisterStorageConversion(new ConstantStringStorageConversion());

        [Batched]
        public static void InjectedTypeConversionScript(DatastoreModel model) =>
            model.Entities["BatchedTypeConversion"].Properties["Value"].Refactor.Convert(typeof(Guid));

        [Batched]
        public static void InjectedRelationshipConversionScript(DatastoreModel model) =>
            model.Relations["BatchedRelationship"].Properties["Value"].Refactor.RegisterStorageConversion(new ReplayableStringConversion());

        [Batched]
        public static void InjectedUniqueRelationshipConversionScript(DatastoreModel model) =>
            model.Relations["BatchedRelationship"].Properties["Value"].Refactor.RegisterStorageConversion(new ConstantStringStorageConversion());

        [Batched]
        public static void InjectedConversionScript(DatastoreModel model)
        {
            injectedConversionEntries++;
            model.Entities["InjectedConversion"].Properties["Value"].Refactor.RegisterStorageConversion(new ReplayableStringConversion());
            if (watchInjectedVersionCommit)
                injectedVersionCommitReady = true;
        }

        [Batched]
        public static void InjectedRepeatedConversionScript(DatastoreModel model)
        {
            var property = model.Entities["InjectedConversion"].Properties["Value"];
            property.Refactor.RegisterStorageConversion(new ReplayableStringConversion());
            property.Refactor.RegisterStorageConversion(new ReplayableStringConversion("next:"));
        }

        [Batched]
        public static void InjectedUnsupportedRenameScript(DatastoreModel model) =>
            model.Entities["InjectedConversion"].Properties["Value"].Refactor.Rename("RenamedValue");

        [Batched]
        public static void InjectedSkippedConversionScript(DatastoreModel model) =>
            model.Entities["InjectedConversion"].Properties["Value"].Refactor.Convert(typeof(long), skipConversionLogic: true);

        [Batched]
        public static void InjectedUnusedStorageConversionScript(DatastoreModel model) =>
            ((BatchedConversionInjectionModel)model).RegisterUnusedDecimalConversion();

        [Test]
        public void InjectedUnusedBatchedStorageConversionIsRejectedButReconstructsTheModel()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedUnusedStorageConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
            Assert.That(error!.InnerException!.Message, Does.Contain("must affect at least one property"));
            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            var reconstruction = Connect<BatchedConversionInjectionModel>(teardown: false);
            Assert.DoesNotThrow(() => execute.Invoke(reconstruction, new object?[] { false, method }));
        }

        [Test]
        public void InjectedBatchedSkippedConversionIsRejectedButReconstructsTheModel()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedSkippedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
            Assert.That(error!.InnerException!.Message, Does.Contain("Skipping conversion logic is not supported"));
            Assert.That(model.Entities["InjectedConversion"].Properties["Value"].SystemReturnType, Is.EqualTo(typeof(string)));
            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value IS NOT NULL RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            }
            var reconstruction = Connect<BatchedConversionInjectionModel>(teardown: false);
            Assert.DoesNotThrow(() => execute.Invoke(reconstruction, new object?[] { false, method }));
            Assert.That(reconstruction.Entities["InjectedConversion"].Properties["Value"].SystemReturnType, Is.EqualTo(typeof(long)));
        }

        [Test]
        public void InjectedBatchedRenameFailsBeforeDataChangesButReconstructsTheModel()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedUnsupportedRenameScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
            Assert.That(error!.InnerException!.Message, Does.Contain("only replayable conversions and label operations are allowed"));
            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value IS NOT NULL AND n.RenamedValue IS NULL RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
#if NEO4J
                Assert.That(session.Run("SHOW INDEXES YIELD name WHERE name = 'InjectedConversion_Value_RangeIndex' RETURN count(*) AS count").First()["count"].As<long>(), Is.EqualTo(1));
#elif MEMGRAPH
                Assert.That(session.Run("SHOW INDEX INFO").ToList().Any(row =>
                {
                    if (row["label"]?.As<string>() != "InjectedConversion" || row["index type"]?.As<string>() != "label+property") return false;
                    object value = row["property"];
                    string[] properties = value is string text ? new[] { text } : value.As<List<object>>().Cast<string>().ToArray();
                    return properties.Length == 1 && properties[0] == "Value";
                }), Is.False);
#endif
            }
            var reconstruction = Connect<BatchedConversionInjectionModel>(teardown: false);
            Assert.DoesNotThrow(() => execute.Invoke(reconstruction, new object?[] { false, method }));
            Assert.That(reconstruction.Entities["InjectedConversion"].Properties.Any(property => property.Name == "RenamedValue"), Is.True);
            Assert.That(reconstruction.Entities["InjectedConversion"].Properties.Any(property => property.Name == "Value"), Is.False);
        }

        [Test]
        public void InjectedBatchedConversionCallbackCannotIssueDatabaseStatements()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            ReplayableStringConversion.AttemptStatement = true;
            ReplayableStringConversion.Calls = 0;
            try
            {
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("explicitly idempotent framework operation"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:ForbiddenConverterStatement) RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value IS NOT NULL RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                ReplayableStringConversion.AttemptStatement = false;
                ReplayableStringConversion.Calls = 0;
            }
        }

        [Test]
        public void InjectedAppliedBatchedScriptReconstructsModelWithoutDatabaseMutation()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedUnsupportedRenameScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var initial = Connect<BatchedConversionInjectionModel>();
            initial.Execute(true);
            using (var session = initial.PersistenceProvider.Driver.Session(config =>
            {
                if (initial.PersistenceProvider.Database is not null)
                    config.WithDatabase(initial.PersistenceProvider.Database);
            }))
            {
                session.Run("MATCH (n:RefactorVersion) SET n.Patch = 2").Consume();
#if MEMGRAPH
                session.Run("CREATE INDEX ON :BatchedExternalIndex(Other)").Consume();
#endif
            }

            var reconstruction = Connect<BatchedConversionInjectionModel>(teardown: false);
            Assert.DoesNotThrow(() => execute.Invoke(reconstruction, new object?[] { true, method }));
            Assert.That(reconstruction.Entities["InjectedConversion"].Properties.Any(property => property.Name == "RenamedValue"), Is.True);
            Assert.That(reconstruction.Entities["InjectedConversion"].Properties.Any(property => property.Name == "Value"), Is.False);
            using (var session = reconstruction.PersistenceProvider.Driver.Session(config =>
            {
                if (reconstruction.PersistenceProvider.Database is not null)
                    config.WithDatabase(reconstruction.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value IS NOT NULL AND n.RenamedValue IS NULL RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
#if MEMGRAPH
                Assert.That(HasExternalBatchedIndex(session), Is.True);
                session.Run("DROP INDEX ON :BatchedExternalIndex(Other)").Consume();
#endif
            }
        }

        [Test]
        public void InjectedBatchedUnindexedRenameFailsBeforeDatabaseChanges()
        {
            BatchedConversionInjectionModel.ChangeSchema = true;
            try
            {
                var method = typeof(TestDataModel).GetMethod(nameof(InjectedUnsupportedRenameScript));
                var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
                var model = Connect<BatchedConversionInjectionModel>();
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.Message, Does.Contain("only replayable conversions and label operations are allowed"));
                Assert.That(model.Entities["InjectedConversion"].Properties["Value"].IndexType, Is.EqualTo(IndexType.None));
                Assert.That(model.Entities["InjectedConversion"].Properties.Any(property => property.Name == "Value"), Is.True);
                Assert.That(model.Entities["InjectedConversion"].Properties.Any(property => property.Name == "RenamedValue"), Is.False);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value IS NOT NULL AND n.RenamedValue IS NULL RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                BatchedConversionInjectionModel.ChangeSchema = false;
            }
        }

        [Test]
        public void BatchedUniqueConversionRejectsCollisionsBeforeDroppingSchema()
        {
            var model = Connect<BatchedUniqueConversionModel>();
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedUniqueConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
            Assert.That(error!.InnerException!.Message, Does.Contain("unique schema"));

            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE n.Value IN ['one', 'two', 'three'] RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            }
        }

        [Test]
        public void BatchedKeyConversionFailsClosedBeforePromotion()
        {
            var model = Connect<BatchedUniqueConversionModel>();
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedUniqueKeyConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
#if NEO4J
            Assert.That(error!.InnerException!.ToString(), Does.Contain("Non-nullable keys cannot safely be reconstructed"));
#elif MEMGRAPH
            Assert.That(error!.InnerException!.ToString(), Does.Contain("unique schema"));
#endif

            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE n.Uid IN ['one', 'two', 'three'] RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
#if NEO4J
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
#elif MEMGRAPH
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
#endif
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            }
        }

        [Test]
        public void BatchedTypeConversionMigratesAcrossCommittedPages()
        {
            var model = Connect<BatchedTypeConversionModel>();
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedTypeConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            execute.Invoke(model, new object?[] { true, method });
            Assert.That(model.Entities["BatchedTypeConversion"].Properties["Value"].SystemReturnType, Is.EqualTo(typeof(Guid)));
            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:BatchedTypeConversion) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                Assert.That(session.Run("MATCH (n:BatchedTypeConversion) WHERE n.Value <> '{c5d601e0-8312-4aa3-9c44-c804720a950b}' RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                Assert.That(session.Run("MATCH (n:BatchedTypeConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"], Is.Null);
            }
        }

        [Test]
        public void BatchedRelationshipConversionRecoversAndRestoresSchemaOrFailsClosedByProvider()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedRelationshipConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.InterruptAt = 101;
            ReplayableStringConversion.Interrupt = true;
            try
            {
                var model = Connect<BatchedRelationshipConversionModel>();
                long RelationshipIndexCount(Blueprint41.Persistence.DriverSession session)
                {
                    if (model.PersistenceProvider.IsMemgraph)
                        return session.Run("SHOW INDEX INFO").ToList().LongCount(record =>
                            record["label"]?.As<string>() == "BATCHED_RELATIONSHIP" &&
                            record["property"]?.As<string>() == "Value" &&
                            record["index type"]?.As<string>().StartsWith("edge-type", StringComparison.OrdinalIgnoreCase) == true);
                    return session.Run("SHOW INDEXES YIELD name WHERE name = 'BATCHED_RELATIONSHIP_Value_RangeIndex' RETURN count(*) AS count").First()["count"].As<long>();
                }
                if (!model.PersistenceProvider.IsMemgraph && model.PersistenceProvider.Major < 5)
                {
                    var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                    Assert.That(error!.InnerException!.Message, Does.Contain("Neo4j 5+ node or relationship properties"));
                    using (var session = model.PersistenceProvider.Driver.Session(config =>
                    {
                        if (model.PersistenceProvider.Database is not null)
                            config.WithDatabase(model.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE r.Value STARTS WITH 'stored:' RETURN count(r) AS count").First()["count"].As<long>(), Is.Zero);
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    }
                    return;
                }

                var interrupted = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(interrupted!.InnerException!.ToString(), Does.Contain("interrupt conversion"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(100));
                    Assert.That(RelationshipIndexCount(session), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }

                ReplayableStringConversion.Calls = 0;
                ReplayableStringConversion.Interrupt = false;
                var retry = Connect<BatchedRelationshipConversionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(ReplayableStringConversion.Calls, Is.EqualTo(5));
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE r.Value STARTS WITH 'stored:' RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(RelationshipIndexCount(session), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                ReplayableStringConversion.Interrupt = false;
                ReplayableStringConversion.InterruptAt = 101;
                ReplayableStringConversion.Calls = 0;
            }
        }

        [Test]
        public void BatchedRelationshipUniqueConversionRejectsCollisionsBeforeDroppingSchema()
        {
            BatchedRelationshipConversionModel.UseUniqueRelationshipIndex = true;
            try
            {
                var model = Connect<BatchedRelationshipConversionModel>();
                var method = typeof(TestDataModel).GetMethod(nameof(InjectedUniqueRelationshipConversionScript));
                var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
                if (!model.PersistenceProvider.RelationshipPropertyFeatures.Unique && !model.PersistenceProvider.IsMemgraph)
                    Assert.Ignore("The active Neo4j provider does not support relationship uniqueness constraints.");
                if (!model.PersistenceProvider.RelationshipPropertyFeatures.Unique)
                {
                    var rejected = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                    Assert.That(rejected!.InnerException!.Message, Does.Contain("relationship uniqueness and keys are unsupported"));
                    using (var session = model.PersistenceProvider.Driver.Session(config =>
                    {
                        if (model.PersistenceProvider.Database is not null)
                            config.WithDatabase(model.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.Zero);
                        Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE r.Value = '1' RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    }
                    return;
                }
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.Message, Does.Contain("unique schema"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE r.Value = '1' RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("SHOW CONSTRAINTS YIELD name WHERE name = 'BATCHED_RELATIONSHIP_Value_UniqueConstraint' RETURN count(*) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                BatchedRelationshipConversionModel.UseUniqueRelationshipIndex = false;
            }
        }

        [Test]
        public void BatchedUniqueRelationshipConversionRejectsOutOfModelRelationshipsBeforeCopy()
        {
            BatchedRelationshipConversionModel.UseUniqueRelationshipIndex = true;
            BatchedRelationshipConversionModel.IncludeOutOfModelRelationship = true;
            try
            {
                var model = Connect<BatchedRelationshipConversionModel>();
                var method = typeof(TestDataModel).GetMethod(nameof(InjectedUniqueRelationshipConversionScript));
                var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                if (!model.PersistenceProvider.RelationshipPropertyFeatures.Unique)
                {
                    Assert.That(error!.InnerException!.Message, Does.Contain("relationship uniqueness and keys are unsupported"));
                    using (var session = model.PersistenceProvider.Driver.Session(config =>
                    {
                        if (model.PersistenceProvider.Database is not null)
                            config.WithDatabase(model.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.Zero);
                        Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE r.Value = '1' RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    }
                    return;
                }
                Assert.That(error!.InnerException!.Message, Does.Contain("cannot safely restore its constraint"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH ()-[r:BATCHED_RELATIONSHIP]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("SHOW CONSTRAINTS YIELD name WHERE name = 'BATCHED_RELATIONSHIP_Value_UniqueConstraint' RETURN count(*) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                BatchedRelationshipConversionModel.UseUniqueRelationshipIndex = false;
                BatchedRelationshipConversionModel.IncludeOutOfModelRelationship = false;
            }
        }

        [Test]
        public void BatchedUniqueConversionPreservesDistinctValuesAndRestoresSchema()
        {
            var model = Connect<BatchedUniqueConversionModel>();
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedUniquePreservingConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            execute.Invoke(model, new object?[] { true, method });

            using (var session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
                Assert.That(session.Run("MATCH (n:BatchedUniqueConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"], Is.Null);
            }
        }

        [Test]
        public void InjectedRepeatedBatchedConversionResumesSecondOperation()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedRepeatedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.InterruptAt = 206;
            ReplayableStringConversion.Interrupt = true;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("interrupt conversion"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(100));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                ReplayableStringConversion.Interrupt = false;
                ReplayableStringConversion.Calls = 0;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(ReplayableStringConversion.Calls, Is.EqualTo(5));
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'2'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("next:stored:1"));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'next:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"], Is.Null);
                }
            }
            finally
            {
                ReplayableStringConversion.Interrupt = false;
                ReplayableStringConversion.InterruptAt = 101;
                ReplayableStringConversion.Calls = 0;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InjectedBatchedConversionRecoversAfterVersionCommitFailureOrLostAcknowledgement(bool failBeforeCommit)
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.Interrupt = false;
            watchInjectedVersionCommit = true;
            injectedVersionCommitReady = false;
            int rollbackCallbackQueriesRejected = 0;
            var batched = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            Action<Transaction, Blueprint41.Events.TransactionEventArgs> onBegin = (transaction, _) =>
            {
                if (!injectedVersionCommitReady || !(bool)batched.GetValue(model)!)
                    return;
                if (failBeforeCommit)
                {
                    transaction.RequireMatchingBeforeCommitHandlers = false;
                    transaction.OnBeforeCommit += (_, _) => throw new InvalidOperationException("version commit aborted before commit");
                    transaction.RequireMatchingAfterRollbackHandlers = false;
                    transaction.OnAfterRollback += _ =>
                    {
                        using (model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                        {
                            var queryError = Assert.Throws<InvalidOperationException>(() => Session.Run("CREATE (:ForbiddenRollbackCallback)").Consume());
                            Assert.That(queryError!.Message, Does.Contain("idempotent"));
                            rollbackCallbackQueriesRejected++;
                        }
                        var asyncSession = model.PersistenceProvider.NewAsyncSession(ReadWriteMode.ReadWrite);
                        try
                        {
                            var queryError = Assert.ThrowsAsync<InvalidOperationException>(async () => await Blueprint41.Async.AsyncSession.RunAsync("CREATE (:ForbiddenRollbackCallback)"));
                            Assert.That(queryError!.Message, Does.Contain("Asynchronous"));
                            rollbackCallbackQueriesRejected++;
                        }
                        finally
                        {
                            asyncSession.DisposeAsync().AsTask().GetAwaiter().GetResult();
                        }
                        var asyncTransaction = model.PersistenceProvider.NewAsyncTransaction(ReadWriteMode.ReadWrite);
                        try
                        {
                            var queryError = Assert.ThrowsAsync<InvalidOperationException>(async () => await Blueprint41.Async.AsyncTransaction.RunAsync("CREATE (:ForbiddenRollbackCallback)"));
                            Assert.That(queryError!.Message, Does.Contain("Asynchronous"));
                            rollbackCallbackQueriesRejected++;
                        }
                        finally
                        {
                            asyncTransaction.DisposeAsync().AsTask().GetAwaiter().GetResult();
                        }
                    };
                }
                else
                {
                    transaction.RequireMatchingAfterCommitHandlers = false;
                    transaction.OnAfterCommit += _ => throw new InvalidOperationException("version commit outcome not observed");
                }
            };
            try
            {
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain(failBeforeCommit ? "version commit aborted before commit" : "version commit outcome not observed"));
                Assert.That(rollbackCallbackQueriesRejected, Is.EqualTo(failBeforeCommit ? 3 : 0));
                TransactionBase.OnBegin -= onBegin;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(failBeforeCommit ? 1 : 2));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                ReplayableStringConversion.Calls = 0;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'2'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("stored:stored:1"));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionVersion AS version").First()["version"], Is.Null);
                }
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
                watchInjectedVersionCommit = false;
                injectedVersionCommitReady = false;
                ReplayableStringConversion.Calls = 0;
            }
        }

#if (NEO4J || MEMGRAPH) && NET10_0_OR_GREATER
        [Test]
        public void InjectedBatchedConversionRecoversAfterCommitAcknowledgementIsLost()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.Interrupt = false;
            watchInjectedVersionCommit = true;
            injectedVersionCommitReady = false;
            Action<Transaction, Blueprint41.Events.TransactionEventArgs> onBegin = (transaction, _) =>
            {
                if (!injectedVersionCommitReady)
                    return;

                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var driverTransaction = (Blueprint41.Persistence.DriverTransaction?)typeof(TransactionBase).GetField("_driverTransaction", flags)!.GetValue(transaction);
                if (driverTransaction is null)
                    return;
                var instanceField = typeof(Blueprint41.Persistence.DriverTransaction).GetProperty("_instance", flags)!;
                object? inner = instanceField.GetValue(driverTransaction);
                if (inner is null)
                    return;
                var proxy = System.Reflection.DispatchProxy.Create<Neo4j.Driver.IAsyncTransaction, CommitAcknowledgementProxy>();
                var proxyState = (CommitAcknowledgementProxy)(object)proxy;
                proxyState.Inner = inner;
                proxyState.Wrapper = driverTransaction;
                instanceField.SetValue(driverTransaction, proxy);
            };
            try
            {
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("simulated commit acknowledgement loss"));
                Assert.That(error.InnerException.ToString(), Does.Contain("outcome is uncertain"));
                Assert.That(error.InnerException.ToString(), Does.Contain("rollback are disabled"));
                TransactionBase.OnBegin -= onBegin;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }

                ReplayableStringConversion.Calls = 0;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'2'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("stored:stored:1"));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionVersion AS version").First()["version"], Is.Null);
                }
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
                watchInjectedVersionCommit = false;
                injectedVersionCommitReady = false;
                ReplayableStringConversion.Calls = 0;
            }
        }
#endif

        [Test]
        public void InjectedBatchedConversionResumesAfterPartialPromotion()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            var model = Connect<BatchedConversionInjectionModel>();
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.Interrupt = false;
            Action<Transaction, Blueprint41.Events.TransactionEventArgs> onBegin = (_, __) =>
            {
                if (ReplayableStringConversion.Calls < 105)
                    return;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    long remaining = session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>();
                    if (remaining > 0 && remaining < 105)
                        throw new InvalidOperationException("interrupt promotion");
                }
            };
            try
            {
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("interrupt promotion"));
                TransactionBase.OnBegin -= onBegin;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(5));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                ReplayableStringConversion.Calls = 0;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
#if NEO4J || MEMGRAPH
#if NEO4J
                const string unexpectedIndex = "bp41_replay_unexpected";
#endif
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
#if NEO4J
                    session.Run($"CREATE INDEX `{unexpectedIndex}` FOR (n:InjectedConversion) ON (n.Value, n.Uid)").Consume();
#else
                    session.Run("CREATE INDEX ON :InjectedConversion(Value, Uid)").Consume();
#endif
                }
                var schemaError = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(retry, new object?[] { true, method }));
                Assert.That(schemaError!.InnerException!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(5));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
#if NEO4J
                    session.Run($"DROP INDEX `{unexpectedIndex}` IF EXISTS").Consume();
#else
                    session.Run("DROP INDEX ON :InjectedConversion(Value, Uid)").Consume();
#endif
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                retry = Connect<BatchedConversionInjectionModel>(teardown: false);
#endif
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'2'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("stored:stored:1"));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
                ReplayableStringConversion.Calls = 0;
            }
        }

        [Test]
        public void InjectedBatchedStorageConversionResumesAndCommitsVersion()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.Interrupt = true;
            injectedConversionEntries = 0;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                var interruption = Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)model).Execute(true, method));
                Assert.That(interruption!.ToString(), Does.Contain("interrupt conversion"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(100));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                ReplayableStringConversion.Interrupt = false;
                ReplayableStringConversion.Calls = 0;
                var missingScript = Connect<BatchedConversionInjectionModel>(teardown: false);
                var missing = Assert.Throws<InvalidOperationException>(() => missingScript.Execute(true));
                Assert.That(missing!.Message, Does.Contain("no matching uncommitted script"));
                using (var session = missingScript.PersistenceProvider.Driver.Session(config =>
                {
                    if (missingScript.PersistenceProvider.Database is not null)
                        config.WithDatabase(missingScript.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                string fingerprint;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    fingerprint = session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionFingerprint AS fingerprint").First()["fingerprint"].As<string>();
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.conversionFingerprint = $fingerprint", new Dictionary<string, object?> { ["fingerprint"] = "changed-script" }).Consume();
                }
                injectedConversionEntries = 0;
                var changedScript = Connect<BatchedConversionInjectionModel>(teardown: false);
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(changedScript, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("fingerprint"));
                Assert.That(injectedConversionEntries, Is.Zero);
                using (var session = changedScript.PersistenceProvider.Driver.Session(config =>
                {
                    if (changedScript.PersistenceProvider.Database is not null)
                        config.WithDatabase(changedScript.PersistenceProvider.Database);
                }))
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.conversionFingerprint = $fingerprint, n.owner = null, n.expiresAt = null", new Dictionary<string, object?> { ["fingerprint"] = fingerprint }).Consume();
                ReplayableStringConversion.Version = "injected-prefix-v2";
                var changed = Connect<BatchedConversionInjectionModel>(teardown: false);
                error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(changed, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("signature"));
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = changed.PersistenceProvider.Driver.Session(config =>
                {
                    if (changed.PersistenceProvider.Database is not null)
                        config.WithDatabase(changed.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                ReplayableStringConversion.Version = "injected-prefix-v1";
                BatchedConversionInjectionModel.ChangeSchema = true;
                var changedSchema = Connect<BatchedConversionInjectionModel>(teardown: false);
                error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(changedSchema, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("signature"));
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = changedSchema.PersistenceProvider.Driver.Session(config =>
                {
                    if (changedSchema.PersistenceProvider.Database is not null)
                        config.WithDatabase(changedSchema.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                BatchedConversionInjectionModel.ChangeSchema = false;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                ((IDatastoreUnitTesting)retry).Execute(true, method);
                Assert.That(ReplayableStringConversion.Calls, Is.EqualTo(5));
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value STARTS WITH 'stored:' RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid: '2'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("stored:stored:1"));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"], Is.Null);
#if NEO4J
                    Assert.That(session.Run("SHOW INDEXES YIELD name WHERE name = 'InjectedConversion_Value_RangeIndex' RETURN count(*) AS count").First()["count"].As<long>(), Is.EqualTo(1));
#elif MEMGRAPH
                    Assert.That(session.Run("SHOW INDEX INFO").ToList().Any(row =>
                    {
                        if (row["label"]?.As<string>() != "InjectedConversion" || row["index type"]?.As<string>() != "label+property") return false;
                        object value = row["property"];
                        string[] properties = value is string text ? new[] { text } : value.As<List<object>>().Cast<string>().ToArray();
                        return properties.Length == 1 && properties[0] == "Value";
                    }), Is.True);
#endif
                }
            }
            finally
            {
                ReplayableStringConversion.Interrupt = false;
                ReplayableStringConversion.Calls = 0;
                ReplayableStringConversion.Version = "injected-prefix-v1";
                BatchedConversionInjectionModel.ChangeSchema = false;
                injectedConversionEntries = 0;
            }
        }

        [Batched]
        public static void InjectedCollectionConversionScript(DatastoreModel model) =>
            ((BatchedConversionInjectionModel)model).RegisterReplayableGuidConversion();

        [Batched]
        public static void InjectedRemoveStringConversionScript(DatastoreModel model) =>
            ((BatchedConversionInjectionModel)model).RemoveReplayableStringConversion();

        [Test]
        public void BatchedPropertyConversionRejectsUnsupportedSchemaBeforeCopying()
        {
            var initial = Connect<BatchedConversionInjectionModel>();
            initial.Execute(true);
            using (var session = initial.PersistenceProvider.Driver.Session(config =>
            {
                if (initial.PersistenceProvider.Database is not null)
                    config.WithDatabase(initial.PersistenceProvider.Database);
            }))
            {
#if NEO4J
                session.Run("CREATE INDEX BP41_CompositePropertyConversionTest FOR (n:InjectedConversion) ON (n.Value, n.GuidMap)").Consume();
#elif MEMGRAPH
                session.Run("CREATE CONSTRAINT ON (n:InjectedConversion) ASSERT n.Value, n.GuidMap IS UNIQUE").Consume();
#endif
            }
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            ReplayableStringConversion.Calls = 0;
            ReplayableStringConversion.Interrupt = false;
            bool schemaDropped = false;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>(teardown: false);
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("composite").Or.Contain("reconstructable"));
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("1"));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
#if NEO4J
                    session.Run("DROP INDEX BP41_CompositePropertyConversionTest IF EXISTS").Consume();
#elif MEMGRAPH
                    session.Run("DROP CONSTRAINT ON (n:InjectedConversion) ASSERT n.Value, n.GuidMap IS UNIQUE").Consume();
#endif
                    schemaDropped = true;
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }

                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(ReplayableStringConversion.Calls, Is.EqualTo(105));
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Value AS value").First()["value"].As<string>(), Is.EqualTo("stored:1"));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                if (!schemaDropped)
                {
                    using (var session = initial.PersistenceProvider.Driver.Session(config =>
                    {
                        if (initial.PersistenceProvider.Database is not null)
                            config.WithDatabase(initial.PersistenceProvider.Database);
                    }))
                    {
#if NEO4J
                        session.Run("DROP INDEX BP41_CompositePropertyConversionTest IF EXISTS").Consume();
#elif MEMGRAPH
                        session.Run("DROP CONSTRAINT ON (n:InjectedConversion) ASSERT n.Value, n.GuidMap IS UNIQUE").Consume();
#endif
                    }
                }
                ReplayableStringConversion.Calls = 0;
                ReplayableStringConversion.Interrupt = false;
            }
        }

        [Test]
        public void ModelWideBatchedConversionRejectsLaterUnsupportedSchemaBeforeConvertingEarlierProperties()
        {
            var initial = Connect<BatchedConversionInjectionModel>();
            initial.Execute(true);
            using (var session = initial.PersistenceProvider.Driver.Session(config =>
            {
                if (initial.PersistenceProvider.Database is not null)
                    config.WithDatabase(initial.PersistenceProvider.Database);
            }))
            {
#if NEO4J
                session.Run("CREATE INDEX BP41_CompositeConversionTest FOR (n:InjectedConversion) ON (n.GuidMap, n.Value)").Consume();
#elif MEMGRAPH
                session.Run("CREATE CONSTRAINT ON (n:InjectedConversion) ASSERT n.GuidMap, n.Value IS UNIQUE").Consume();
#endif
            }
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedCollectionConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            LiveGuidStorageConversion.Calls = 0;
            LiveGuidStorageConversion.Interrupt = false;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>(teardown: false);
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("composite").Or.Contain("reconstructable"));
                Assert.That(LiveGuidStorageConversion.Calls, Is.Zero);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Guids AS guids").First()["guids"].As<List<string>>(), Is.EqualTo(new[] { "{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                using (var session = initial.PersistenceProvider.Driver.Session(config =>
                {
                    if (initial.PersistenceProvider.Database is not null)
                        config.WithDatabase(initial.PersistenceProvider.Database);
                }))
                {
#if NEO4J
                    session.Run("DROP INDEX BP41_CompositeConversionTest IF EXISTS").Consume();
#elif MEMGRAPH
                    session.Run("DROP CONSTRAINT ON (n:InjectedConversion) ASSERT n.GuidMap, n.Value IS UNIQUE").Consume();
#endif
                }
                LiveGuidStorageConversion.Calls = 0;
                LiveGuidStorageConversion.Interrupt = false;
            }
        }

        [Test]
        public void ModelWideBatchedConversionRemovalRejectsUnsafeNodeKeyBeforeAnyConversion()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedRemoveStringConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            BatchedConversionInjectionModel.IncludeGuidRelationship = true;
            BatchedConversionInjectionModel.IncludeStringConversion = true;
            ReplayableStringConversion.Calls = 0;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                if (!model.PersistenceProvider.IsNeo4j || model.PersistenceProvider.Major < 5)
                    Assert.Ignore("This unsafe key reconstruction case is specific to Neo4j 5+.");
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("Non-nullable keys cannot safely be reconstructed"));
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE n.Value IS NOT NULL RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(105));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                BatchedConversionInjectionModel.IncludeGuidRelationship = false;
                BatchedConversionInjectionModel.IncludeStringConversion = false;
                ReplayableStringConversion.Calls = 0;
            }
        }

        [Test]
        public void Neo4j4BatchedConversionRejectsUnindexedPropertiesBeforeCopy()
        {
            BatchedConversionInjectionModel.IncludeGuidRelationship = false;
            BatchedConversionInjectionModel.IncludeIndexedGuidProperty = false;
            BatchedConversionInjectionModel.IncludeStringConversion = false;
            BatchedConversionInjectionModel.ChangeSchema = false;
            LiveGuidStorageConversion.Calls = 0;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                if (!model.PersistenceProvider.IsNeo4j || model.PersistenceProvider.Major != 4)
                    Assert.Ignore("This case is specific to Neo4j 4.");
                var method = typeof(TestDataModel).GetMethod(nameof(InjectedCollectionConversionScript));
                var error = Assert.Throws<NotSupportedException>(() => ((IDatastoreUnitTesting)model).Execute(true, method));
                Assert.That(error!.Message, Does.Contain("earlier than 5"));
                Assert.That(LiveGuidStorageConversion.Calls, Is.Zero);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                BatchedConversionInjectionModel.IncludeGuidRelationship = false;
                BatchedConversionInjectionModel.IncludeIndexedGuidProperty = false;
                BatchedConversionInjectionModel.IncludeStringConversion = false;
                BatchedConversionInjectionModel.ChangeSchema = false;
                LiveGuidStorageConversion.Calls = 0;
            }
        }

        [Test]
        public void Neo4j4BatchedConversionRejectsIndexedPropertiesBeforeCopy()
        {
            BatchedConversionInjectionModel.IncludeGuidRelationship = false;
            BatchedConversionInjectionModel.IncludeIndexedGuidProperty = true;
            BatchedConversionInjectionModel.IncludeStringConversion = false;
            BatchedConversionInjectionModel.ChangeSchema = false;
            LiveGuidStorageConversion.Calls = 0;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                if (!model.PersistenceProvider.IsNeo4j || model.PersistenceProvider.Major != 4)
                    Assert.Ignore("This recovery case is specific to Neo4j 4.");

                var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, typeof(TestDataModel).GetMethod(nameof(InjectedCollectionConversionScript)) }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("earlier than 5"));
                Assert.That(LiveGuidStorageConversion.Calls, Is.Zero);
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.GuidValue AS value").First()["value"].As<string>(), Is.EqualTo("{c5d601e0-8312-4aa3-9c44-c804720a950b}"));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                }
            }
            finally
            {
                BatchedConversionInjectionModel.IncludeGuidRelationship = false;
                BatchedConversionInjectionModel.IncludeIndexedGuidProperty = false;
                BatchedConversionInjectionModel.IncludeStringConversion = false;
                BatchedConversionInjectionModel.ChangeSchema = false;
                LiveGuidStorageConversion.Calls = 0;
            }
        }

        [Test]
        public void ModelWideBatchedConversionSupportsRelationshipsAndFailsClosedOnNeo4j4()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedCollectionConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            BatchedConversionInjectionModel.IncludeGuidRelationship = true;
            LiveGuidStorageConversion.Calls = 0;
            LiveGuidStorageConversion.Interrupt = false;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                if (model.PersistenceProvider.IsNeo4j && model.PersistenceProvider.Major < 5)
                {
                    var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                    Assert.That(error!.InnerException!.ToString(), Does.Contain("earlier than 5"));
                    Assert.That(LiveGuidStorageConversion.Calls, Is.Zero);
                    using (var session = model.PersistenceProvider.Driver.Session(config =>
                    {
                        if (model.PersistenceProvider.Database is not null)
                            config.WithDatabase(model.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                        Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Guids AS guids").First()["guids"].As<List<string>>(), Is.EqualTo(new[] { "{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    }
                }
                else
                {
                    bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
                    Action<Transaction, Blueprint41.Events.TransactionEventArgs> onBegin = (_, __) =>
                    {
                        using (var session = model.PersistenceProvider.Driver.Session(config =>
                        {
                            if (model.PersistenceProvider.Database is not null)
                                config.WithDatabase(model.PersistenceProvider.Database);
                        }))
                        {
                            long remaining = session.Run("MATCH ()-[r:INJECTED_GUID]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>();
                            if (remaining == 4)
                                throw new InvalidOperationException("interrupt relationship promotion");
                        }
                    };
                    try
                    {
                        TransactionBase.RequireMatchingOnBeginHandlers = false;
                        TransactionBase.OnBegin += onBegin;
                        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                        Assert.That(error!.InnerException!.ToString(), Does.Contain("interrupt relationship promotion"));
                    }
                    finally
                    {
                        TransactionBase.OnBegin -= onBegin;
                        TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
                    }
                    using (var session = model.PersistenceProvider.Driver.Session(config =>
                    {
                        if (model.PersistenceProvider.Database is not null)
                            config.WithDatabase(model.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH ()-[r:INJECTED_GUID]->() RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(104));
                        Assert.That(session.Run("MATCH ()-[r:INJECTED_GUID]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(4));
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                        session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                    }
                    LiveGuidStorageConversion.Calls = 0;
                    var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                    execute.Invoke(retry, new object?[] { true, method });
                    Assert.That(LiveGuidStorageConversion.Calls, Is.Zero);
                    using (var session = retry.PersistenceProvider.Driver.Session(config =>
                    {
                        if (retry.PersistenceProvider.Database is not null)
                            config.WithDatabase(retry.PersistenceProvider.Database);
                    }))
                    {
                        Assert.That(session.Run("MATCH ()-[r:INJECTED_GUID]->() RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(104));
                        Assert.That(session.Run("MATCH ()-[r:INJECTED_GUID]->() WHERE r.Guid STARTS WITH 'guid:' RETURN count(r) AS count").First()["count"].As<long>(), Is.EqualTo(104));
                        Assert.That(session.Run("MATCH ()-[r:INJECTED_GUID]->() WHERE any(k IN keys(r) WHERE k STARTS WITH '__bp41c_') RETURN count(r) AS count").First()["count"].As<long>(), Is.Zero);
#if MEMGRAPH
#pragma warning disable CS0618
                        Assert.That(session.Run("SHOW INDEX INFO").ToList().Any(row => row["index type"].As<string>() == "edge-type+property" && row["label"].As<string>() == "INJECTED_GUID" && row["property"].As<string>() == "Guid"), Is.True);
#pragma warning restore CS0618
#endif
                        Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                    }
                }
            }
            finally
            {
                BatchedConversionInjectionModel.IncludeGuidRelationship = false;
                LiveGuidStorageConversion.Calls = 0;
                LiveGuidStorageConversion.Interrupt = false;
            }
        }

        [Test]
        public void ModelWideBatchedConversionResumesAfterEarlierPropertyCompleted()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedCollectionConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            LiveGuidStorageConversion.Calls = 0;
            LiveGuidStorageConversion.InterruptAt = 206;
            LiveGuidStorageConversion.Interrupt = true;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("interrupt collection conversion"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS count").First()["count"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Guids AS guids").First()["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                LiveGuidStorageConversion.Interrupt = false;
                LiveGuidStorageConversion.Calls = 0;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(LiveGuidStorageConversion.Calls, Is.InRange(5, 6));
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    var record = session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Guids AS guids, n.GuidMap AS map").First();
                    Assert.That(record["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                    Assert.That((Dictionary<string, Guid?>)retry.PersistenceProvider.ConvertFromStoredType(typeof(Dictionary<string, Guid?>), record["map"].As<string>())!,
                        Is.EqualTo(new Dictionary<string, Guid?> { ["value"] = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b"), ["missing"] = null }));
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                LiveGuidStorageConversion.Interrupt = false;
                LiveGuidStorageConversion.InterruptAt = 101;
                LiveGuidStorageConversion.Calls = 0;
            }
        }

        [Test]
        public void InjectedBatchedModelWideCollectionConversionResumesAfterInterruption()
        {
            var method = typeof(TestDataModel).GetMethod(nameof(InjectedCollectionConversionScript));
            var execute = typeof(DatastoreModel).GetMethod("Execute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(bool), typeof(System.Reflection.MethodInfo) }, null)!;
            LiveGuidStorageConversion.Calls = 0;
            LiveGuidStorageConversion.Interrupt = true;
            try
            {
                var model = Connect<BatchedConversionInjectionModel>();
                var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => execute.Invoke(model, new object?[] { true, method }));
                Assert.That(error!.InnerException!.ToString(), Does.Contain("interrupt collection conversion"));
                long copiedGuids;
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(100));
                    copiedGuids = session.Run("MATCH (n:InjectedConversion) WHERE size(n.Guids) > 0 AND any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>();
                    Assert.That(copiedGuids, Is.InRange(99, 100));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                LiveGuidStorageConversion.Interrupt = false;
                LiveGuidStorageConversion.Calls = 0;
                var retry = Connect<BatchedConversionInjectionModel>(teardown: false);
                execute.Invoke(retry, new object?[] { true, method });
                Assert.That(LiveGuidStorageConversion.Calls, Is.EqualTo(210 - copiedGuids));
                using (var session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                {
                    var record = session.Run("MATCH (n:InjectedConversion {Uid:'1'}) RETURN n.Guids AS guids, n.GuidMap AS map").First();
                    Assert.That(record["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                    Assert.That((Dictionary<string, Guid?>)retry.PersistenceProvider.ConvertFromStoredType(typeof(Dictionary<string, Guid?>), record["map"].As<string>())!,
                        Is.EqualTo(new Dictionary<string, Guid?> { ["value"] = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b"), ["missing"] = null }));
                    var empty = session.Run("MATCH (n:InjectedConversion {Uid:'empty'}) RETURN n.Guids AS guids, n.GuidMap AS map").First();
                    Assert.That(empty["guids"].As<List<string>>(), Is.Empty);
                    Assert.That(empty["map"].As<string>(), Is.EqualTo("{}"));
                    var missing = session.Run("MATCH (n:InjectedConversion {Uid:'null'}) RETURN n.Guids AS guids, n.GuidMap AS map").First();
                    Assert.That(missing["guids"], Is.Null);
                    Assert.That(missing["map"], Is.Null);
                    Assert.That(session.Run("MATCH (n:InjectedConversion) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count").First()["count"].As<long>(), Is.Zero);
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                LiveGuidStorageConversion.Interrupt = false;
                LiveGuidStorageConversion.Calls = 0;
            }
        }

        private class ApplyLabelsReplayModel : DatastoreModelEx<ApplyLabelsReplayModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static bool FailAfterBatch;

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("ReplayBase").Abstract();
                Entities.New("ReplayChild", Entities["ReplayBase"])
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData() => Transaction.Run("CREATE (:ReplayChild {Uid: 'one'})").Consume();

            [Version(0, 0, 2)]
            public void ApplyLabels()
            {
                if (TransactionBase.Current is not null)
                {
                    var state = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                    state.SetValue(this, true);
                    try
                    {
                        Assert.That(Assert.Throws<InvalidOperationException>(() => Transaction.Run("CREATE (:ForbiddenBatchedQuery)").Consume())!.Message, Does.Contain("idempotent"));
                        using (PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                            Assert.That(Assert.Throws<InvalidOperationException>(() => Session.Run("CREATE (:ForbiddenBatchedQuery)").Consume())!.Message, Does.Contain("idempotent"));
                        var asyncSession = PersistenceProvider.NewAsyncSession(ReadWriteMode.ReadWrite);
                        try
                        {
                            Assert.That(Assert.ThrowsAsync<InvalidOperationException>(async () => await Blueprint41.Async.AsyncSession.RunAsync("CREATE (:ForbiddenBatchedQuery)"))!.Message, Does.Contain("Asynchronous"));
                        }
                        finally
                        {
                            asyncSession.DisposeAsync().AsTask().GetAwaiter().GetResult();
                        }
                        var asyncTransaction = PersistenceProvider.NewAsyncTransaction(ReadWriteMode.ReadWrite);
                        try
                        {
                            Assert.That(Assert.ThrowsAsync<InvalidOperationException>(async () => await Blueprint41.Async.AsyncTransaction.RunAsync("CREATE (:ForbiddenBatchedQuery)"))!.Message, Does.Contain("Asynchronous"));
                        }
                        finally
                        {
                            asyncTransaction.DisposeAsync().AsTask().GetAwaiter().GetResult();
                        }
                        Entities["ReplayChild"].Refactor.ApplyLabels();
                        if (FailAfterBatch)
                            throw new InvalidOperationException("Failure after independently committed batch");
                        Entities["ReplayChild"].Refactor.ApplyLabels();
                    }
                    finally
                    {
                        state.SetValue(this, false);
                    }
                }
            }
        }

        [Test]
        public void ApplyLabelsCanBeReplayed()
        {
            Connect<ApplyLabelsReplayModel>().Execute(true);
            using (Transaction.Begin<ApplyLabelsReplayModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:ReplayChild:ReplayBase) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                Assert.That(Transaction.Run("MATCH (n:ForbiddenBatchedQuery) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
            }
        }

        [Test]
        public void InterruptedIdempotentBatchCommitsAndCanBeReplayed()
        {
            ApplyLabelsReplayModel.FailAfterBatch = true;
            try
            {
                var model = Connect<ApplyLabelsReplayModel>();
                var error = Assert.Throws<InvalidOperationException>(() => model.Execute(true));
                Assert.That(error!.ToString(), Does.Contain("Failure after independently committed batch"));
                using (var session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:ReplayChild:ReplayBase) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                ApplyLabelsReplayModel.FailAfterBatch = false;
                var retryModel = Connect<ApplyLabelsReplayModel>(teardown: false);
                retryModel.Execute(true);
                using (var session = retryModel.PersistenceProvider.Driver.Session(config =>
                {
                    if (retryModel.PersistenceProvider.Database is not null)
                        config.WithDatabase(retryModel.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:ReplayChild:ReplayBase) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                }
            }
            finally
            {
                ApplyLabelsReplayModel.FailAfterBatch = false;
            }
        }

        [Test]
        public void UpgradeScriptMarkerRulesAreEnforced()
        {
            Assert.DoesNotThrow(() => new BatchedMarkerModel().Execute(false));
            Assert.DoesNotThrow(() => new DataMarkerModel().Execute(false));
            Assert.DoesNotThrow(() => new DataMarkerModel().Execute(true));
            Assert.That(Assert.Throws<InvalidOperationException>(() => new ConflictingMarkersModel().Execute(false))!.Message, Does.Contain("both batched"));
            Assert.That(Assert.Throws<InvalidOperationException>(() => new UnversionedMarkerModel().Execute(false))!.Message, Does.Contain("Version attribute"));
            Assert.That(Assert.Throws<InvalidOperationException>(() => new UnversionedDataMarkerModel().Execute(false))!.Message, Does.Contain("Version attribute"));
        }

        [Test]
        public void VersionedBatchedConversionIsDiscoveredAndCommits()
        {
            try
            {
                var model = Connect<BatchedMarkerModel>();
                model.Execute(true);
                ReplayableStringConversion.Calls = 0;
                var reconstructed = Connect<BatchedMarkerModel>(teardown: false);
                reconstructed.Execute(true);
                Assert.That(ReplayableStringConversion.Calls, Is.Zero);
                using (var session = reconstructed.PersistenceProvider.Driver.Session(config =>
                {
                    if (reconstructed.PersistenceProvider.Database is not null)
                        config.WithDatabase(reconstructed.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:PublicBatched) WHERE n.Value IN ['stored:one', 'stored:two'] RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key:'upgrade'}) RETURN n.conversionVersion AS version").First()["version"], Is.Null);
                }
            }
            finally
            {
                ReplayableStringConversion.Calls = 0;
            }
        }

        #region DataModelWithRowVersion

        private class DataModelWithRowVersion : DatastoreModelEx<DataModelWithRowVersion>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntityWithRowVersion")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("PersonInheritedBase", Entities["BaseEntityWithRowVersion"])
                       .AddProperty("Name", typeof(string));

                Entities.New("AddressWithNoParent")
                        .AddProperty("Name", typeof(string))
                        .AddProperty("LastModifiedOn", typeof(DateTime));
            }
        }

        [Test]
        public void EnsureEntitiesHaveRowVersionPropertyOrInherited()
        {
            DatastoreModel model = Connect<DataModelWithRowVersion>().ExecuteModel(false);

            Assert.IsTrue(model.Entities["BaseEntityWithRowVersion"].Properties["LastModifiedOn"].IsRowVersion);
            Assert.IsTrue(model.Entities["PersonInheritedBase"].IsSubsclassOf(model.Entities["BaseEntityWithRowVersion"]));
            Assert.IsFalse(model.Entities["AddressWithNoParent"].Properties["LastModifiedOn"].IsRowVersion);
        }

        #endregion

        #region DataModelWithInvalidRowVersion
        private class DataModelWithInvalidRowVersion : DatastoreModelEx<DataModelWithInvalidRowVersion>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));

                Entities.New("Address")
                        .AddProperty("Name", typeof(string))
                        .AddProperty("LastModifiedOn", typeof(string))
                        .SetRowVersionField("LastModifiedOn");
            }
        }

        [Test]
        public void EnsureRowVersionPropertyIsDateTime()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithInvalidRowVersion>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("You cannot make a non-datetime field the row version."));
        }

        #endregion

        #region DataModelWithMultipleRowVersion
        private class DataModelWithMultipleRowVersion : DatastoreModelEx<DataModelWithMultipleRowVersion>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .AddProperty("ModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn")
                       .SetRowVersionField("ModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));
            }
        }

        [Test]
        public void EnsureRowVersionIsOnlyOnePerEntity()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithMultipleRowVersion>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("Multiple row version fields are not allowed."));
        }

        #endregion

        #region DataModelEntityKey
        private class DataModelKeyNotUnique : DatastoreModelEx<DataModelKeyNotUnique>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");
            }
        }

        private class DataModelKeyIsUnique : DatastoreModelEx<DataModelKeyIsUnique>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Assert.IsTrue(Entities["BaseEntity"].Properties["Uid"].IsKey);
                Assert.IsTrue(Entities["BaseEntity"].Properties["Uid"].IndexType == IndexType.Unique);
            }
        }

        private class DataModelMultipleKey : DatastoreModelEx<DataModelMultipleKey>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .AddProperty("Uid2", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .SetKey("Uid2")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");
            }
        }

        [Test]
        public void EnsureEntityKeyIsUnique()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelKeyNotUnique>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("You cannot make a non-unique field the key."));

            exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelMultipleKey>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("Multiple key not allowed."));

            Connect<DataModelKeyIsUnique>().Execute(false);
        }

        #endregion        

        #region DataModelProperties
        private class DataModelEntityWithSameProperties : DatastoreModelEx<DataModelEntityWithSameProperties>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("Person")
                       .AddProperty("Name", typeof(string))
                       .AddProperty("Name", typeof(string));
            }
        }

        private class DataModelEntityWithSamePropertiesFromBase : DatastoreModelEx<DataModelEntityWithSamePropertiesFromBase>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .AddProperty("Name", typeof(string))
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));
            }
        }

        private class DataModelEntityWithSamePropertiesFromChangedInheritance : DatastoreModelEx<DataModelEntityWithSamePropertiesFromChangedInheritance>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("BaseEntity")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .AddProperty("Name", typeof(string))
                    .Abstract(true)
                    .Virtual(true)
                    .SetKey("Uid")
                    .AddProperty("LastModifiedOn", typeof(DateTime))
                    .SetRowVersionField("LastModifiedOn");

                Entities.New("Person")
                    .AddProperty("Name", typeof(string));

                Entities.New("Continent", Entities["BaseEntity"])
                    .AddProperty("Location", typeof(string));

                Assert.AreEqual(Entities["Continent"].Inherits, Entities["BaseEntity"]);
            }

            [Version(0, 0, 1)]
            public void UpdateInheritance()
            {
                // TODO: Bug, Changing inheritance with same properties does not trigger an exception
                Entities["Person"].Refactor.ChangeInheritance(Entities["BaseEntity"]);
                Assert.AreEqual(Entities["Person"].Inherits, Entities["BaseEntity"]);
            }
        }

        [Test]
        public void EnsurePropertiesAreUnique()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelEntityWithSameProperties>().Execute(false));
            Assert.That(exception.Message, Contains.Substring("Property with the name Name already exists on Entity Person"));

            exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelEntityWithSamePropertiesFromBase>().Execute(false));
            Assert.That(exception.Message, Contains.Substring("Property with the name Name already exists on base class Entity BaseEntity"));

            exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelEntityWithSamePropertiesFromChangedInheritance>().Execute(false));
            Assert.That(exception.Message, Contains.Substring("Property with the name Name already exists on base class Entity BaseEntity"));
        }
        #endregion

        #region IRefactorEntity CreateNode

        private class DataModelWithStaticData : DatastoreModelEx<DataModelWithStaticData>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "81", Name = "MTMSAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "89", Name = "FinancialAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "90", Name = "BillingAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "91", Name = "AxaptaAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "349", Name = "Aircraft" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "350", Name = "Installation" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "351", Name = "SiteTrackingObject" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "352", Name = "StaticSite" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "353", Name = "Vessel" });

                Entities.New("ContactStatus")
                    .Summary("The ContactStatus is describing the status of a Contact")
                    .Example("Active, Inactive, Blacklisted")
                    //.HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });

                Entities.New("ReferenceType")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false)
                    .AddProperty("Fields", typeof(List<string>));

                Entities["ReferenceType"].Refactor.CreateNode(new { Uid = "1", Name = "Opportunity", Fields = new List<string>() { "Field1" } });
            }

#if NEO4J
            [Version(0, 0, 1), DataMigration]
            public void CreateAccountTypeWithExplicitUpgradeKey()
            {
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "7000001", Name = "ExplicitUpgradeKey" });
            }
#endif
        }

        [Test]
        public void EnsureStaticDataAreCreated()
        {
            var model = Connect<DataModelWithStaticData>().ExecuteModel(false);

            Entity accountType = model.Entities["AccountType"];

            Assert.IsTrue(accountType.ContainsStaticData);
            Assert.IsNotNull(accountType.StaticData);
            Assert.IsTrue(accountType.StaticData.Count == 10);

            // TODO: Should it create a static data when HasStaticData == false ??
            Entity contactStatus = model.Entities["ContactStatus"];

            Assert.IsTrue(contactStatus.ContainsStaticData);
            Assert.IsNotNull(contactStatus.StaticData);
            Assert.IsTrue(contactStatus.StaticData.Count == 3);

            Entity referenceType = model.Entities["ReferenceType"];

            dynamic? node = referenceType.Refactor.MatchNode("1");
            Assert.IsInstanceOf<DynamicEntity>(node);

            DynamicEntity? nodeType = node as DynamicEntity;
            IReadOnlyDictionary<string, object?>? values = nodeType?.GetDynamicEntityValues();

            Assert.IsNotNull(values);
            Assert.AreEqual(values!["Uid"], "1");
            Assert.AreEqual(values["Name"], "Opportunity");
            Assert.IsInstanceOf<List<string>>(values["Fields"]);
        }

        [Test]
        public void ExplicitKeysAreAllowedOnlyForDynamicEntitiesInsideUpgradeScripts()
        {
            var model = Connect<DataModelWithStaticData>().ExecuteModel(false);
            Entity referenceType = model.Entities["ReferenceType"];
            DynamicEntity dynamicNode = (DynamicEntity?)referenceType.Refactor.MatchNode("1")
                ?? throw new AssertionException("Expected the static node created by the upgrade script.");

            Assert.That(dynamicNode.GetDynamicEntityValues()["Uid"], Is.EqualTo("1"));
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => dynamicNode.TrySetMember("Uid", "2"));
            Assert.That(error.Message, Is.EqualTo("A functional ID key can only be set in an upgrade script."));
        }

#if NEO4J
        [Test]
        public void ExplicitNumericKeyInUpgradeMigrationAdvancesFunctionalIdSequence()
        {
            Connect<DataModelWithStaticData>().Execute(true);

            using (Transaction.Begin<DataModelWithStaticData>())
            {
                long? sequence = System.ValueExtensions.As<long?>(Transaction.Run("CALL blueprint41.functionalid.current('Shared')").First()["Sequence"]);
                Assert.That(sequence, Is.GreaterThanOrEqualTo(7000001));
            }
        }
#endif

        private class DataModelWithStaticDataKeyDuplicate : DatastoreModelEx<DataModelWithStaticDataKeyDuplicate>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Unknown", OrderBy = "11" });
            }
        }

        [Test]
        public void EnsureStaticDataAreUnique()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithStaticDataKeyDuplicate>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("A static entity with the same key already exists."));
        }

        private class DataModelWithStaticDataWithoutKey : DatastoreModelEx<DataModelWithStaticDataWithoutKey>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
            }
        }

        [Test]
        public void EnsureStaticDataHaveKeys()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                Connect<DataModelWithStaticDataWithoutKey>().Execute(false);
            });

            Assert.That(exception.Message, Contains.Substring("No key exists for entity 'ContactStatus'"));
        }

        private class DataModelWithStaticDataMissingProperty : DatastoreModelEx<DataModelWithStaticDataMissingProperty>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Label", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
            }
        }

        [Test]
        public void EnsureStaticDataHaveCorrectProperties()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithStaticDataMissingProperty>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("The property 'Name' is not contained within entity 'ContactStatus'."));
        }

        #endregion

        #region IRefactorEntity DeleteNode

        private class DataModelStaticDataWithDeleteNode : DatastoreModelEx<DataModelStaticDataWithDeleteNode>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
            }

            [Version(0, 0, 1)]
            public void DeleteNode1()
            {
                Entities["ContactStatus"].Refactor.DeleteNode("1");
            }
        }

        [Test]
        public void EnsureStaticDataIsDeleted()
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                DatastoreModel model = Connect<DataModelStaticDataWithDeleteNode>().ExecuteModel(true);
                dynamic? contactStatus = model.Entities["ContactStatus"].Refactor.MatchNode("1");
            });
            
            Assert.That(exception.Message, Contains.Substring("Specified argument was out of the range of valid values."));
        }

        #endregion

        #region IRefactorEntity Deprecate
        private class DataModelWithDeprecatedEntities : DatastoreModelEx<DataModelWithDeprecatedEntities>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));

                Entities.New("Address")
                        .AddProperty("Name", typeof(string))
                        .AddProperty("LastModifiedOn", typeof(DateTime));
            }

            [Version(0, 0, 1)]
            public void DeprecatePerson()
            {
                Entities["Person"].Refactor.Deprecate();
            }
        }

        [Test]
        public void IRefactorEntityDeprecate()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                var model = Connect<DataModelWithDeprecatedEntities>(true).ExecuteModel(true);

                Assert.Throws<ArgumentOutOfRangeException>(() => Assert.IsNotNull(model.Entities["Person"]));
                Assert.That(output.GetOutput(), Contains.Substring("Deprecate entity from Person"));
            }
        }

        #endregion

        #region IRefactorEntity MatchNode

        [Test]
        public void EnsureMatchNodeReturnsCorrectNode()
        {
            DatastoreModel model = Connect<DataModelWithStaticData>().ExecuteModel(true);

            Entity accountType = model.Entities["AccountType"];
            dynamic? account = accountType.Refactor.MatchNode("6");

            Assert.IsInstanceOf<DynamicEntity>(account);

            DynamicEntity? nodeType = account as DynamicEntity;
            IReadOnlyDictionary<string, object?>? values = nodeType?.GetDynamicEntityValues();
            Assert.IsNotNull(values);
            Assert.AreEqual(values!["Uid"], "6");
            Assert.AreEqual(values["Name"], "Account");

            Assert.Throws<ArgumentNullException>(() => accountType.Refactor.MatchNode(null!));
            Assert.Throws<InvalidCastException>(() => accountType.Refactor.MatchNode(6));
            Assert.Throws<ArgumentOutOfRangeException>(() => accountType.Refactor.MatchNode("7"));
        }
        #endregion

        #region IRefactorEntity Rename

        private class DatastoreEntityRefactor : DatastoreModelEx<DatastoreEntityRefactor>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].Refactor.Rename("NewAccountType");

                Entities["NewAccountType"].AddProperty("Unique", typeof(string), IndexType.Unique);
                Entities["NewAccountType"].AddProperty("Indexed", typeof(string), IndexType.Indexed);

                Assert.Throws<ArgumentOutOfRangeException>(() => { Entity oldType = Entities["AccountType"]; });

                Assert.Throws<ArgumentNullException>(() => Entities["NewAccountType"].Refactor.Rename(""));
                Assert.Throws<ArgumentNullException>(() => Entities["NewAccountType"].Refactor.Rename(null!));
            }
        }

        [Test]
        public void IRefactorEntityRename()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntityRefactor>(true).Execute(true);
            }
        }
        #endregion

        #region IRefactorEntity ApplyConstraints

        private class DatastoreEntityRefactorConstraints : DatastoreModelEx<DatastoreEntityRefactorConstraints>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].AddProperty("Unique", typeof(string), IndexType.Unique);
                Entities["AccountType"].AddProperty("Indexed", typeof(string), IndexType.Indexed);
            }

            public void RunMigrationForTest(bool fail)
            {
                Transaction.Run("CREATE (n:MigrationTransactionTest {name: 'script'}) RETURN n").ToList();
                {
                    Entity entity = Entities["AccountType"];
                    FunctionalId defaultId = FunctionalIds.Default!;
                    Action[] schemaChanges =
                    {
                        () => Entities.New("MigrationEntity"),
                        () => Entities.New("MigrationEntity", defaultId),
                        () => Relations.New(entity, entity, "MigrationRelationship"),
                        () => Relations.New((Interface)null!, entity, "MigrationRelationship"),
                        () => Relations.New(entity, (Interface)null!, "MigrationRelationship"),
                        () => Relations.New((Interface)null!, (Interface)null!, "MigrationRelationship"),
                        () => Enumerations.New("MigrationEnumeration"),
                        () => Interfaces.New("MigrationInterface"),
                        () => SubModels.New("MigrationSubModel"),
                        () => SubModels.Remove("Main"),
                        () => FunctionalIds.New("MigrationId", "migration"),
                        () => FunctionalIds.Default = defaultId
                    };
                    foreach (Action change in schemaChanges)
                        Assert.That(Assert.Throws<InvalidOperationException>(() => change())!.Message, Contains.Substring("cannot be used inside a data migration"));

                    Assert.That(Entities.Any(item => item.Name == "MigrationEntity"), Is.False);
                    Assert.That(Relations.Any(item => item.Name == "MigrationRelationship"), Is.False);
                    Assert.That(FunctionalIds.Default, Is.SameAs(defaultId));
                    long count = DataMigration.ExecuteCypher("MATCH (n:MigrationTransactionTest {name: 'script'}) RETURN count(n) AS count").First()["count"].As<long>();
                    Assert.That(count, Is.EqualTo(1));
                    DataMigration.ExecuteCypher("CREATE (n:MigrationTransactionTest {name: 'first'}) RETURN n").ToList();
                    Entities["AccountType"].Refactor.CreateNode(new { Uid = "7654321", Name = "MigrationTransactionTest" });
                }
                {
                    long count = DataMigration.ExecuteCypher("MATCH (n:MigrationTransactionTest {name: 'first'}) RETURN count(n) AS count").First()["count"].As<long>();
                    Assert.That(count, Is.EqualTo(1));
                    DataMigration.ExecuteCypher("CREATE (n:MigrationTransactionTest {name: 'second'}) RETURN n").ToList();
                }

                if (fail)
                    throw new InvalidOperationException("script failure after migration");
            }
        }

        [DataMigration]
        public static void FailingMigrationScript(DatastoreModel model)
            => ((DatastoreEntityRefactorConstraints)model).RunMigrationForTest(true);

        [DataMigration]
        public static void SuccessfulMigrationScript(DatastoreModel model)
            => ((DatastoreEntityRefactorConstraints)model).RunMigrationForTest(false);

        [Test]
        public void DataMigrationsCommitAndRollBackWithScriptVersion()
        {
            Connect<DatastoreEntityRefactorConstraints>().Execute(true);

            var failingModel = Connect<DatastoreEntityRefactorConstraints>(teardown: false);
            var failure = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failingModel).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailingMigrationScript))));
            Assert.That(failure!.ToString(), Contains.Substring("script failure after migration"));

            using (Transaction.Begin<MockModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:MigrationTransactionTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
                Assert.That(Transaction.Run("MATCH (n:AccountType {Uid: '7654321'}) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            }

            using (Session.Begin<MockModel>())
            {
                Assert.That(Session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.owner AS owner").First()["owner"].As<string>(), Is.Not.Empty);
                Session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
            }

            var retryModel = Connect<DatastoreEntityRefactorConstraints>(teardown: false);
            ((IDatastoreUnitTesting)retryModel).Execute(true, typeof(TestDataModel).GetMethod(nameof(SuccessfulMigrationScript)));

            using (Transaction.Begin<MockModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:MigrationTransactionTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
                Assert.That(Transaction.Run("MATCH (n:AccountType {Uid: '7654321'}) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
            }

            var appliedModel = Connect<DatastoreEntityRefactorConstraints>(teardown: false);
            ((IDatastoreUnitTesting)appliedModel).Execute(true, typeof(TestDataModel).GetMethod(nameof(SuccessfulMigrationScript)));
            using (Transaction.Begin<MockModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:MigrationTransactionTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
            }
        }

        private sealed class LivePrefixStringStorageConversion : StorageConversion<string, string>
        {
            public override string ToStorage(string value) => "stored:" + value;
            public override string FromStorage(string value)
            {
                if (!value.StartsWith("stored:", StringComparison.Ordinal))
                    throw new FormatException("The stored value does not have the expected prefix.");
                return value.Substring("stored:".Length);
            }
        }

        private class ConvertedDynamicKeyModel : DatastoreModelEx<ConvertedDynamicKeyModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("ConvertedStaticKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique, new LivePrefixStringStorageConversion())
                    .SetKey("Uid");
                Entities.New("ConvertedDynamicKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique, new LivePrefixStringStorageConversion())
                    .SetKey("Uid");
                Entities["ConvertedStaticKey"].Refactor.CreateNode(new { Uid = "static" });
            }

            [Version(0, 0, 1), DataMigration]
            public void DeleteDynamicNode()
            {
                Transaction.Run("CREATE (:ConvertedDynamicKey {Uid: 'stored:dynamic'})").Consume();
                Assert.That(Entities["ConvertedDynamicKey"].Refactor.MatchNode("dynamic"), Is.Not.Null);
                Entities["ConvertedDynamicKey"].Refactor.DeleteNode("dynamic");
            }
        }

        [Test]
        public void DynamicAndStaticLookupsUseConvertedKeysAndDynamicDeleteDoesNotChangeStaticData()
        {
            var model = Connect<ConvertedDynamicKeyModel>().ExecuteModel(true);
            Assert.That(model.Entities["ConvertedStaticKey"].Refactor.MatchNode("static"), Is.Not.Null);
            Assert.That(model.Entities["ConvertedStaticKey"].StaticData.Count, Is.EqualTo(1));
            using (Transaction.Begin<ConvertedDynamicKeyModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:ConvertedDynamicKey) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
                Assert.That(Transaction.Run("MATCH (n:ConvertedStaticKey {Uid: 'stored:static'}) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
            }
        }

        private class StaticKeyRefactorModel : DatastoreModelEx<StaticKeyRefactorModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("StaticStorageKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Entities.New("StaticTypeKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Entities.New("SameScriptKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Entities.New("SameScriptTypeKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Entities.New("DynamicTypeKey")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Entities["StaticStorageKey"].Refactor.CreateNode(new { Uid = "key" });
                Entities["StaticTypeKey"].Refactor.CreateNode(new { Uid = "42" });
                Entities["SameScriptKey"].Refactor.CreateNode(new { Uid = "same" });
                Entities["SameScriptKey"].Properties["Uid"].Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
                Assert.That(Entities["SameScriptKey"].Refactor.MatchNode("same"), Is.Not.Null);
                object sameScriptType = Entities["SameScriptTypeKey"].Refactor.CreateNode(new { Uid = "99" });
                Entities["SameScriptTypeKey"].Properties["Uid"].Refactor.Convert(typeof(long));
                Assert.That(ReferenceEquals(sameScriptType, Entities["SameScriptTypeKey"].Refactor.MatchNode(99L)), Is.True);

                DynamicEntity? loaded = null;
                if (TransactionBase.Current is not null)
                {
                    Transaction.Run("CREATE (:DynamicTypeKey {Uid: '77'})").Consume();
                    loaded = DynamicEntity.Load(TransactionBase.RunningTransaction, Entities["DynamicTypeKey"], "77")
                        ?? throw new AssertionException("Expected the dynamic node created in this script.");
                }
                Entities["DynamicTypeKey"].Properties["Uid"].Refactor.Convert(typeof(long));
                if (loaded is not null)
                {
                    Assert.That(loaded.GetDynamicEntityValues()["Uid"], Is.EqualTo(77L));
                    Assert.That(ReferenceEquals(loaded, DynamicEntity.Load(TransactionBase.RunningTransaction, Entities["DynamicTypeKey"], 77L)), Is.True);
                }

                object? original = Entities["StaticStorageKey"].Refactor.MatchNode("key");
                Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
                Assert.That(ReferenceEquals(original, Entities["StaticStorageKey"].Refactor.MatchNode("key")), Is.True);
                Refactor.RemoveStorageConversion(typeof(string));
                Assert.That(ReferenceEquals(original, Entities["StaticStorageKey"].Refactor.MatchNode("key")), Is.True);
            }

            [Version(0, 0, 1)]
            public void RefactorKeys()
            {
                Entities["StaticStorageKey"].Properties["Uid"].Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
                Entities["StaticTypeKey"].Properties["Uid"].Refactor.Convert(typeof(long));
                Assert.That(Entities["StaticStorageKey"].Refactor.MatchNode("key"), Is.Not.Null);
                Assert.That(Entities["StaticTypeKey"].Refactor.MatchNode(42L), Is.Not.Null);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StaticKeysRemainFindableAfterStorageAndTypeRefactors(bool upgrade)
        {
            var model = Connect<StaticKeyRefactorModel>();
            model.Execute(upgrade);
            Assert.That(model.Entities["StaticStorageKey"].Refactor.MatchNode("key"), Is.Not.Null);
            Assert.That(model.Entities["StaticTypeKey"].Refactor.MatchNode(42L), Is.Not.Null);
            if (upgrade)
            {
                using (Transaction.Begin<StaticKeyRefactorModel>())
                {
                    Assert.That(Transaction.Run("MATCH (n:StaticStorageKey) RETURN n.Uid AS uid").First()["uid"].As<string>(), Is.EqualTo("stored:key"));
                    Assert.That(Transaction.Run("MATCH (n:StaticTypeKey) RETURN n.Uid AS uid").First()["uid"].As<long>(), Is.EqualTo(42L));
                }
            }
        }

        private sealed class LiveReplacementPrefixStorageConversion : StorageConversion<string, string>
        {
            public string? FailOnValue { get; set; }
            public override string ToStorage(string value)
            {
                if (value == FailOnValue)
                    throw new FormatException("Deliberate conversion failure");
                return "replacement:" + value;
            }
            public override string FromStorage(string value)
            {
                if (!value.StartsWith("replacement:", StringComparison.Ordinal))
                    throw new FormatException("The stored value does not have the replacement prefix.");
                return value.Substring("replacement:".Length);
            }
        }

        private class LiveStorageMigrationModel : DatastoreModelEx<LiveStorageMigrationModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("LiveStorageMigration")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Secret", typeof(string));
                Entities["LiveStorageMigration"].Refactor.CreateNode(new { Uid = "live", Secret = "value" });
            }

            [Version(0, 0, 1)]
            public void AddStoragePolicy()
            {
                if (TransactionBase.Current is not null)
                    Transaction.Run("CREATE (:LiveStorageMigration {Uid: 'current', Secret: 'value'})").Consume();
                Entities["LiveStorageMigration"].Properties["Secret"]
                    .Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
            }
        }

        private class LiveStorageReplacementModel : DatastoreModelEx<LiveStorageReplacementModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("LiveStorageReplacement")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Secret", typeof(string), false, IndexType.Unique, new LivePrefixStringStorageConversion())
                    .AddProperty("Removed", typeof(string), false, IndexType.Unique, new LivePrefixStringStorageConversion());
                Entities["LiveStorageReplacement"].Refactor.CreateNode(new
                {
                    Uid = "replacement",
                    Secret = "value",
                    Removed = "value"
                });
            }

            [Version(0, 0, 1)]
            public void ReplaceAndRemoveStoragePolicies()
            {
                Entities["LiveStorageReplacement"].Properties["Secret"]
                    .Refactor.RegisterStorageConversion(new LiveReplacementPrefixStorageConversion());
                Entities["LiveStorageReplacement"].Properties["Removed"]
                    .Refactor.RemoveStorageConversion();
            }
        }

        private sealed class LiveGuidStorageConversion : StorageConversion<Guid, string>
        {
            public static bool Interrupt;
            public static int InterruptAt = 101;
            public static int Calls;
            public override string ReplayIdentity => "test:guid-prefix:v1";
            public override string ToStorage(Guid value)
            {
                if (++Calls == InterruptAt && Interrupt)
                    throw new InvalidOperationException("interrupt collection conversion");
                return "guid:" + value.ToString("B");
            }
            public override Guid FromStorage(string value) => Guid.Parse(value.Substring("guid:".Length));
        }

        private class LiveCollectionAndRelationshipMigrationModel : DatastoreModelEx<LiveCollectionAndRelationshipMigrationModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Refactor.RegisterStorageConversion(new Blueprint41.TypeConversion.GuidToStringStorageConversion());
                Entities.New("LiveMigrationSource")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Text", typeof(string))
                    .AddProperty("Guids", typeof(List<Guid>))
                    .AddProperty("GuidMap", typeof(Dictionary<string, Guid?>));
                Entities.New("LiveMigrationTarget")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid");
                Relations.New(Entities["LiveMigrationSource"], Entities["LiveMigrationTarget"], "LIVE_MIGRATION", "LIVE_MIGRATION")
                    .SetOutProperty("Sources", PropertyType.Collection)
                    .AddProperty("Guid", typeof(Guid))
                    .AddProperty("Guids", typeof(List<Guid>));

                Guid value = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
                for (int index = 0; index < 205; index++)
                {
                    Entities["LiveMigrationSource"].Refactor.CreateNode(new
                    {
                        Uid = "source-" + index,
                        Text = index == 0 ? "plain" : index == 100 ? "stored:plain" : "text-" + index,
                        Guids = new List<Guid> { value },
                        GuidMap = new Dictionary<string, Guid?> { ["value"] = value, ["missing"] = null }
                    });
                }
                if (TransactionBase.Current is not null)
                    Transaction.Run("CREATE (source:LiveMigrationSource {Uid: 'relation-source'}), (target:LiveMigrationTarget {Uid: 'relation-target'}), (source)-[rel:LIVE_MIGRATION {Guid: '{c5d601e0-8312-4aa3-9c44-c804720a950b}', Guids: ['{c5d601e0-8312-4aa3-9c44-c804720a950b}']}]->(target) RETURN id(rel) AS Id").First();
            }

            [Version(0, 0, 1)]
            public void RegisterStorageConversions()
            {
                Entities["LiveMigrationSource"].Properties["Text"]
                    .Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
                Refactor.RegisterStorageConversion(new LiveGuidStorageConversion());
            }
        }

        private class LiveTypeConversionModel : DatastoreModelEx<LiveTypeConversionModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Refactor.RegisterStorageConversion(new TestStorageConversion.DateTimeToStringStorageConversion());
                Entities.New("VirtualTypeBase")
                    .Abstract(true).Virtual(true)
                    .AddProperty("Inherited", typeof(string));
                Entities.New("TypeSource", Entities["VirtualTypeBase"])
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Moment", typeof(DateTime))
                    .AddProperty("Number", typeof(string))
                    .AddProperty("AlreadyConverted", typeof(string));
                Entities.New("TypeTarget").AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
                Relations.New(Entities["VirtualTypeBase"], Entities["TypeTarget"], "TYPE_CONVERSION", "TYPE_CONVERSION")
                    .SetOutProperty("Sources", PropertyType.Collection)
                    .AddProperty("Enabled", typeof(string));
                Entities["TypeSource"].Refactor.CreateNode(new
                {
                    Uid = "static",
                    Moment = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                    Number = "123",
                    Inherited = "42",
                    AlreadyConverted = "7"
                });
                if (TransactionBase.Current is not null)
                {
                    Transaction.Run("UNWIND range(0, 204) AS i CREATE (:TypeSource {Uid: toString(i), Moment: '2020-01-02T03:04:05.0000000Z', Number: toString(i), Inherited: '42', AlreadyConverted: 7})").Consume();
                    Transaction.Run("MATCH (s:TypeSource {Uid: '0'}) CREATE (t:TypeTarget {Uid: 't'}), (s)-[:TYPE_CONVERSION {Enabled: 'true'}]->(t)").Consume();
                }
            }

            [Version(0, 0, 1)]
            public void ConvertTypes()
            {
                Entities["TypeSource"].Properties["Moment"].Refactor.Convert(typeof(long));
                Entities["VirtualTypeBase"].Properties["Inherited"].Refactor.Convert(typeof(long));
                Entities["TypeSource"].Properties["AlreadyConverted"].Refactor.Convert(typeof(long), true);
                Relations["TYPE_CONVERSION"].Properties["Enabled"].Refactor.Convert(typeof(bool));
            }
        }

        public static void ConvertInvalidNumber(DatastoreModel model)
        {
            model.Entities["TypeSource"].Properties["Number"].Refactor.Convert(typeof(long));
        }

        [Test]
        public void PropertyTypeConversionUsesCSharpAndRollsBackOnLaterPageFailure()
        {
            var model = Connect<LiveTypeConversionModel>(true).ExecuteModel(true);
            var staticData = ((OGM)model.Entities["TypeSource"].StaticData.Single()).GetData();
            Assert.That(staticData["Moment"], Is.EqualTo(1577934245000L));
            Assert.That(staticData["Inherited"], Is.EqualTo(42L));
            Assert.That(staticData["AlreadyConverted"], Is.EqualTo(7L));
            using (Transaction.Begin<LiveTypeConversionModel>())
            {
                var values = Transaction.Run("MATCH (s:TypeSource {Uid: '0'})-[r:TYPE_CONVERSION]->() RETURN s.Moment AS moment, s.Inherited AS inherited, s.AlreadyConverted AS alreadyConverted, r.Enabled AS enabled").First();
                Assert.That(values["moment"].As<long>(), Is.EqualTo(1577934245000L));
                Assert.That(values["inherited"].As<long>(), Is.EqualTo(42L));
                Assert.That(values["alreadyConverted"].As<long>(), Is.EqualTo(7L));
                Assert.That(values["enabled"].As<bool>(), Is.True);
                Transaction.Run("MATCH (s:TypeSource {Uid: '150'}) SET s.Number = 'invalid'").Consume();
                Transaction.Commit();
            }

            var retry = Connect<LiveTypeConversionModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)retry).Execute(true, typeof(TestDataModel).GetMethod(nameof(ConvertInvalidNumber))));
            Assert.That(error!.ToString(), Does.Contain("TypeSource.Number").And.Contain("invalid"));
            using (Transaction.Begin<LiveTypeConversionModel>())
            {
                var values = Transaction.Run("MATCH (s:TypeSource) WHERE s.Uid IN ['0', '150'] RETURN s.Uid AS uid, s.Number AS number").ToList();
                Assert.That(values.Single(item => item["uid"].As<string>() == "0")["number"].As<string>(), Is.EqualTo("0"));
                Assert.That(values.Single(item => item["uid"].As<string>() == "150")["number"].As<string>(), Is.EqualTo("invalid"));
                Assert.That(Transaction.Run("MATCH (v:RefactorVersion) RETURN v.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }

        }

        [Test]
        public void LivePropertyStorageConversionMigratesExistingNodeData()
        {
            LiveStorageMigrationModel model = Connect<LiveStorageMigrationModel>(true).ExecuteModel(true);

            using (Transaction.Begin<LiveStorageMigrationModel>())
            {
                var record = Transaction.Run("MATCH (n:LiveStorageMigration {Uid: 'live'}) RETURN n.Secret AS secret").First();
                Assert.That(record["secret"].As<string>(), Is.EqualTo("stored:value"));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(model.Entities["LiveStorageMigration"].Properties["Secret"], "stored:value"), Is.EqualTo("value"));
                var current = Transaction.Run("MATCH (n:LiveStorageMigration {Uid: 'current'}) RETURN n.Secret AS secret").First();
                Assert.That(current["secret"].As<string>(), Is.EqualTo("stored:value"));
                Transaction.Commit();
            }
        }

        public static void FailAfterStorageMigration(DatastoreModel model)
        {
            model.Entities["LiveStorageMigration"].Properties["Secret"].Refactor.RegisterStorageConversion(new LiveReplacementPrefixStorageConversion());
            throw new InvalidOperationException("Failure after conversion");
        }

        [Test]
        public void FailedStorageMigrationRollsBackConvertedValuesAndVersion()
        {
            Connect<LiveStorageMigrationModel>().Execute(true);
            var failing = Connect<LiveStorageMigrationModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failing).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailAfterStorageMigration))));
            Assert.That(error!.ToString(), Does.Contain("Failure after conversion"));

            using (Transaction.Begin<LiveStorageMigrationModel>())
            {
                var values = Transaction.Run("MATCH (n:LiveStorageMigration) RETURN n.Secret AS secret").ToList();
                Assert.That(values.Select(item => item["secret"].As<string>()), Is.EqualTo(new[] { "stored:value", "stored:value" }));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }
        }

        public static void FailAfterRenamingProperty(DatastoreModel model)
        {
            Transaction.Run("CREATE (:LiveStorageMigration {Uid: 'uncommitted', Secret: 'stored:current'})").Consume();
            model.Entities["LiveStorageMigration"].Properties["Secret"].Refactor.Rename("RenamedSecret");
            var current = Transaction.Run("MATCH (n:LiveStorageMigration {Uid: 'uncommitted'}) RETURN n.Secret AS old, n.RenamedSecret AS renamed").First();
            Assert.That(current["old"], Is.Null);
            Assert.That(current["renamed"].As<string>(), Is.EqualTo("stored:current"));
            throw new InvalidOperationException("Failure after rename");
        }

        [Test]
        public void FailedRefactorRollsBackRenamedValuesAndVersion()
        {
            Connect<LiveStorageMigrationModel>().Execute(true);
            var failing = Connect<LiveStorageMigrationModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failing).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailAfterRenamingProperty))));
            Assert.That(error!.ToString(), Does.Contain("Failure after rename"));

            using (Transaction.Begin<LiveStorageMigrationModel>())
            {
                var values = Transaction.Run("MATCH (n:LiveStorageMigration) RETURN n.Secret AS secret, n.RenamedSecret AS renamed").ToList();
                Assert.That(values, Has.Count.EqualTo(2));
                Assert.That(values.Select(item => item["secret"].As<string>()), Is.EqualTo(new[] { "stored:value", "stored:value" }));
                Assert.That(values.All(item => item["renamed"] is null), Is.True);
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }
        }

        [Test]
        public void LivePropertyStorageReplacementAndRemovalMigrateExistingData()
        {
            LiveStorageReplacementModel model = Connect<LiveStorageReplacementModel>(true).ExecuteModel(true);

            using (Transaction.Begin<LiveStorageReplacementModel>())
            {
                var record = Transaction.Run("MATCH (n:LiveStorageReplacement {Uid: 'replacement'}) RETURN n.Secret AS secret, n.Removed AS removed").First();
                Assert.That(record["secret"].As<string>(), Is.EqualTo("replacement:value"));
                Assert.That(record["removed"].As<string>(), Is.EqualTo("value"));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(model.Entities["LiveStorageReplacement"].Properties["Secret"], "replacement:value"), Is.EqualTo("value"));
                Transaction.Commit();
            }
            IndexAssert.Unique("LiveStorageReplacement", "Secret", mandatory: true);
            IndexAssert.Unique("LiveStorageReplacement", "Removed", mandatory: true);
        }

        public static void FailDuringLaterStorageMigrationPage(DatastoreModel model)
        {
            model.Entities["LiveMigrationSource"].Properties["Text"].Refactor.RegisterStorageConversion(
                new LiveReplacementPrefixStorageConversion { FailOnValue = "text-150" });
        }

        [Test]
        public void FailedLaterStorageMigrationPageRollsBackEarlierPages()
        {
            Connect<LiveCollectionAndRelationshipMigrationModel>().Execute(true);
            var failing = Connect<LiveCollectionAndRelationshipMigrationModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failing).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailDuringLaterStorageMigrationPage))));
            Assert.That(error!.ToString(), Does.Contain("LiveMigrationSource.Text").And.Contain("stored:text-150").And.Contain("Deliberate conversion failure"));

            using (Transaction.Begin<LiveCollectionAndRelationshipMigrationModel>())
            {
                var record = Transaction.Run("MATCH (n:LiveMigrationSource) WHERE n.Uid = 'source-0' OR n.Uid = 'source-150' RETURN n.Uid AS uid, n.Text AS text").ToList();
                Assert.That(record.Single(item => item["uid"].As<string>() == "source-0")["text"].As<string>(), Is.EqualTo("stored:plain"));
                Assert.That(record.Single(item => item["uid"].As<string>() == "source-150")["text"].As<string>(), Is.EqualTo("stored:text-150"));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }
        }

        [Test]
        public void LiveStorageMigrationPagesByRecordAndConvertsCollectionsAndRelationships()
        {
            LiveCollectionAndRelationshipMigrationModel model = Connect<LiveCollectionAndRelationshipMigrationModel>(true).ExecuteModel(true);
            Guid expected = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");

            using (Transaction.Begin<LiveCollectionAndRelationshipMigrationModel>())
            {
                var nodes = Transaction.Run("MATCH (n:LiveMigrationSource) WHERE n.Uid IN ['source-0', 'source-100'] RETURN n.Uid AS uid, n.Text AS text, n.Guids AS guids, n.GuidMap AS guidMap").ToList();
                Assert.That(nodes, Has.Count.EqualTo(2));
                var firstNode = nodes.Single(item => item["uid"].As<string>() == "source-0");
                var overlappingNode = nodes.Single(item => item["uid"].As<string>() == "source-100");
                Assert.That(firstNode["text"].As<string>(), Is.EqualTo("stored:plain"));
                Assert.That(overlappingNode["text"].As<string>(), Is.EqualTo("stored:stored:plain"));
                Assert.That(firstNode["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));

                Dictionary<string, Guid?> guidMap = (Dictionary<string, Guid?>)model.PersistenceProvider.ConvertFromStoredType(
                    typeof(Dictionary<string, Guid?>), firstNode["guidMap"].As<string>())!;
                Assert.That(guidMap, Is.EqualTo(new Dictionary<string, Guid?> { ["value"] = expected, ["missing"] = null }));

                var relationship = Transaction.Run("MATCH (source:LiveMigrationSource {Uid: 'relation-source'})-[rel]-(target:LiveMigrationTarget {Uid: 'relation-target'}) RETURN type(rel) AS type, rel.Guid AS guid, rel.Guids AS guids").First();
                Assert.That(relationship["type"].As<string>(), Is.EqualTo("LIVE_MIGRATION"));
                Assert.That(relationship["guid"].As<string>(), Is.EqualTo("guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}"));
                Assert.That(relationship["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(typeof(Guid), relationship["guid"].As<string>()), Is.EqualTo(expected));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(typeof(List<Guid>), relationship["guids"].As<List<string>>()), Is.EqualTo(new List<Guid> { expected }));
                Transaction.Commit();
            }
        }

        [Test]
        public void IRefactorEntityApplyConstraints()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntityRefactorConstraints>(true).Execute(true);

#if NEO4J
                Assert.That(output.GetOutput(), Contains.Substring("CREATE INDEX AccountType_Indexed_RangeIndex FOR (node:AccountType) ON (node.Indexed)"));
                Assert.That(output.GetOutput(), Contains.Substring("CREATE CONSTRAINT AccountType_Unique_UniqueConstraint FOR (node:AccountType) REQUIRE node.Unique IS UNIQUE"));
#elif MEMGRAPH
                Assert.That(output.GetOutput(), Contains.Substring("CREATE INDEX ON :AccountType(Indexed)"));
                Assert.That(output.GetOutput(), Contains.Substring("CREATE CONSTRAINT ON (node:AccountType) ASSERT node.Unique IS UNIQUE"));
#endif
            }
        }

#if !MEMGRAPH
        private class DatastoreEntityRefactorConstraintsHackedWithCompositeConstraint : DatastoreModelEx<DatastoreEntityRefactorConstraintsHackedWithCompositeConstraint>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].AddProperty("Unique", typeof(string), IndexType.Unique);
                Entities["AccountType"].AddProperty("Indexed", typeof(string), IndexType.Indexed);
            }
        }

        [Test]
        public void IRefactorEntityDontTouchCompositeConstraint()
        {
            var model = Connect<DatastoreEntityRefactorConstraintsHackedWithCompositeConstraint>(true);
            using (Transaction.Begin<MockModel>())
            {
                Transaction.Run("CREATE CONSTRAINT AccountType_Uid_And_Name_UniqueConstraint FOR (node:AccountType) REQUIRE (node.Uid, node.Name) IS UNIQUE");
                Transaction.Commit();
            }

            using (ConsoleOutput output = new ConsoleOutput())
            {
                model.Execute(true);
                Assert.That(output.GetOutput(), Contains.Substring("CREATE INDEX AccountType_Indexed_RangeIndex FOR (node:AccountType) ON (node.Indexed)"));
                Assert.That(output.GetOutput(), Contains.Substring("CREATE CONSTRAINT AccountType_Unique_UniqueConstraint FOR (node:AccountType) REQUIRE node.Unique IS UNIQUE"));

                using (Transaction.Begin<MockModel>())
                {
                    Assert.That(Transaction.Run("show constraints").ToList().Select(item => item["name"]?.ToString()).Any(item => item == "AccountType_Uid_And_Name_UniqueConstraint"));
                }
            }
        }
#endif

        #endregion

        #region IRefactorEntity ChangeInheritance()

        private class DatastoreEntityBaseWithoutParent : DatastoreModelEx<DatastoreEntityBaseWithoutParent>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseOne")
                  .Abstract(true)
                  .Virtual(true)
                  .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                  .SetKey("Uid")
                  .AddProperty("LastModifiedOn", typeof(DateTime))
                  .SetRowVersionField("LastModifiedOn");

                Entities.New("BaseTwo")
                  .Abstract(true)
                  .Virtual(true)
                  .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                  .SetKey("Uid")
                  .AddProperty("LastModifiedOn", typeof(DateTime))
                  .SetRowVersionField("LastModifiedOn"); ;

                Entities.New("Child", Entities["BaseOne"])
                   .AddProperty("Name", typeof(string), false);
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Child"].Refactor.ChangeInheritance(Entities["BaseTwo"]);
            }
        }

        private class DatastoreEntityBaseWithParent : DatastoreModelEx<DatastoreEntityBaseWithParent>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseOne")
                  .Abstract(true)
                  .Virtual(true)
                  .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                  .SetKey("Uid")
                  .AddProperty("LastModifiedOn", typeof(DateTime))
                  .SetRowVersionField("LastModifiedOn");

                Entities.New("BaseTwo", Entities["BaseOne"]);

                Entities.New("Child", Entities["BaseOne"])
                   .AddProperty("Name", typeof(string), false);
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Child"].Refactor.ChangeInheritance(Entities["BaseTwo"]);
            }
        }

        [Test]
        public void IRefactorChangeInheritance()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DatastoreEntityBaseWithoutParent>().Execute(true));
            Assert.That(exception.Message, Contains.Substring("Specified method is not supported."));

            var model = Connect<DatastoreEntityBaseWithParent>().ExecuteModel(true);

            Assert.AreEqual(model.Entities["Child"].Inherits?.Name, "BaseTwo");
        }

        #endregion

        #region IRefactorEntity ResetFunctionalId
        private class DatastoreEntityResetFunctionalId : DatastoreModelEx<DatastoreEntityResetFunctionalId>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);
                FunctionalId accountId = FunctionalIds.New("Acct", "A_", IdFormat.Hash, 0);

                Entities.New("AccountType", accountId)
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });

                Assert.IsNotNull(Entities["AccountType"].FunctionalId);
                Assert.AreEqual(Entities["AccountType"].FunctionalId, accountId);

            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].Refactor.ResetFunctionalId();
            }
        }

        [Test]
        public void IRefactorEntityResetFunctionalId()
        {
            var model = Connect<DatastoreEntityResetFunctionalId>().ExecuteModel(true);

            Assert.AreEqual(model.Entities["AccountType"].FunctionalId, model.FunctionalIds.Default);
        }
        #endregion

        #region IRefactorEntity CopyValue

        private class DatastoreEntityCopyValue : DatastoreModelEx<DatastoreEntityCopyValue>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("Account")
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .AddProperty("CopyName", typeof(string))
                   .SetFullTextProperty("Name");

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .AddProperty("CopyName", typeof(string))
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Account"].Refactor.CopyValue("Name", "CopyName");
                Assert.Throws<NotSupportedException>(() => Entities["Account"].Refactor.CopyValue("Name", "NonExistentProperty"));
                Assert.Throws<NotSupportedException>(() => Entities["Account"].Refactor.CopyValue("NonExistentProperty", "Name"));
                Assert.Throws<NotSupportedException>(() => Entities["AccountType"].Refactor.CopyValue("Name", "CopyName"));
            }
        }

        [Test]
        public void IRefactorCopyValue()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntityCopyValue>(true).Execute(true);

                Assert.IsTrue(Regex.IsMatch(output.GetOutput(), "Copy properties from Name to CopyName for entity Account"));
            }
        }

        #endregion

        #region IRefactorEntity SetDefaultValue

        private class DatastoreEntitySetDefaultValue : DatastoreModelEx<DatastoreEntitySetDefaultValue>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("Account")
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false)
                   .SetFullTextProperty("Name");
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Account"].Refactor.SetDefaultValue((a) => a.Name = "First Account");

                ArgumentException exception = Assert.Throws<ArgumentException>(() =>
                {
                    Entities["Account"].Refactor.SetDefaultValue((a) => a.Label = "First Account");
                });

                Assert.That(exception.Message, Contains.Substring("The field 'Label' was not present on entity 'Account'."));

            }
        }

        [Test]
        public void IRefactorEntitySetDefaultValue()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntitySetDefaultValue>(true).Execute(true);

                string query = "SetDefaultConstantValue -> Account.Name = 'First Account'";
                Assert.That(output.GetOutput(), Contains.Substring(query));
            }
        }

        #endregion

        #region IRefactorEntity SetFunctionalId
        private class DatastoreEntitySetFunctionalId : DatastoreModelEx<DatastoreEntitySetFunctionalId>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("Account")
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false)
                   .SetFullTextProperty("Name");

                Assert.AreEqual(Entities["Account"].FunctionalId, FunctionalIds.Default);
            }

            [Version(0, 0, 1)]
            public void UpdateFunctionalId()
            {
                FunctionalId account = FunctionalIds.New("Account", "A_", IdFormat.Hash);
                Entities["Account"].Refactor.SetFunctionalId(account);
                Assert.AreEqual(Entities["Account"].FunctionalId, account);
            }

            [Version(0, 0, 2)]
            public void ChnageFunctionalId()
            {
                FunctionalId toChangeFunctionalId = FunctionalIds.New("ChangeAccount", "CA_", IdFormat.Hash);

                Entities["Account"].Refactor.SetFunctionalId(toChangeFunctionalId, ApplyAlgorithm.ReapplyAll);
                Assert.AreEqual(Entities["Account"].FunctionalId, toChangeFunctionalId);
            }
        }
        private class DatastoreEntityInheritedFunctionalId : DatastoreModelEx<DatastoreEntityInheritedFunctionalId>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);
                FunctionalId account = FunctionalIds.New("Account", "A_", IdFormat.Hash);

                Entities.New("BaseAccount", account)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid");

                Entities.New("Account", Entities["BaseAccount"])
                   .AddProperty("Name", typeof(string), false)
                   .SetFullTextProperty("Name");

                Assert.AreEqual(Entities["Account"].FunctionalId, account);
            }

            [Version(0, 0, 1)]
            public void UpdateFunctionalId()
            {
                FunctionalId toChangeFunctionalId = FunctionalIds.New("ChangeAccount", "CA_", IdFormat.Hash);
                Entities["Account"].Refactor.SetFunctionalId(toChangeFunctionalId);
            }
        }

#if NEO4J
        [Test]
        public void IRefactorEntitySetFunctionalId()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntitySetFunctionalId>(true).Execute(true);

                Assert.That(output.GetOutput(), Contains.Substring("Differences for Account (\"A_\" : 1) -> CreateFunctionalId"));
                Assert.That(output.GetOutput(), Contains.Substring("Differences for ChangeAccount (\"CA_\" : 1) -> CreateFunctionalId"));
            }

            TearDown();

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                Connect<DatastoreEntityInheritedFunctionalId>().Execute(true);
            });

            Assert.That(exception.Message, Contains.Substring("The entity 'Account' already inherited a functional id 'A_ (Account)', you cannot assign another one."));
        }
#endif

        #endregion
    }
#if (NEO4J || MEMGRAPH) && NET10_0_OR_GREATER
    public class CommitAcknowledgementProxy : System.Reflection.DispatchProxy
    {
        public object Inner { get; set; } = null!;
        public Blueprint41.Persistence.DriverTransaction Wrapper { get; set; } = null!;

        public bool Armed { get; set; }

        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
        {
            object? result = targetMethod!.Invoke(Inner, args);
            if (targetMethod.Name == "RunAsync" && args?.FirstOrDefault() is string query &&
                query.IndexOf("RefactorVersion", StringComparison.Ordinal) >= 0)
                Armed = true;
            if (targetMethod.Name != "CommitAsync" || !Armed)
                return result;

            Armed = false;
            return ThrowAfterCommit((System.Threading.Tasks.Task)result!);
        }

        private async System.Threading.Tasks.Task ThrowAfterCommit(System.Threading.Tasks.Task commit)
        {
            await commit.ConfigureAwait(false);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Blueprint41.Persistence.DriverTransaction).GetProperty("_instance", flags)!.SetValue(Wrapper, Inner);
            throw new System.IO.IOException("simulated commit acknowledgement loss");
        }
    }
#endif
}
