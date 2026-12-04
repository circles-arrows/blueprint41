using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Events;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

using SyncModel = Datastore.Manipulation.Sync;
using AsyncModel = Datastore.Manipulation.Async;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Committed lifecycle scenarios against a real database. The database is wiped between tests by <see cref="TestBase"/>.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestTransactionCommitIntegration : TestBase
    {
        [Test]
        public void BlockingBeforeCommitEntitiesAreCommittedAndKeepExplicitKeys()
        {
            string? afterCommitState = null;
            using (Transaction transaction = Transaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                transaction.RequireMatchingBeforeFlushHandlers = false;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.RequireMatchingAfterCommitHandlers = false;
                _ = new SyncModel.Person { Uid = "explicit-initial", Name = "initial" };
                transaction.OnBeforeCommit += (sender, args) =>
                {
                    _ = new SyncModel.Person { Uid = "explicit-handler", Name = "handler explicit" };
                    _ = new SyncModel.Person { Name = "handler generated" };
                    args.TransactionData["state"] = "from before commit";
                };
                transaction.OnAfterCommit += args => afterCommitState = args.TransactionData["state"] as string;

                Transaction.Commit();
            }

            Assert.That(afterCommitState, Is.EqualTo("from before commit"));
            using (Transaction.Begin<MockModel>())
            {
                var people = SyncModel.Person.GetAll().ToDictionary(item => item.Name!);
                Assert.That(people.Keys, Is.EquivalentTo(new[] { "initial", "handler explicit", "handler generated" }));
                Assert.That(people["initial"].Uid, Is.EqualTo("explicit-initial"));
                Assert.That(people["handler explicit"].Uid, Is.EqualTo("explicit-handler"));
                Assert.That(people["handler generated"].Uid, Is.Not.Null.And.Not.Empty);
                Assert.That(people.Values.Select(item => item.Uid).Distinct().Count(), Is.EqualTo(3));
            }
        }

        [Test]
        public async Task AsyncBeforeCommitEntitiesAreCommittedAndKeepExplicitKeys()
        {
            string? afterCommitState = null;
            await using (AsyncTransaction transaction = AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                transaction.RequireMatchingBeforeFlushHandlers = false;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.RequireMatchingAfterCommitHandlers = false;
                _ = new AsyncModel.Person { Uid = "explicit-initial", Name = "initial" };
                transaction.OnBeforeCommitAsync += async (sender, args) =>
                {
                    await Task.Yield();
                    _ = new AsyncModel.Person { Uid = "explicit-handler", Name = "handler explicit" };
                    _ = new AsyncModel.Person { Name = "handler generated" };
                    args.TransactionData["state"] = "from before commit";
                };
                transaction.OnAfterCommitAsync += async args =>
                {
                    await Task.Yield();
                    afterCommitState = args.TransactionData["state"] as string;
                };

                await AsyncTransaction.CommitAsync();
            }

            Assert.That(afterCommitState, Is.EqualTo("from before commit"));
            await using (AsyncTransaction.Begin<MockModel>())
            {
                var people = (await AsyncModel.Person.GetAllAsync()).ToDictionary(item => item.Name!);
                Assert.That(people.Keys, Is.EquivalentTo(new[] { "initial", "handler explicit", "handler generated" }));
                Assert.That(people["initial"].Uid, Is.EqualTo("explicit-initial"));
                Assert.That(people["handler explicit"].Uid, Is.EqualTo("explicit-handler"));
                Assert.That(people["handler generated"].Uid, Is.Not.Null.And.Not.Empty);
                Assert.That(people.Values.Select(item => item.Uid).Distinct().Count(), Is.EqualTo(3));
            }
        }

        [Test]
        public void BlockingRetryRestoresTransactionDataAndCommitsHandlerWorkOnTheNewDriverTransaction()
        {
            var begins = 0;
            var handlerRuns = new List<bool>();
            Action<Transaction, TransactionEventArgs> onBegin = (_, _) => begins++;
            TransactionBase.OnBegin += onBegin;
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            try
            {
                using (var transaction = new RetryTransaction())
                {
                    transaction.RequireMatchingBeforeFlushHandlers = false;
                    transaction.RequireMatchingBeforeCommitHandlers = false;
                    transaction.RequireMatchingAfterCommitHandlers = false;
                    _ = new SyncModel.Person { Uid = "explicit-initial", Name = "initial" };
                    transaction.OnBeforeCommit += (sender, args) =>
                    {
                        handlerRuns.Add(args.TransactionData.ContainsKey("ran"));
                        args.TransactionData["ran"] = true;
                        _ = new SyncModel.Person { Uid = "explicit-handler-" + handlerRuns.Count, Name = "handler " + handlerRuns.Count };
                    };

                    Transaction.Commit();
                    Assert.That(transaction.Flushes, Is.EqualTo(4));
                }
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
            }

            Assert.That(begins, Is.EqualTo(2));
            Assert.That(handlerRuns, Is.EqualTo(new[] { false, false }));
            using (Transaction.Begin<MockModel>())
            {
                Assert.That(SyncModel.Person.GetAll().Select(item => item.Uid), Is.EquivalentTo(new[] { "explicit-initial", "explicit-handler-1", "explicit-handler-2" }));
            }
        }

        [Test]
        public async Task AsyncRetryRestoresTransactionDataAndCommitsHandlerWorkOnTheNewDriverTransaction()
        {
            var begins = 0;
            var handlerRuns = new List<bool>();
            Func<AsyncTransaction, TransactionEventArgs, Task> onBegin = (_, _) => { begins++; return Task.CompletedTask; };
            TransactionBase.OnBeginAsync += onBegin;
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            try
            {
                await using (var transaction = new RetryAsyncTransaction())
                {
                    transaction.RequireMatchingBeforeFlushHandlers = false;
                    transaction.RequireMatchingBeforeCommitHandlers = false;
                    transaction.RequireMatchingAfterCommitHandlers = false;
                    _ = new AsyncModel.Person { Uid = "explicit-initial", Name = "initial" };
                    transaction.OnBeforeCommitAsync += async (sender, args) =>
                    {
                        await Task.Yield();
                        handlerRuns.Add(args.TransactionData.ContainsKey("ran"));
                        args.TransactionData["ran"] = true;
                        _ = new AsyncModel.Person { Uid = "explicit-handler-" + handlerRuns.Count, Name = "handler " + handlerRuns.Count };
                    };

                    await AsyncTransaction.CommitAsync();
                    Assert.That(transaction.Flushes, Is.EqualTo(4));
                }
            }
            finally
            {
                TransactionBase.OnBeginAsync -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
            }

            Assert.That(begins, Is.EqualTo(2));
            Assert.That(handlerRuns, Is.EqualTo(new[] { false, false }));
            await using (AsyncTransaction.Begin<MockModel>())
            {
                Assert.That((await AsyncModel.Person.GetAllAsync()).Select(item => item.Uid), Is.EquivalentTo(new[] { "explicit-initial", "explicit-handler-1", "explicit-handler-2" }));
            }
        }

        // Neo4j only: Memgraph uses UUID keys and has no functional-ID sequence.
#if NEO4J
        private const long HighExplicitKey = 7000001;
        private const string SequenceQuery = "CALL blueprint41.functionalid.current('Shared')";

        [Test]
        public void BlockingCommittedExplicitKeyAdvancesTheFunctionalIdSequence()
        {
            using (Transaction transaction = Transaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                transaction.RequireMatchingBeforeFlushHandlers = false;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.OnBeforeCommit += (sender, args) => _ = new SyncModel.Person { Uid = HighExplicitKey.ToString(), Name = "explicit key from handler" };

                Transaction.Commit();
            }

            using (Transaction.Begin<MockModel>())
            {
                long? sequence = Transaction.Run(SequenceQuery).First()["Sequence"].As<long?>();
                Assert.That(sequence, Is.GreaterThanOrEqualTo(HighExplicitKey));
                Assert.That(SyncModel.Person.Load(HighExplicitKey.ToString())!.Name, Is.EqualTo("explicit key from handler"));
            }
        }

        [Test]
        public async Task AsyncCommittedExplicitKeyAdvancesTheFunctionalIdSequence()
        {
            await using (AsyncTransaction transaction = AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                transaction.RequireMatchingBeforeFlushHandlers = false;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.OnBeforeCommitAsync += (sender, args) =>
                {
                    _ = new AsyncModel.Person { Uid = HighExplicitKey.ToString(), Name = "explicit key from handler" };
                    return Task.CompletedTask;
                };

                await AsyncTransaction.CommitAsync();
            }

            await using (AsyncTransaction.Begin<MockModel>())
            {
                var result = await AsyncTransaction.RunAsync(SequenceQuery);
                long? sequence = (await result.FirstAsync())["Sequence"].As<long?>();
                Assert.That(sequence, Is.GreaterThanOrEqualTo(HighExplicitKey));
                Assert.That((await AsyncModel.Person.LoadAsync(HighExplicitKey.ToString()))!.Name, Is.EqualTo("explicit key from handler"));
            }
        }
#endif

        // Fails the final flush once after the real statements ran, which makes the commit loop roll back and retry on a new driver transaction.
        private sealed class RetryTransaction : Transaction
        {
            public RetryTransaction() : base(MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null) => Activate();
            public int Flushes { get; private set; }
            protected override void FlushInternal()
            {
                base.FlushInternal();
                if (++Flushes == 2)
                    throw new InvalidOperationException("can't acquire ExclusiveLock");
            }
        }

        private sealed class RetryAsyncTransaction : AsyncTransaction
        {
            public RetryAsyncTransaction() : base(MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null) => Activate();
            public int Flushes { get; private set; }
            protected override async Task FlushAsyncInternal()
            {
                await base.FlushAsyncInternal();
                if (++Flushes == 2)
                    throw new InvalidOperationException("can't acquire ExclusiveLock");
            }
        }
    }
}
