using System;
using System.Collections.Generic;
using System.Reflection;
using Blueprint41.Core;
using Blueprint41.Refactoring;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for conversion replay identities, which batched upgrade scripts use to resume an interrupted migration safely:
    /// - Every StorageConversion must declare a ReplayIdentity; it is abstract, and an empty identity is rejected at registration.
    /// - Within a model, an identity belongs to one conversion class. Registering a different class with the same identity is rejected on every
    ///   registration path; registering the same class again is allowed.
    /// - Identities starting with "bp41:" are reserved for Blueprint41's own conversions.
    /// - Every directional conversion, including casts and IConvertible conversions, is identified by its type pair, without assembly names or versions,
    ///   so the identity is the same across Blueprint41 releases and target frameworks.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestConversionReplayIdentity
    {
        private sealed class FirstSharedIdentityConversion : StorageConversion<string, string>
        {
            public override string ReplayIdentity => "test:shared-identity";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override string ToStorage(string value) => "first:" + value;
            public override string FromStorage(string value) => value.Substring("first:".Length);
        }

        private sealed class SecondSharedIdentityConversion : StorageConversion<string, string>
        {
            public override string ReplayIdentity => "test:shared-identity";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override string ToStorage(string value) => "second:" + value;
            public override string FromStorage(string value) => value.Substring("second:".Length);
        }

        private sealed class ConfigurableIdentityConversion : StorageConversion<string, string>
        {
            public static string Identity = "";
            public override string ReplayIdentity => Identity;
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override string ToStorage(string value) => value;
            public override string FromStorage(string value) => value;
        }

        private sealed class ReservedIdentityConversion : StorageConversion<decimal, string>
        {
            public override string ReplayIdentity => "bp41:decimal-custom";
            public override string ToStorage(decimal value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            public override decimal FromStorage(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void ExecuteModel(Action<DatastoreModel> script)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)new MockModel()).Execute(false, script.Method);
        }

        [Test]
        public void StorageConversionReplayIdentityIsAbstract()
        {
            PropertyInfo identity = typeof(StorageConversion).GetProperty(nameof(StorageConversion.ReplayIdentity))!;
            Assert.That(identity.GetMethod!.IsAbstract, Is.True);
            Assert.That(identity.PropertyType, Is.EqualTo(typeof(string)));
        }

        [Test]
        public void DifferentClassWithTheSameIdentityIsRejectedModelWide() => ExecuteModel(DifferentClassWithTheSameIdentityIsRejectedModelWideScript);

        private static void DifferentClassWithTheSameIdentityIsRejectedModelWideScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new FirstSharedIdentityConversion());
            InvalidOperationException failure = Assert.Throws<InvalidOperationException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(new SecondSharedIdentityConversion()))!;
            Assert.That(failure.Message, Does.Contain("test:shared-identity").And.Contain(nameof(FirstSharedIdentityConversion)));
        }

        [Test]
        public void DifferentClassWithTheSameIdentityIsRejectedPerProperty() => ExecuteModel(DifferentClassWithTheSameIdentityIsRejectedPerPropertyScript);

        private static void DifferentClassWithTheSameIdentityIsRejectedPerPropertyScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("Example")
                .AddProperty("First", typeof(string)).WithStorageConversion(new FirstSharedIdentityConversion())
                .AddProperty("Second", typeof(string));
            Assert.Throws<InvalidOperationException>(() => entity.Properties["Second"].Refactor.RegisterStorageConversion(new SecondSharedIdentityConversion()));
        }

        [Test]
        public void TheSameClassCanBeRegisteredAgain() => ExecuteModel(TheSameClassCanBeRegisteredAgainScript);

        private static void TheSameClassCanBeRegisteredAgainScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("Example")
                .AddProperty("First", typeof(string)).WithStorageConversion(new FirstSharedIdentityConversion())
                .AddProperty("Second", typeof(string)).WithStorageConversion(new FirstSharedIdentityConversion());
            Assert.DoesNotThrow(() => ((IRefactorGlobal)model).RegisterStorageConversion(new FirstSharedIdentityConversion()));
            Assert.That(entity.Properties["Second"].ConvertToStoredType("value"), Is.EqualTo("first:value"));
        }

        [Test]
        public void TheSameClassWithDifferentScalesCanBeUsedSideBySide() => ExecuteModel(TheSameClassWithDifferentScalesCanBeUsedSideBySideScript);

        private static void TheSameClassWithDifferentScalesCanBeUsedSideBySideScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("Example")
                .AddProperty("Cents", typeof(decimal)).WithStorageConversion(new DecimalToLongStorageConversion(2))
                .AddProperty("Rate", typeof(decimal)).WithStorageConversion(new DecimalToLongStorageConversion(6));
            Assert.That(entity.Properties["Cents"].ConvertToStoredType(1.5m), Is.EqualTo(150L));
            Assert.That(entity.Properties["Rate"].ConvertToStoredType(1.5m), Is.EqualTo(1500000L));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void MissingIdentityIsRejected(string? identity)
        {
            ConfigurableIdentityConversion.Identity = identity!;
            try
            {
                ExecuteModel(MissingIdentityIsRejectedScript);
            }
            finally
            {
                ConfigurableIdentityConversion.Identity = "";
            }
        }

        private static void MissingIdentityIsRejectedScript(DatastoreModel model)
        {
            ArgumentException failure = Assert.Throws<ArgumentException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(new ConfigurableIdentityConversion()))!;
            Assert.That(failure.Message, Does.Contain(nameof(StorageConversion.ReplayIdentity)));
        }

        [Test]
        public void Bp41IdentitiesAreReservedForBlueprint41() => ExecuteModel(Bp41IdentitiesAreReservedForBlueprint41Script);

        private static void Bp41IdentitiesAreReservedForBlueprint41Script(DatastoreModel model)
        {
            ArgumentException failure = Assert.Throws<ArgumentException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(new ReservedIdentityConversion()))!;
            Assert.That(failure.Message, Does.Contain("bp41:").And.Contain("reserved"));
            Assert.DoesNotThrow(() => ((IRefactorGlobal)model).RegisterStorageConversion(new DecimalToStringStorageConversion()));
        }

        [Test]
        public void BuiltInStorageConversionIdentitiesUseTheBp41Prefix()
        {
            StorageConversion[] conversions =
            {
                new DateTimeToLongStorageConversion(),
                new DecimalToLongStorageConversion(8),
                new DecimalToStringStorageConversion(),
                new GuidToStringStorageConversion(GuidStorage.CanonicalLower),
            };
            Assert.That(Array.ConvertAll(conversions, item => item.ReplayIdentity), Is.EqualTo(new[]
            {
                "bp41:datetime-unix-milliseconds",
                "bp41:decimal-scaled-long-8",
                "bp41:decimal-string",
                "bp41:guid-canonical-lower",
            }));
        }

        [Test]
        public void DirectionalConversionsAreIdentifiedByTheirTypePair()
        {
            Assert.That(GetReplayIdentity(typeof(DateTime), typeof(long)), Is.EqualTo("bp41:System.DateTime->System.Int64"));
            Assert.That(GetReplayIdentity(typeof(DateTime?), typeof(long?)), Is.EqualTo("bp41:System.Nullable`1[System.DateTime]->System.Nullable`1[System.Int64]"));
            Assert.That(GetReplayIdentity(typeof(List<DateTime?>), typeof(List<object?>)),
                Is.EqualTo("bp41:System.Collections.Generic.List`1[System.Nullable`1[System.DateTime]]->System.Collections.Generic.List`1[System.Object]"));
            Assert.That(GetReplayIdentity(typeof(decimal[]), typeof(List<object?>)), Is.EqualTo("bp41:System.Decimal[]->System.Collections.Generic.List`1[System.Object]"));
        }

        [Test]
        public void CastAndConvertibleConversionsAreIdentifiedByTheirTypePair()
        {
            Assert.That(GetReplayIdentity(typeof(int), typeof(long)), Is.EqualTo("bp41:System.Int32->System.Int64"));
            Assert.That(GetReplayIdentity(typeof(int?), typeof(long?)), Is.EqualTo("bp41:System.Nullable`1[System.Int32]->System.Nullable`1[System.Int64]"));
            Assert.That(GetReplayIdentity(typeof(string), typeof(long)), Is.EqualTo("bp41:System.String->System.Int64"));
            Assert.That(GetReplayIdentity(typeof(string), typeof(CompressedString)), Is.EqualTo("bp41:System.String->System.CompressedString"));
        }

        private static string GetReplayIdentity(Type from, Type to)
        {
            MethodInfo getConverter = typeof(Conversion).GetMethod("GetConverter", BindingFlags.NonPublic | BindingFlags.Static)!;
            MethodInfo getReplayIdentity = typeof(Conversion).GetMethod("GetReplayIdentity", BindingFlags.NonPublic | BindingFlags.Instance)!;
            object converter = getConverter.Invoke(null, new object[] { from, to }) ?? throw new InvalidOperationException($"No conversion from '{from}' to '{to}'.");
            return (string)getReplayIdentity.Invoke(converter, null)!;
        }
    }
}
