#if MEMGRAPH
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Blueprint41.Persistence;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestMemgraphConversionSchemaRecoveryLive
    {
        private class LiveModel : DatastoreModel<LiveModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static LiveModel ConnectForTest() => ConnectForUnitTest(new Uri(DatabaseConnectionSettings.URI),
                AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RejectsCompositeBeforeDropThenResumesAcrossAcquisitionAndReconciles(bool interrupted)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_SCHEMA_INTENT_TESTS") != "1")
                Assert.Ignore("Requires an isolated Memgraph database with no upgrade marker or version metadata.");
            Driver.Configure<Neo4j.Driver.IDriver>();
            LiveModel model = LiveModel.ConnectForTest();
            using DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null) config.WithDatabase(model.PersistenceProvider.Database);
                config.WithDefaultAccessMode(AccessMode.Write);
            });
            if (session.Run("MATCH (n:BP41DbUpgradeLock) RETURN count(n) AS Count").First()["Count"].As<long>() != 0 ||
                session.Run("MATCH (n:RefactorVersion) RETURN count(n) AS Count").First()["Count"].As<long>() != 0)
                Assert.Ignore("Use an isolated database without upgrade metadata.");
            string suffix = Guid.NewGuid().ToString("N");
            string root = "BP41Recovery" + suffix;
            string child = "BP41Child" + suffix;
            string external = "BP41External" + suffix;
            Entity entity = model.Entities.New(root).AddProperty("Value", typeof(string), false, IndexType.Unique);
            model.Entities.New(child, entity);
            Property property = entity.Properties["Value"];
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object? upgradeLock = null;
            string? owner = null;
            string? releasedPrefix = null;
            var batched = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", flags)!;
            try
            {
                foreach (string label in new[] { root, child })
                {
                    session.Run($"CREATE INDEX ON :{label}(Value)").Consume();
                    session.Run($"CREATE CONSTRAINT ON (node:{label}) ASSERT node.Value IS UNIQUE").Consume();
                    session.Run($"CREATE CONSTRAINT ON (node:{label}) ASSERT EXISTS (node.Value)").Consume();
                }
                session.Run($"CREATE INDEX ON :{external}(Other)").Consume();
                session.Run($"CREATE CONSTRAINT ON (node:{child}) ASSERT node.Value, node.Other IS UNIQUE").Consume();
                upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
                lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(upgradeLock)!;
                var progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))lockType.GetMethod("GetConversionProgress", flags)!.Invoke(upgradeLock, new object[] { "1.2.3", "fingerprint", "signature" })!;
                lockType.GetMethod("StartConversion", flags)!.Invoke(upgradeLock, new object[] { progress.OperationKey, "1.2.3", "fingerprint", "signature" });
                MethodInfo getSchema = typeof(DatastoreModel).GetMethod("GetSchemaInfo", flags)!;
                object schema = getSchema.Invoke(model, null)!;
                MethodInfo remove = schema.GetType().GetMethod("RemoveAdoptedConversionSchema", flags)!;
                object[] args = { property, upgradeLock, progress.OperationKey, "1.2.3", "signature" };
                batched.SetValue(model, true);
                var rejected = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, args));
                Assert.That(rejected!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(HasIndex(session, root, "Value"), Is.True);
                Assert.That(HasConstraint(session, root, "Value", "unique"), Is.True);
                Assert.That(HasConstraint(session, child, "Value", "exists"), Is.True);
                batched.SetValue(model, false);
                Assert.That(getSchema.Invoke(model, null), Is.Not.SameAs(schema));
                batched.SetValue(model, true);
                session.Run($"DROP CONSTRAINT ON (node:{child}) ASSERT node.Value, node.Other IS UNIQUE").Consume();
                session.Run($"CREATE (:{root}:{external} {{Value:'one'}})").Consume();
                session.Run($"CREATE CONSTRAINT ON (node:{external}) ASSERT node.Value IS UNIQUE").Consume();
                rejected = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, args));
                Assert.That(rejected!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(HasIndex(session, root, "Value"), Is.True);
                Assert.That(HasConstraint(session, root, "Value", "unique"), Is.True);
                session.Run($"DROP CONSTRAINT ON (node:{external}) ASSERT node.Value IS UNIQUE").Consume();

                string[] labels = new[] { root, child }.OrderBy(value => value, StringComparer.Ordinal).ToArray();
                if (interrupted)
                {
                    string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
                    string plan = string.Join(",", labels.Select(Encode)) + ":" + Encode("Value");
                    string entries = string.Join(",", labels.SelectMany(label => new[] { "E:" + label, "I:" + label, "U:" + label }).OrderBy(value => value, StringComparer.Ordinal).Select(Encode));
                    string intent = "v1:" + Encode("memgraph-v1\n" + plan + "\n" + entries + "\n" + entries);
                    lockType.GetMethod("GetOrStartConversionSchemaIntent", flags)!.Invoke(upgradeLock, new object[] { progress.OperationKey, "1.2.3", "signature", intent });
                    session.Run($"DROP CONSTRAINT ON (node:{root}) ASSERT EXISTS (node.Value)").Consume();
                    session.Run($"DROP INDEX ON :{child}(Value)").Consume();
                    releasedPrefix = session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) RETURN n.conversionPrefix AS Prefix", new Dictionary<string, object?> { ["owner"] = owner }).First()["Prefix"].As<string>();
                    lockType.GetMethod("Detach", flags)!.Invoke(upgradeLock, null);
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) REMOVE n.owner, n.expiresAt", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                    owner = null;
                    upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
                    lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null);
                    owner = (string)lockType.GetField("owner", flags)!.GetValue(upgradeLock)!;
                    progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))lockType.GetMethod("GetConversionProgress", flags)!.Invoke(upgradeLock, new object[] { "1.2.3", "fingerprint", "signature" })!;
                    Assert.That(progress.IsNew, Is.False);
                    args = new object[] { property, upgradeLock, progress.OperationKey, "1.2.3", "signature" };
                }
                remove.Invoke(schema, args);
                remove.Invoke(schema, args);
                foreach (string label in labels)
                {
                    Assert.That(HasIndex(session, label, "Value"), Is.False);
                    Assert.That(HasConstraint(session, label, "Value", "unique"), Is.False);
                    Assert.That(HasConstraint(session, label, "Value", "exists"), Is.False);
                }
                Assert.That(HasIndex(session, external, "Other"), Is.True);
                Assert.That(property.IndexType, Is.EqualTo(IndexType.Unique));
                Assert.That(property.Nullable, Is.False);
                batched.SetValue(model, false);
                object fresh = getSchema.Invoke(model, null)!;
                typeof(Blueprint41.Refactoring.Schema.SchemaInfo).GetMethod("UpdateConstraints", flags)!.Invoke(fresh, null);
                foreach (string label in labels)
                {
                    Assert.That(HasIndex(session, label, "Value"), Is.True);
                    Assert.That(HasConstraint(session, label, "Value", "unique"), Is.True);
                    Assert.That(HasConstraint(session, label, "Value", "exists"), Is.True);
                }
                Assert.That(HasIndex(session, external, "Other"), Is.True);
            }
            finally
            {
                batched.SetValue(model, false);
                if (upgradeLock is not null) lockType.GetMethod("Detach", flags)!.Invoke(upgradeLock, null);
                if (owner is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) DETACH DELETE n", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                else if (releasedPrefix is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', conversionPrefix: $prefix}) WHERE n.owner IS NULL DETACH DELETE n", new Dictionary<string, object?> { ["prefix"] = releasedPrefix }).Consume();
                foreach (string label in new[] { root, child })
                {
                    if (HasConstraint(session, label, "Value", "unique", true)) session.Run($"DROP CONSTRAINT ON (node:{label}) ASSERT node.Value, node.Other IS UNIQUE").Consume();
                    if (HasConstraint(session, label, "Value", "unique")) session.Run($"DROP CONSTRAINT ON (node:{label}) ASSERT node.Value IS UNIQUE").Consume();
                    if (HasConstraint(session, label, "Value", "exists")) session.Run($"DROP CONSTRAINT ON (node:{label}) ASSERT EXISTS (node.Value)").Consume();
                    if (HasIndex(session, label, "Value")) session.Run($"DROP INDEX ON :{label}(Value)").Consume();
                }
                if (HasConstraint(session, external, "Value", "unique")) session.Run($"DROP CONSTRAINT ON (node:{external}) ASSERT node.Value IS UNIQUE").Consume();
                session.Run($"MATCH (node:{external}) DETACH DELETE node").Consume();
                if (HasIndex(session, external, "Other")) session.Run($"DROP INDEX ON :{external}(Other)").Consume();
            }
        }

        private static bool HasIndex(DriverSession session, string label, string property) => session.Run("SHOW INDEX INFO").ToList().Any(row =>
        {
            if (row["label"]?.As<string>() != label || row["index type"]?.As<string>() != "label+property") return false;
            object value = row["property"];
            string[] properties = value is string text ? new[] { text } : value.As<List<object>>().Cast<string>().ToArray();
            return properties.Length == 1 && properties[0] == property;
        });
        private static bool HasConstraint(DriverSession session, string label, string property, string type, bool composite = false) => session.Run("SHOW CONSTRAINT INFO").ToList().Any(row =>
        {
            if (row["label"]?.As<string>() != label || row["constraint type"]?.As<string>() != type) return false;
            object value = row["properties"];
            string[] properties = value is string text ? new[] { text } : value.As<List<object>>().Cast<string>().ToArray();
            return properties.Contains(property) && (composite ? properties.Length == 2 && properties.Contains("Other") : properties.Length == 1);
        });
    }
}
#endif
