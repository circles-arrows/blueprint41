using System;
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
    internal class TestUnusedTransaction
    {
        [TestCase(false)]
        [TestCase(true)]
        public async Task CompletionDoesNotStartADriverTransaction(bool commit)
        {
            MockModel model = MockModel.Model;
            foreach (Type type in new[] { typeof(Transaction), typeof(AsyncTransaction) })
            {
                var transaction = (TransactionBase)Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
                GC.SuppressFinalize(transaction);
#pragma warning disable SYSLIB0050
                var session = (DriverSession)FormatterServices.GetUninitializedObject(typeof(DriverSession));
#pragma warning restore SYSLIB0050
                typeof(TransactionBase).GetField("_driverSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(transaction, session);
                typeof(TransactionBase).GetProperty("FireEvents")!.SetValue(transaction, EventOptions.AllEvents);

                string method = commit ? "CommitCore" : "RollbackCore";
                if (type == typeof(AsyncTransaction))
                    method += "Async";
                object? result = typeof(TransactionBase).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(transaction, null);
                if (result is Task task)
                    await task;

                Assert.That(transaction.InTransaction, Is.False);
                Assert.That(typeof(TransactionBase).GetField("_driverTransaction", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transaction), Is.Null);
            }
        }
    }
}
