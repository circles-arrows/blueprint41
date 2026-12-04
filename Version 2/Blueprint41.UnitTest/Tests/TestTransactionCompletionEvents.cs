using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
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
    internal class TestTransactionCompletionEvents
    {
        [TestCase(true)]
        [TestCase(false)]
        public void BlockingCompletionFiresOnlyBlockingHandlerAfterCompletion(bool commit)
        {
            var transaction = CreateTransaction<Transaction>();
            int blockingCount = 0;
            int asyncCount = 0;
            Action<TransactionCompletedEventArgs> blocking = args =>
            {
                blockingCount++;
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(args.EventType, Is.EqualTo(commit ? EventTypeEnum.OnAfterCommit : EventTypeEnum.OnAfterRollback));
                Assert.Throws<InvalidOperationException>(() => ((IStatementRunner)transaction).Run("RETURN 1"));
                var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "FlushCore"));
                Assert.That(error!.InnerException!.Message, Does.Contain("transaction event handler"));
                args.TransactionData["completed"] = true;
            };
            Func<TransactionCompletedEventArgs, Task> asynchronous = _ => { asyncCount++; return Task.CompletedTask; };
            if (commit)
            {
                transaction.OnAfterCommit += blocking;
                transaction.OnAfterCommitAsync += asynchronous;
            }
            else
            {
                transaction.OnAfterRollback += blocking;
                transaction.OnAfterRollbackAsync += asynchronous;
            }

            Invoke(transaction, commit ? "CommitCore" : "RollbackCore");

            Assert.That(blockingCount, Is.EqualTo(1));
            Assert.That(asyncCount, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task AsyncCompletionAwaitsHandlersSequentiallyAndNeverRunsBlockingHandler(bool commit)
        {
            var transaction = CreateTransaction<AsyncTransaction>();
            var order = new List<int>();
            Action<TransactionCompletedEventArgs> blocking = _ => Assert.Fail("Blocking handler ran on an async transaction.");
            Func<TransactionCompletedEventArgs, Task> first = async args =>
            {
                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(args.EventType, Is.EqualTo(commit ? EventTypeEnum.OnAfterCommit : EventTypeEnum.OnAfterRollback));
                order.Add(1);
                await Task.Yield();
                args.TransactionData["value"] = 42;
                order.Add(2);
            };
            Func<TransactionCompletedEventArgs, Task> second = args =>
            {
                Assert.That(args.TransactionData["value"], Is.EqualTo(42));
                order.Add(3);
                return Task.CompletedTask;
            };
            if (commit)
            {
                transaction.OnAfterCommit += blocking;
                transaction.OnAfterCommitAsync += first;
                transaction.OnAfterCommitAsync += second;
            }
            else
            {
                transaction.OnAfterRollback += blocking;
                transaction.OnAfterRollbackAsync += first;
                transaction.OnAfterRollbackAsync += second;
            }

            await (Task)Invoke(transaction, commit ? "CommitCoreAsync" : "RollbackCoreAsync")!;

            Assert.That(order, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.ThrowsAsync<InvalidOperationException>(() => ((IStatementRunnerAsync)transaction).RunAsync("RETURN 1"));
        }

        [Test]
        public async Task AfterCommitExceptionDoesNotRetryOrUndoCompletion()
        {
            var transaction = CreateTransaction<AsyncTransaction>();
            transaction.RequireMatchingAfterCommitHandlers = false;
            int count = 0;
            transaction.OnAfterCommitAsync += _ =>
            {
                count++;
                throw new InvalidOperationException("can't acquire ExclusiveLock");
            };

            var error = Assert.ThrowsAsync<InvalidOperationException>(async () => await (Task)Invoke(transaction, "CommitCoreAsync")!);
            Assert.That(error!.Message, Is.EqualTo("can't acquire ExclusiveLock"));
            Assert.That(count, Is.EqualTo(1));
            Assert.That(transaction.InTransaction, Is.False);
            await Task.CompletedTask;
        }

        [Test]
        public void CommitRejectsMissingFlavorHandlerBeforeCompletionAndSupportsOptOut()
        {
            RuntimeHelpers.RunClassConstructor(typeof(Datastore.Manipulation.Sync.Person).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(Datastore.Manipulation.Async.Person).TypeHandle);
            var transaction = CreateTransaction<Transaction>();
            int count = 0;
            transaction.OnAfterCommit += _ => count++;

            var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "CommitCore"));
            Assert.That(error!.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(transaction.InTransaction, Is.True);
            Assert.That(count, Is.Zero);

            transaction.RequireMatchingAfterCommitHandlers = false;
            Invoke(transaction, "CommitCore");
            Assert.That(transaction.InTransaction, Is.False);
            Assert.That(count, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task RollbackHandlerFailureStillDisposesSession(bool asynchronous)
        {
            TransactionBase transaction = asynchronous ? CreateTransaction<AsyncTransaction>() : CreateTransaction<Transaction>();
            var disposable = new TrackingSession();
            var session = (DriverSession)Activator.CreateInstance(typeof(DriverSession), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { disposable }, null)!;
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
            transaction.RequireMatchingAfterRollbackHandlers = false;
            if (asynchronous)
            {
                transaction.OnAfterRollbackAsync += _ => throw new InvalidOperationException("rollback handler failed");
                var error = Assert.ThrowsAsync<InvalidOperationException>(async () => await (Task)Invoke(transaction, "CleanupAsync")!);
                Assert.That(error!.Message, Is.EqualTo("rollback handler failed"));
            }
            else
            {
                transaction.OnAfterRollback += _ => throw new InvalidOperationException("rollback handler failed");
                var error = Assert.Throws<TargetInvocationException>(() => Invoke(transaction, "Cleanup"));
                Assert.That(error!.InnerException!.Message, Is.EqualTo("rollback handler failed"));
            }

            Assert.That(transaction.InTransaction, Is.False);
            Assert.That(disposable.Disposed, Is.True);
        }

        private sealed class TrackingSession : IDisposable, IAsyncDisposable
        {
            public bool Disposed { get; private set; }
            public void Dispose() => Disposed = true;
            public ValueTask DisposeAsync()
            {
                Disposed = true;
                return default;
            }
        }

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
