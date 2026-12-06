using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Events;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestTransactionBeforeEvents
    {
        [TestCase(false)]
        [TestCase(true)]
        public void BlockingCommitRunsFinalFlushOnlyWhenBeforeCommitHandlerRuns(bool beforeCommit)
        {
            var transaction = CreateTransaction<Transaction>();
            transaction.RequireMatchingBeforeFlushHandlers = false;
            transaction.RequireMatchingBeforeCommitHandlers = false;
            var order = new List<string>();
            transaction.OnBeforeFlush += (sender, args) =>
            {
                Assert.That(sender, Is.SameAs(transaction));
                Assert.That(args.PendingEntities, Is.Empty);
                var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "RollbackCore"));
                Assert.That(error!.InnerException!.Message, Does.Contain("transaction event handler"));
                order.Add("flush");
            };
            if (beforeCommit)
                transaction.OnBeforeCommit += (_, args) => { args.TransactionData["from commit"] = true; order.Add("commit"); };
            transaction.RequireMatchingAfterCommitHandlers = false;
            transaction.OnAfterCommit += args =>
            {
                Assert.That(args.TransactionData.ContainsKey("from commit"), Is.EqualTo(beforeCommit));
                order.Add("after");
            };

            Invoke(transaction, "CommitCore");

            Assert.That(order, Is.EqualTo(beforeCommit ? new[] { "flush", "commit", "flush", "after" } : new[] { "flush", "after" }));
        }

        [Test]
        public async Task AsyncCommitAwaitsBeforeHandlersAndFinalFlush()
        {
            var transaction = CreateTransaction<AsyncTransaction>();
            transaction.RequireMatchingBeforeFlushHandlers = false;
            transaction.RequireMatchingBeforeCommitHandlers = false;
            transaction.RequireMatchingAfterCommitHandlers = false;
            var order = new List<string>();
            transaction.OnBeforeFlushAsync += async (sender, args) =>
            {
                Assert.That(sender, Is.SameAs(transaction));
                Assert.That(args.PendingEntities, Is.Empty);
                order.Add("flush-start");
                await Task.Yield();
                order.Add("flush-end");
            };
            transaction.OnBeforeCommitAsync += async (_, args) =>
            {
                order.Add("commit-start");
                await Task.Yield();
                args.TransactionData["value"] = 1;
                order.Add("commit-end");
            };
            transaction.OnAfterCommitAsync += args =>
            {
                Assert.That(args.TransactionData["value"], Is.EqualTo(1));
                order.Add("after");
                return Task.CompletedTask;
            };

            await (Task)Invoke(transaction, "CommitCoreAsync")!;

            Assert.That(order, Is.EqualTo(new[] { "flush-start", "flush-end", "commit-start", "commit-end", "flush-start", "flush-end", "after" }));
        }

        [Test]
        public void BeforeHandlerFailureIsNotRetriedEvenWhenItLooksLikeALockFailure()
        {
            var transaction = CreateTransaction<Transaction>();
            transaction.RequireMatchingBeforeFlushHandlers = false;
            int count = 0;
            transaction.OnBeforeFlush += (_, _) => { count++; throw new InvalidOperationException("can't acquire ExclusiveLock"); };

            var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "CommitCore"));

            Assert.That(error!.InnerException!.Message, Is.EqualTo("can't acquire ExclusiveLock"));
            Assert.That(count, Is.EqualTo(1));
            Assert.That(transaction.InTransaction, Is.True);
        }

        [Test]
        public void BeforeFlushSnapshotsOnlyPendingEntitiesAndRecalculatesAfterMutation()
        {
            var transaction = CreateTransaction<Transaction>();
            transaction.RequireMatchingBeforeFlushHandlers = false;
            var current = (AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            try
            {
                current.Value = new Stack<TransactionBase>();
                current.Value.Push(transaction);
                var pending = new Datastore.Manipulation.Sync.Person { Name = "pending" };
                var unchanged = new Datastore.Manipulation.Sync.Person();
                IReadOnlyList<OGM>? firstSnapshot = null;
                int calls = 0;
                transaction.OnBeforeFlush += (_, args) =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        firstSnapshot = args.PendingEntities;
                        Assert.That(firstSnapshot, Is.EquivalentTo(new[] { pending }));
                        unchanged.Name = "changed by handler";
                    }
                    else
                    {
                        Assert.That(args.PendingEntities, Is.EquivalentTo(new[] { pending, unchanged }));
                        Assert.That(firstSnapshot, Is.EquivalentTo(new[] { pending }));
                    }
                };

                MethodInfo raise = typeof(TransactionBase).GetMethod("RaiseBeforeEvent", BindingFlags.Instance | BindingFlags.NonPublic)!;
                raise.Invoke(transaction, new object[] { EventTypeEnum.OnBeforeFlush });
                raise.Invoke(transaction, new object[] { EventTypeEnum.OnBeforeFlush });
                Assert.That(calls, Is.EqualTo(2));
            }
            finally
            {
                current.Value = previous;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task LiveAsyncBeginCanAddAnEntityDuringTheFirstFlush(bool valid)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_EVENT_TESTS") != "1")
                Assert.Ignore("Set BLUEPRINT41_RUN_LIVE_EVENT_TESTS=1 to run live database integration tests; Neo4j functional IDs are consumed even on rollback.");

            Driver.Configure<Neo4j.Driver.IDriver>();
            await using var driver = Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD));
            var transaction = CreateTransaction<AsyncTransaction>();
            string? database = DatabaseConnectionSettings.DATA_BASE;
            DriverSession session = database is null ? driver.Session() : driver.Session(config => config.WithDatabase(database));
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            var current = (AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            PersistenceProvider provider = transaction.PersistenceProvider;
            PropertyInfo uriProperty = typeof(PersistenceProvider).GetProperty("Uri")!;
            object? previousUri = uriProperty.GetValue(provider);
            string previousVersion = provider.Version;
            int previousMajor = provider.Major;
            object? previousTranslator = typeof(PersistenceProvider).GetField("_translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider);
            Datastore.Manipulation.Async.Person? added = null;
            Func<AsyncTransaction, TransactionEventArgs, Task> begin = (_, _) =>
            {
                added = new Datastore.Manipulation.Async.Person { Name = "created by begin" };
                return Task.CompletedTask;
            };
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            TransactionBase.OnBeginAsync += begin;
            try
            {
                InitializeLiveProvider(provider, session);
                current.Value = new Stack<TransactionBase>();
                current.Value.Push(transaction);
                uriProperty.SetValue(provider, new Uri(DatabaseConnectionSettings.URI));
                var original = new Datastore.Manipulation.Async.Person { Name = "created before flush" };
                if (!valid)
                {
                    original.Name = null!;
                    Assert.ThrowsAsync<PersistenceException>(async () => await (Task)Invoke(transaction, "FlushCoreAsync")!);
                    Assert.That(added, Is.Null);
                    Assert.That(GetDriverField(transaction), Is.Null);
                    return;
                }

                await (Task)Invoke(transaction, "FlushCoreAsync")!;

                Assert.That(original.PersistenceState, Is.EqualTo(PersistenceState.Persisted));
                Assert.That(added, Is.Not.Null);
                Assert.That(added!.PersistenceState, Is.EqualTo(PersistenceState.Persisted));
                Assert.That(original.Uid, Is.Not.Null.And.Not.Empty);
                Assert.That(added.Uid, Is.Not.Null.And.Not.Empty.And.Not.EqualTo(original.Uid));
                var parameters = new Dictionary<string, object?> { ["first"] = original.Uid, ["second"] = added.Uid };
                var result = await ((IStatementRunnerAsync)transaction).RunAsync("MATCH (n:Person) WHERE n.Uid = $first OR n.Uid = $second RETURN count(n) AS count", parameters);
                var row = await result.FirstAsync();
                Assert.That(row["count"].As<long>(), Is.EqualTo(2));
            }
            finally
            {
                TransactionBase.OnBeginAsync -= begin;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
                try
                {
                    await (Task)Invoke(transaction, "CleanupAsync")!;
                }
                finally
                {
                    current.Value = previous;
                    uriProperty.SetValue(provider, previousUri);
                    SetProviderVersion(provider, previousVersion, previousMajor, previousTranslator);
                }
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LiveBlockingBeginCanAddAnEntityDuringTheFirstFlush(bool valid)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_EVENT_TESTS") != "1")
                Assert.Ignore("Set BLUEPRINT41_RUN_LIVE_EVENT_TESTS=1 to run live database integration tests; Neo4j functional IDs are consumed even on rollback.");

            Driver.Configure<Neo4j.Driver.IDriver>();
            using var driver = Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD));
            var transaction = CreateTransaction<Transaction>();
            string? database = DatabaseConnectionSettings.DATA_BASE;
            DriverSession session = database is null ? driver.Session() : driver.Session(config => config.WithDatabase(database));
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            var current = (AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            PersistenceProvider provider = transaction.PersistenceProvider;
            PropertyInfo uriProperty = typeof(PersistenceProvider).GetProperty("Uri")!;
            object? previousUri = uriProperty.GetValue(provider);
            string previousVersion = provider.Version;
            int previousMajor = provider.Major;
            object? previousTranslator = typeof(PersistenceProvider).GetField("_translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider);
            Datastore.Manipulation.Sync.Person? added = null;
            Action<Transaction, TransactionEventArgs> begin = (_, _) => added = new Datastore.Manipulation.Sync.Person { Name = "created by begin" };
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            TransactionBase.OnBegin += begin;
            try
            {
                InitializeLiveProvider(provider, session);
                current.Value = new Stack<TransactionBase>();
                current.Value.Push(transaction);
                uriProperty.SetValue(provider, new Uri(DatabaseConnectionSettings.URI));
                var original = new Datastore.Manipulation.Sync.Person { Name = "created before flush" };
                if (!valid)
                {
                    original.Name = null!;
                    var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "FlushCore"));
                    Assert.That(error!.InnerException, Is.TypeOf<PersistenceException>());
                    Assert.That(added, Is.Null);
                    Assert.That(GetDriverField(transaction), Is.Null);
                    return;
                }

                Invoke(transaction, "FlushCore");

                Assert.That(original.PersistenceState, Is.EqualTo(PersistenceState.Persisted));
                Assert.That(added, Is.Not.Null);
                Assert.That(added!.PersistenceState, Is.EqualTo(PersistenceState.Persisted));
                Assert.That(original.Uid, Is.Not.Null.And.Not.Empty);
                Assert.That(added.Uid, Is.Not.Null.And.Not.Empty.And.Not.EqualTo(original.Uid));
                var parameters = new Dictionary<string, object?> { ["first"] = original.Uid, ["second"] = added.Uid };
                var row = ((IStatementRunner)transaction).Run("MATCH (n:Person) WHERE n.Uid = $first OR n.Uid = $second RETURN count(n) AS count", parameters).First();
                Assert.That(row["count"].As<long>(), Is.EqualTo(2));
            }
            finally
            {
                TransactionBase.OnBegin -= begin;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
                try
                {
                    Invoke(transaction, "Cleanup");
                }
                finally
                {
                    current.Value = previous;
                    uriProperty.SetValue(provider, previousUri);
                    SetProviderVersion(provider, previousVersion, previousMajor, previousTranslator);
                }
            }
        }

        [Test]
        public async Task LiveFinalFlushPersistsBeforeCommitChangesBeforeRollback()
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_EVENT_TESTS") != "1")
                Assert.Ignore("Set BLUEPRINT41_RUN_LIVE_EVENT_TESTS=1 to run live database integration tests; Neo4j functional IDs are consumed even on rollback.");

            Driver.Configure<Neo4j.Driver.IDriver>();
            await using var driver = Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD));
            var transaction = new FailingCommitAsyncTransaction();
            GC.SuppressFinalize(transaction);
            string? database = DatabaseConnectionSettings.DATA_BASE;
            DriverSession session = database is null ? driver.Session() : driver.Session(config => config.WithDatabase(database));
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(transaction, EventOptions.AllEvents);
            var current = (AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            PersistenceProvider provider = transaction.PersistenceProvider;
            PropertyInfo uriProperty = typeof(PersistenceProvider).GetProperty("Uri")!;
            object? previousUri = uriProperty.GetValue(provider);
            string previousVersion = provider.Version;
            int previousMajor = provider.Major;
            object? previousTranslator = typeof(PersistenceProvider).GetField("_translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider);
            transaction.RequireMatchingBeforeCommitHandlers = false;
            transaction.RequireMatchingBeforeFlushHandlers = false;
            try
            {
                InitializeLiveProvider(provider, session);
                current.Value = new Stack<TransactionBase>();
                current.Value.Push(transaction);
                uriProperty.SetValue(provider, new Uri(DatabaseConnectionSettings.URI));
                var person = new Datastore.Manipulation.Async.Person { Name = "initial" };
                int flushEvents = 0;
                transaction.OnBeforeFlushAsync += (_, args) =>
                {
                    Assert.That(args.PendingEntities, Is.EquivalentTo(new[] { person }));
                    flushEvents++;
                    return Task.CompletedTask;
                };
                transaction.OnBeforeCommitAsync += (_, _) =>
                {
                    Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.Persisted));
                    person.Name = "changed in before commit";
                    return Task.CompletedTask;
                };

                var error = Assert.ThrowsAsync<InvalidOperationException>(async () => await transaction.CommitForTest());
                Assert.That(error!.Message, Is.EqualTo("stop before driver commit"));
                Assert.That(flushEvents, Is.EqualTo(2));
                Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.Persisted));
                Assert.That(person.Uid, Is.Not.Null.And.Not.Empty);
                var result = await ((IStatementRunnerAsync)transaction).RunAsync("MATCH (n:Person {Uid: $key}) RETURN n.Name AS name", new Dictionary<string, object?> { ["key"] = person.Uid });
                var row = await result.FirstAsync();
                Assert.That(row["name"].As<string>(), Is.EqualTo("changed in before commit"));
            }
            finally
            {
                try
                {
                    await (Task)Invoke(transaction, "CleanupAsync")!;
                }
                finally
                {
                    current.Value = previous;
                    uriProperty.SetValue(provider, previousUri);
                    SetProviderVersion(provider, previousVersion, previousMajor, previousTranslator);
                }
            }
        }

        private static void InitializeLiveProvider(PersistenceProvider provider, DriverSession session)
        {
            if (!provider.IsNeo4j)
                return;

            var metadata = session.Run("CALL dbms.components() YIELD versions UNWIND versions AS version RETURN version");
            string version = metadata.First()["version"].As<string>();
            metadata.Consume();
            SetProviderVersion(provider, version, int.Parse(version.Split('.')[0]), null);

            var definitions = session.Run("CALL blueprint41.functionalid.list() YIELD Label WHERE Label = 'Shared' RETURN count(*) AS count");
            long count = definitions.First()["count"].As<long>();
            definitions.Consume();
            if (count == 0)
                session.Run("CALL blueprint41.functionalid.create('Shared', '0', 0)").Consume();
        }

        private static void SetProviderVersion(PersistenceProvider provider, string version, int major, object? translator)
        {
            typeof(PersistenceProvider).GetProperty(nameof(PersistenceProvider.Version))!.SetValue(provider, version);
            typeof(PersistenceProvider).GetProperty(nameof(PersistenceProvider.Major))!.SetValue(provider, major);
            typeof(PersistenceProvider).GetField("_translator", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(provider, translator);
        }

        private sealed class FailingCommitAsyncTransaction : AsyncTransaction
        {
            private int flushCount;
            public FailingCommitAsyncTransaction() : base(MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null) { }
            public Task CommitForTest() => CommitCoreAsync();
            protected override async Task FlushAsyncInternal()
            {
                await base.FlushAsyncInternal();
                if (++flushCount == 2)
                    throw new InvalidOperationException("stop before driver commit");
            }
        }

        private static object? GetDriverField(TransactionBase transaction) =>
            typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction);

        private static T CreateTransaction<T>() where T : TransactionBase
        {
            var transaction = (T)Activator.CreateInstance(typeof(T), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
#pragma warning disable SYSLIB0050
            var session = (DriverSession)FormatterServices.GetUninitializedObject(typeof(DriverSession));
#pragma warning restore SYSLIB0050
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(transaction, EventOptions.AllEvents);
            return transaction;
        }

        private static object? Invoke(TransactionBase transaction, string method) =>
            typeof(TransactionBase).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null);
    }
}
