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
        public void BlockingBeforeCommitEntitiesAreCommittedWithGeneratedKeys()
        {
            string? afterCommitState = null;
            using (Transaction transaction = Transaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                transaction.RequireMatchingBeforeFlushHandlers = false;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.RequireMatchingAfterCommitHandlers = false;
                _ = new SyncModel.Person { Name = "initial" };
                transaction.OnBeforeCommit += (sender, args) =>
                {
                    _ = new SyncModel.Person { Name = "handler created" };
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
                Assert.That(people.Keys, Is.EquivalentTo(new[] { "initial", "handler created", "handler generated" }));
                Assert.That(people.Values.All(item => !string.IsNullOrEmpty(item.Uid)), Is.True);
                Assert.That(people.Values.Select(item => item.Uid).Distinct().Count(), Is.EqualTo(3));
            }
        }

        [Test]
        public async Task AsyncBeforeCommitEntitiesAreCommittedWithGeneratedKeys()
        {
            string? afterCommitState = null;
            await using (AsyncTransaction transaction = AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                transaction.RequireMatchingBeforeFlushHandlers = false;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.RequireMatchingAfterCommitHandlers = false;
                _ = new AsyncModel.Person { Name = "initial" };
                transaction.OnBeforeCommitAsync += async (sender, args) =>
                {
                    await Task.Yield();
                    _ = new AsyncModel.Person { Name = "handler created" };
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
                Assert.That(people.Keys, Is.EquivalentTo(new[] { "initial", "handler created", "handler generated" }));
                Assert.That(people.Values.All(item => !string.IsNullOrEmpty(item.Uid)), Is.True);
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
                    _ = new SyncModel.Person { Name = "initial" };
                    transaction.OnBeforeCommit += (sender, args) =>
                    {
                        handlerRuns.Add(args.TransactionData.ContainsKey("ran"));
                        args.TransactionData["ran"] = true;
                        _ = new SyncModel.Person { Name = "handler " + handlerRuns.Count };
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
                var people = SyncModel.Person.GetAll().ToDictionary(item => item.Name!);
                Assert.That(people.Keys, Is.EquivalentTo(new[] { "initial", "handler 1", "handler 2" }));
                Assert.That(people.Values.All(item => !string.IsNullOrEmpty(item.Uid)), Is.True);
                Assert.That(people.Values.Select(item => item.Uid).Distinct().Count(), Is.EqualTo(3));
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
                    _ = new AsyncModel.Person { Name = "initial" };
                    transaction.OnBeforeCommitAsync += async (sender, args) =>
                    {
                        await Task.Yield();
                        handlerRuns.Add(args.TransactionData.ContainsKey("ran"));
                        args.TransactionData["ran"] = true;
                        _ = new AsyncModel.Person { Name = "handler " + handlerRuns.Count };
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
                var people = (await AsyncModel.Person.GetAllAsync()).ToDictionary(item => item.Name!);
                Assert.That(people.Keys, Is.EquivalentTo(new[] { "initial", "handler 1", "handler 2" }));
                Assert.That(people.Values.All(item => !string.IsNullOrEmpty(item.Uid)), Is.True);
                Assert.That(people.Values.Select(item => item.Uid).Distinct().Count(), Is.EqualTo(3));
            }
        }

#if NEO4J
        [Test]
        public void TypeSafeQueryGeneratesAFunctionalIdInTheDatabase()
        {
            using (Transaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                Blueprint41.Query.JsNotation<string> functionalId = MockModel.Model.FunctionalIds.Default!;
                Blueprint41.Query.JsNotation<string> name = "query created";
                Blueprint41.Query.JsNotation<DateTime> modified = DateTime.UtcNow;
                var query = ((Blueprint41.Query.IModifyQuery)Blueprint41.Query.Cypher.Query)
                    .Create(Datastore.Query.Node.Person.Alias(out var person))
                    .Set(new[] { new Blueprint41.Query.Assignment(person.Uid, functionalId), new Blueprint41.Query.Assignment(person.Name, name), new Blueprint41.Query.Assignment(person.LastModifiedOn, modified) })
                    .Return(person.Uid)
                    .Compile();

                var rows = query.GetExecutionContext().Execute();
                Assert.That(rows, Has.Count.EqualTo(1));
                var row = (IDictionary<string, object>)rows[0];
                Assert.That(long.TryParse((string)row["Column1"], out long key) && key > 0, Is.True);
                Transaction.Commit();
            }

            using (Transaction.Begin<MockModel>())
                Assert.That(SyncModel.Person.GetAll().Select(item => item.Name), Does.Contain("query created"));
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
