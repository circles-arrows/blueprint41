#if NEO4J
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Persistence;
using Blueprint41.Refactoring.Schema;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestConversionSchemaRecoveryLive
    {
        private class LiveModel : DatastoreModel<LiveModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static LiveModel ConnectForTest() => ConnectForUnitTest(new Uri(DatabaseConnectionSettings.URI),
                AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
        }

        private static LiveModel Connect()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            LiveModel model = LiveModel.ConnectForTest();
            if (model.PersistenceProvider.Major < 5)
                Assert.Ignore("These schema fixtures require Neo4j 5 or later.");
            return model;
        }

        private static DriverSession Session(LiveModel model) => model.PersistenceProvider.Driver.Session(config =>
        {
            if (model.PersistenceProvider.Database is not null)
                config.WithDatabase(model.PersistenceProvider.Database);
        });

        [Test]
        public void FailedReconciliationReloadsSnapshotAfterEarlierIndexCreation()
        {
            LiveModel model = Connect();
            string label = "BP41Recovery" + Guid.NewGuid().ToString("N");
            string index = label + "_A_RangeIndex";
            string constraint = label + "_B_UniqueConstraint";
            model.Entities.New(label).AddProperty("A", typeof(string), true, IndexType.Indexed)
                .AddProperty("B", typeof(string), true, IndexType.Unique);
            using DriverSession session = Session(model);
            try
            {
                session.Run($"CREATE (:{label} {{A:'a', B:'duplicate'}}), (:{label} {{A:'b', B:'duplicate'}})").Consume();
                MethodInfo getSchema = typeof(DatastoreModel).GetMethod("GetSchemaInfo", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var before = (SchemaInfo)getSchema.Invoke(model, null)!;
                MethodInfo update = typeof(SchemaInfo).GetMethod("UpdateConstraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.Throws<TargetInvocationException>(() => update.Invoke(before, null));
                var reloaded = (SchemaInfo)getSchema.Invoke(model, null)!;
                Assert.That(reloaded, Is.Not.SameAs(before));
                Assert.That(reloaded.Indexes.Any(item => item.Name == index), Is.True);
            }
            finally
            {
                session.Run($"DROP CONSTRAINT `{constraint}` IF EXISTS").Consume();
                session.Run($"DROP INDEX `{index}` IF EXISTS").Consume();
                session.Run($"MATCH (n:{label}) DETACH DELETE n").Consume();
            }
        }

        [Test]
        public void CompositeAndCanonicalLookingExternalIndexesArePreserved()
        {
            LiveModel model = Connect();
            string label = "BP41Recovery" + Guid.NewGuid().ToString("N");
            string canonical = label + "_Value_RangeIndex";
            string external = "bp41_external_" + Guid.NewGuid().ToString("N");
            Property property = model.Entities.New(label).AddProperty("Value", typeof(string), true, IndexType.Indexed).Properties["Value"];
            using DriverSession session = Session(model);
            try
            {
                session.Run($"CREATE INDEX `{canonical}` FOR (n:{label}) ON (n.Value)").Consume();
                session.Run($"CREATE INDEX `{external}` FOR (n:{label}) ON (n.Value, n.Other)").Consume();
                Type schema = typeof(SchemaInfo);
#pragma warning disable SYSLIB0050
                object instance = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(schema);
#pragma warning restore SYSLIB0050
                MethodInfo remove = schema.GetMethod("RemoveConversionConstraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var error = Assert.Throws<TargetInvocationException>(() => remove.Invoke(instance, new object[] { property }));
                Assert.That(error!.InnerException, Is.TypeOf<NotSupportedException>());
                var parameters = new Dictionary<string, object?> { ["names"] = new[] { canonical, external } };
                var rows = session.Run("SHOW INDEXES YIELD name WHERE name IN $names RETURN count(*) AS Count", parameters).ToList();
                Assert.That(rows.Single()["Count"].As<long>(), Is.EqualTo(2));
            }
            finally
            {
                session.Run($"DROP INDEX `{external}` IF EXISTS").Consume();
                session.Run($"DROP INDEX `{canonical}` IF EXISTS").Consume();
            }
        }
    }
}
#endif
