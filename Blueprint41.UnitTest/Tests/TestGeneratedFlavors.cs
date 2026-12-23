using System;
using System.Reflection;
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
    internal class TestGeneratedFlavors
    {
        private static readonly BindingFlags NonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(EntityFlavor.Blocking, true)]
        [TestCase(EntityFlavor.Async, true)]
        [TestCase(EntityFlavor.Dynamic, false)]
        public void GeneratedFlavorsAreDeclaredByAssemblyMetadata(EntityFlavor flavor, bool expected)
        {
            // Independent of whether a generated entity class has registered itself with the model yet.
            MethodInfo method = typeof(DatastoreModel).GetMethod("IsFlavorDeclared", NonPublic)!;

            Assert.That((bool)method.Invoke(MockModel.Model, new object[] { flavor })!, Is.EqualTo(expected));
        }

        [Test]
        public void MissingHandlerForGeneratedFlavorIsRejected()
        {
            var transaction = (TransactionBase)Activator.CreateInstance(typeof(Transaction), NonPublic,
                null, new object?[] { MockModel.Model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            Action<TransactionCompletedEventArgs> blockingOnly = _ => { };

            var exception = Assert.Throws<TargetInvocationException>(() => Validate(transaction, blockingOnly, true));
            Assert.That(exception!.InnerException, Is.TypeOf<InvalidOperationException>());

            Assert.DoesNotThrow(() => Validate(transaction, blockingOnly, false));
        }

        private static void Validate(TransactionBase transaction, Delegate blocking, bool requireMatching)
        {
            typeof(TransactionBase).GetMethod("ValidateCompletionHandlers", NonPublic)!
                .Invoke(transaction, new object?[] { EventTypeEnum.OnAfterCommit, blocking, null, requireMatching });
        }
    }
}
