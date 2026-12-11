using System;
using System.Collections.Generic;
using System.Reflection;
using Blueprint41.Persistence;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestConversionSchemaIntentLive
    {
        private class LiveModel : DatastoreModel<LiveModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            public static LiveModel ConnectForTest() => ConnectForUnitTest(new Uri(DatabaseConnectionSettings.URI),
                AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
        }

        private static string Encode(string value) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value));
        private static string Intent(bool present) => "v1:" + Encode("indexes-v1\n" + Encode("Person") + ":" + Encode("Name") + "\n" + (present ? Encode("Person_Name_RangeIndex") : string.Empty));

        [Test]
        public void IntentSurvivesLockReacquisitionAndCannotBeReplaced()
        {
            if (Environment.GetEnvironmentVariable("BLUEPRINT41_RUN_LIVE_SCHEMA_INTENT_TESTS") != "1")
                Assert.Ignore("Requires an isolated test database with no BP41DbUpgradeLock marker.");
            Driver.Configure<Neo4j.Driver.IDriver>();
            LiveModel model = LiveModel.ConnectForTest();
            using DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            });
            if (session.Run("MATCH (n:BP41DbUpgradeLock) RETURN count(n) AS Count").First()["Count"].As<long>() != 0 ||
                session.Run("MATCH (n:RefactorVersion) RETURN count(n) AS Count").First()["Count"].As<long>() != 0)
                Assert.Ignore("The database already contains upgrade metadata; use an isolated database.");

            Type lockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object first = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
            object? second = null;
            string? owner = null;
            bool released = false;
            try
            {
                lockType.GetMethod("Acquire", flags)!.Invoke(first, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(first)!;
                var progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))lockType.GetMethod("GetConversionProgress", flags)!.Invoke(first, new object[] { "1.2.3", "fingerprint", "signature" })!;
                lockType.GetMethod("StartConversion", flags)!.Invoke(first, new object[] { progress.OperationKey, "1.2.3", "fingerprint", "signature" });
                MethodInfo save = lockType.GetMethod("GetOrStartConversionSchemaIntent", flags)!;
                Assert.That(save.Invoke(first, new object[] { progress.OperationKey, "1.2.3", "signature", Intent(true) }), Is.EqualTo(Intent(true)));
                lockType.GetMethod("Detach", flags)!.Invoke(first, null);
                session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) REMOVE n.owner, n.expiresAt", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                released = true;
                owner = null;
                second = Activator.CreateInstance(lockType, flags, null, new object[] { model }, null)!;
                lockType.GetMethod("Acquire", flags)!.Invoke(second, null);
                owner = (string)lockType.GetField("owner", flags)!.GetValue(second)!;
                progress = ((string OperationKey, string TemporaryProperty, string? Phase, bool IsNew))lockType.GetMethod("GetConversionProgress", flags)!.Invoke(second, new object[] { "1.2.3", "fingerprint", "signature" })!;
                Assert.That(progress.IsNew, Is.False);
                Assert.That(save.Invoke(second, new object[] { progress.OperationKey, "1.2.3", "signature", Intent(false) }), Is.EqualTo(Intent(true)));
            }
            finally
            {
                lockType.GetMethod("Detach", flags)!.Invoke(first, null);
                if (second is not null)
                    lockType.GetMethod("Detach", flags)!.Invoke(second, null);
                if (owner is not null)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', owner: $owner}) DETACH DELETE n", new Dictionary<string, object?> { ["owner"] = owner }).Consume();
                else if (released)
                    session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade', conversionFingerprint: 'fingerprint'}) WHERE n.owner IS NULL DETACH DELETE n").Consume();
            }
        }
    }
}
