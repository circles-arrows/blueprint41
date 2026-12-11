using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Events;
using Blueprint41.Persistence;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestConversionBoundaryLive
    {
        private class LiveModel : DatastoreModel<LiveModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static LiveModel ConnectForTest() => ConnectForUnitTest(new Uri(DatabaseConnectionSettings.URI),
                AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
        }

        private static readonly PropertyInfo BatchedState = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", BindingFlags.Instance | BindingFlags.NonPublic)!;
        private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        private static object? Invoke(object target, string name, params object?[] arguments)
        {
            try
            {
                return target.GetType() == typeof(PersistenceProvider)
                    ? typeof(PersistenceProvider).GetMethod(name, PrivateInstance)!.Invoke(target, arguments)
                    : target.GetType().GetMethod(name, PrivateInstance)!.Invoke(target, arguments);
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }

        private static LiveModel Connect()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            return LiveModel.ConnectForTest();
        }

        private static DriverSession Session(LiveModel model) => model.PersistenceProvider.Driver.Session(config =>
        {
            if (model.PersistenceProvider.Database is not null)
                config.WithDatabase(model.PersistenceProvider.Database);
        });

        [Test]
        public void SimulatedBatchesRejectCallbacksAndReplayCopyPromotionAndCollisionChecks()
        {
            LiveModel model = Connect();
            string label = "BP41Replay" + Guid.NewGuid().ToString("N");
            const string temporary = "bp41`temporary";
            Entity entity = model.Entities.New(label).AddProperty("Value", typeof(string));
            Property property = entity.Properties["Value"];
            PersistenceProvider provider = model.PersistenceProvider;
            using DriverSession session = Session(model);
            int callbackQueriesRejected = 0;
            int beginQueriesRejected = 0;
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            Action<Transaction, TransactionEventArgs> onBegin = (_, __) =>
            {
                Assert.Throws<InvalidOperationException>(() => Transaction.Run($"CREATE (:{label} {{Forbidden:true}})").Consume());
                beginQueriesRejected++;
            };
            try
            {
                session.Run($"CREATE (:{label} {{Value:'one'}}), (:{label} {{Value:'two'}}), (:{label} {{Value:'three'}}), (:{label})").Consume();
                BatchedState.SetValue(model, true);
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                Assert.That((bool)Invoke(provider, "HasTemporaryProperty", property, temporary)!, Is.False);
                int attempts = 0;
                Func<object, object?> interrupted = value =>
                {
                    Assert.Throws<InvalidOperationException>(() => Transaction.Run($"CREATE (:{label} {{Forbidden:true}})").Consume());
                    callbackQueriesRejected++;
                    if (++attempts == 2)
                        throw new InvalidOperationException("interrupt copy");
                    return "converted:" + value;
                };
                Assert.That(Assert.Throws<InvalidOperationException>(() => Invoke(provider, "RunConversionCopyPhase", property, temporary, interrupted, 1))!.Message, Is.EqualTo("interrupt copy"));
                Assert.That((bool)Invoke(provider, "HasTemporaryProperty", property, temporary)!, Is.True);
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.`bp41``temporary` IS NOT NULL RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(1));

                int resumed = 0;
                Func<object, object?> convert = value => { resumed++; return "converted:" + value; };
                Invoke(provider, "RunConversionCopyPhase", property, temporary, convert, 1);
                Assert.That(resumed, Is.EqualTo(2));
                Invoke(provider, "RunConversionCopyPhase", property, temporary, convert, 1);
                Assert.That(resumed, Is.EqualTo(2));
                session.Run($"MATCH (n:{label}) WHERE n.`bp41``temporary` IS NOT NULL WITH n LIMIT 1 SET n.Value = n.`bp41``temporary` REMOVE n.`bp41``temporary`").Consume();
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.`bp41``temporary` IS NOT NULL RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(2));
                Invoke(provider, "RunConversionPromotionPhase", property, temporary, 1);
                Invoke(provider, "RunConversionPromotionPhase", property, temporary, 1);
                Assert.That((bool)Invoke(provider, "HasTemporaryProperty", property, temporary)!, Is.False);
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.Value STARTS WITH 'converted:' RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(3));
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.Value IS NULL RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(1));
                Assert.That(session.Run($"MATCH (n:{label}) WHERE n.Forbidden = true RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(0));
                Assert.That(callbackQueriesRejected, Is.EqualTo(2));
                Assert.That(beginQueriesRejected, Is.GreaterThan(0));
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
                BatchedState.SetValue(model, false);
                session.Run($"MATCH (n:{label}) DETACH DELETE n").Consume();
            }
        }

        [Test]
        public void LabelBatchDoesNotAuthorizeTransactionEventQueries()
        {
            LiveModel model = Connect();
            string suffix = Guid.NewGuid().ToString("N");
            string parentLabel = "BP41Parent" + suffix;
            string childLabel = "BP41Child" + suffix;
            Entity parent = model.Entities.New(parentLabel).Abstract();
            Entity child = model.Entities.New(childLabel, parent);
            object parser = typeof(DatastoreModel).GetProperty("Parser", PrivateInstance)!.GetValue(model)!;
            FieldInfo hasScript = parser.GetType().GetField("hasScript", PrivateInstance)!;
            using DriverSession session = Session(model);
            bool matchingBefore = TransactionBase.RequireMatchingOnBeginHandlers;
            int rejected = 0;
            int rejectedOnCommit = 0;
            Action<Transaction, TransactionEventArgs> onBegin = (transaction, _) =>
            {
                Assert.Throws<InvalidOperationException>(() => Transaction.Run($"CREATE (:{childLabel} {{Forbidden:true}})").Consume());
                rejected++;
                transaction.RequireMatchingBeforeCommitHandlers = false;
                transaction.OnBeforeCommit += (__, ___) =>
                {
                    Assert.Throws<InvalidOperationException>(() => Transaction.Run($"CREATE (:{childLabel} {{Forbidden:true}})").Consume());
                    rejectedOnCommit++;
                };
            };
            try
            {
                session.Run($"CREATE (:{childLabel})").Consume();
                hasScript.SetValue(parser, false);
                BatchedState.SetValue(model, true);
                TransactionBase.RequireMatchingOnBeginHandlers = false;
                TransactionBase.OnBegin += onBegin;
                child.Refactor.ApplyLabels();
                Assert.That(rejected, Is.GreaterThan(0));
                Assert.That(rejectedOnCommit, Is.GreaterThan(0));
                Assert.That(session.Run($"MATCH (n:{childLabel}:{parentLabel}) RETURN count(n) AS Count").First()["Count"].As<long>(), Is.EqualTo(1));
                Assert.That(session.Run($"MATCH (n:{childLabel} {{Forbidden:true}}) RETURN count(n) AS Count").First()["Count"].As<long>(), Is.Zero);
            }
            finally
            {
                TransactionBase.OnBegin -= onBegin;
                TransactionBase.RequireMatchingOnBeginHandlers = matchingBefore;
                BatchedState.SetValue(model, false);
                hasScript.SetValue(parser, true);
                session.Run($"MATCH (n:{childLabel}) DETACH DELETE n").Consume();
            }
        }

