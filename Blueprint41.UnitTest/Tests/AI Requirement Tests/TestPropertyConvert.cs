using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for <c>property.Refactor.Convert(...)</c>:
    /// - Stored values are decoded with the property's current storage conversion (property-specific or model-wide), converted and
    ///   encoded with the target storage conversion; a property-specific source conversion does not block the conversion.
    /// - Without a target storage conversion the property-specific conversion is dropped; with one it becomes the property's conversion.
    /// - Custom conversion logic replaces the built-in conversion for database values and static data, also when the model is reconstructed.
    /// - The custom logic's source type must be the property's type (or its nullable form); a null result aborts the script.
    /// - Custom logic works in [Batched] scripts: an interrupted conversion resumes, and the logic cannot issue database statements.
    /// - Built-in conversions, including casts and IConvertible, also work in [Batched] scripts.
    /// - Built-in conversions don't depend on the current culture.
    /// - Converting to CompressedString decodes with the property's storage conversion and drops it; databases without byte arrays reject it.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestPropertyConvert : TestBase
    {
        private sealed class PrefixStorageConversion : StorageConversion<string, string>
        {
            public override string ReplayIdentity => "test:property-convert-prefix";
            public override string ToStorage(string value) => "stored:" + value;
            public override string FromStorage(string value)
            {
                if (!value.StartsWith("stored:", StringComparison.Ordinal))
                    throw new FormatException("The stored value does not have the expected prefix.");
                return value.Substring("stored:".Length);
            }
        }

        private class ConvertModel : DatastoreModelEx<ConvertModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("PropertyConvert")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Code", typeof(string))
                    .AddProperty("Secret", typeof(string))
                    .AddProperty("Amount", typeof(long))
                    .AddProperty("Maybe", typeof(long), true);
                Entities["PropertyConvert"].Properties["Secret"].Refactor.RegisterStorageConversion(new PrefixStorageConversion());
                Entities["PropertyConvert"].Refactor.CreateNode(new { Uid = "static", Code = "x7", Secret = "123", Amount = 5L, Maybe = (long?)9L });
                if (TransactionBase.Current is not null)
                    Transaction.Run("UNWIND range(1, 105) AS i CREATE (:PropertyConvert {Uid: toString(i), Code: 'x' + toString(i), Secret: 'stored:' + toString(i), Amount: i, Maybe: CASE WHEN i = 1 THEN null ELSE i END})").Consume();
            }

            [Version(0, 0, 1)]
            public void ConvertTypes()
            {
                Entity entity = Entities["PropertyConvert"];
                Assert.Throws<ArgumentException>(() => entity.Properties["Code"].Refactor.Convert((long value) => value.ToString(CultureInfo.InvariantCulture)));
                Assert.Throws<ArgumentException>(() => entity.Properties["Code"].Refactor.Convert(typeof(long), new PrefixStorageConversion()));
                Assert.Throws<NotSupportedException>(() => entity.Properties["Code"].Refactor.Convert(typeof(string)));

                entity.Properties["Code"].Refactor.Convert((string value) => long.Parse(value.Substring(1), CultureInfo.InvariantCulture));
                entity.Properties["Secret"].Refactor.Convert(typeof(long));
                entity.Properties["Amount"].Refactor.Convert(typeof(string), new PrefixStorageConversion());
                entity.Properties["Maybe"].Refactor.Convert((long? value) => "n" + value);
            }
        }

        private class BatchedConvertModel : DatastoreModelEx<BatchedConvertModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("BatchedPropertyConvert")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Code", typeof(string))
                    .AddProperty("Number", typeof(string));
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData() => ExecuteCypher("UNWIND range(1, 105) AS i CREATE (:BatchedPropertyConvert {Uid: toString(i), Code: 'x' + toString(i), Number: toString(i)})").Consume();
        }

        private class CultureConvertModel : DatastoreModelEx<CultureConvertModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("CultureConvert")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Ratio", typeof(double))
                    .AddProperty("Text", typeof(string));
                Entities["CultureConvert"].Refactor.CreateNode(new { Uid = "static", Ratio = 1.5, Text = "2.5" });
                if (TransactionBase.Current is not null)
                    Transaction.Run("UNWIND range(1, 3) AS i CREATE (:CultureConvert {Uid: toString(i), Ratio: i + 0.5, Text: toString(i) + '.5'})").Consume();
            }

            [Version(0, 0, 1)]
            public void ConvertTypes()
            {
                Entities["CultureConvert"].Properties["Ratio"].Refactor.Convert(typeof(string));
                Entities["CultureConvert"].Properties["Text"].Refactor.Convert(typeof(double));
            }
        }

        private class CompressConvertModel : DatastoreModelEx<CompressConvertModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("CompressConvert")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Note", typeof(string));
                Entities["CompressConvert"].Properties["Note"].Refactor.RegisterStorageConversion(new PrefixStorageConversion());
                Entities["CompressConvert"].Refactor.CreateNode(new { Uid = "static", Note = "hello" });
                if (TransactionBase.Current is not null)
                    Transaction.Run("UNWIND range(1, 3) AS i CREATE (:CompressConvert {Uid: toString(i), Note: 'stored:note' + toString(i)})").Consume();
            }

            [Version(0, 0, 1)]
            public void Compress() => Entities["CompressConvert"].Properties["Note"].Refactor.Convert(typeof(CompressedString));
        }

        private static int batchedCalls;
        private static int interruptAt;

        public static void ConvertToNull(DatastoreModel model) =>
            model.Entities["PropertyConvert"].Properties["Code"].Refactor.Convert((long value) => (string)null!);

        [Batched]
        public static void BatchedCustomConversion(DatastoreModel model) =>
            model.Entities["BatchedPropertyConvert"].Properties["Code"].Refactor.Convert((string value) =>
            {
                if (++batchedCalls == interruptAt)
                    throw new InvalidOperationException("interrupt custom conversion");
                return long.Parse(value.Substring(1), CultureInfo.InvariantCulture);
            });

        [Batched]
        public static void BatchedCustomConversionWithStatement(DatastoreModel model) =>
            model.Entities["BatchedPropertyConvert"].Properties["Code"].Refactor.Convert((string value) =>
            {
                Transaction.Run("CREATE (:ForbiddenCustomConversionStatement)").Consume();
                return long.Parse(value.Substring(1), CultureInfo.InvariantCulture);
            });

        [Batched]
        public static void BatchedBuiltInConversions(DatastoreModel model)
        {
            model.Entities["BatchedPropertyConvert"].Properties["Number"].Refactor.Convert(typeof(long));
#if NEO4J
            model.Entities["BatchedPropertyConvert"].Properties["Code"].Refactor.Convert(typeof(CompressedString));
#endif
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

        private static long Count(DatastoreModel model, string cypher) => Run(model, cypher).Single()["count"].As<long>();

        private static void AssertConvertedModel(DatastoreModel model)
        {
            Entity entity = model.Entities["PropertyConvert"];
            Assert.That(entity.Properties["Code"].SystemReturnType, Is.EqualTo(typeof(long)));
            Assert.That(entity.Properties["Secret"].SystemReturnType, Is.EqualTo(typeof(long)));
            Assert.That(entity.Properties["Amount"].SystemReturnType, Is.EqualTo(typeof(string)));
            Assert.That(entity.Properties["Maybe"].SystemReturnType, Is.EqualTo(typeof(string)));

            Assert.That(model.PersistenceProvider.ConvertFromStoredType(entity.Properties["Amount"], "stored:5"), Is.EqualTo("5"), "The target storage conversion becomes the property's conversion.");
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(entity.Properties["Secret"], 7L), Is.EqualTo(7L), "The property-specific source conversion is dropped.");

            var staticData = ((Dynamic.DynamicEntity)entity.StaticData.Single()).GetDynamicEntityValues();
            Assert.That(staticData["Code"], Is.EqualTo(7L));
            Assert.That(staticData["Secret"], Is.EqualTo(123L));
            Assert.That(staticData["Amount"], Is.EqualTo("5"));
            Assert.That(staticData["Maybe"], Is.EqualTo("n9"));
        }

        [Test]
        public void ConvertUsesPropertyStorageConversionsAndCustomLogicForDatabaseAndStaticData()
        {
            ConvertModel model = Connect<ConvertModel>().ExecuteModel(true);
            AssertConvertedModel(model);

            Assert.That(Count(model, "MATCH (n:PropertyConvert) WHERE n.Uid <> 'static' AND n.Code = toInteger(n.Uid) AND n.Secret = toInteger(n.Uid) AND n.Amount = 'stored:' + n.Uid RETURN count(n) AS count"), Is.EqualTo(105));
            Assert.That(Count(model, "MATCH (n:PropertyConvert) WHERE n.Uid <> 'static' AND n.Uid <> '1' AND n.Maybe = 'n' + n.Uid RETURN count(n) AS count"), Is.EqualTo(104));
            Assert.That(Count(model, "MATCH (n:PropertyConvert {Uid: '1'}) WHERE n.Maybe IS NULL RETURN count(n) AS count"), Is.EqualTo(1));
            Record stored = Run(model, "MATCH (n:PropertyConvert {Uid: 'static'}) RETURN n.Code AS code, n.Secret AS secret, n.Amount AS amount, n.Maybe AS maybe").Single();
            Assert.That(stored["code"].As<long>(), Is.EqualTo(7L));
            Assert.That(stored["secret"].As<long>(), Is.EqualTo(123L));
            Assert.That(stored["amount"].As<string>(), Is.EqualTo("stored:5"));
            Assert.That(stored["maybe"].As<string>(), Is.EqualTo("n9"));

            ConvertModel reconstructed = Connect<ConvertModel>(teardown: false).ExecuteModel(true);
            AssertConvertedModel(reconstructed);
        }

        [Test]
        public void CustomLogicReturningNullAbortsTheScript()
        {
            Connect<ConvertModel>().Execute(true);
            ConvertModel retry = Connect<ConvertModel>(teardown: false);
            Exception error = Assert.Catch(() => ((IDatastoreUnitTesting)retry).Execute(true, typeof(TestPropertyConvert).GetMethod(nameof(ConvertToNull))))!;
            Assert.That(error.ToString(), Does.Contain("PropertyConvert.Code"));

            Assert.That(Count(retry, "MATCH (n:PropertyConvert) WHERE n.Uid <> 'static' AND n.Code = toInteger(n.Uid) RETURN count(n) AS count"), Is.EqualTo(105));
            Assert.That(Run(retry, "MATCH (n:RefactorVersion) RETURN n.Patch AS patch").Single()["patch"].As<long>(), Is.EqualTo(1));
        }

        [Test]
        public void BatchedCustomLogicResumesAfterInterruption()
        {
            var method = typeof(TestPropertyConvert).GetMethod(nameof(BatchedCustomConversion));
            batchedCalls = 0;
            interruptAt = 101;
            try
            {
                BatchedConvertModel model = Connect<BatchedConvertModel>();
                Exception error = Assert.Catch(() => ((IDatastoreUnitTesting)model).Execute(true, method))!;
                Assert.That(error.ToString(), Does.Contain("interrupt custom conversion"));
                Assert.That(Run(model, "MATCH (n:RefactorVersion) RETURN n.Patch AS patch").Single()["patch"].As<long>(), Is.EqualTo(1));
                Run(model, "MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null");

                batchedCalls = 0;
                interruptAt = 0;
                BatchedConvertModel retry = Connect<BatchedConvertModel>(teardown: false);
                ((IDatastoreUnitTesting)retry).Execute(true, method);

                Assert.That(batchedCalls, Is.EqualTo(5), "The retry resumes after the committed first page.");
                Assert.That(retry.Entities["BatchedPropertyConvert"].Properties["Code"].SystemReturnType, Is.EqualTo(typeof(long)));
                Assert.That(Count(retry, "MATCH (n:BatchedPropertyConvert) WHERE n.Code = toInteger(n.Uid) RETURN count(n) AS count"), Is.EqualTo(105));
                Assert.That(Count(retry, "MATCH (n:BatchedPropertyConvert) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count"), Is.Zero);
                Assert.That(Run(retry, "MATCH (n:RefactorVersion) RETURN n.Patch AS patch").Single()["patch"].As<long>(), Is.EqualTo(2));
            }
            finally
            {
                batchedCalls = 0;
                interruptAt = 0;
            }
        }

        [Test]
        public void BatchedCustomLogicCannotIssueDatabaseStatements()
        {
            BatchedConvertModel model = Connect<BatchedConvertModel>();
            Exception error = Assert.Catch(() => ((IDatastoreUnitTesting)model).Execute(true, typeof(TestPropertyConvert).GetMethod(nameof(BatchedCustomConversionWithStatement))))!;
            Assert.That(error.ToString(), Does.Contain("explicitly idempotent framework operation"));

            Assert.That(Count(model, "MATCH (n:ForbiddenCustomConversionStatement) RETURN count(n) AS count"), Is.Zero);
            Assert.That(Count(model, "MATCH (n:BatchedPropertyConvert) WHERE n.Code STARTS WITH 'x' RETURN count(n) AS count"), Is.EqualTo(105));
            Assert.That(Run(model, "MATCH (n:RefactorVersion) RETURN n.Patch AS patch").Single()["patch"].As<long>(), Is.EqualTo(1));
        }

        [Test]
        public void BuiltInConversionDoesNotDependOnTheCurrentCulture()
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("nl-NL");
            try
            {
                CultureConvertModel model = Connect<CultureConvertModel>().ExecuteModel(true);

                Assert.That(Count(model, "MATCH (n:CultureConvert) WHERE n.Uid <> 'static' AND n.Ratio = n.Uid + '.5' AND n.Text = toInteger(n.Uid) + 0.5 RETURN count(n) AS count"), Is.EqualTo(3));
                Record stored = Run(model, "MATCH (n:CultureConvert {Uid: 'static'}) RETURN n.Ratio AS ratio, n.Text AS text").Single();
                Assert.That(stored["ratio"].As<string>(), Is.EqualTo("1.5"));
                Assert.That(stored["text"].As<double>(), Is.EqualTo(2.5));

                var staticData = ((Dynamic.DynamicEntity)model.Entities["CultureConvert"].StaticData.Single()).GetDynamicEntityValues();
                Assert.That(staticData["Ratio"], Is.EqualTo("1.5"));
                Assert.That(staticData["Text"], Is.EqualTo(2.5));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void BuiltInConversionsWorkInBatchedScripts()
        {
            BatchedConvertModel model = Connect<BatchedConvertModel>();
            ((IDatastoreUnitTesting)model).Execute(true, typeof(TestPropertyConvert).GetMethod(nameof(BatchedBuiltInConversions)));

            Entity entity = model.Entities["BatchedPropertyConvert"];
            Assert.That(entity.Properties["Number"].SystemReturnType, Is.EqualTo(typeof(long)));
            Assert.That(Count(model, "MATCH (n:BatchedPropertyConvert) WHERE n.Number = toInteger(n.Uid) RETURN count(n) AS count"), Is.EqualTo(105));
#if NEO4J
            Assert.That(entity.Properties["Code"].SystemReturnType, Is.EqualTo(typeof(CompressedString)));
            foreach (Record record in Run(model, "MATCH (n:BatchedPropertyConvert) RETURN n.Uid AS uid, n.Code AS code"))
                Assert.That(((CompressedString)record["code"].As<byte[]>()!).Value, Is.EqualTo("x" + record["uid"].As<string>()));
#endif
            Assert.That(Count(model, "MATCH (n:BatchedPropertyConvert) WHERE any(k IN keys(n) WHERE k STARTS WITH '__bp41c_') RETURN count(n) AS count"), Is.Zero);
            Assert.That(Run(model, "MATCH (n:RefactorVersion) RETURN n.Patch AS patch").Single()["patch"].As<long>(), Is.EqualTo(2));
        }

        [Test]
        public void ConvertToCompressedStringDecodesWithThePropertyStorageConversionAndDropsIt()
        {
#if NEO4J
            CompressConvertModel model = Connect<CompressConvertModel>().ExecuteModel(true);
            Property note = model.Entities["CompressConvert"].Properties["Note"];
            Assert.That(note.SystemReturnType, Is.EqualTo(typeof(CompressedString)));
            Assert.That(model.PersistenceProvider.GetStoredType(note), Is.EqualTo(typeof(byte[])));

            foreach (Record record in Run(model, "MATCH (n:CompressConvert) RETURN n.Uid AS uid, n.Note AS note"))
            {
                string uid = record["uid"].As<string>();
                string expected = uid == "static" ? "hello" : "note" + uid;
                Assert.That(((CompressedString)record["note"].As<byte[]>()!).Value, Is.EqualTo(expected));
            }

            var staticData = ((Dynamic.DynamicEntity)model.Entities["CompressConvert"].StaticData.Single()).GetDynamicEntityValues();
            Assert.That(((CompressedString)staticData["Note"]!).Value, Is.EqualTo("hello"));
#else
            Exception error = Assert.Catch(() => Connect<CompressConvertModel>().Execute(true))!;
            Assert.That(error.ToString(), Does.Contain("'CompressedString' has no storage mapping on this database"));
#endif
        }
    }
}
