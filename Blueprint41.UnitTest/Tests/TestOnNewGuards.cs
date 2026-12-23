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
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;
using BlockingPerson = Datastore.Manipulation.Sync.Person;
using AsyncPerson = Datastore.Manipulation.Async.Person;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestOnNewGuards
    {
        [Test]
        public void ConstructorsRunOnlyTheirOwnHandlerAndInternalMaterializationSuppressesIt()
        {
            MockModel model = MockModel.Model;
            var current = (AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var blockingTransaction = (Transaction)Activator.CreateInstance(typeof(Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            var asyncTransaction = (AsyncTransaction)Activator.CreateInstance(typeof(AsyncTransaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(blockingTransaction);
            GC.SuppressFinalize(asyncTransaction);
            typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(blockingTransaction, EventOptions.AllEvents);
            typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(asyncTransaction, EventOptions.AllEvents);
            int blockingCount = 0;
            int asyncCount = 0;
            Blueprint41.DatastoreTemplates.EventHandler<BlockingPerson, EntityEventArgs> blocking = (person, _) => { blockingCount++; person.Name = "blocking default"; };
            Blueprint41.DatastoreTemplates.EventHandler<AsyncPerson, EntityEventArgs> asynchronous = (person, _) => { asyncCount++; person.Name = "async default"; };
            try
            {
                BlockingPerson.Events.OnNew += blocking;
                current.Value = new Stack<TransactionBase>();
                current.Value.Push(blockingTransaction);
                Assert.Throws<InvalidOperationException>(() => _ = new BlockingPerson());
                var registered = (System.Collections.IDictionary)typeof(TransactionBase)
                    .GetField("registeredEntities", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(blockingTransaction)!;
                Assert.That(registered.Count, Is.Zero);
                AsyncPerson.Events.OnNew += asynchronous;
                var blockingPerson = new BlockingPerson();
                Assert.That(blockingPerson.Name, Is.EqualTo("blocking default"));
                _ = TransactionBase.Execute(() => new BlockingPerson(), EventOptions.GraphEvents);
                current.Value.Pop();
                current.Value.Push(asyncTransaction);
                var asyncPerson = new AsyncPerson();
                Assert.That(asyncPerson.Name, Is.EqualTo("async default"));
                _ = TransactionBase.Execute(() => new AsyncPerson(), EventOptions.GraphEvents);
                Assert.That(blockingCount, Is.EqualTo(1));
                Assert.That(asyncCount, Is.EqualTo(1));
            }
            finally
            {
                current.Value = previous;
                BlockingPerson.Events.OnNew -= blocking;
                AsyncPerson.Events.OnNew -= asynchronous;
            }
        }

        [Test]
        public void GeneratedOnNewDispatchesOnlyTheMatchingFlavorAndRequiresBothByDefault()
        {
            Entity entity = MockModel.Model.Entities["Person"];
            int blockingCount = 0;
            int asyncCount = 0;
            Blueprint41.DatastoreTemplates.EventHandler<BlockingPerson, EntityEventArgs> blocking = (_, _) => blockingCount++;
            Blueprint41.DatastoreTemplates.EventHandler<AsyncPerson, EntityEventArgs> asynchronous = (_, _) => asyncCount++;
#pragma warning disable SYSLIB0050
            var transaction = (Transaction)FormatterServices.GetUninitializedObject(typeof(Transaction));
            var blockingPerson = (BlockingPerson)FormatterServices.GetUninitializedObject(typeof(BlockingPerson));
            var asyncPerson = (AsyncPerson)FormatterServices.GetUninitializedObject(typeof(AsyncPerson));
#pragma warning restore SYSLIB0050
            typeof(TransactionBase).GetField("onNewDepth", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, new AsyncLocal<int>());
            typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(transaction, EventOptions.AllEvents);
            typeof(OgmClass).GetField("eventHistory", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(blockingPerson, new List<EntityEventArgs>());
            typeof(OgmClass).GetField("eventHistory", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(asyncPerson, new List<EntityEventArgs>());
            MethodInfo raise = typeof(Entity).GetMethod("RaiseOnNew", BindingFlags.Instance | BindingFlags.NonPublic)!;
            try
            {
                BlockingPerson.Events.OnNew += blocking;
                var missing = Assert.Throws<TargetInvocationException>(() => raise.Invoke(entity, new object[] { blockingPerson, transaction }));
                Assert.That(missing.InnerException, Is.TypeOf<InvalidOperationException>());
                Assert.That(blockingCount, Is.Zero);

                AsyncPerson.Events.OnNew += asynchronous;
                raise.Invoke(entity, new object[] { blockingPerson, transaction });
                raise.Invoke(entity, new object[] { asyncPerson, transaction });
                Assert.That(blockingCount, Is.EqualTo(1));
                Assert.That(asyncCount, Is.EqualTo(1));

                AsyncPerson.Events.OnNew -= asynchronous;
                entity.Events.RequireMatchingOnNewHandlers = false;
                raise.Invoke(entity, new object[] { blockingPerson, transaction });
                raise.Invoke(entity, new object[] { asyncPerson, transaction });
                Assert.That(blockingCount, Is.EqualTo(2));
                Assert.That(asyncCount, Is.EqualTo(1));
            }
            finally
            {
                BlockingPerson.Events.OnNew -= blocking;
                AsyncPerson.Events.OnNew -= asynchronous;
                entity.Events.RequireMatchingOnNewHandlers = true;
            }
        }

        [Test]
        public void ModelOnNewRegistrationsDispatchByFlavorAndTrackSubscriptions()
        {
            Entity entity = MockModel.Model.Entities["Person"];
            _ = BlockingPerson.Events;
            _ = AsyncPerson.Events;
            int blockingCount = 0;
            int asyncCount = 0;
            EventHandler<EntityEventArgs> blocking = (_, _) => blockingCount++;
            EventHandler<EntityEventArgs> asynchronous = (_, _) => asyncCount++;
#pragma warning disable SYSLIB0050
            var transaction = (Transaction)FormatterServices.GetUninitializedObject(typeof(Transaction));
            var blockingPerson = (BlockingPerson)FormatterServices.GetUninitializedObject(typeof(BlockingPerson));
            var asyncPerson = (AsyncPerson)FormatterServices.GetUninitializedObject(typeof(AsyncPerson));
#pragma warning restore SYSLIB0050
            typeof(TransactionBase).GetField("onNewDepth", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, new AsyncLocal<int>());
            typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(transaction, EventOptions.AllEvents);
            typeof(OgmClass).GetField("eventHistory", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(blockingPerson, new List<EntityEventArgs>());
            typeof(OgmClass).GetField("eventHistory", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(asyncPerson, new List<EntityEventArgs>());
            MethodInfo raise = typeof(Entity).GetMethod("RaiseOnNew", BindingFlags.Instance | BindingFlags.NonPublic)!;
            try
            {
                Assert.That(entity.Events.HasRegisteredOnNewHandlers, Is.False);
                entity.Events.OnNewBlocking += blocking;
                Assert.That(entity.Events.HasRegisteredOnNewHandlers, Is.True);
                var missing = Assert.Throws<TargetInvocationException>(() => raise.Invoke(entity, new object[] { blockingPerson, transaction }));
                Assert.That(missing.InnerException, Is.TypeOf<InvalidOperationException>());

                entity.Events.OnNewAsync += asynchronous;
                raise.Invoke(entity, new object[] { blockingPerson, transaction });
                raise.Invoke(entity, new object[] { asyncPerson, transaction });
                Assert.That(blockingCount, Is.EqualTo(1));
                Assert.That(asyncCount, Is.EqualTo(1));

                entity.Events.OnNewBlocking -= blocking;
                Assert.That(entity.Events.HasRegisteredOnNewHandlers, Is.True);
                missing = Assert.Throws<TargetInvocationException>(() => raise.Invoke(entity, new object[] { asyncPerson, transaction }));
                Assert.That(missing.InnerException, Is.TypeOf<InvalidOperationException>());
                entity.Events.RequireMatchingOnNewHandlers = false;
                raise.Invoke(entity, new object[] { blockingPerson, transaction });
                raise.Invoke(entity, new object[] { asyncPerson, transaction });
                Assert.That(blockingCount, Is.EqualTo(1));
                Assert.That(asyncCount, Is.EqualTo(2));

                entity.Events.OnNewAsync -= asynchronous;
                Assert.That(entity.Events.HasRegisteredOnNewHandlers, Is.False);
            }
            finally
            {
                entity.Events.OnNewBlocking -= blocking;
                entity.Events.OnNewAsync -= asynchronous;
                entity.Events.RequireMatchingOnNewHandlers = true;
            }
        }

        [Test]
        public void OnNewRejectsDatabaseAndTransactionOperationsAndRestoresGuard()
        {
#pragma warning disable SYSLIB0050
            var transaction = (Transaction)FormatterServices.GetUninitializedObject(typeof(Transaction));
#pragma warning restore SYSLIB0050
            Type type = typeof(TransactionBase);
            type.GetField("onNewDepth", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, new AsyncLocal<int>());
            MethodInfo invoke = type.GetMethod("InvokeOnNew", BindingFlags.Instance | BindingFlags.NonPublic)!;
            MethodInfo ensure = type.GetMethod("EnsureNotInOnNew", BindingFlags.Instance | BindingFlags.NonPublic)!;

            EventHandler<EntityEventArgs> handler = (_, _) =>
            {
                InvalidOperationException database = Assert.Throws<InvalidOperationException>(
                    () => ((IStatementRunner)transaction).Run("RETURN 1"));
                Assert.That(database.Message, Does.Contain("access the database").And.Contain("OnNew"));

                foreach (string method in new[] { "FlushCore", "CommitCore", "RollbackCore" })
                {
                    var error = Assert.Throws<TargetInvocationException>(() =>
                        type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null));
                    Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
                    Assert.That(error.InnerException!.Message, Does.Contain("OnNew"));
                }
                throw new InvalidOperationException("handler failed");
            };

            var failure = Assert.Throws<TargetInvocationException>(() => invoke.Invoke(transaction, new object?[] { handler, null, null }));
            Assert.That(failure.InnerException!.Message, Is.EqualTo("handler failed"));
            Assert.DoesNotThrow(() => ensure.Invoke(transaction, new object[] { "access the database" }));
        }

        [Test]
        public void NestedOnNewKeepsAsyncOperationsGuarded()
        {
#pragma warning disable SYSLIB0050
            var transaction = (AsyncTransaction)FormatterServices.GetUninitializedObject(typeof(AsyncTransaction));
#pragma warning restore SYSLIB0050
            Type type = typeof(TransactionBase);
            type.GetField("onNewDepth", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, new AsyncLocal<int>());
            MethodInfo invoke = type.GetMethod("InvokeOnNew", BindingFlags.Instance | BindingFlags.NonPublic)!;
            EventHandler<EntityEventArgs> inner = (_, _) => { };
            EventHandler<EntityEventArgs> outer = (_, _) =>
            {
                invoke.Invoke(transaction, new object?[] { inner, null, null });
                var error = Assert.ThrowsAsync<InvalidOperationException>(
                    () => ((IStatementRunnerAsync)transaction).RunAsync("RETURN 1"));
                Assert.That(error.Message, Does.Contain("access the database").And.Contain("OnNew"));

                var flush = Assert.Throws<TargetInvocationException>(() =>
                    type.GetMethod("FlushCoreAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null));
                Assert.That(flush.InnerException, Is.TypeOf<InvalidOperationException>());
                foreach (string method in new[] { "CommitCoreAsync", "RollbackCoreAsync" })
                {
                    var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
                        (Task)type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null)!);
                    Assert.That(exception.Message, Does.Contain("OnNew"));
                }
            };

            Assert.DoesNotThrow(() => invoke.Invoke(transaction, new object?[] { outer, null, null }));
            Assert.DoesNotThrow(() => type.GetMethod("EnsureNotInOnNew", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, new object[] { "access the database" }));
        }
    }
}
