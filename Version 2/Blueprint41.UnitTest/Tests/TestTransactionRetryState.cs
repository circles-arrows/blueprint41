using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestTransactionRetryState
    {
        [Test]
        public void RetryRestoresEntriesInTheSameDictionaryWithShallowValues()
        {
            var transaction = CreateTransaction();
            var data = GetData(transaction);
            var mutableValue = new List<int> { 1 };
            data["original"] = mutableValue;
            data["removed"] = 42;
            object? snapshot = Snapshot(transaction);

            mutableValue.Add(2);
            data["original"] = "replacement";
            data.TryRemove("removed", out _);
            data["added"] = 99;
            Restore(transaction, snapshot);

            Assert.That(GetData(transaction), Is.SameAs(data));
            Assert.That(data.Count, Is.EqualTo(2));
            Assert.That(data["original"], Is.SameAs(mutableValue));
            Assert.That(mutableValue, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(data["removed"], Is.EqualTo(42));
            Assert.That(data.ContainsKey("added"), Is.False);

            data["second attempt"] = true;
            Restore(transaction, snapshot);
            Assert.That(data.Count, Is.EqualTo(2));
            Assert.That(data.ContainsKey("second attempt"), Is.False);
        }

        [Test]
        public void RetryClearsEntriesCreatedAfterAnUnallocatedSnapshot()
        {
            var transaction = CreateTransaction();
            object? snapshot = Snapshot(transaction);
            Assert.That(snapshot, Is.Null);
            var data = GetData(transaction);
            data["attempt"] = 1;

            Restore(transaction, snapshot);

            Assert.That(GetData(transaction), Is.SameAs(data));
            Assert.That(data, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task RetryDisposesOldSessionBeforeInitializingReplacement(bool asynchronous)
        {
            var session = new TrackingSession();
            TransactionBase transaction = asynchronous ? new RetryAsyncTransaction() : new RetryTransaction();
            GC.SuppressFinalize(transaction);
            SetSession(transaction, session);

            if (transaction is RetryAsyncTransaction asyncTransaction)
                await asyncTransaction.Retry();
            else
                ((RetryTransaction)transaction).Retry();

            Assert.That(session.Disposed, Is.True);
            Assert.That(transaction is RetryTransaction blocking ? blocking.Initializations : ((RetryAsyncTransaction)transaction).Initializations, Is.EqualTo(1));
            Assert.That(typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction), Is.Null);
            Assert.That(typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction), Is.Null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task RetryDoesNotInitializeReplacementWhenSessionDisposalFails(bool asynchronous)
        {
            var session = new TrackingSession { ThrowOnDispose = true };
            TransactionBase transaction = asynchronous ? new RetryAsyncTransaction() : new RetryTransaction();
            GC.SuppressFinalize(transaction);
            SetSession(transaction, session);

            if (transaction is RetryAsyncTransaction asyncTransaction)
                Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.Retry());
            else
                Assert.Throws<InvalidOperationException>(() => ((RetryTransaction)transaction).Retry());

            Assert.That(session.Disposed, Is.True);
            Assert.That(transaction is RetryTransaction blocking ? blocking.Initializations : ((RetryAsyncTransaction)transaction).Initializations, Is.Zero);
            Assert.That(typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction), Is.Null);
            await Task.CompletedTask;
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CommitRetryRestoresStateBeforeTheNextAttempt(bool asynchronous)
        {
            TransactionBase transaction = asynchronous ? new RetryAsyncTransaction { CreateSessionOnInitialize = true } : new RetryTransaction { CreateSessionOnInitialize = true };
            GC.SuppressFinalize(transaction);
            var originalSession = new TrackingSession();
            SetSession(transaction, originalSession);
            var data = GetData(transaction);
            data["original"] = 1;
            transaction.RequireMatchingAfterCommitHandlers = false;
            object? completedValue = null;
            if (transaction is RetryAsyncTransaction asyncTransaction)
            {
                transaction.OnAfterCommitAsync += args => { completedValue = args.TransactionData["attempt"]; return Task.CompletedTask; };
                await asyncTransaction.CommitForTest();
                Assert.That(asyncTransaction.Flushes, Is.EqualTo(2));
            }
            else
            {
                transaction.OnAfterCommit += args => completedValue = args.TransactionData["attempt"];
                var blocking = (RetryTransaction)transaction;
                blocking.CommitForTest();
                Assert.That(blocking.Flushes, Is.EqualTo(2));
            }

            Assert.That(originalSession.Disposed, Is.True);
            Assert.That(data["original"], Is.EqualTo(1));
            Assert.That(data["attempt"], Is.EqualTo("success"));
            Assert.That(completedValue, Is.EqualTo("success"));
            Assert.That(transaction.InTransaction, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CommitDoesNotReplayLockConflictsDuringUpgrade(bool asynchronous)
        {
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            FieldInfo currentField = lockType.GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!;
            object asyncLocal = currentField.GetValue(null)!;
            PropertyInfo valueProperty = asyncLocal.GetType().GetProperty("Value")!;
            object? previous = valueProperty.GetValue(asyncLocal);
            object upgradeLock = Activator.CreateInstance(lockType, BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { MockModel.Model }, null)!;
            TransactionBase transaction = asynchronous ? new RetryAsyncTransaction() : new RetryTransaction();
            GC.SuppressFinalize(transaction);

            try
            {
                valueProperty.SetValue(asyncLocal, upgradeLock);
                if (transaction is RetryAsyncTransaction asyncTransaction)
                {
                    var error = Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.CommitForTest());
                    Assert.That(error!.Message, Does.Contain("Automatic retry is disabled"));
                    Assert.That(asyncTransaction.Flushes, Is.EqualTo(1));
                }
                else
                {
                    var blocking = (RetryTransaction)transaction;
                    var error = Assert.Throws<InvalidOperationException>(() => blocking.CommitForTest());
                    Assert.That(error!.Message, Does.Contain("Automatic retry is disabled"));
                    Assert.That(blocking.Flushes, Is.EqualTo(1));
                }
            }
            finally
            {
                valueProperty.SetValue(asyncLocal, previous);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task RollbackIsRejectedAfterAnUncertainUpgradeCommit(bool asynchronous)
        {
            TransactionBase transaction = asynchronous ? new RetryAsyncTransaction() : new RetryTransaction();
            GC.SuppressFinalize(transaction);
            typeof(TransactionBase).GetField("commitOutcomeUncertain", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, true);

            if (transaction is RetryAsyncTransaction asyncTransaction)
            {
                var error = Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.RollbackForTest());
                Assert.That(error!.Message, Does.Contain("outcome is uncertain"));
            }
            else
            {
                var error = Assert.Throws<InvalidOperationException>(() => ((RetryTransaction)transaction).RollbackForTest());
                Assert.That(error.Message, Does.Contain("outcome is uncertain"));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task FurtherTransactionOperationsAreRejectedAfterAnUncertainUpgradeCommit(bool asynchronous)
        {
            TransactionBase transaction = asynchronous ? new RetryAsyncTransaction() : new RetryTransaction();
            GC.SuppressFinalize(transaction);
            typeof(TransactionBase).GetField("commitOutcomeUncertain", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, true);

            if (transaction is RetryAsyncTransaction asyncTransaction)
            {
                var commitError = Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.CommitForTest());
                Assert.That(commitError!.Message, Does.Contain("outcome is uncertain"));
                var flushError = Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.FlushForTest());
                Assert.That(flushError!.Message, Does.Contain("outcome is uncertain"));
                var accessError = Assert.ThrowsAsync<InvalidOperationException>(async () => { await asyncTransaction.GetDriverTransactionForTest(); });
                Assert.That(accessError!.Message, Does.Contain("outcome is uncertain"));
                var directCommitError = Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.CommitInternalForTest());
                Assert.That(directCommitError!.Message, Does.Contain("outcome is uncertain"));
                var retryError = Assert.ThrowsAsync<InvalidOperationException>(async () => await asyncTransaction.RetryForTest());
                Assert.That(retryError!.Message, Does.Contain("outcome is uncertain"));
                Assert.That(asyncTransaction.Flushes, Is.Zero);
            }
            else
            {
                var blocking = (RetryTransaction)transaction;
                var commitError = Assert.Throws<InvalidOperationException>(() => blocking.CommitForTest());
                Assert.That(commitError!.Message, Does.Contain("outcome is uncertain"));
                var flushError = Assert.Throws<InvalidOperationException>(() => blocking.FlushForTest());
                Assert.That(flushError!.Message, Does.Contain("outcome is uncertain"));
                var accessError = Assert.Throws<InvalidOperationException>(() => blocking.GetDriverTransactionForTest());
                Assert.That(accessError!.Message, Does.Contain("outcome is uncertain"));
                var directCommitError = Assert.Throws<InvalidOperationException>(() => blocking.CommitInternalForTest());
                Assert.That(directCommitError!.Message, Does.Contain("outcome is uncertain"));
                var retryError = Assert.Throws<InvalidOperationException>(() => blocking.RetryForTest());
                Assert.That(retryError!.Message, Does.Contain("outcome is uncertain"));
                Assert.That(blocking.Flushes, Is.Zero);
            }
        }

        [TestCase("can't acquire ExclusiveLock", false, true)]
        [TestCase("can't acquire UpdateLock", false, true)]
        [TestCase("can't acquire ExclusiveLock", true, false)]
        [TestCase("database unavailable", false, false)]
        public void UpgradeLockConflictsAreNotAutomaticallyRetried(string message, bool upgradeActive, bool expected)
        {
            MethodInfo retryable = typeof(TransactionBase).GetMethod("IsRetryableLockConflict", BindingFlags.Static | BindingFlags.NonPublic)!;
            Assert.That((bool)retryable.Invoke(null, new object[] { new InvalidOperationException(message), upgradeActive })!, Is.EqualTo(expected));
        }

        private static void SetSession(TransactionBase transaction, TrackingSession session)
        {
            var driverSession = (DriverSession)Activator.CreateInstance(typeof(DriverSession), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { session }, null)!;
            typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, driverSession);
        }

        private sealed class TrackingSession : IDisposable, IAsyncDisposable
        {
            public bool Disposed { get; private set; }
            public bool ThrowOnDispose { get; set; }
            public void Dispose()
            {
                Disposed = true;
                if (ThrowOnDispose)
                    throw new InvalidOperationException("session disposal failed");
            }
            public ValueTask DisposeAsync()
            {
                Dispose();
                return default;
            }
        }

        private sealed class RetryTransaction : Transaction
        {
            public RetryTransaction() : base(MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null) { }
            public int Initializations { get; private set; }
            public int Flushes { get; private set; }
            public bool CreateSessionOnInitialize { get; set; }
            protected override void Initialize()
            {
                Initializations++;
                if (CreateSessionOnInitialize)
                    SetSession(this, new TrackingSession());
            }
            protected override void FlushInternal()
            {
                var data = GetData(this);
                Flushes++;
                if (Flushes == 1)
                {
                    data["original"] = 2;
                    data["attempt"] = "failed";
                    throw new InvalidOperationException("can't acquire ExclusiveLock");
                }
                Assert.That(data["original"], Is.EqualTo(1));
                Assert.That(data.ContainsKey("attempt"), Is.False);
                data["attempt"] = "success";
            }
            public void Retry() => RetryInternal();
            public void CommitForTest() => CommitCore();
            public void CommitInternalForTest() => CommitInternal();
            public void FlushForTest() => FlushCore();
            public DriverTransaction? GetDriverTransactionForTest() => GetDriverTransaction();
            public void RetryForTest() => RetryInternal();
            public void RollbackForTest() => RollbackCore();
        }

        private sealed class RetryAsyncTransaction : AsyncTransaction
        {
            public RetryAsyncTransaction() : base(MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null) { }
            public int Initializations { get; private set; }
            public int Flushes { get; private set; }
            public bool CreateSessionOnInitialize { get; set; }
            protected override void Initialize()
            {
                Initializations++;
                if (CreateSessionOnInitialize)
                    SetSession(this, new TrackingSession());
            }
            protected override Task FlushAsyncInternal()
            {
                var data = GetData(this);
                Flushes++;
                if (Flushes == 1)
                {
                    data["original"] = 2;
                    data["attempt"] = "failed";
                    throw new InvalidOperationException("can't acquire ExclusiveLock");
                }
                Assert.That(data["original"], Is.EqualTo(1));
                Assert.That(data.ContainsKey("attempt"), Is.False);
                data["attempt"] = "success";
                return Task.CompletedTask;
            }
            public Task Retry() => RetryAsyncInternal();
            public Task CommitForTest() => CommitCoreAsync();
            public Task CommitInternalForTest() => CommitAsyncInternal();
            public Task FlushForTest() => FlushCoreAsync();
            public Task<DriverTransaction?> GetDriverTransactionForTest() => GetDriverTransactionAsync();
            public Task RetryForTest() => RetryAsyncInternal();
            public Task RollbackForTest() => RollbackCoreAsync();
        }

        private static Transaction CreateTransaction()
        {
            var transaction = (Transaction)Activator.CreateInstance(typeof(Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            return transaction;
        }

        private static ConcurrentDictionary<string, object> GetData(TransactionBase transaction) =>
            (ConcurrentDictionary<string, object>)typeof(TransactionBase).GetProperty("TransactionData", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction)!;

        private static object? Snapshot(TransactionBase transaction) =>
            typeof(TransactionBase).GetMethod("SnapshotTransactionData", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null);

        private static void Restore(TransactionBase transaction, object? snapshot) =>
            typeof(TransactionBase).GetMethod("RestoreTransactionData", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, new[] { snapshot });
    }
}
