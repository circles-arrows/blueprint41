using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Query;
using Blueprint41.Refactoring;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestStorageConversion
    {
        internal static T NormalizeOnAssignment<T>(Property property, T value)
            => (T)typeof(Property).GetMethod("NormalizeOnAssignment", BindingFlags.Instance | BindingFlags.NonPublic)!.MakeGenericMethod(typeof(T)).Invoke(property, new object?[] { value })!;

        internal sealed class UriToStringStorageConversion : StorageConversion<Uri, string>
        {
            public override string ReplayIdentity => "test:uri-absolute";
            public override string ToStorage(Uri value) => value.AbsoluteUri;
            public override Uri FromStorage(string value) => new Uri(value, UriKind.Absolute);
        }

        internal sealed class PrefixStringStorageConversion : StorageConversion<string, string>
        {
            public override string ReplayIdentity => "test:string-prefix";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public bool ReturnNullToStorage { get; set; }
            public bool ReturnNullFromStorage { get; set; }

            public override string ToStorage(string value) => ReturnNullToStorage ? null! : "stored:" + value;
            public override string FromStorage(string value)
            {
                if (ReturnNullFromStorage)
                    return null!;
                if (!value.StartsWith("stored:", StringComparison.Ordinal))
                    throw new FormatException("The stored value does not have the expected prefix.");
                return value.Substring("stored:".Length);
            }
        }

        internal sealed class DateTimeToStringStorageConversion : StorageConversion<DateTime, string>
        {
            public override string ReplayIdentity => "test:datetime-roundtrip";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override string ToStorage(DateTime value) => value.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            public override DateTime FromStorage(string value) => DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind);
        }

        // MockModel has decimal properties, which cannot be stored without storage options; this model only has what the scripts below use.
        private sealed class UnconvertedModel : DatastoreModelEx<UnconvertedModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void Script()
            {
                Entities.New("BaseEntity")
                    .Abstract()
                    .Virtual()
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("LastModifiedOn", typeof(DateTime)).SetRowVersionField();

                Entities.New("Person", Entities["BaseEntity"])
                    .AddProperty("Name", typeof(string), false);
            }
        }

        private static void ExecuteModel(Action<DatastoreModel> script, DatastoreModel? model = null)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)(model ?? new UnconvertedModel())).Execute(false, script.Method);
        }

        private static void WithMockTransaction(DatastoreModel model, Action action)
        {
            var current = (System.Threading.AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var transaction = (Blueprint41.Blocking.Transaction)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            current.Value = new Stack<TransactionBase>(new[] { transaction });
            try
            {
                action();
            }
            finally
            {
                current.Value = previous;
            }
        }

        [Test]
        public void BuiltInStorageConversionsAreSelectedByInitialStorageConversions()
        {
            ExecuteModel(BuiltInStorageConversionsAreNotSupportedWithoutInitialStorageConversionsScript);
            ExecuteModel(BuiltInStorageConversionsUseV1RepresentationsScript, new MockModel());
        }

        private static void BuiltInStorageConversionsAreNotSupportedWithoutInitialStorageConversionsScript(DatastoreModel model)
        {
            var provider = model.PersistenceProvider;
            Assert.Throws<NotSupportedException>(() => provider.ConvertToStoredType(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            Assert.Throws<NotSupportedException>(() => provider.ConvertToStoredType(12.5m));
            Assert.Throws<NotSupportedException>(() => provider.ConvertToStoredType(Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b")));
        }

        private static void BuiltInStorageConversionsUseV1RepresentationsScript(DatastoreModel model)
        {
            var provider = model.PersistenceProvider;
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            Guid guid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");

            Assert.That(provider.ConvertToStoredType(date), Is.EqualTo(1577934245000L));
            Assert.That(provider.ConvertFromStoredType<DateTime>(1577934245000L), Is.EqualTo(date));
            Assert.That(provider.ConvertToStoredType(12.5m), Is.EqualTo(1250000000L));
            Assert.That(provider.ConvertToStoredType(guid), Is.EqualTo(guid.ToString("B")));
            Assert.That(provider.ConvertFromStoredType<Guid>(guid.ToString("B")), Is.EqualTo(guid));
        }

        [Test]
        public void PropertyConversionResolvesCurrentUpgradePolicyAndNormalizesOptedInValues() => ExecuteModel(PropertyConversionResolvesCurrentUpgradePolicyAndNormalizesOptedInValuesScript);

        private static void PropertyConversionResolvesCurrentUpgradePolicyAndNormalizesOptedInValuesScript(DatastoreModel model)
        {
            EntityProperty property = (EntityProperty)model.Entities.New("Example").AddProperty("Moment", typeof(DateTime));
            DateTime value = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234);
            Assert.That(property.GetStoredType(), Is.Null);
            Assert.That(NormalizeOnAssignment(property, value), Is.EqualTo(value));

            ((IRefactorGlobal)model).RegisterStorageConversion(new DateTimeToLongStorageConversion());
            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(long?)));
            Assert.That(NormalizeOnAssignment(property, value), Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            property.Refactor.RegisterStorageConversion(new DateTimeToStringStorageConversion());
            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(NormalizeOnAssignment(property, value), Is.EqualTo(value));
            Assert.That(property.ConvertFromStoredType(property.ConvertToStoredType(value)), Is.EqualTo(value));
        }

        [Test]
        public void PropertyConversionFailuresIncludePropertyValueAndOriginalException() => ExecuteModel(PropertyConversionFailuresIncludePropertyValueAndOriginalExceptionScript);

        private static void PropertyConversionFailuresIncludePropertyValueAndOriginalExceptionScript(DatastoreModel model)
        {
            Property property = (EntityProperty)model.Entities.New("Example").AddProperty("Secret", typeof(string), nullable: false).WithStorageConversion(new PrefixStringStorageConversion());
            PersistenceException failure = Assert.Throws<PersistenceException>(() => property.ConvertFromStoredType("unprefixed"))!;
            Assert.That(failure.Message, Does.Contain("Example.Secret").And.Contain("unprefixed").And.Contain("model representation"));
            Assert.That(failure.Data["Value"], Is.EqualTo("unprefixed"));
            Assert.That(failure.InnerException, Is.TypeOf<FormatException>());
        }

        [Test]
        public void MigrationRejectsNullResultsAndReportsSourceProperty() => ExecuteModel(MigrationRejectsNullResultsAndReportsSourcePropertyScript);

        private static void MigrationRejectsNullResultsAndReportsSourcePropertyScript(DatastoreModel model)
        {
            Property property = (EntityProperty)model.Entities.New("Example").AddProperty("Secret", typeof(string));
            MethodInfo migrate = typeof(PersistenceProvider).GetMethod("MigrateStoredValue", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var invalid = new PrefixStringStorageConversion { ReturnNullToStorage = true };

            Assert.That(migrate.Invoke(model.PersistenceProvider, new object?[] { property, typeof(string), null, null, invalid }), Is.Null);
            var error = Assert.Throws<TargetInvocationException>(() =>
                migrate.Invoke(model.PersistenceProvider, new object?[] { property, typeof(string), "value", null, invalid }));
            Assert.That(error!.InnerException, Is.TypeOf<PersistenceException>());
            var failure = (PersistenceException)error.InnerException!;
            Assert.That(failure.Message, Does.Contain("Example.Secret").And.Contain("value").And.Contain("storage migration"));
            Assert.That(failure.Data["Value"], Is.EqualTo("value"));
            Assert.That(failure.InnerException, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void DynamicMappingReportsConversionFailuresWithPropertyContext() => ExecuteModel(DynamicMappingReportsConversionFailuresWithPropertyContextScript);

        private static void DynamicMappingReportsConversionFailuresWithPropertyContextScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("Example").AddProperty("Secret", typeof(string), nullable: false).WithStorageConversion(new PrefixStringStorageConversion());
            var dynamicEntity = (OGM)Activator.CreateInstance(typeof(Blueprint41.Dynamic.DynamicEntity), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object?[] { null, entity, false, null }, null)!;

            PersistenceException failure = Assert.Throws<PersistenceException>(() => dynamicEntity.SetData(new Dictionary<string, object?> { ["Secret"] = "unprefixed" }))!;
            Assert.That(failure.Message, Does.Contain("Example.Secret").And.Contain("unprefixed").And.Contain("model representation"));
            Assert.That(failure.Data["Value"], Is.EqualTo("unprefixed"));
            Assert.That(failure.InnerException, Is.TypeOf<FormatException>());
        }

        [Test]
        public void DateTimeConverterUsesExistingMillisecondRepresentation()
        {
            var converter = new DateTimeToLongStorageConversion();
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            Assert.That(converter.ModelType, Is.EqualTo(typeof(DateTime)));
            Assert.That(converter.StorageType, Is.EqualTo(typeof(long)));
            Assert.That(converter.ToStorage(date), Is.EqualTo(1577934245000L));
            Assert.That(converter.FromStorage(1577934245000L), Is.EqualTo(date));
        }

        [Test]
        public void DecimalConverterPreservesExistingScaleAndRounding()
        {
            var converter = new DecimalToLongStorageConversion(8);

            Assert.That(converter.ToStorage(12.345678914m), Is.EqualTo(1234567891L));
            Assert.That(converter.FromStorage(1234567891L), Is.EqualTo(12.34567891m));
        }

        [Test]
        public void GuidConverterPreservesBraceFormattedRepresentation()
        {
            var converter = new GuidToStringStorageConversion(GuidStorage.BracedLower);
            Guid guid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            string stored = "{c5d601e0-8312-4aa3-9c44-c804720a950b}";

            Assert.That(converter.ToStorage(guid), Is.EqualTo(stored));
            Assert.That(converter.FromStorage(stored), Is.EqualTo(guid));
        }

        [Test]
        public void PairedConversionsAreProviderScopedAndHandleNullableCollections() => ExecuteModel(PairedConversionsAreProviderScopedAndHandleNullableCollectionsScript);

        private static void PairedConversionsAreProviderScopedAndHandleNullableCollectionsScript(DatastoreModel model)
        {
            PersistenceProvider first = model.PersistenceProvider;
            PersistenceProvider second = new UnconvertedModel().PersistenceProvider;
            foreach (PersistenceProvider provider in new[] { first, second })
            {
                var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                    .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
                var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                    .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
                toCache[typeof(DateTime)] = null;
                toCache[typeof(DateTime?)] = null;
                fromCache[typeof(DateTime)] = null;
                fromCache[typeof(DateTime?)] = null;
            }
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            register.Invoke(first, new object[] { new DateTimeToLongStorageConversion() });
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var values = new List<DateTime?> { date, null };

            Assert.That(first.ConvertToStoredType(date), Is.EqualTo(1577934245000L));
            Assert.That(first.ConvertFromStoredType<DateTime>(1577934245000L), Is.EqualTo(date));
            Assert.Throws<NotSupportedException>(() => second.ConvertToStoredType(date));
            Assert.That(first.GetStoredType(typeof(DateTime?)), Is.EqualTo(typeof(long?)));
            Assert.That(second.GetStoredType(typeof(DateTime?)), Is.Null);
            Assert.That(first.ConvertToStoredType<DateTime?>(null), Is.Null);
            Assert.That(first.ConvertFromStoredType<DateTime?>(null), Is.Null);
            Assert.That(first.ConvertToStoredType(values), Is.EqualTo(new object?[] { 1577934245000L, null }));
            Assert.That(first.ConvertFromStoredType<List<DateTime?>>(new List<object?> { 1577934245000L, null }), Is.EqualTo(values));
            var dictionary = new Dictionary<string, DateTime?> { ["date"] = date, ["missing"] = null };
            object? storedDictionary = first.ConvertToStoredType(dictionary);
            Assert.That(first.ConvertFromStoredType<Dictionary<string, DateTime?>>(storedDictionary), Is.EquivalentTo(dictionary));
            Assert.DoesNotThrow(() => register.Invoke(first, new object[] { new DateTimeToLongStorageConversion() }));
            TargetInvocationException missing = Assert.Throws<TargetInvocationException>(() => register.Invoke(second, new object?[] { null }))!;
            Assert.That(missing.InnerException, Is.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void RegisteredCollectionMappingsDoNotRequireDirectionalCollectionConverters() => ExecuteModel(RegisteredCollectionMappingsDoNotRequireDirectionalCollectionConvertersScript);

        private static void RegisteredCollectionMappingsDoNotRequireDirectionalCollectionConvertersScript(DatastoreModel model)
        {
            var provider = model.PersistenceProvider;
            typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(provider, new object[] { new GuidToStringStorageConversion(GuidStorage.BracedLower) });
            var to = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
            var from = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
            foreach (Type type in new[] { typeof(List<Guid?>), typeof(Dictionary<Guid, string>), typeof(Dictionary<string, Guid?>) })
            {
                to.Remove(type);
                from.Remove(type);
            }
            Guid id = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            var list = new List<Guid?> { id, null };
            Assert.That(provider.GetStoredType(typeof(List<Guid?>)), Is.EqualTo(typeof(List<object>)));
            Assert.That(provider.ConvertToStoredType(list), Is.EqualTo(new object?[] { id.ToString("B"), null }));
            Assert.That(provider.ConvertFromStoredType<List<Guid?>>(new List<object?> { id.ToString("B"), null }), Is.EqualTo(list));
            var keys = new Dictionary<Guid, string> { [id] = "value" };
            Assert.That(provider.GetStoredType(keys.GetType()), Is.EqualTo(typeof(string)));
            Assert.That(provider.ConvertFromStoredType<Dictionary<Guid, string>>(provider.ConvertToStoredType(keys)), Is.EquivalentTo(keys));
            var values = new Dictionary<string, Guid?> { ["id"] = id, ["missing"] = null };
            Assert.That(provider.ConvertFromStoredType<Dictionary<string, Guid?>>(provider.ConvertToStoredType(values)), Is.EquivalentTo(values));
            Assert.That(provider.GetStoredType(typeof(List<List<Guid>>)), Is.Null);
        }

        [Test]
        public void CustomPairedConversionsAreProviderScopedAndRoundTripCollections() => ExecuteModel(CustomPairedConversionsAreProviderScopedAndRoundTripCollectionsScript);

        private static void CustomPairedConversionsAreProviderScopedAndRoundTripCollectionsScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new UriToStringStorageConversion());
            ((IRefactorGlobal)model).RegisterStorageConversion(new PrefixStringStorageConversion());
            PersistenceProvider provider = model.PersistenceProvider;
            PersistenceProvider other = new UnconvertedModel().PersistenceProvider;
            var uri = new Uri("https://example.test/path");

            Assert.That(provider.GetStoredType(typeof(Uri)), Is.EqualTo(typeof(string)));
            Assert.That(other.GetStoredType(typeof(Uri)), Is.Null);
            Assert.That(provider.ConvertToStoredType(uri), Is.EqualTo("https://example.test/path"));
            Assert.That(provider.ConvertFromStoredType<Uri>("https://example.test/path"), Is.EqualTo(uri));
            Assert.That(provider.ConvertToStoredType("value"), Is.EqualTo("stored:value"));
            Assert.That(provider.ConvertFromStoredType<string>("stored:value"), Is.EqualTo("value"));
            Assert.That(other.ConvertToStoredType("value"), Is.EqualTo("value"));
            Assert.That(provider.ConvertToStoredType<string?>(null), Is.Null);
            Assert.That(provider.ConvertFromStoredType<string?>(null), Is.Null);
            Assert.Throws<FormatException>(() => provider.ConvertFromStoredType<string>("unprefixed"));

            var uris = new List<Uri?> { uri, null };
            Assert.That(provider.ConvertToStoredType(uris), Is.EqualTo(new object?[] { "https://example.test/path", null }));
            Assert.That(provider.ConvertFromStoredType<List<Uri?>>(new List<object?> { "https://example.test/path", null }), Is.EqualTo(uris));
            var strings = new List<string?> { "value", null };
            Assert.That(provider.ConvertToStoredType(strings), Is.EqualTo(new object?[] { "stored:value", null }));
            Assert.That(provider.ConvertFromStoredType<List<string?>>(new List<object?> { "stored:value", null }), Is.EqualTo(strings));
            var dictionary = new Dictionary<string, Uri?> { ["key"] = uri, ["missing"] = null };
            object? stored = provider.ConvertToStoredType(dictionary);
            Assert.That(provider.GetStoredType(dictionary.GetType()), Is.EqualTo(typeof(string)));
            Assert.That(provider.ConvertFromStoredType<Dictionary<string, Uri?>>(stored), Is.EquivalentTo(dictionary));
        }

        [Test]
        public void NonTemporalRelationshipStartDateIsAnOrdinaryProperty() => ExecuteModel(NonTemporalRelationshipStartDateIsAnOrdinaryPropertyScript);

        private static void NonTemporalRelationshipStartDateIsAnOrdinaryPropertyScript(DatastoreModel model)
        {
            Entity first = model.Entities.New("First");
            Entity second = model.Entities.New("Second");
            Relationship relationship = model.Relations.New(first, second, "CONNECTED")
                .SetInProperty("Connections", PropertyType.Collection)
                .AddProperty("StartDate", typeof(Guid));
            Guid value = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            PersistenceException failure = Assert.Throws<PersistenceException>(() => model.PersistenceProvider.ConvertToStoredType(relationship.Properties["StartDate"], value))!;
            Assert.That(failure.InnerException, Is.TypeOf<NotSupportedException>());
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.DoesNotThrow(() => register.Invoke(model.PersistenceProvider, new object[] { new GuidToStringStorageConversion(GuidStorage.BracedLower) }));
            Assert.That(model.PersistenceProvider.GetStoredType(relationship.Properties["StartDate"]), Is.EqualTo(typeof(string)));
        }

        [Test]
        public void ListElementsUseTheOwningProvidersScalarMapping() => ExecuteModel(ListElementsUseTheOwningProvidersScalarMappingScript);

        private static void ListElementsUseTheOwningProvidersScalarMappingScript(DatastoreModel model)
        {
            PersistenceProvider first = new UnconvertedModel().PersistenceProvider;
            PersistenceProvider second = model.PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            toCache[typeof(DateTime?)] = null;
            fromCache[typeof(DateTime?)] = null;
            RegisterStorageConversion(second, new DateTimeToLongStorageConversion());
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var values = new List<DateTime?> { date, null };

            Assert.Throws<NotSupportedException>(() => first.ConvertToStoredType(values));
            Assert.That(second.ConvertToStoredType(values), Is.EqualTo(new object?[] { 1577934245000L, null }));
            Assert.Throws<NotSupportedException>(() => first.ConvertFromStoredType<List<DateTime?>>(new List<object?> { date, null }));
            Assert.That(second.ConvertFromStoredType<List<DateTime?>>(new List<object?> { 1577934245000L, null }), Is.EqualTo(values));
            Assert.That(first.ConvertToStoredType<List<DateTime?>>(null!), Is.Null);
            Assert.That(second.ConvertFromStoredType<List<DateTime?>>(null), Is.Null);
            Assert.That(second.ConvertToStoredType(new List<int> { 1, -2 }), Is.EqualTo(new object[] { 1L, -2L }));
            Assert.That(second.ConvertFromStoredType<List<int>>(new List<object> { 1L, -2L }), Is.EqualTo(new[] { 1, -2 }));
        }

        [Test]
        public void DictionaryKeysUseTheOwningProvidersScalarMapping() => ExecuteModel(DictionaryKeysUseTheOwningProvidersScalarMappingScript);

        private static void DictionaryKeysUseTheOwningProvidersScalarMappingScript(DatastoreModel model)
        {
            PersistenceProvider first = new UnconvertedModel().PersistenceProvider;
            PersistenceProvider second = model.PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            toCache[typeof(Guid)] = null;
            fromCache[typeof(Guid)] = null;
            RegisterStorageConversion(second, new GuidToStringStorageConversion(GuidStorage.BracedLower));
            Guid key = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            var values = new Dictionary<Guid, int> { [key] = 42 };

            Assert.Throws<NotSupportedException>(() => first.ConvertToStoredType(values));
            string secondStored = (string)second.ConvertToStoredType(values)!;
            Assert.That(secondStored, Does.Contain(key.ToString("B")));
            Assert.That(secondStored, Is.EqualTo(Conversion<Dictionary<Guid, int>, string>.Convert(values)));
            Assert.Throws<NotSupportedException>(() => first.ConvertFromStoredType<Dictionary<Guid, int>>(secondStored));
            Assert.That(second.ConvertFromStoredType<Dictionary<Guid, int>>(secondStored), Is.EqualTo(values));
        }

        [Test]
        public void DictionaryEntriesUseTheOwningProvidersScalarMapping() => ExecuteModel(DictionaryEntriesUseTheOwningProvidersScalarMappingScript);

        private static void DictionaryEntriesUseTheOwningProvidersScalarMappingScript(DatastoreModel model)
        {
            PersistenceProvider first = new UnconvertedModel().PersistenceProvider;
            PersistenceProvider second = model.PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            toCache[typeof(DateTime?)] = null;
            fromCache[typeof(DateTime?)] = null;
            RegisterStorageConversion(second, new DateTimeToLongStorageConversion());
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var values = new Dictionary<string, DateTime?> { ["date"] = date, ["missing"] = null };

            Assert.Throws<NotSupportedException>(() => first.ConvertToStoredType(values));
            string secondStored = (string)second.ConvertToStoredType(values)!;
            Assert.That(secondStored, Is.EqualTo(Conversion<Dictionary<string, DateTime?>, string>.Convert(values)));
            Assert.That(second.ConvertFromStoredType<Dictionary<string, DateTime?>>(secondStored), Is.EqualTo(values));
            Assert.That(second.ConvertFromStoredType<Dictionary<string, DateTime?>>(secondStored), Is.EqualTo(values));
            Assert.That(first.ConvertToStoredType<Dictionary<string, DateTime?>>(null!), Is.Null);
            Assert.That(second.ConvertFromStoredType<Dictionary<string, DateTime?>>(null), Is.Null);
            RegisterStorageConversion(second, new DecimalToLongStorageConversion(8));
            var numbers = new Dictionary<int, decimal?> { [1] = 12.5m, [2] = null };
            string storedNumbers = (string)second.ConvertToStoredType(numbers)!;
            Assert.That(storedNumbers, Is.EqualTo(Conversion<Dictionary<int, decimal?>, string>.Convert(numbers)));
            Assert.That(second.ConvertFromStoredType<Dictionary<int, decimal?>>(storedNumbers), Is.EqualTo(numbers));
        }

        [Test]
        public void DictionaryStorageRemainsCompatibleWithDirectionalConverters() => ExecuteModel(DictionaryStorageRemainsCompatibleWithDirectionalConvertersScript);

        private static void DictionaryStorageRemainsCompatibleWithDirectionalConvertersScript(DatastoreModel model)
        {
            PersistenceProvider provider = model.PersistenceProvider;
            RegisterStorageConversion(provider, new GuidToStringStorageConversion(GuidStorage.BracedLower));
            RegisterStorageConversion(provider, new DateTimeToLongStorageConversion());
            RegisterStorageConversion(provider, new DecimalToLongStorageConversion(8));
            Check(new Dictionary<bool, float?> { [true] = 1.5f, [false] = null });
            Check(new Dictionary<char, Guid> { ['x'] = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b") });
            Check(new Dictionary<DateTime, string> { [new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)] = "value" });
            Check(new Dictionary<string, char?> { ["letter"] = 'a', ["none"] = null });

            void Check<TKey, TValue>(Dictionary<TKey, TValue> values) where TKey : notnull
            {
                string expected = Conversion<Dictionary<TKey, TValue>, string>.Convert(values)!;
                string actual = (string)provider.ConvertToStoredType(values)!;
                Assert.That(actual, Is.EqualTo(expected));
                Assert.That(provider.ConvertFromStoredType<Dictionary<TKey, TValue>>(expected), Is.EqualTo(values));
            }
        }

        [Test]
        public void ReflectedPropertyUsesPropertyOnlyStorageConversion() => ExecuteModel(ReflectedPropertyUsesPropertyOnlyStorageConversionScript);

        private static void ReflectedPropertyUsesPropertyOnlyStorageConversionScript(DatastoreModel model)
        {
            Property property = (EntityProperty)model.Entities.New("Example")
                .AddProperty("LastModifiedOn", typeof(DateTime), nullable: false).WithStorageConversion(new DateTimeToStringStorageConversion());
            Assert.That(model.PersistenceProvider.GetStoredType(typeof(DateTime)), Is.Null);
            Type detailType = typeof(Data).GetNestedType("PropertyDetail", BindingFlags.NonPublic)!;
            PropertyInfo info = typeof(Datastore.Manipulation.Sync.Person.PersonData).GetProperty("LastModifiedOn")!;
            object detail = Activator.CreateInstance(detailType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { model.PersistenceProvider, property, info }, null)!;
            var get = (Func<Data, object?>)detailType.GetField("GetValue")!.GetValue(detail)!;
            var set = (Action<Data, object?>)detailType.GetField("SetValue")!.GetValue(detail)!;
            var data = new Datastore.Manipulation.Sync.Person.PersonData();
            var date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            string stored = date.ToString("O", System.Globalization.CultureInfo.InvariantCulture);

            set(data, stored);
            Assert.That(data.LastModifiedOn, Is.EqualTo(date));
            Assert.That(get(data), Is.EqualTo(stored));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GeneratedEntityMappingUsesItsModelsProvider(bool asyncFlavor)
        {
            PersistenceProvider provider = MockModel.Model.PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
            Conversion? oldTo = toCache[typeof(DateTime)];
            Conversion? oldFrom = fromCache[typeof(DateTime)];
            try
            {
                Data data = asyncFlavor
                    ? new Datastore.Manipulation.Async.Person.PersonData()
                    : new Datastore.Manipulation.Sync.Person.PersonData();
                data.MapFrom(new Dictionary<string, object?> { ["Name"] = "Ada", ["Uid"] = "1", ["LastModifiedOn"] = 1577934245000L });
                Assert.That(data.MapTo()["LastModifiedOn"], Is.EqualTo(1577934245000L));

                toCache[typeof(DateTime)] = null;
                fromCache[typeof(DateTime)] = null;
                data.MapFrom(new Dictionary<string, object?> { ["Name"] = "Ada", ["Uid"] = "1", ["LastModifiedOn"] = 1577934245000L });

                IDictionary<string, object?> stored = data.MapTo();
                Assert.That(stored["Name"], Is.EqualTo("Ada"));
                Assert.That(stored["Uid"], Is.EqualTo("1"));
                Assert.That(stored["LastModifiedOn"], Is.EqualTo(1577934245000L));
            }
            finally
            {
                toCache[typeof(DateTime)] = oldTo;
                fromCache[typeof(DateTime)] = oldFrom;
            }
        }

        [Test]
        public void DynamicRowVersionUsesFrameworkTimestampConversion() => ExecuteModel(DynamicRowVersionUsesFrameworkTimestampConversionScript);

        private static void DynamicRowVersionUsesFrameworkTimestampConversionScript(DatastoreModel model)
        {
            Entity person = model.Entities.New("ConversionPerson")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("LastModifiedOn", typeof(DateTime)).SetRowVersionField();
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            Conversion? oldTo = toCache[typeof(DateTime)];
            Conversion? oldFrom = fromCache[typeof(DateTime)];
            try
            {
                toCache[typeof(DateTime)] = null;
                fromCache[typeof(DateTime)] = null;
                var entity = (OGM)Activator.CreateInstance(typeof(Blueprint41.Dynamic.DynamicEntity), BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new object?[] { null, person, false, null }, null)!;
                entity.SetData(new Dictionary<string, object?> { ["Uid"] = "person-1", ["LastModifiedOn"] = 1577934245000L });

                Assert.That(entity.GetRowVersion(), Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
                Assert.That(entity.GetData()["LastModifiedOn"], Is.EqualTo(1577934245000L));
            }
            finally
            {
                toCache[typeof(DateTime)] = oldTo;
                fromCache[typeof(DateTime)] = oldFrom;
            }
        }

        [Test]
        public void TypedQueryResultsUseTheirModelsProvider() => ExecuteModel(TypedQueryResultsUseTheirModelsProviderScript);

        private static void TypedQueryResultsUseTheirModelsProviderScript(DatastoreModel model)
        {
            var firstModel = model;
            var secondModel = new UnconvertedModel();
            var firstCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(firstModel.PersistenceProvider)!;
            var secondCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(secondModel.PersistenceProvider)!;
            var firstTransaction = (Blueprint41.Blocking.Transaction)FormatterServices.GetUninitializedObject(typeof(Blueprint41.Blocking.Transaction));
            var secondTransaction = (Blueprint41.Blocking.Transaction)FormatterServices.GetUninitializedObject(typeof(Blueprint41.Blocking.Transaction));
            typeof(TransactionBase).GetProperty(nameof(TransactionBase.Model))!.SetValue(firstTransaction, firstModel);
            typeof(TransactionBase).GetProperty(nameof(TransactionBase.Model))!.SetValue(secondTransaction, secondModel);
            AsResult result = new DateTimeResult(null, null, typeof(DateTime)).As("date");
            Type fieldType = typeof(CompiledQueryInfo).GetNestedType("FieldInfo", BindingFlags.NonPublic)!;
            object firstField = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { firstTransaction, result }, null)!;
            object secondField = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { secondTransaction, result }, null)!;
            PropertyInfo convert = fieldType.GetProperty("ConvertMethod")!;
            var firstConvert = (Func<object?, object?>)convert.GetValue(firstField)!;
            var secondConvert = (Func<object?, object?>)convert.GetValue(secondField)!;
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            RegisterStorageConversion(firstModel.PersistenceProvider, new DateTimeToLongStorageConversion());
            Assert.That(firstConvert(1577934245000L), Is.EqualTo(date));
            Assert.Throws<NotSupportedException>(() => secondConvert(1577934245000L));
            Assert.That(firstCache[typeof(DateTime)], Is.Null);
            Assert.That(secondCache[typeof(DateTime)], Is.Null);
        }

        [Test]
        public void RowVersionQueryResultsUseFrameworkTimestampConversion()
        {
            MockModel model = MockModel.Model;
            var cache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            Conversion? old = cache[typeof(DateTime)];
            try
            {
                cache[typeof(DateTime)] = null;
                var transaction = (Blueprint41.Blocking.Transaction)FormatterServices.GetUninitializedObject(typeof(Blueprint41.Blocking.Transaction));
                typeof(TransactionBase).GetProperty(nameof(TransactionBase.Model))!.SetValue(transaction, model);
                Entity entity = model.Entities["Person"];
                AsResult result = new DateTimeResult(null!, entity.RowVersion!.Name, entity, entity.RowVersion).As("version");
                Type fieldType = typeof(CompiledQueryInfo).GetNestedType("FieldInfo", BindingFlags.NonPublic)!;
                object field = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, result }, null)!;
                var convert = (Func<object?, object?>)fieldType.GetProperty("ConvertMethod")!.GetValue(field)!;

                Assert.That(convert(1577934245000L), Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
                Assert.That(convert(null), Is.Null);
            }
            finally
            {
                cache[typeof(DateTime)] = old;
            }
        }

        [Test]
        public void QueryParametersRetainTheirStoredValuesForExecutionAndDisplay()
        {
            var compiled = (CompiledQueryInfo)FormatterServices.GetUninitializedObject(typeof(CompiledQueryInfo));
            typeof(CompiledQueryInfo).GetProperty(nameof(CompiledQueryInfo.QueryText))!.SetValue(compiled, "RETURN {date: $date}, $dateLong, $missing");
            var context = (QueryExecutionContext)FormatterServices.GetUninitializedObject(typeof(QueryExecutionContext));
            context.CompiledQuery = compiled;
            typeof(QueryExecutionContext).GetProperty("QueryParameters", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(context,
                new Dictionary<string, (object? value, bool isConstant)> { ["date"] = (1577934245000L, true), ["dateLong"] = (42L, false), ["missing"] = (null, false) });

            Dictionary<string, object?> parameters = ((IQueryExecutionContext)context).GetParameters();
            Assert.That(parameters["date"], Is.TypeOf<long>().And.EqualTo(1577934245000L));
            Assert.That(parameters["dateLong"], Is.EqualTo(42L));
            Assert.That(parameters["missing"], Is.Null);
            Assert.That(context.ToString(), Is.EqualTo("RETURN {date: 1577934245000}, 42, $missing"));
        }

        [Test]
        public void PropertyStorageConversionsOverrideModelDefaultsForEntityAndRelationshipProperties() => ExecuteModel(PropertyStorageConversionsOverrideModelDefaultsForEntityAndRelationshipPropertiesScript);

        private static void PropertyStorageConversionsOverrideModelDefaultsForEntityAndRelationshipPropertiesScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new DateTimeToLongStorageConversion());
            DateTime moment = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            Uri uri = new Uri("https://example.test/secret");
            Entity entity = model.Entities.New("Converted")
                .AddProperty("Address", typeof(Uri), nullable: false).WithStorageConversion(new UriToStringStorageConversion())
                .AddProperty("Secret", typeof(string), nullable: true).WithStorageConversion(new PrefixStringStorageConversion())
                .AddProperty("ModelMoment", typeof(DateTime))
                .AddProperty("Moment", typeof(DateTime), nullable: false).WithStorageConversion(new DateTimeToStringStorageConversion());
            Property address = entity.Properties["Address"];
            Property secret = entity.Properties["Secret"];
            Property modelMoment = entity.Properties["ModelMoment"];
            Property momentOverride = entity.Properties["Moment"];

            Assert.That(model.PersistenceProvider.GetStoredType(address), Is.EqualTo(typeof(string)));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(address, uri), Is.EqualTo(uri.AbsoluteUri));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(address, uri.AbsoluteUri), Is.EqualTo(uri));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(secret, "value"), Is.EqualTo("stored:value"));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(secret, "stored:value"), Is.EqualTo("value"));
            Assert.That(model.PersistenceProvider.ConvertToStoredType("value"), Is.EqualTo("value"));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(moment), Is.EqualTo(1577934245000L));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(modelMoment, moment), Is.EqualTo(1577934245000L));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(momentOverride, moment), Is.EqualTo(moment.ToString("O", System.Globalization.CultureInfo.InvariantCulture)));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(momentOverride, moment.ToString("O", System.Globalization.CultureInfo.InvariantCulture)), Is.EqualTo(moment));

            model.Entities.New("Source");
            model.Entities.New("Target");
            Relationship relationship = model.Relations.New(model.Entities["Source"], model.Entities["Target"], "SOURCE_TARGET", "SOURCE_TARGET")
                .SetInProperty("Targets", PropertyType.Collection)
                .AddProperty("Moment", typeof(DateTime)).WithStorageConversion(new DateTimeToStringStorageConversion());
            Property relationshipMoment = relationship.Properties["Moment"];
            string storedMoment = moment.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(model.PersistenceProvider.ConvertToStoredType(relationshipMoment, moment), Is.EqualTo(storedMoment));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(relationshipMoment, storedMoment), Is.EqualTo(moment));
        }

        [Test]
        public void QueryTypeMappingsUsePropertyStorageTypesForCustomClrTypes() => ExecuteModel(QueryTypeMappingsUsePropertyStorageTypesForCustomClrTypesScript);

        private static void QueryTypeMappingsUsePropertyStorageTypesForCustomClrTypesScript(DatastoreModel model)
        {
            Property address = (EntityProperty)model.Entities.New("Converted").AddProperty("Address", typeof(Uri), nullable: false).WithStorageConversion(new UriToStringStorageConversion());
            object translator = typeof(PersistenceProvider).GetProperty("Translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var state = (CompileState)Activator.CreateInstance(typeof(CompileState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { model.PersistenceProvider.SupportedTypeMappings, translator }, null)!;
            MethodInfo getGroup = translator.GetType().GetMethod("GetConversionGroup", BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(Property), typeof(Type), typeof(IReadOnlyDictionary<Type, TypeMapping>) }, null)!;
            MethodInfo getDefaultGroup = translator.GetType().GetMethod("GetConversionGroup", BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(Type), typeof(IReadOnlyDictionary<Type, TypeMapping>) }, null)!;
            string propertyGroup = (string)getGroup.Invoke(translator, new object[] { address, typeof(Uri), state.TypeMappings })!;
            string stringGroup = (string)getDefaultGroup.Invoke(translator, new object[] { typeof(string), state.TypeMappings })!;

            Assert.That(state.TypeMappings.ContainsKey(typeof(Uri)), Is.False);
            Assert.That(address.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(propertyGroup, Is.EqualTo(stringGroup));
        }

        [Test]
        public void PropertyStorageConversionDoesNotOverrideDefaultQueryMapping() => ExecuteModel(PropertyStorageConversionDoesNotOverrideDefaultQueryMappingScript);

        private static void PropertyStorageConversionDoesNotOverrideDefaultQueryMappingScript(DatastoreModel model)
        {
            Property property = (EntityProperty)model.Entities.New("Converted").AddProperty("CreatedAt", typeof(DateTime), nullable: false).WithStorageConversion(new DateTimeToStringStorageConversion());
            object translator = typeof(PersistenceProvider).GetProperty("Translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var state = (CompileState)Activator.CreateInstance(typeof(CompileState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { model.PersistenceProvider.QueryTypeMappings, translator }, null)!;

            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(state.TypeMappings[typeof(DateTime)].PersistedType, Is.EqualTo(typeof(long)));
        }

        [Test]
        public void PropertyRefactorStorageConversionSupportsNewAndExistingProperties()
        {
            ExecuteModel(PropertyRefactorStorageConversionSupportsNewAndExistingPropertiesScript);
            var model = new UnconvertedModel();
            var invalid = Assert.Throws<InvalidOperationException>(() => ExecuteModel(RejectMismatchedPropertyConversionScript, model));
            Assert.That(invalid!.InnerException, Is.TypeOf<ArgumentException>());
            Assert.That(model.PersistenceProvider.ConvertToStoredType(model.Entities["ScriptAdded"].Properties["Secret"], "other"), Is.EqualTo("stored:other"));
        }

        private static void PropertyRefactorStorageConversionSupportsNewAndExistingPropertiesScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("ScriptAdded").AddProperty("Secret", typeof(string));
            EntityProperty configuredProperty = entity.Properties["Secret"];
            configuredProperty.Refactor.RegisterStorageConversion(new PrefixStringStorageConversion());
            Assert.That(model.PersistenceProvider.ConvertToStoredType(configuredProperty, "value"), Is.EqualTo("stored:value"));
            Assert.DoesNotThrow(() => configuredProperty.Refactor.RegisterStorageConversion(new PrefixStringStorageConversion()));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(configuredProperty, "other"), Is.EqualTo("stored:other"));

            EntityProperty existing = model.Entities["Person"].Properties["Name"];
            Assert.DoesNotThrow(() => existing.Refactor.RegisterStorageConversion(new PrefixStringStorageConversion()));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(existing, "other"), Is.EqualTo("stored:other"));

            Entity timestampEntity = model.Entities.New("Timestamped").AddProperty("Modified", typeof(DateTime)).SetRowVersionField();
            Assert.Throws<InvalidOperationException>(() => timestampEntity.Properties["Modified"].Refactor.RegisterStorageConversion(new DateTimeToLongStorageConversion()));
            Assert.Throws<ArgumentException>(() => model.Entities.New("Invalid").AddProperty("Value", typeof(string), nullable: false).WithStorageConversion(new UriToStringStorageConversion()));
        }

        private static void RejectMismatchedPropertyConversionScript(DatastoreModel model)
        {
            EntityProperty property = (EntityProperty)model.Entities.New("ScriptAdded").AddProperty("Secret", typeof(string), nullable: false).WithStorageConversion(new PrefixStringStorageConversion());
            property.Refactor.RegisterStorageConversion(new UriToStringStorageConversion());
        }

        [Test]
        public void StorageConversionsCanBeRemovedFromPropertiesAndNativeModelTypes()
        {
            ExecuteModel(RemovePropertyStorageConversionScript);
            ExecuteModel(RemoveModelStorageConversionScript);
            InvalidOperationException unsupportedRemoval = Assert.Throws<InvalidOperationException>(() => ExecuteModel(RejectUnsupportedStorageRemovalScript))!;
            Assert.That(unsupportedRemoval.InnerException, Is.TypeOf<NotSupportedException>());
        }

        private static void RemovePropertyStorageConversionScript(DatastoreModel model)
        {
            EntityProperty property = (EntityProperty)model.Entities.New("NativeOrExplicit").AddProperty("Secret", typeof(string), nullable: false).WithStorageConversion(new PrefixStringStorageConversion());
            Assert.DoesNotThrow(() => property.Refactor.RemoveStorageConversion());
            Assert.That(model.PersistenceProvider.ConvertToStoredType(property, "value"), Is.EqualTo("value"));
        }

        private static void RemoveModelStorageConversionScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new PrefixStringStorageConversion());
            Property nativeProperty = (EntityProperty)model.Entities.New("ModelWide").AddProperty("Secret", typeof(string));
            Assert.DoesNotThrow(() => ((IRefactorGlobal)model).RemoveStorageConversion(typeof(string)));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(nativeProperty, "value"), Is.EqualTo("value"));
        }

        private static void RejectUnsupportedStorageRemovalScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new GuidToStringStorageConversion(GuidStorage.BracedLower));
            ((IRefactorGlobal)model).RemoveStorageConversion(typeof(Guid));
        }

        [Test]
        public void CustomModelWideConversionsCanBeRegisteredInUpgradeScripts() => ExecuteModel(CustomModelWideConversionsCanBeRegisteredInUpgradeScriptsScript);

        private static void CustomModelWideConversionsCanBeRegisteredInUpgradeScriptsScript(DatastoreModel model)
        {
            var other = new UnconvertedModel();
            Uri address = new Uri("https://example.test/profile");
            ((IRefactorGlobal)model).RegisterStorageConversion(new UriToStringStorageConversion());
            Property property = (EntityProperty)model.Entities.New("Converted").AddProperty("Address", typeof(Uri));

            Assert.That(model.PersistenceProvider.GetStoredType(property), Is.EqualTo(typeof(string)));
            Assert.That(model.PersistenceProvider.SupportedTypeMappings.Single(item => item.ReturnType == typeof(Uri)).PersistedType, Is.EqualTo(typeof(string)));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(property, address), Is.EqualTo(address.AbsoluteUri));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(property, address.AbsoluteUri), Is.EqualTo(address));
            Assert.That(other.PersistenceProvider.GetStoredType(typeof(Uri)), Is.Null);
            Assert.That(model.PersistenceProvider.ConvertFromStoredType<List<Uri>>(model.PersistenceProvider.ConvertToStoredType(new List<Uri> { address })), Is.EqualTo(new List<Uri> { address }));

            object translator = typeof(PersistenceProvider).GetProperty("Translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var state = (CompileState)Activator.CreateInstance(typeof(CompileState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { model.PersistenceProvider.SupportedTypeMappings, translator }, null)!;
            Assert.That(state.TypeMappings[typeof(Uri)].PersistedType, Is.EqualTo(typeof(string)));
        }

        [Test]
        public void UpgradeScriptRegistrationEnforcesOrderingAndModelIsolation()
        {
            var model = new UnconvertedModel();
            IRefactorGlobal refactor = (IRefactorGlobal)model;
            Assert.Throws<InvalidOperationException>(() => refactor.RegisterStorageConversion(new GuidToStringStorageConversion(GuidStorage.BracedLower)));
            ExecuteModel(UpgradeScriptRegistrationEnforcesOrderingAndModelIsolationScript, model);
            ExecuteModel(RegisterConversionForExistingPropertyScript);

            var dataMigrationModel = new UnconvertedModel();
            InvalidOperationException dataMigration = Assert.Throws<InvalidOperationException>(() => RunScript(dataMigrationModel, () =>
            {
                typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dataMigrationModel, true);
                try { ((IRefactorGlobal)dataMigrationModel).RegisterStorageConversion(new DecimalToLongStorageConversion(8)); }
                finally { typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dataMigrationModel, false); }
            }))!;
            Assert.That(dataMigration.InnerException!.Message, Does.Contain("data migration"));
        }

        private static void UpgradeScriptRegistrationEnforcesOrderingAndModelIsolationScript(DatastoreModel model)
        {
            var other = new UnconvertedModel();
            IRefactorGlobal refactor = (IRefactorGlobal)model;
            refactor.RegisterStorageConversion(new GuidToStringStorageConversion(GuidStorage.BracedLower));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(Guid.Empty), Is.EqualTo(Guid.Empty.ToString("B")));
            var conversions = (Dictionary<Type, StorageConversion>)typeof(PersistenceProvider)
                .GetField("storageConversions", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(other.PersistenceProvider)!;
            Assert.That(conversions, Does.Not.ContainKey(typeof(Guid)));
            Assert.DoesNotThrow(() => refactor.RegisterStorageConversion(new GuidToStringStorageConversion(GuidStorage.BracedLower)));
        }

        private static void RegisterConversionForExistingPropertyScript(DatastoreModel model)
        {
            Property existing = (EntityProperty)model.Entities.New("Existing").AddProperty("Value", typeof(Guid));
            Assert.DoesNotThrow(() => ((IRefactorGlobal)model).RegisterStorageConversion(new GuidToStringStorageConversion(GuidStorage.BracedLower)));
            Assert.That(model.PersistenceProvider.GetStoredType(existing), Is.EqualTo(typeof(string)));

            Property earlier = model.Entities["Person"].Properties["Name"];
            Assert.That(model.PersistenceProvider.ConvertToStoredType(earlier, "value"), Is.EqualTo("value"));
            Assert.DoesNotThrow(() => ((IRefactorGlobal)model).RegisterStorageConversion(new PrefixStringStorageConversion()));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(earlier, "value"), Is.EqualTo("stored:value"));
        }

        private static void RegisterStorageConversion(PersistenceProvider provider, StorageConversion conversion)
        {
            typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(provider, new object[] { conversion });
        }

        private static void RunScript(DatastoreModel model, Action action)
        {
            Type scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", BindingFlags.NonPublic)!;
            object script = Activator.CreateInstance(scriptType, new object[] { action, 0L, 0L, 0L, "test" })!;
            try
            {
                typeof(DatastoreModel).GetMethod("RunScriptChecked", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(model, new[] { script });
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                throw error.InnerException;
            }
        }

        [Test]
        public void SameTypeCustomConversionAppliesToQueryParametersAndStoredValues()
        {
            var model = new UnconvertedModel();
            ExecuteModel(RegisterSameTypeConversionScript, model);
            Property nameProperty = model.Entities["Person"].Properties["Name"];

            WithMockTransaction(model, () =>
            {
                var pattern = Datastore.Query.Node.Person.Alias(out var person);
                var name = new StringResult(person, "Name", model.Entities["Person"], nameProperty);
                var query = Cypher.Match(pattern)
                    .Where((name == Parameter.New("name", "Ada")) & name.In(Parameter.New<string>("names")))
                    .Return(name).Compile();
                var context = query.GetExecutionContext();
                Assert.That(((IQueryExecutionContext)context).GetParameters()["name"], Is.EqualTo("stored:Ada"));
                context.SetParameter("name", "Grace");
                context.SetParameter("names", new[] { "Ada", "Grace" });
                Assert.That(((IQueryExecutionContext)context).GetParameters()["name"], Is.EqualTo("stored:Grace"));
                Assert.That(((IQueryExecutionContext)context).GetParameters()["names"], Is.EqualTo(new[] { "stored:Ada", "stored:Grace" }));

                var constantPattern = Datastore.Query.Node.Person.Alias(out var constantPerson);
                var constantName = new StringResult(constantPerson, "Name", model.Entities["Person"], nameProperty);
                var constantQuery = Cypher.Match(constantPattern).Where(constantName == "Ada").Return(constantName).Compile();
                Assert.That(constantQuery.Query.CompiledQuery!.ToString(), Does.Contain("'stored:Ada'"));
                Assert.That(constantQuery.GetExecutionContext().ToString(), Does.Contain("'stored:Ada'"));

                Assert.That(model.PersistenceProvider.ConvertFromStoredType(nameProperty, "stored:Ada"), Is.EqualTo("Ada"));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(typeof(List<string>), new List<object?> { "stored:Ada", "stored:Grace" }),
                    Is.EqualTo(new[] { "Ada", "Grace" }));

                Property rowVersion = model.Entities["Person"].RowVersion!;
                var conflictPattern = Datastore.Query.Node.Person.Alias(out var conflictPerson);
                var conflictName = new StringResult(conflictPerson, "Name", model.Entities["Person"], nameProperty);
                var timestamp = new DateTimeResult(conflictPerson, rowVersion.Name, model.Entities["Person"], rowVersion);
                QueryException conflict = Assert.Throws<QueryException>(() => Cypher.Match(conflictPattern)
                    .Where((conflictName == Parameter.New<string>("shared")) & (timestamp == Parameter.New<string>("shared")))
                    .Return(conflictName).Compile())!;
                Assert.That(conflict.ErrorMessages, Has.Some.Contains("different storage conversions"));
            });
        }

        private static void RegisterSameTypeConversionScript(DatastoreModel model) =>
            ((IRefactorGlobal)model).RegisterStorageConversion(new PrefixStringStorageConversion());

        [Test]
        public void FrameworkTimestampQueryParametersUseFixedRepresentation()
        {
            MockModel model = MockModel.Model;
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            WithMockTransaction(model, () =>
            {
                var pattern = Datastore.Query.Node.Person.Alias(out var person);
                var query = Cypher.Match(pattern)
                    .Where(person.LastModifiedOn == Parameter.New("moment", date))
                    .Return(person.LastModifiedOn)
                    .Compile();
                var context = query.GetExecutionContext();
                Assert.That(((IQueryExecutionContext)context).GetParameters()["moment"], Is.EqualTo(1577934245000L));

                context.SetParameter("moment", date.AddSeconds(1));
                Assert.That(((IQueryExecutionContext)context).GetParameters()["moment"], Is.EqualTo(1577934246000L));
                context.SetParameter("moment", null);
                Assert.That(((IQueryExecutionContext)context).GetParameters()["moment"], Is.Null);

                var dates = Parameter.New("dates", new List<DateTime?> { date, null });
                var listContext = Cypher.Match(Datastore.Query.Node.Person.Alias(out var listPerson))
                    .Where(new QueryCondition(listPerson.LastModifiedOn, Operator.In, dates))
                    .Return(listPerson.LastModifiedOn)
                    .Compile()
                    .GetExecutionContext();
                Assert.That(((IQueryExecutionContext)listContext).GetParameters()["dates"], Is.EqualTo(new object?[] { 1577934245000L, null }));
                listContext.SetParameter("dates", new DateTime?[] { null, date.AddSeconds(1) });
                Assert.That(((IQueryExecutionContext)listContext).GetParameters()["dates"], Is.EqualTo(new object?[] { null, 1577934246000L }));
            });
        }

        [Test]
        public void FrameworkTimestampQueryResultsDecodeFixedRepresentation()
        {
            MockModel model = MockModel.Model;
            Property rowVersion = model.Entities["Person"].RowVersion!;
            DateTime expected = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            Assert.That(model.PersistenceProvider.ConvertFromStoredType(rowVersion, 1577934245000L), Is.EqualTo(expected));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(rowVersion, null), Is.Null);
        }

        [Test]
        public void NonGenericContractConvertsValuesAndPropagatesNull()
        {
            var converter = new PrefixStringStorageConversion();
            StorageConversion nonGeneric = converter;

            Assert.That(nonGeneric.ToStorageObject("value"), Is.EqualTo("stored:value"));
            Assert.That(nonGeneric.FromStorageObject("stored:value"), Is.EqualTo("value"));
            Assert.That(nonGeneric.ToStorageObject(null), Is.Null);
            Assert.That(nonGeneric.FromStorageObject(null), Is.Null);
            Assert.Throws<InvalidCastException>(() => nonGeneric.ToStorageObject(42));
            Assert.Throws<InvalidCastException>(() => nonGeneric.FromStorageObject(42));

            converter.ReturnNullToStorage = true;
            converter.ReturnNullFromStorage = true;
            Assert.Throws<InvalidOperationException>(() => nonGeneric.ToStorageObject("value"));
            Assert.Throws<InvalidOperationException>(() => nonGeneric.FromStorageObject("stored:value"));
        }

        [Test]
        public void StorageConversionsPropagateNullInputsAndRejectNullOutputsForValues()
        {
            var converter = new PrefixStringStorageConversion { ReturnNullToStorage = true, ReturnNullFromStorage = true };

            Assert.That(converter.ToStorageObject(null), Is.Null);
            Assert.That(converter.FromStorageObject(null), Is.Null);
            Assert.That(Assert.Throws<InvalidOperationException>(() => converter.ToStorageObject("value"))!.Message,
                Does.Contain("non-null model value"));
            Assert.That(Assert.Throws<InvalidOperationException>(() => converter.FromStorageObject("stored:value"))!.Message,
                Does.Contain("non-null stored value"));
        }
    }
}
