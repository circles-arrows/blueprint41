using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Blueprint41.Blocking;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests.Blocking
{
    [TestFixture]
    internal class TestUpgradeLock : TestBase
    {
        private static readonly ManualResetEventSlim entered = new ManualResetEventSlim();
        private static readonly ManualResetEventSlim resume = new ManualResetEventSlim();
        private static int scriptRuns;
        private static bool skipConversionProgress;
        private static bool failAfterConversionProgress;

        public static void ConversionProgressScript(DatastoreModel model)
        {
            if (skipConversionProgress)
                return;

            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            object upgradeLock = lockType.GetMethod("CurrentFor", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.Invoke(null, new object[] { model })!;
            object script = typeof(DatastoreModel).GetProperty("CurrentUpgradeScript", flags)!.GetValue(model)!;
            var identity = ((string Version, string Fingerprint))typeof(PersistenceProvider).GetMethod("GetConversionScriptIdentity", flags)!.Invoke(model.PersistenceProvider, new[] { script })!;
            const string signature = "replay-test-operation";
            object recovery = lockType.GetProperty("Recovery", flags)!.GetValue(upgradeLock)!;
            Type recoveryType = recovery.GetType();
            recoveryType.GetMethod("BeginBatchedScript", flags)!.Invoke(recovery, new object[] { identity.Version, identity.Fingerprint });
            var progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))recoveryType.GetMethod("GetConversionProgress", flags)!.Invoke(recovery, new object[] { identity.Version, identity.Fingerprint, signature })!;
            if (progress.IsNew)
            {
                recoveryType.GetMethod("StartConversion", flags)!.Invoke(recovery, new object[] { progress.OperationKey, identity.Version, identity.Fingerprint, signature });
                recoveryType.GetMethod("SetConversionPhase", flags)!.Invoke(recovery, new object[] { progress.OperationKey, identity.Version, signature, "Phase2" });
                recoveryType.GetMethod("SetConversionPhase", flags)!.Invoke(recovery, new object[] { progress.OperationKey, identity.Version, signature, "Done" });
            }
            if (failAfterConversionProgress)
                throw new InvalidOperationException("Failure after completed conversion progress");
        }

        public static void BlockingScript(DatastoreModel model)
        {
            if (TransactionBase.Current is null)
                return;

            int run = Interlocked.Increment(ref scriptRuns);
            Transaction.Run("CREATE (:UpgradeLockTest {run: $run})", new Dictionary<string, object?> { { "run", run } }).Consume();
            if (run == 1)
            {
                entered.Set();
                if (!resume.Wait(TimeSpan.FromSeconds(60)))
                    throw new TimeoutException("The upgrade test was not released.");
            }
        }

        private static void ExecuteScript(MockModel model)
        {
            ((IDatastoreUnitTesting)model).Execute(true, typeof(TestUpgradeLock).GetMethod(nameof(BlockingScript)));
        }

        private static void SetExpiry(MockModel model, long expiry)
        {
            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.expiresAt = $expiry", new Dictionary<string, object?> { { "expiry", expiry } }).Consume();
        }

        private static string? ReadOwner(MockModel model)
        {
            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                return session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.owner AS owner").First()["owner"].As<string?>();
        }

        private static long Count(MockModel model, string label)
        {
            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                return session.Run("MATCH (n:" + label + ") RETURN count(n) AS count").First()["count"].As<long>();
        }

        [Test]
        public void UncertainCommitPoisonsUpgradeLockFrameworkOperations()
        {
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            object upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { MockModel.Model }, null)!;
            lockType.GetMethod("MarkCommitOutcomeUncertain", flags)!.Invoke(upgradeLock, null);

            var acquisition = Assert.Throws<System.Reflection.TargetInvocationException>(() => lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null));
            Assert.That(acquisition!.InnerException!.Message, Does.Contain("outcome is uncertain"));

            var renewal = Assert.Throws<System.Reflection.TargetInvocationException>(() => lockType.GetMethod("Renew", flags)!.Invoke(upgradeLock, null));
            Assert.That(renewal!.InnerException!.Message, Does.Contain("outcome is uncertain"));

            object recovery = lockType.GetProperty("Recovery", flags)!.GetValue(upgradeLock)!;
            var progress = Assert.Throws<System.Reflection.TargetInvocationException>(() =>
                recovery.GetType().GetMethod("BeginBatchedScript", flags)!.Invoke(recovery, new object[] { "1.2.3", "fingerprint" }));
            Assert.That(progress!.InnerException!.Message, Does.Contain("outcome is uncertain"));
        }

        [Test]
        public void ConversionProgressRejectsMissingReplayAndClearsAfterVersionCommit()
        {
            Connect<MockModel>().Execute(true);
            var method = typeof(TestUpgradeLock).GetMethod(nameof(ConversionProgressScript))!;
            try
            {
                failAfterConversionProgress = true;
                var failedModel = Connect<MockModel>(teardown: false);
                var first = Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)failedModel).Execute(true, method));
                Assert.That(first!.ToString(), Does.Contain("Failure after completed conversion progress"));

                using (DriverSession session = failedModel.PersistenceProvider.Driver.Session(config =>
                {
                    if (failedModel.PersistenceProvider.Database is not null)
                        config.WithDatabase(failedModel.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS Count").First()["Count"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }

                failAfterConversionProgress = false;
                skipConversionProgress = true;
                var changedModel = Connect<MockModel>(teardown: false);
                var mismatch = Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)changedModel).Execute(true, method));
                Assert.That(mismatch!.ToString(), Does.Contain("missing or additional conversion operations"));

                using (DriverSession session = changedModel.PersistenceProvider.Driver.Session(config =>
                {
                    if (changedModel.PersistenceProvider.Database is not null)
                        config.WithDatabase(changedModel.PersistenceProvider.Database);
                }))
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();

                skipConversionProgress = false;
                var retryModel = Connect<MockModel>(teardown: false);
                ((IDatastoreUnitTesting)retryModel).Execute(true, method);
                using (DriverSession session = retryModel.PersistenceProvider.Driver.Session(config =>
                {
                    if (retryModel.PersistenceProvider.Database is not null)
                        config.WithDatabase(retryModel.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS Patch").First()["Patch"].As<long>(), Is.EqualTo(1));
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS Count").First()["Count"].As<long?>(), Is.Null);
                }
            }
            finally
            {
                skipConversionProgress = false;
                failAfterConversionProgress = false;
            }
        }

        [Test]
        public void CommittedConversionProgressIsReconciledOnNextAcquisition()
        {
            Connect<MockModel>().Execute(true);
            var model = Connect<MockModel>(teardown: false);
            try
            {
                failAfterConversionProgress = true;
                var method = typeof(TestUpgradeLock).GetMethod(nameof(ConversionProgressScript))!;
                Assert.Throws<InvalidOperationException>(() => ((IDatastoreUnitTesting)model).Execute(true, method));
                using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
                {
                    if (model.PersistenceProvider.Database is not null)
                        config.WithDatabase(model.PersistenceProvider.Database);
                }))
                {
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS Count").First()["Count"].As<long>(), Is.EqualTo(1));
                    session.Run("MATCH (n:RefactorVersion) SET n.Patch = 1").Consume();
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
                }
                failAfterConversionProgress = false;
                var retry = Connect<MockModel>(teardown: false);
                retry.Execute(true);
                using (DriverSession session = retry.PersistenceProvider.Driver.Session(config =>
                {
                    if (retry.PersistenceProvider.Database is not null)
                        config.WithDatabase(retry.PersistenceProvider.Database);
                }))
                    Assert.That(session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.conversionCount AS Count").First()["Count"].As<long?>(), Is.Null);
            }
            finally
            {
                skipConversionProgress = false;
                failAfterConversionProgress = false;
            }
        }

        [Test]
        public void Neo4jLockCycleIsRecognizedAsRetryableConflict()
        {
            Type type = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", throwOnError: true)!;
            var isConflict = type.GetMethod("IsConflict", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
            var cycle = new InvalidOperationException("ForsetiClient can't acquire ExclusiveLock on NODE because holders of that lock are waiting for ForsetiClient.");
            var other = new InvalidOperationException("can't acquire a lock because access was denied");
            Assert.That(isConflict.Invoke(null, new object[] { cycle }), Is.True);
            Assert.That(isConflict.Invoke(null, new object[] { other }), Is.False);
        }

        [Test]
        public void ExecutingAnotherInstanceDoesNotMarkRegisteredModelExecuted()
        {
            MockModel registered = Connect<MockModel>(teardown: false);
            MockModel other = Connect<MockModel>(teardown: false);
            DatastoreModel[] previous;
            lock (DatastoreModel.RegisteredModels)
            {
                previous = DatastoreModel.RegisteredModels.Where(model => model.GetType() == typeof(MockModel)).ToArray();
                DatastoreModel.RegisteredModels.RemoveAll(model => model.GetType() == typeof(MockModel));
                DatastoreModel.RegisteredModels.Add(registered);
            }
            try
            {
                other.Execute(true);
                Assert.That(registered.HasExecuted, Is.False);
                registered.Execute(true);
                Assert.That(registered.HasExecuted, Is.True);
                Assert.That(ReadOwner(registered), Is.Null);
            }
            finally
            {
                lock (DatastoreModel.RegisteredModels)
                {
                    DatastoreModel.RegisteredModels.Remove(registered);
                    DatastoreModel.RegisteredModels.AddRange(previous);
                }
            }
        }

        [Test]
        public void NewVersionNodeDoesNotMarkFirstScriptCompleted()
        {
            MockModel model = Connect<MockModel>();
            model.Execute(true);

            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                var record = session.Run("MATCH (n:RefactorVersion) RETURN count(n) AS count, max(n.Major) AS major, max(n.Minor) AS minor, max(n.Patch) AS patch").First();
                Assert.That(record["count"].As<long>(), Is.EqualTo(1));
                Assert.That(record["major"].As<long>(), Is.EqualTo(0));
                Assert.That(record["minor"].As<long>(), Is.EqualTo(0));
                Assert.That(record["patch"].As<long>(), Is.EqualTo(0));
            }
        }

        [TestCase("MATCH (n:RefactorVersion) REMOVE n.Patch", "invalid or incomplete script version")]
        [TestCase("CREATE (:RefactorVersion)", "exactly one RefactorVersion node")]
        public void InvalidVersionRecordStopsUpgrade(string cypher, string expectedMessage)
        {
            MockModel model = Connect<MockModel>(teardown: false);
            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                session.Run(cypher).Consume();

            var error = Assert.Throws<InvalidOperationException>(() => model.Execute(true));
            Assert.That(error!.Message, Does.Contain(expectedMessage));
            Assert.That(model.HasExecuted, Is.False);
        }

        [Test]
        public void ConversionBatchCannotSeeUncommittedScriptData()
        {
            MockModel model = Connect<MockModel>(teardown: false);
            using (DriverSession scriptSession = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            using (DriverSession batchSession = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                using (DriverTransaction transaction = scriptSession.BeginTransaction())
                {
                    transaction.Run("CREATE (:ConversionVisibilityTest {value: 'before'})").Consume();
                    Assert.That(batchSession.Run("MATCH (n:ConversionVisibilityTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
                    transaction.Commit();
                }
                Assert.That(batchSession.Run("MATCH (n:ConversionVisibilityTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
            }
        }

        [Test]
        public void LockMarkerProgressDoesNotConflictWithScriptVersionCommit()
        {
            MockModel model = Connect<MockModel>(teardown: false);
            using (DriverSession scriptSession = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            using (DriverSession batchSession = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                using (DriverTransaction transaction = scriptSession.BeginTransaction())
                {
                    Assert.That(transaction.Run("RETURN 1 AS value").First()["value"].As<long>(), Is.EqualTo(1));
                    batchSession.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.ConversionProgress = 'Done'").Consume();
                    transaction.Run("MATCH (n:RefactorVersion) SET n.Patch = 1").Consume();
                    transaction.Commit();
                }
                Assert.That(batchSession.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Assert.That(batchSession.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.ConversionProgress AS progress").First()["progress"].As<string>(), Is.EqualTo("Done"));
            }
        }

#if MEMGRAPH
        [Test]
        public void ProgressUpdateConflictsWithOpenReadCommittedScriptTransaction()
        {
            MockModel model = Connect<MockModel>(teardown: false);
            using (DriverSession scriptSession = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            using (DriverSession batchSession = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
            {
                scriptSession.Run("SET NEXT TRANSACTION ISOLATION LEVEL READ COMMITTED").Consume();
                using (DriverTransaction transaction = scriptSession.BeginTransaction())
                {
                    Assert.That(transaction.Run("RETURN 1 AS value").First()["value"].As<long>(), Is.EqualTo(1));
                    batchSession.Run("MATCH (n:RefactorVersion) SET n.ConversionProgress = 'Done'").Consume();
                    Assert.That(transaction.Run("MATCH (n:RefactorVersion) RETURN n.ConversionProgress AS progress").First()["progress"].As<string>(), Is.EqualTo("Done"));
                    var error = Assert.Throws<AggregateException>(() => transaction.Run("MATCH (n:RefactorVersion) SET n.Patch = 1 REMOVE n.ConversionProgress").Consume());
                    Assert.That(error!.GetBaseException().Message, Does.Contain("conflicting transactions"));
                }
            }
        }
#endif

        [Test]
        public void InvalidLeaseDoesNotClaimMarker()
        {
            MockModel model = Connect<MockModel>(teardown: false);
            model.PersistenceProvider.AdvancedConfig!.UpgradeLockLeaseDuration = TimeSpan.Zero;
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Execute(true));
            Assert.That(ReadOwner(model), Is.Null);
            Assert.That(model.HasExecuted, Is.False);
        }

        [Test]
        public void RepeatedExecuteDoesNotLeaveFailedMarker()
        {
            MockModel model = Connect<MockModel>(teardown: false);
            model.Execute(true);
            Assert.Throws<InvalidOperationException>(() => model.Execute(true));
            Assert.That(ReadOwner(model), Is.Null);
            Assert.That(model.HasExecuted, Is.True);
        }

        [Test]
        public void WaiterTimesOutWithoutDisturbingActiveOwner()
        {
            entered.Reset();
            resume.Reset();
            scriptRuns = 0;
            MockModel owner = Connect<MockModel>(teardown: false);
            MockModel waiter = Connect<MockModel>(teardown: false);
            waiter.PersistenceProvider.AdvancedConfig!.UpgradeLockWaitTimeout = TimeSpan.FromSeconds(1);
            Task ownerTask = Task.Run(() => ExecuteScript(owner));
            try
            {
                Assert.That(entered.Wait(TimeSpan.FromSeconds(60)), Is.True);
                string? originalOwner = ReadOwner(owner);
                Assert.That(originalOwner, Is.Not.Null);
                Assert.Throws<TimeoutException>(() => ExecuteScript(waiter));
                Assert.That(ReadOwner(owner), Is.EqualTo(originalOwner));
                Assert.That(scriptRuns, Is.EqualTo(1));
                resume.Set();
                Assert.That(ownerTask.Wait(TimeSpan.FromSeconds(60)), Is.True);
                ExecuteScript(waiter);
                Assert.That(Count(owner, "UpgradeLockTest"), Is.EqualTo(1));
            }
            finally
            {
                resume.Set();
                ownerTask.Wait(TimeSpan.FromSeconds(60));
            }
        }

        [Test]
        public void ExpiredOwnerCanContinueAfterWaiterFails()
        {
            entered.Reset();
            resume.Reset();
            scriptRuns = 0;
            MockModel owner = Connect<MockModel>(teardown: false);
            MockModel waiter = Connect<MockModel>(teardown: false);
            waiter.PersistenceProvider.AdvancedConfig!.UpgradeLockWaitTimeout = TimeSpan.FromSeconds(10);
            Task ownerTask = Task.Run(() => ExecuteScript(owner));
            try
            {
                Assert.That(entered.Wait(TimeSpan.FromSeconds(60)), Is.True, "Owner did not reach the script.");
                SetExpiry(owner, 0);
                var error = Assert.Throws<InvalidOperationException>(() => ExecuteScript(waiter));
                Assert.That(error!.Message, Does.Contain("expired"));
                resume.Set();
                Assert.That(ownerTask.Wait(TimeSpan.FromSeconds(60)), Is.True);
                ExecuteScript(waiter);
                Assert.That(Count(owner, "UpgradeLockTest"), Is.EqualTo(1));
                Assert.That(Count(owner, "BP41DbUpgradeLock"), Is.EqualTo(1));
                Assert.That(ReadOwner(owner), Is.Null);
            }
            finally
            {
                resume.Set();
                ownerTask.Wait(TimeSpan.FromSeconds(60));
            }
        }

        [Test]
        public void TakeoverRollsBackDisplacedOwnersOpenTransaction()
        {
            entered.Reset();
            resume.Reset();
            scriptRuns = 0;
            MockModel owner = Connect<MockModel>(teardown: false);
            MockModel successor = Connect<MockModel>(teardown: false);
            successor.PersistenceProvider.AdvancedConfig!.AllowExpiredUpgradeLockTakeover = true;
            Task ownerTask = Task.Run(() => ExecuteScript(owner));
            Task? successorTask = null;
            try
            {
                Assert.That(entered.Wait(TimeSpan.FromSeconds(60)), Is.True, "Owner did not reach the script.");
                string? originalOwner = ReadOwner(owner);
                SetExpiry(owner, 0);
                successorTask = Task.Run(() => ExecuteScript(successor));
                Assert.That(SpinWait.SpinUntil(() => ReadOwner(owner) != originalOwner, TimeSpan.FromSeconds(60)), Is.True, "Successor did not take ownership.");
                resume.Set();
                var error = Assert.Throws<AggregateException>(() => ownerTask.Wait(TimeSpan.FromSeconds(60)));
                Assert.That(error!.ToString(), Does.Contain("ownership was lost"));
                Assert.That(successorTask.Wait(TimeSpan.FromSeconds(60)), Is.True);
                Assert.That(Count(owner, "UpgradeLockTest"), Is.EqualTo(1));
                Assert.That(scriptRuns, Is.EqualTo(2));
                Assert.That(ReadOwner(owner), Is.Null);
            }
            finally
            {
                resume.Set();
                try { ownerTask.Wait(TimeSpan.FromSeconds(60)); } catch (AggregateException) { }
                if (successorTask is not null && !successorTask.IsCompleted)
                    successorTask.Wait(TimeSpan.FromSeconds(60));
            }
        }

        [Test]
        public void SimultaneousColdStartsCreateOneMarkerAndRunScriptOnce()
        {
            entered.Reset();
            resume.Reset();
            scriptRuns = 0;
            MockModel[] models = Enumerable.Range(0, 3).Select(_ => Connect<MockModel>(teardown: false)).ToArray();
            TearDown();
            using (var start = new ManualResetEventSlim())
            {
                Task[] tasks = models.Select(model => Task.Run(() => { start.Wait(); ExecuteScript(model); })).ToArray();
                try
                {
                    start.Set();
                    Assert.That(entered.Wait(TimeSpan.FromSeconds(120)), Is.True, "No upgrader reached the script.");
                    resume.Set();
                    Assert.That(Task.WaitAll(tasks, TimeSpan.FromSeconds(120)), Is.True);
                    Assert.That(scriptRuns, Is.EqualTo(1));
                    Assert.That(Count(models[0], "UpgradeLockTest"), Is.EqualTo(1));
                    Assert.That(Count(models[0], "BP41DbUpgradeLock"), Is.EqualTo(1));
                    Assert.That(ReadOwner(models[0]), Is.Null);
                    string? database = models[0].PersistenceProvider.Database;
                    using (DriverSession session = models[0].PersistenceProvider.Driver.Session(config =>
                    {
                        if (database is not null)
                            config.WithDatabase(database);
                    }))
                    {
                        Assert.Catch(() => session.Run("CREATE (:BP41DbUpgradeLock {key: 'upgrade'})").Consume());
                    }
                }
                finally
                {
                    resume.Set();
                    Task.WaitAll(tasks, TimeSpan.FromSeconds(120));
                }
            }
        }
    }
}
