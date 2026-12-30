using System;
using System.Reflection;
using Blueprint41.Refactoring;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for the initial storage conversions selected by DatastoreModel.InitialStorageConversions():
    /// - Every model states its initial DateTime, decimal and Guid representations; there is no hidden default and no opt-in call in a script.
    /// - A field that is not set means "not supported": the type gets no storage representation.
    /// - StorageOptions.UseV1Conversions() selects the Blueprint41 version 1 representations.
    /// - An undefined enum value is rejected when the model executes.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestInitialStorageConversions
    {
        private static readonly Guid SampleGuid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");

        private sealed class StringStorageMockModel : MockModel
        {
            protected override StorageOptions InitialStorageConversions() => new StorageOptions
            {
                DateTime = DateTimeStorage.UnixMilliseconds,
                Decimal = DecimalStorage.String,
                Guid = GuidStorage.String,
            };
        }

        private sealed class NothingSupportedMockModel : MockModel
        {
            protected override StorageOptions InitialStorageConversions() => new StorageOptions();
        }

        private sealed class UndefinedOptionMockModel : MockModel
        {
            protected override StorageOptions InitialStorageConversions() => new StorageOptions { Decimal = (DecimalStorage)99 };
        }

        private static void ExecuteModel(MockModel model, Action<DatastoreModel> script)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)model).Execute(false, script.Method);
        }

        [Test]
        public void UnsetOptionsAreNotSupported()
        {
            StorageOptions options = new StorageOptions();
            Assert.That(options.DateTime, Is.EqualTo(DateTimeStorage.NotSupported));
            Assert.That(options.Decimal, Is.EqualTo(DecimalStorage.NotSupported));
            Assert.That(options.Guid, Is.EqualTo(GuidStorage.NotSupported));
            Assert.That((int)DateTimeStorage.NotSupported, Is.Zero);
            Assert.That((int)DecimalStorage.NotSupported, Is.Zero);
            Assert.That((int)GuidStorage.NotSupported, Is.Zero);

            ExecuteModel(new NothingSupportedMockModel(), UnsetOptionsAreNotSupportedScript);
        }

        private static void UnsetOptionsAreNotSupportedScript(DatastoreModel model)
        {
            Assert.Throws<NotSupportedException>(() => model.PersistenceProvider.ConvertToStoredType(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            Assert.Throws<NotSupportedException>(() => model.PersistenceProvider.ConvertToStoredType(12.5m));
            Assert.Throws<NotSupportedException>(() => model.PersistenceProvider.ConvertToStoredType(SampleGuid));
        }

        [Test]
        public void UseV1ConversionsSelectsVersion1Representations()
        {
            StorageOptions options = StorageOptions.UseV1Conversions();
            Assert.That(options.DateTime, Is.EqualTo(DateTimeStorage.UnixMilliseconds));
            Assert.That(options.Decimal, Is.EqualTo(DecimalStorage.ScaledLong));
            Assert.That(options.Guid, Is.EqualTo(GuidStorage.BracedString));
        }

        [Test]
        public void SelectedOptionsAreAppliedBeforeTheFirstScript() => ExecuteModel(new StringStorageMockModel(), SelectedOptionsAreAppliedBeforeTheFirstScriptScript);

        private static void SelectedOptionsAreAppliedBeforeTheFirstScriptScript(DatastoreModel model)
        {
            var provider = model.PersistenceProvider;
            Assert.That(provider.ConvertToStoredType(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)), Is.EqualTo(1577934245000L));
            Assert.That(provider.ConvertToStoredType(1.50m), Is.EqualTo("1.5"));
            Assert.That(provider.ConvertFromStoredType<decimal>("1.5"), Is.EqualTo(1.5m));
            Assert.That(provider.ConvertToStoredType(SampleGuid), Is.EqualTo("c5d601e0-8312-4aa3-9c44-c804720a950b"));
            Assert.That(provider.ConvertFromStoredType<Guid>("c5d601e0-8312-4aa3-9c44-c804720a950b"), Is.EqualTo(SampleGuid));
        }

        [Test]
        public void UndefinedOptionIsRejectedWhenTheModelExecutes()
        {
            InvalidOperationException failure = Assert.Throws<InvalidOperationException>(() => ExecuteModel(new UndefinedOptionMockModel(), NoScript))!;
            Assert.That(failure.Message, Does.Contain("99").And.Contain("Decimal"));
        }

        private static void NoScript(DatastoreModel model) { }

        [Test]
        public void ScriptsCannotOptInToVersion1ConversionsAnymore()
        {
            Assert.That(typeof(IRefactorGlobal).GetMethod("UseV1Conversions"), Is.Null);
        }

        [TestCase("1.50", "1.5")]
        [TestCase("1.5", "1.5")]
        [TestCase("100", "100")]
        [TestCase("100.000", "100")]
        [TestCase("0.000", "0")]
        [TestCase("-0.00012300", "-0.000123")]
        [TestCase("0.0000000000000000000000000001", "0.0000000000000000000000000001")]
        [TestCase("79228162514264337593543950335", "79228162514264337593543950335")]
        [TestCase("-79228162514264337593543950335", "-79228162514264337593543950335")]
        public void DecimalStringStorageIsInvariantWithoutTrailingZerosAndLossless(string input, string expected)
        {
            decimal value = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);
            var conversion = new DecimalToStringStorageConversion();
            Assert.That(conversion.ToStorage(value), Is.EqualTo(expected));
            Assert.That(conversion.FromStorage(conversion.ToStorage(value)), Is.EqualTo(value));
        }

        [Test]
        public void DecimalStringStorageIgnoresTheCurrentCulture()
        {
            var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("nl-NL");
            try
            {
                var conversion = new DecimalToStringStorageConversion();
                Assert.That(conversion.ToStorage(1234.5m), Is.EqualTo("1234.5"));
                Assert.That(conversion.FromStorage("1234.5"), Is.EqualTo(1234.5m));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void GuidStorageConversionsDifferOnlyInBraces()
        {
            Assert.That(new GuidToStringStorageConversion().ToStorage(SampleGuid), Is.EqualTo("c5d601e0-8312-4aa3-9c44-c804720a950b"));
            Assert.That(new GuidToBracedStringStorageConversion().ToStorage(SampleGuid), Is.EqualTo("{c5d601e0-8312-4aa3-9c44-c804720a950b}"));
            Assert.That(new GuidToStringStorageConversion().ReplayIdentity, Is.Not.EqualTo(new GuidToBracedStringStorageConversion().ReplayIdentity));
        }
    }
}
