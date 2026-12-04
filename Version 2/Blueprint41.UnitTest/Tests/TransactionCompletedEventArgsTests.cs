using System;
using System.Collections.Concurrent;
using System.Reflection;

using Blueprint41.Events;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    internal class TransactionCompletedEventArgsTests
    {
        [Test]
        public void TransactionDataIsLazyAndSharedWithoutExposingTheTransaction()
        {
            int allocations = 0;
            var state = new Lazy<ConcurrentDictionary<string, object>>(() =>
            {
                allocations++;
                return new ConcurrentDictionary<string, object>();
            });

            var args = (TransactionCompletedEventArgs)Activator.CreateInstance(
                typeof(TransactionCompletedEventArgs), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { EventTypeEnum.OnAfterCommit, state }, null)!;

            Assert.That(allocations, Is.EqualTo(0));
            Assert.That(typeof(TransactionCompletedEventArgs).GetProperty("Transaction"), Is.Null);
            Assert.That(args.EventType, Is.EqualTo(EventTypeEnum.OnAfterCommit));

            args.TransactionData["key"] = "value";
            Assert.That(allocations, Is.EqualTo(1));
            Assert.That(args.TransactionData, Is.SameAs(state.Value));
            Assert.That(args.TransactionData["key"], Is.EqualTo("value"));
        }
    }
}
