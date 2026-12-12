using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Blueprint41.Refactoring.Schema;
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
            model.Entities.New("SchemaRecovery").AddProperty("Value", typeof(string));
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
            model.Entities.New("SchemaRecovery").AddProperty("Value", typeof(string));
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

        [TestCase("NODE_KEY", "NODE")]
        [TestCase("RELATIONSHIP_KEY", "RELATIONSHIP")]
        public void Neo4jKeyConstraintMetadataIdentifiesKeys(string type, string entityType)
        {
            Blueprint41.Persistence.Driver.Configure<Neo4j.Driver.IDriver>();
            var record = new Dictionary<string, object>
            {
                ["name"] = "key_constraint",
                ["entityType"] = entityType,
                ["type"] = type,
                ["labelsOrTypes"] = new List<object> { "Example" },
                ["properties"] = new List<object> { "Value" }
            };
            var constraint = (ConstraintInfo)Activator.CreateInstance(typeof(ConstraintInfo_Neo4jV5), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { record, null }, null)!;
            Assert.That(constraint.IsKey, Is.True);
            Assert.That(constraint.EntityType, Is.EqualTo(entityType));
            Assert.That(constraint.Field, Is.EqualTo(new[] { "Value" }));
        }

        [Test]
        public void FailedConstraintRemovalInvalidatesSchemaSnapshot()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("SchemaRecovery").AddProperty("Value", typeof(string), false, IndexType.Unique).SetKey("Value");
            Property property = entity.Properties["Value"];
            object snapshot = InstallSnapshot(model);
            try
            {
                MethodInfo remove = SchemaType.GetMethod("RemoveIndexesAndContraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.Throws<TargetInvocationException>(() => remove.Invoke(snapshot, new object[] { property }));
                Assert.That(Cache.GetValue(null), Is.Null);
                Assert.That(property.Nullable, Is.False);
                Assert.That(property.IndexType, Is.EqualTo(IndexType.Unique));
                Assert.That(property.IsKey, Is.True);
            }
            finally
            {
                Cache.SetValue(null, null);
            }
        }
    }
}
