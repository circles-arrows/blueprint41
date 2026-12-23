using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Events;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestTransactionBeginEvents
    {
        [Test]
        public void BlockingBeginRunsOnFirstDriverUseAndAllowsNestedUse()
        {
            int count = 0;
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            Action<Transaction, TransactionEventArgs> handler = (transaction, args) =>
            {
                count++;
                Assert.That(args.Transaction, Is.SameAs(transaction));
                Assert.That(GetDriverTransaction(transaction), Is.SameAs(GetDriverField(transaction)));
                var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "CommitCore"));
                Assert.That(error!.InnerException!.Message, Does.Contain("transaction event handler"));
            };
            TransactionBase.OnBegin += handler;
            try
            {
                var transaction = CreateTransaction<Transaction>();
                Assert.That(count, Is.Zero);
                Assert.That(GetDriverTransaction(transaction), Is.SameAs(GetDriverField(transaction)));
                Assert.That(GetDriverTransaction(transaction), Is.SameAs(GetDriverField(transaction)));
                Assert.That(count, Is.EqualTo(1));
            }
            finally
            {
                TransactionBase.OnBegin -= handler;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
            }
        }

        [Test]
        public async Task AsyncBeginAwaitsHandlersInOrderAndAllowsNestedUseAcrossAwait()
        {
            var order = new List<string>();
            var entered = new TaskCompletionSource<bool>();
            var release = new TaskCompletionSource<bool>();
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            Func<AsyncTransaction, TransactionEventArgs, Task> firstHandler = async (transaction, args) =>
            {
                order.Add("first start");
                Assert.That(args.Transaction, Is.SameAs(transaction));
                Assert.That(await GetDriverTransactionAsync(transaction), Is.SameAs(GetDriverField(transaction)));
                entered.SetResult(true);
                await release.Task;
                Assert.That(await GetDriverTransactionAsync(transaction), Is.SameAs(GetDriverField(transaction)));
                order.Add("first end");
            };
            Func<AsyncTransaction, TransactionEventArgs, Task> secondHandler = (transaction, _) =>
            {
                order.Add("second");
                return Task.CompletedTask;
            };
            TransactionBase.OnBeginAsync += firstHandler;
            TransactionBase.OnBeginAsync += secondHandler;
            try
            {
                var transaction = CreateTransaction<AsyncTransaction>();
                Task<DriverTransaction?> first = GetDriverTransactionAsync(transaction);
                Task completed = await Task.WhenAny(entered.Task, first, Task.Delay(TimeSpan.FromSeconds(5)));
                if (completed == first)
                    await first;
                Assert.That(completed, Is.SameAs(entered.Task), "The begin handler did not reach its suspension point.");
                Assert.That(first.IsCompleted, Is.False);
                Assert.That(order, Is.EqualTo(new[] { "first start" }));
                release.SetResult(true);
                completed = await Task.WhenAny(first, Task.Delay(TimeSpan.FromSeconds(5)));
                Assert.That(completed, Is.SameAs(first), "The begin handler did not complete after resuming.");
                Assert.That(await first, Is.SameAs(GetDriverField(transaction)));
                Assert.That(order, Is.EqualTo(new[] { "first start", "first end", "second" }));
                Assert.That(await GetDriverTransactionAsync(transaction), Is.SameAs(GetDriverField(transaction)));
                Assert.That(order, Has.Count.EqualTo(3));
            }
            finally
            {
                release.TrySetResult(true);
                TransactionBase.OnBeginAsync -= firstHandler;
                TransactionBase.OnBeginAsync -= secondHandler;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
            }
        }

        [Test]
        public async Task FailedBeginIsNotRepeatedAndCannotBeCommitted()
        {
            int blockingCount = 0;
            int asyncCount = 0;
            Action<Transaction, TransactionEventArgs> blocking = (_, _) => { blockingCount++; throw new InvalidOperationException("can't acquire ExclusiveLock"); };
            Func<AsyncTransaction, TransactionEventArgs, Task> asynchronous = async (_, _) => { asyncCount++; await Task.Yield(); throw new InvalidOperationException("can't acquire ExclusiveLock"); };
            TransactionBase.OnBegin += blocking;
            TransactionBase.OnBeginAsync += asynchronous;
            try
            {
                var blockingTransaction = CreateTransaction<Transaction>();
                var asyncTransaction = CreateTransaction<AsyncTransaction>();
                for (int i = 0; i < 2; i++)
                {
                    var error = Assert.Throws<TargetInvocationException>(() => GetDriverTransaction(blockingTransaction));
                    Assert.That(error!.InnerException!.Message, Is.EqualTo("can't acquire ExclusiveLock"));
                    var asyncError = Assert.ThrowsAsync<InvalidOperationException>(async () => await GetDriverTransactionAsync(asyncTransaction));
                    Assert.That(asyncError!.Message, Is.EqualTo("can't acquire ExclusiveLock"));
                }
                var commitError = Assert.Throws<TargetInvocationException>(() => Invoke(blockingTransaction, "CommitCore"));
                Assert.That(commitError!.InnerException!.Message, Is.EqualTo("can't acquire ExclusiveLock"));
                var asyncCommitError = Assert.ThrowsAsync<InvalidOperationException>(async () => await (Task)Invoke(asyncTransaction, "CommitCoreAsync")!);
                Assert.That(asyncCommitError!.Message, Is.EqualTo("can't acquire ExclusiveLock"));
                Assert.That(blockingCount, Is.EqualTo(1));
                Assert.That(asyncCount, Is.EqualTo(1));
                Assert.That(blockingTransaction.InTransaction, Is.True);
                Assert.That(asyncTransaction.InTransaction, Is.True);
            }
            finally
            {
                TransactionBase.OnBegin -= blocking;
                TransactionBase.OnBeginAsync -= asynchronous;
            }
            await Task.CompletedTask;
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task LiveAsyncLifecycleRunsWithARealDriverTransaction(bool commit)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_EVENT_TESTS") != "1")
                Assert.Ignore("Set BLUEPRINT41_RUN_LIVE_EVENT_TESTS=1 to run read-only database integration tests.");

            Driver.Configure<Neo4j.Driver.IDriver>();
            await using var driver = Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD));
            var transaction = CreateTransaction<AsyncTransaction>();
            string? database = DatabaseConnectionSettings.DATA_BASE;
            DriverSession session = database is null
                ? driver.Session()
                : driver.Session(config => config.WithDatabase(database));
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, null);
            PersistenceProvider provider = transaction.PersistenceProvider;
            PropertyInfo uriProperty = typeof(PersistenceProvider).GetProperty("Uri")!;
            object? previousUri = uriProperty.GetValue(provider);
            var order = new List<string>();
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            transaction.RequireMatchingBeforeFlushHandlers = false;
            transaction.RequireMatchingBeforeCommitHandlers = false;
            transaction.RequireMatchingAfterCommitHandlers = false;
            transaction.RequireMatchingAfterRollbackHandlers = false;
            Func<AsyncTransaction, TransactionEventArgs, Task> handler = async (sender, args) =>
            {
                order.Add("begin");
                args.TransactionData["from begin"] = 42;
                var result = await ((IStatementRunnerAsync)sender).RunAsync("RETURN 1 AS value");
                Assert.That(await result.FetchAsync(), Is.True);
                await result.ConsumeAsync();
            };
            transaction.OnBeforeFlushAsync += (_, args) =>
            {
                Assert.That(args.TransactionData["from begin"], Is.EqualTo(42));
                order.Add("flush");
                return Task.CompletedTask;
            };
            transaction.OnBeforeCommitAsync += async (sender, args) =>
            {
                order.Add("before commit");
                var result = await ((IStatementRunnerAsync)sender).RunAsync("RETURN 3 AS value");
                Assert.That(await result.FetchAsync(), Is.True);
                await result.ConsumeAsync();
                args.TransactionData["from commit"] = true;
            };
            transaction.OnAfterCommitAsync += args =>
            {
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(args.TransactionData["from commit"], Is.EqualTo(true));
                order.Add("after commit");
                return Task.CompletedTask;
            };
            transaction.OnAfterRollbackAsync += args =>
            {
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(args.TransactionData["from begin"], Is.EqualTo(42));
                order.Add("after rollback");
                return Task.CompletedTask;
            };
            TransactionBase.OnBeginAsync += handler;
            try
            {
                uriProperty.SetValue(provider, new Uri(DatabaseConnectionSettings.URI));
                var result = await ((IStatementRunnerAsync)transaction).RunAsync("RETURN 2 AS value");
                Assert.That(await result.FetchAsync(), Is.True);
                await result.ConsumeAsync();
                await (Task)Invoke(transaction, commit ? "CommitCoreAsync" : "RollbackCoreAsync")!;
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(order, Is.EqualTo(commit
                    ? new[] { "begin", "flush", "before commit", "flush", "after commit" }
                    : new[] { "begin", "after rollback" }));
            }
            finally
            {
                uriProperty.SetValue(provider, previousUri);
                TransactionBase.OnBeginAsync -= handler;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
                await (Task)Invoke(transaction, "CleanupAsync")!;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LiveBlockingLifecycleRunsWithARealDriverTransaction(bool commit)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_EVENT_TESTS") != "1")
                Assert.Ignore("Set BLUEPRINT41_RUN_LIVE_EVENT_TESTS=1 to run read-only database integration tests.");

            Driver.Configure<Neo4j.Driver.IDriver>();
            using var driver = Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD));
            var transaction = CreateTransaction<Transaction>();
            string? database = DatabaseConnectionSettings.DATA_BASE;
            DriverSession session = database is null ? driver.Session() : driver.Session(config => config.WithDatabase(database));
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, null);
            PropertyInfo uriProperty = typeof(PersistenceProvider).GetProperty("Uri")!;
            PersistenceProvider provider = transaction.PersistenceProvider;
            object? previousUri = uriProperty.GetValue(provider);
            var order = new List<string>();
            TransactionBase.RequireMatchingOnBeginHandlers = false;
            transaction.RequireMatchingBeforeFlushHandlers = false;
            transaction.RequireMatchingBeforeCommitHandlers = false;
            transaction.RequireMatchingAfterCommitHandlers = false;
            transaction.RequireMatchingAfterRollbackHandlers = false;
            Action<Transaction, TransactionEventArgs> handler = (sender, args) =>
            {
                order.Add("begin");
                args.TransactionData["from begin"] = 42;
                Assert.That(((IStatementRunner)sender).Run("RETURN 1 AS value").FirstOrDefault(), Is.Not.Null);
            };
            transaction.OnBeforeFlush += (_, args) =>
            {
                Assert.That(args.TransactionData["from begin"], Is.EqualTo(42));
                order.Add("flush");
            };
            transaction.OnBeforeCommit += (sender, args) =>
            {
                order.Add("before commit");
                Assert.That(((IStatementRunner)sender).Run("RETURN 3 AS value").FirstOrDefault(), Is.Not.Null);
                args.TransactionData["from commit"] = true;
            };
            transaction.OnAfterCommit += args =>
            {
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(args.TransactionData["from commit"], Is.EqualTo(true));
                order.Add("after commit");
            };
            transaction.OnAfterRollback += args =>
            {
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(args.TransactionData["from begin"], Is.EqualTo(42));
                order.Add("after rollback");
            };
            TransactionBase.OnBegin += handler;
            try
            {
                uriProperty.SetValue(provider, new Uri(DatabaseConnectionSettings.URI));
                Assert.That(((IStatementRunner)transaction).Run("RETURN 2 AS value").FirstOrDefault(), Is.Not.Null);
                Invoke(transaction, commit ? "CommitCore" : "RollbackCore");
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(order, Is.EqualTo(commit
                    ? new[] { "begin", "flush", "before commit", "flush", "after commit" }
                    : new[] { "begin", "after rollback" }));
            }
            finally
            {
                uriProperty.SetValue(provider, previousUri);
                TransactionBase.OnBegin -= handler;
                TransactionBase.RequireMatchingOnBeginHandlers = true;
                Invoke(transaction, "Cleanup");
            }
        }

        private static T CreateTransaction<T>() where T : TransactionBase
        {
            var transaction = (T)Activator.CreateInstance(typeof(T), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
#pragma warning disable SYSLIB0050
            var session = (DriverSession)FormatterServices.GetUninitializedObject(typeof(DriverSession));
            var driverTransaction = (DriverTransaction)FormatterServices.GetUninitializedObject(typeof(DriverTransaction));
#pragma warning restore SYSLIB0050
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, driverTransaction);
            return transaction;
        }

        private static object? Invoke(TransactionBase transaction, string method) =>
            typeof(TransactionBase).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null);
        private static DriverTransaction? GetDriverTransaction(TransactionBase transaction) => (DriverTransaction?)Invoke(transaction, "GetDriverTransaction");
        private static Task<DriverTransaction?> GetDriverTransactionAsync(TransactionBase transaction) => (Task<DriverTransaction?>)Invoke(transaction, "GetDriverTransactionAsync")!;
        private static object? GetDriverField(TransactionBase transaction) => typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction);
    }
}
