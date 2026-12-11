using System;
using System.Reflection;
using System.Runtime.Serialization;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestSchemaCacheRecovery
    {
        private static readonly Type SchemaType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo", true)!;
        private static readonly FieldInfo Cache = typeof(DatastoreModel<MockModel>).GetField("_schemaInfo", BindingFlags.NonPublic | BindingFlags.Static)!;

        private static object InstallSnapshot(MockModel model, Type? type = null)
        {
#pragma warning disable SYSLIB0050
            object snapshot = FormatterServices.GetUninitializedObject(type ?? SchemaType);
#pragma warning restore SYSLIB0050
            SchemaType.GetField("DatastoreModel", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(snapshot, model);
            Cache.SetValue(null, snapshot);
            return snapshot;
        }

        [Test]
        public void FailedReconciliationInvalidatesSchemaSnapshot()
        {
            var model = new MockModel();
            object snapshot = InstallSnapshot(model);
            try
            {
                MethodInfo update = SchemaType.GetMethod("UpdateConstraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.Throws<TargetInvocationException>(() => update.Invoke(snapshot, null));
                Assert.That(Cache.GetValue(null), Is.Null);
            }
            finally
            {
                Cache.SetValue(null, null);
            }
        }

        [Test]
        public void FailedMemgraphReconciliationInvalidatesSchemaSnapshot()
        {
            var model = new MockModel();
            Type memgraph = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_MemgraphV1", true)!;
            object snapshot = InstallSnapshot(model, memgraph);
            try
            {
                MethodInfo update = memgraph.GetMethod("UpdateConstraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.That(update.DeclaringType, Is.EqualTo(SchemaType));
                Assert.Throws<TargetInvocationException>(() => update.Invoke(snapshot, null));
                Assert.That(Cache.GetValue(null), Is.Null);
            }
            finally
            {
                Cache.SetValue(null, null);
            }
        }

        [Test]
        public void FailedConstraintRemovalInvalidatesSchemaSnapshot()
        {
            var model = new MockModel();
            Property property = model.Entities.New("SchemaRecovery").AddProperty("Value", typeof(string), nullable: false).Properties["Value"];
            object snapshot = InstallSnapshot(model);
            try
            {
                MethodInfo remove = SchemaType.GetMethod("RemoveIndexesAndContraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.Throws<TargetInvocationException>(() => remove.Invoke(snapshot, new object[] { property }));
                Assert.That(Cache.GetValue(null), Is.Null);
            }
            finally
            {
                Cache.SetValue(null, null);
            }
        }
    }
}