#if NEO4J
        [Test]
        public void UnsupportedCompositeSchemaIsNotDroppedInSimulatedMode()
        {
            LiveModel model = Connect();
            if (model.PersistenceProvider.Major < 5)
                Assert.Ignore("The composite-index fixture requires Neo4j 5 or later.");
            string suffix = Guid.NewGuid().ToString("N");
            string label = "BP41SchemaReplay" + suffix;
            string index = "bp41_schema_replay_" + suffix;
            Property property = model.Entities.New(label).AddProperty("Value", typeof(string)).Properties["Value"];
            using DriverSession session = Session(model);
            try
            {
                session.Run($"CREATE INDEX `{index}` FOR (n:{label}) ON (n.Value, n.Other)").Consume();
                Type schemaType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo", true)!;
#pragma warning disable SYSLIB0050
                object schema = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(schemaType);
#pragma warning restore SYSLIB0050
                BatchedState.SetValue(model, true);
                Assert.Throws<NotSupportedException>(() => Invoke(schema, "RemoveConversionConstraints", property));
                var parameters = new Dictionary<string, object?> { ["name"] = index };
                Assert.That(session.Run("SHOW INDEXES YIELD name WHERE name = $name RETURN count(*) AS Count", parameters).First()["Count"].As<long>(), Is.EqualTo(1));
            }
            finally
            {
                BatchedState.SetValue(model, false);
                session.Run($"DROP INDEX `{index}` IF EXISTS").Consume();
            }
        }
#endif
    }
}
