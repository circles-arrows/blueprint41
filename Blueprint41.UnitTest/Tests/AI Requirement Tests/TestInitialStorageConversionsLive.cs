using System;
using System.Collections.Generic;
using System.Linq;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for recording the initial storage conversions in the database:
    /// - The first upgrade records the model's options as one readable value on the RefactorVersion node.
    /// - Committing a script version keeps the other properties of the RefactorVersion node.
    /// - Once a script has completed, connecting with different options fails and names the differing fields.
    /// - A database without a recorded value (new, created with Blueprint41 version 1, or whose first upgrade never completed a script) adopts the model's options.
    /// - A field missing from the recorded value counts as not supported, so adding a field later keeps existing databases valid.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestInitialStorageConversionsLive : TestBase
    {
        private const string V1Signature = "DateTime=unix-milliseconds:v1;Decimal=scaled-long:v1;Guid=braced-lower:v1";

        private class V1OptionsModel : DatastoreModelEx<V1OptionsModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            protected override StorageOptions InitialStorageConversions() => StorageOptions.UseV1Conversions();
            [Version(0, 0, 0)]
            public void Script() => Entities.New("InitialStorageOptionsV1").AddProperty("Fee", typeof(decimal));
        }

        private class StringOptionsModel : DatastoreModelEx<StringOptionsModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            protected override StorageOptions InitialStorageConversions() => new StorageOptions
            {
                DateTime = DateTimeStorage.UnixMilliseconds,
                Decimal = DecimalStorage.String,
                Guid = GuidStorage.CanonicalLower,
            };
            [Version(0, 0, 0)]
            public void Script() => Entities.New("InitialStorageOptionsString").AddProperty("Fee", typeof(decimal));
        }

        private class NothingSupportedModel : DatastoreModelEx<NothingSupportedModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }
            [Version(0, 0, 0)]
            public void Script() => Entities.New("InitialStorageOptionsNone").AddProperty("Name", typeof(string));
        }

        private static List<Record> Run(DatastoreModel model, string cypher)
        {
            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                return session.Run(cypher).ToList();
        }

        private static string? ReadRecorded(DatastoreModel model)
        {
            List<Record> records = Run(model, "MATCH (n:RefactorVersion) RETURN n.InitialStorageConversions AS value");
            Assert.That(records, Has.Count.EqualTo(1));
            return records[0]["value"].As<string?>();
        }

        [Test]
        public void FirstUpgradeRecordsTheOptionsAndScriptCommitsKeepOtherVersionProperties()
        {
            V1OptionsModel model = Connect<V1OptionsModel>();
            Run(model, "CREATE (:RefactorVersion {Custom: 'kept'})");

            model.Execute(true);

            Record version = Run(model, "MATCH (n:RefactorVersion) RETURN n.InitialStorageConversions AS value, n.Custom AS custom, n.Major AS major").Single();
            Assert.That(version["value"].As<string>(), Is.EqualTo(V1Signature));
            Assert.That(version["custom"].As<string>(), Is.EqualTo("kept"));
            Assert.That(version["major"].As<long>(), Is.EqualTo(0L), "Precondition: the script version was committed after the options were recorded.");
        }

        [Test]
        public void RecordedValueNamesEveryFieldWithAFixedIdentity()
        {
            StringOptionsModel strings = Connect<StringOptionsModel>();
            strings.Execute(true);
            Assert.That(ReadRecorded(strings), Is.EqualTo("DateTime=unix-milliseconds:v1;Decimal=string:v1;Guid=canonical-lower:v1"));

            NothingSupportedModel nothing = Connect<NothingSupportedModel>();
            nothing.Execute(true);
            Assert.That(ReadRecorded(nothing), Is.EqualTo("DateTime=not-supported;Decimal=not-supported;Guid=not-supported"));
        }

        [Test]
        public void ReconnectingWithTheSameOptionsSucceeds()
        {
            Connect<V1OptionsModel>().Execute(true);
            V1OptionsModel again = Connect<V1OptionsModel>(teardown: false);
            Assert.DoesNotThrow(() => again.Execute(true));
            Assert.That(ReadRecorded(again), Is.EqualTo(V1Signature));
        }

        [Test]
        public void DifferentOptionsAreRejectedOnceAScriptHasCompleted()
        {
            V1OptionsModel original = Connect<V1OptionsModel>();
            original.Execute(true);

            StringOptionsModel changed = Connect<StringOptionsModel>(teardown: false);
            InvalidOperationException failure = Assert.Throws<InvalidOperationException>(() => changed.Execute(true))!;
            Assert.That(failure.Message, Does.Contain("Decimal: database 'scaled-long:v1', model 'string:v1'"));
            Assert.That(failure.Message, Does.Contain("Guid: database 'braced-lower:v1', model 'canonical-lower:v1'"));
            Assert.That(failure.Message, Does.Not.Contain("DateTime:"));
            Assert.That(failure.Message, Does.Contain("RegisterStorageConversion"));
            Assert.That(ReadRecorded(original), Is.EqualTo(V1Signature));
        }

        [Test]
        public void Version1DatabaseWithoutRecordedOptionsAdoptsTheModelOptions()
        {
            V1OptionsModel model = Connect<V1OptionsModel>();
            Run(model, "CREATE (:RefactorVersion {Major: 0, Minor: 0, Patch: 0})");

            model.Execute(true);

            Assert.That(ReadRecorded(model), Is.EqualTo(V1Signature));
        }

        [Test]
        public void FirstUpgradeThatCompletedNoScriptAdoptsTheModelOptions()
        {
            V1OptionsModel model = Connect<V1OptionsModel>();
            Run(model, "CREATE (:RefactorVersion {InitialStorageConversions: 'DateTime=not-supported;Decimal=string:v1;Guid=not-supported'})");

            model.Execute(true);

            Assert.That(ReadRecorded(model), Is.EqualTo(V1Signature));
        }

        [Test]
        public void FieldsMissingFromTheRecordedValueCountAsNotSupported()
        {
            NothingSupportedModel model = Connect<NothingSupportedModel>();
            Run(model, "CREATE (:RefactorVersion {Major: 0, Minor: 0, Patch: 0, InitialStorageConversions: 'DateTime=not-supported'})");

            Assert.DoesNotThrow(() => model.Execute(true));
        }
    }
}
