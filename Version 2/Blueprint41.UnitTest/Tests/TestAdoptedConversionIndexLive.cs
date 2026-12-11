#if NEO4J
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
    internal class TestAdoptedConversionIndexLive
    {
        private class LiveModel : DatastoreModel<LiveModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static LiveModel ConnectForTest() => ConnectForUnitTest(new Uri(DatabaseConnectionSettings.URI),
                AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
        }

        private static void ConversionScriptIdentity() { }

        [Test]
        public void InternalConversionResumesAfterInterruptedCopyAndReconcilesIndex()
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_SCHEMA_INTENT_TESTS") != "1")
                Assert.Ignore("Requires an isolated Neo4j 5+ test database with no upgrade marker.");
            Driver.Configure<Neo4j.Driver.IDriver>();
            LiveModel model = LiveModel.ConnectForTest();
            if (model.PersistenceProvider.Major < 5)
                Assert.Ignore("Requires Neo4j 5 or later.");
            using DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            });
            if (session.Run("MATCH (n:BP41DbUpgradeLock) RETURN count(n) AS Count").First()["Count"].As<long>() != 0)
                Assert.Ignore("An upgrade marker already exists; use an isolated database.");

            string label = "BP41BatchConversion" + Guid.NewGuid().ToString("N");
            string index = label + "_Value_RangeIndex";
            Property property = model.Entities.New(label).AddProperty("Value", typeof(string), true, IndexType.Indexed).Properties["Value"];
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            Type scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", BindingFlags.NonPublic)!;
            object script = Activator.CreateInstance(scriptType, new object[] { new Action(ConversionScriptIdentity), 1L, 2L, 3L, "Conversion" })!;
            PropertyInfo current = typeof(DatastoreModel).GetProperty("CurrentUpgradeScript", flags)!;
            PropertyInfo batched = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", flags)!;
            MethodInfo migrate = typeof(PersistenceProvider).GetMethod("RunBatchedPropertyValues", flags)!;
            object? upgradeLock = null;
            string? owner = null;
            string? releasedPrefix = null;
            try
            {
                session.Run($"CREATE INDEX `{index}` FOR (n:{label}) ON (n.Value)").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                session.Run($"CREATE (:{label} {{Value:'one'}}), (:{label} {{Value:'two'}}), (:{label} {{Value:'three'}}), (:{label})").Consume();
                upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
                lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(upgradeLock)!;
                current.SetValue(model, script);
                batched.SetValue(model, true);
                int attempts = 0;
                Func<object, object?> interrupted = value => ++attempts == 2 ? throw new InvalidOperationException("interrupt copy") : "converted:" + value;
                var error = Assert.Throws<TargetInvocationException>(() => migrate.Invoke(model.PersistenceProvider, new object[] { property, interrupted, "stable-signature", 1 }));
                Assert.That(error!.InnerException!.Message, Is.EqualTo("interrupt copy"));
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.Value STARTS WITH 'converted:' RETURN count(n) AS Count").First()["Count"].As<long>(), Is.Zero);
                Assert.That(session.Run($"MATCH (n:{label}) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(1));
                Assert.That(CountIndexes(session, index), Is.EqualTo(1));
                releasedPrefix = session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) RETURN n.conversionPrefix AS Prefix", new Dictionary<string, object?> { ["owner"] = owner }).First()["Prefix"].As<string>();
                lockType.GetMethod("Detach", flags)!.Invoke(upgradeLock, null);
                session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) REMOVE n.owner, n.expiresAt", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                owner = null;

                upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
                lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(upgradeLock)!;
                int resumed = 0;
                Func<object, object?> convert = value => { resumed++; return "converted:" + value; };
                migrate.Invoke(model.PersistenceProvider, new object[] { property, convert, "stable-signature", 1 });
                Assert.That(resumed, Is.EqualTo(2));
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.Value STARTS WITH 'converted:' RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(3));
                Assert.That(session.Run($"MATCH (n:{label}) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS Count").First()["Count"].As<long>(), Is.Zero);
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.Value IS NULL RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(1));
                Assert.That(CountIndexes(session, index), Is.Zero);
                batched.SetValue(model, false);
                object schema = typeof(DatastoreModel).GetMethod("GetSchemaInfo", flags)!.Invoke(model, null)!;
                typeof(Blueprint41.Refactoring.Schema.SchemaInfo).GetMethod("UpdateConstraints", flags)!.Invoke(schema, null);
                Assert.That(CountIndexes(session, index), Is.EqualTo(1));
            }
            finally
            {
                batched.SetValue(model, false);
                current.SetValue(model, null);
                if (upgradeLock is not null)
                    lockType.GetMethod("Detach", flags)!.Invoke(upgradeLock, null);
                if (owner is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) DETACH DELETE n", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                else if (releasedPrefix is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', conversionPrefix: $prefix}) WHERE n.owner IS NULL DETACH DELETE n", new Dictionary<string, object?> { ["prefix"] = releasedPrefix }).Consume();
                session.Run($"MATCH (n:{label}) DETACH DELETE n").Consume();
                session.Run($"DROP INDEX `{index}` IF EXISTS").Consume();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AdoptedIndexesRejectCompositeThenResumeAndReconcile(bool interrupted)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_SCHEMA_INTENT_TESTS") != "1")
                Assert.Ignore("Requires an isolated Neo4j 5+ test database with no upgrade marker.");
            Driver.Configure<Neo4j.Driver.IDriver>();
            LiveModel model = LiveModel.ConnectForTest();
            if (model.PersistenceProvider.Major < 5)
                Assert.Ignore("Requires Neo4j 5 or later.");
            using DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            });
            if (session.Run("MATCH (n:BP41DbUpgradeLock) RETURN count(n) AS Count").First()["Count"].As<long>() != 0)
                Assert.Ignore("An upgrade marker already exists; use an isolated database.");

            string suffix = Guid.NewGuid().ToString("N");
            string root = "BP41Adopt" + suffix;
            string child = "BP41Child" + suffix;
            string firstIndex = root + "_Value_RangeIndex";
            string secondIndex = child + "_Value_RangeIndex";
            string external = "bp41_composite_" + suffix;
            string externalLabel = "BP41Extra" + suffix;
            string externalConstraint = "bp41_extra_constraint_" + suffix;
            Entity entity = model.Entities.New(root).AddProperty("Value", typeof(string), true, IndexType.Indexed);
            model.Entities.New(child, entity);
            Property property = entity.Properties["Value"];
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
            string? owner = null;
            var batched = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", flags)!;
            try
            {
                session.Run($"CREATE INDEX `{firstIndex}` FOR (n:{root}) ON (n.Value)").Consume();
                session.Run($"CREATE INDEX `{secondIndex}` FOR (n:{child}) ON (n.Value)").Consume();
                session.Run($"CREATE INDEX `{external}` FOR (n:{child}) ON (n.Value, n.Other)").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(upgradeLock)!;
                var progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))lockType.GetMethod("GetConversionProgress", flags)!.Invoke(upgradeLock, new object[] { "1.2.3", "fingerprint", "signature" })!;
                lockType.GetMethod("StartConversion", flags)!.Invoke(upgradeLock, new object[] { progress.OperationKey, "1.2.3", "fingerprint", "signature" });
                MethodInfo getSchema = typeof(DatastoreModel).GetMethod("GetSchemaInfo", flags)!;
                object schema = getSchema.Invoke(model, null)!;
                MethodInfo remove = schema.GetType().GetMethod("RemoveAdoptedConversionIndexes", flags)!;
                batched.SetValue(model, true);
                var arguments = new object[] { property, upgradeLock, progress.OperationKey, "1.2.3", "signature" };
                var rejected = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, arguments));
                Assert.That(rejected!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(CountIndexes(session, firstIndex, secondIndex, external), Is.EqualTo(3));
                session.Run($"DROP INDEX `{external}`").Consume();
                session.Run($"CREATE TEXT INDEX `{external}` FOR (n:{child}) ON (n.Value)").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                rejected = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, arguments));
                Assert.That(rejected!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(CountIndexes(session, firstIndex, secondIndex, external), Is.EqualTo(3));
                session.Run($"DROP INDEX `{external}`").Consume();
                session.Run($"DROP INDEX `{firstIndex}`").Consume();
                session.Run($"CREATE INDEX `{firstIndex}` FOR (n:{root}Other) ON (n.Other)").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                rejected = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, arguments));
                Assert.That(rejected!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(CountIndexes(session, firstIndex, secondIndex), Is.EqualTo(2));
                session.Run($"DROP INDEX `{firstIndex}`").Consume();
                session.Run($"CREATE INDEX `{firstIndex}` FOR (n:{root}) ON (n.Value)").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                session.Run($"CREATE (:{root}:{externalLabel} {{Value:'one'}})").Consume();
                session.Run($"CREATE CONSTRAINT `{externalConstraint}` FOR (n:{externalLabel}) REQUIRE n.Value IS UNIQUE").Consume();
                rejected = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, arguments));
                Assert.That(rejected!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(CountIndexes(session, firstIndex, secondIndex), Is.EqualTo(2));
                session.Run($"DROP CONSTRAINT `{externalConstraint}`").Consume();

                if (interrupted)
                {
                    string[] labels = new[] { root, child }.OrderBy(value => value, StringComparer.Ordinal).ToArray();
                    string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
                    string modelPlan = string.Join(",", labels.Select(Encode)) + ":" + Encode("Value");
                    string[] names = new[] { firstIndex, secondIndex }.OrderBy(value => value, StringComparer.Ordinal).ToArray();
                    string plan = "v1:" + Encode("indexes-v1\n" + modelPlan + "\n" + string.Join(",", names.Select(Encode)));
                    lockType.GetMethod("GetOrStartConversionSchemaIntent", flags)!.Invoke(upgradeLock, new object[] { progress.OperationKey, "1.2.3", "signature", plan });
                    session.Run($"DROP INDEX `{firstIndex}`").Consume();
                }
                remove.Invoke(schema, arguments);
                Assert.That(CountIndexes(session, firstIndex, secondIndex), Is.EqualTo(0));
                remove.Invoke(schema, arguments);
                Assert.That(CountIndexes(session, firstIndex, secondIndex), Is.EqualTo(0));
                batched.SetValue(model, false);
                object fresh = getSchema.Invoke(model, null)!;
                Assert.That(fresh, Is.Not.SameAs(schema));
                MethodInfo reconcile = typeof(Blueprint41.Refactoring.Schema.SchemaInfo).GetMethod("UpdateConstraints", flags)!;
                reconcile.Invoke(fresh, null);
                Assert.That(CountIndexes(session, firstIndex, secondIndex), Is.EqualTo(2));
                session.Run("CALL db.awaitIndexes(60)").Consume();
                entity.Properties["Value"].Refactor.SetIndexType(IndexType.None);
                fresh = getSchema.Invoke(model, null)!;
                reconcile.Invoke(fresh, null);
                Assert.That(CountIndexes(session, firstIndex, secondIndex), Is.EqualTo(0));
            }
            finally
            {
                batched.SetValue(model, false);
                lockType.GetMethod("Detach", flags)!.Invoke(upgradeLock, null);
                if (owner is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) DETACH DELETE n", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                session.Run($"DROP CONSTRAINT `{externalConstraint}` IF EXISTS").Consume();
                session.Run($"MATCH (n:{externalLabel}) DETACH DELETE n").Consume();
                session.Run($"DROP INDEX `{external}` IF EXISTS").Consume();
                session.Run($"DROP INDEX `{firstIndex}` IF EXISTS").Consume();
                session.Run($"DROP INDEX `{secondIndex}` IF EXISTS").Consume();
            }
        }

        [TestCase("unique")]
        [TestCase("exists")]
        [TestCase("key")]
        public void AdoptedConstraintsRejectCompositeResumeAndReconcile(string kind)
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_SCHEMA_INTENT_TESTS") != "1")
                Assert.Ignore("Requires an isolated Neo4j 5+ test database.");
            Driver.Configure<Neo4j.Driver.IDriver>();
            LiveModel model = LiveModel.ConnectForTest();
            var features = model.PersistenceProvider.NodePropertyFeatures;
            if (model.PersistenceProvider.Major < 5 || (kind == "exists" && !features.Exists) || (kind == "key" && !features.Key))
                Assert.Ignore("This Neo4j edition/version does not support the constraint.");
            using DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null) config.WithDatabase(model.PersistenceProvider.Database);
            });
            if (session.Run("MATCH (n:BP41DbUpgradeLock) RETURN count(n) AS Count").First()["Count"].As<long>() != 0)
                Assert.Ignore("An upgrade marker already exists; use an isolated database.");
            string suffix = Guid.NewGuid().ToString("N");
            string root = "BP41Constraint" + suffix;
            string child = "BP41ConstraintChild" + suffix;
            string type = kind == "unique" ? "UniqueConstraint" : kind == "exists" ? "ExistsConstraint" : "KeyConstraint";
            string first = root + "_Value_" + type;
            string second = child + "_Value_" + type;
            string composite = "BP41Composite" + suffix;
            string clause = kind == "unique" ? "IS UNIQUE" : kind == "exists" ? "IS NOT NULL" : "IS NODE KEY";
            Entity entity = model.Entities.New(root).AddProperty("Value", typeof(string), kind != "exists", kind == "exists" ? IndexType.None : IndexType.Unique);
            if (kind == "key") entity.SetKey("Value");
            model.Entities.New(child, entity);
            Property property = entity.Properties["Value"];
            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object upgradeLock = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
            string? owner = null;
            var batched = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", flags)!;
            try
            {
                session.Run($"CREATE CONSTRAINT `{first}` FOR (n:{root}) REQUIRE n.Value {clause}").Consume();
                session.Run($"CREATE CONSTRAINT `{second}` FOR (n:{child}) REQUIRE n.Value {clause}").Consume();
                session.Run($"CREATE CONSTRAINT `{composite}` FOR (n:{child}) REQUIRE (n.Value, n.Other) IS UNIQUE").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                lockType.GetMethod("Acquire", flags)!.Invoke(upgradeLock, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(upgradeLock)!;
                var progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))lockType.GetMethod("GetConversionProgress", flags)!.Invoke(upgradeLock, new object[] { "1.2.3", "fingerprint", "signature" })!;
                lockType.GetMethod("StartConversion", flags)!.Invoke(upgradeLock, new object[] { progress.OperationKey, "1.2.3", "fingerprint", "signature" });
                MethodInfo getSchema = typeof(DatastoreModel).GetMethod("GetSchemaInfo", flags)!;
                object schema = getSchema.Invoke(model, null)!;
                MethodInfo remove = schema.GetType().GetMethod("RemoveAdoptedConversionIndexes", flags)!;
                var args = new object[] { property, upgradeLock, progress.OperationKey, "1.2.3", "signature" };
                batched.SetValue(model, true);
                var error = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, args));
                Assert.That(error!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(CountConstraints(session, first, second, composite), Is.EqualTo(3));
                session.Run($"DROP CONSTRAINT `{composite}`").Consume();
                session.Run($"DROP CONSTRAINT `{second}`").Consume();
                session.Run($"CREATE CONSTRAINT `{composite}` FOR (n:{child}) REQUIRE n.Value {clause}").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                error = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, args));
                Assert.That(error!.InnerException, Is.TypeOf<NotSupportedException>());
                Assert.That(CountConstraints(session, first, composite), Is.EqualTo(2));
                session.Run($"DROP CONSTRAINT `{composite}`").Consume();
                session.Run($"CREATE CONSTRAINT `{second}` FOR (n:{child}) REQUIRE n.Value {clause}").Consume();
                session.Run("CALL db.awaitIndexes(60)").Consume();
                string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
                string labels = string.Join(",", new[] { root, child }.OrderBy(value => value, StringComparer.Ordinal).Select(Encode));
                string entries = string.Join(",", new[] { "C:" + first, "C:" + second }.OrderBy(value => value, StringComparer.Ordinal).Select(Encode));
                string intent = "v1:" + Encode("schema-v2\n" + labels + ":" + Encode("Value") + "\n" + entries + "\n" + entries);
                lockType.GetMethod("GetOrStartConversionSchemaIntent", flags)!.Invoke(upgradeLock, new object[] { progress.OperationKey, "1.2.3", "signature", intent });
                session.Run($"DROP CONSTRAINT `{first}`").Consume();
                remove.Invoke(schema, args);
                remove.Invoke(schema, args);
                Assert.That(CountConstraints(session, first, second), Is.EqualTo(0));
                Assert.That(property.IsKey, Is.EqualTo(kind == "key"));
                Assert.That(property.Nullable, Is.EqualTo(kind != "exists"));
                batched.SetValue(model, false);
                object fresh = getSchema.Invoke(model, null)!;
                Assert.That(fresh, Is.Not.SameAs(schema));
                typeof(Blueprint41.Refactoring.Schema.SchemaInfo).GetMethod("UpdateConstraints", flags)!.Invoke(fresh, null);
                Assert.That(CountConstraints(session, first, second), Is.EqualTo(2));
            }
            finally
            {
                batched.SetValue(model, false);
                lockType.GetMethod("Detach", flags)!.Invoke(upgradeLock, null);
                if (owner is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) DETACH DELETE n", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                session.Run($"DROP CONSTRAINT `{composite}` IF EXISTS").Consume();
                session.Run($"DROP CONSTRAINT `{first}` IF EXISTS").Consume();
                session.Run($"DROP CONSTRAINT `{second}` IF EXISTS").Consume();
            }
        }

        private static long CountConstraints(DriverSession session, params string[] names) => session.Run(
            "SHOW CONSTRAINTS YIELD name WHERE name IN $names RETURN count(*) AS Count", new Dictionary<string, object?> { ["names"] = names }).First()["Count"].As<long>();
        private static long CountIndexes(DriverSession session, params string[] names) => session.Run(
            "SHOW INDEXES YIELD name WHERE name IN $names RETURN count(*) AS Count", new Dictionary<string, object?> { ["names"] = names }).First()["Count"].As<long>();
    }
}
#endif
