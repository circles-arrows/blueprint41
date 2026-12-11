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
        internal sealed class UriToStringStorageConversion : StorageConversion<Uri, string>
        {
            public override string ToStorage(Uri value) => value.AbsoluteUri;
            public override Uri FromStorage(string value) => new Uri(value, UriKind.Absolute);
        }

        internal sealed class PrefixStringStorageConversion : StorageConversion<string, string>
        {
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
            public override string ToStorage(DateTime value) => value.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            public override DateTime FromStorage(string value) => DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind);
        }

        [Test]
        public void BuiltInStorageConversionsAreOptInAndUseV1Helper()
        {
            var model = new MockModel();
            var provider = model.PersistenceProvider;
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            Guid guid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");

            Assert.That(provider.GetStoredType(typeof(DateTime)), Is.Null);
            Assert.That(provider.GetStoredType(typeof(decimal)), Is.Null);
            Assert.That(provider.GetStoredType(typeof(Guid)), Is.Null);
            Assert.That(model.PersistenceProvider.SupportedTypeMappings.Any(item => item.ReturnType == typeof(DateTime)), Is.False);
            Assert.That(model.PersistenceProvider.SupportedTypeMappings.Any(item => item.ReturnType == typeof(decimal)), Is.False);
            Assert.That(model.PersistenceProvider.SupportedTypeMappings.Any(item => item.ReturnType == typeof(Guid)), Is.False);
            Assert.That(model.PersistenceProvider.QueryTypeMappings.Any(item => item.ReturnType == typeof(DateTime)), Is.True);
            Assert.Throws<NotSupportedException>(() => provider.ConvertToStoredType(date));
            Assert.Throws<NotSupportedException>(() => provider.ConvertToStoredType(12.5m));
            Assert.Throws<NotSupportedException>(() => provider.ConvertToStoredType(guid));

            RunScript(model, () => ((IRefactorGlobal)model).UseV1Conversions());

            Assert.That(provider.ConvertToStoredType(date), Is.EqualTo(1577934245000L));
            Assert.That(provider.ConvertFromStoredType<DateTime>(1577934245000L), Is.EqualTo(date));
            Assert.That(provider.ConvertToStoredType(12.5m), Is.EqualTo(1250000000L));
            Assert.That(provider.ConvertToStoredType(guid), Is.EqualTo(guid.ToString("B")));
            Assert.That(provider.ConvertFromStoredType<Guid>(guid.ToString("B")), Is.EqualTo(guid));
            Assert.That(model.PersistenceProvider.SupportedTypeMappings.Single(item => item.ReturnType == typeof(DateTime)).PersistedType, Is.EqualTo(typeof(long)));
            Assert.That(model.PersistenceProvider.SupportedTypeMappings.Single(item => item.ReturnType == typeof(Guid)).PersistedType, Is.EqualTo(typeof(string)));
        }

        [Test]
        public void PropertyConversionResolvesCurrentUpgradePolicyAndNormalizesOptedInValues()
        {
            var model = new MockModel();
            EntityProperty property = model.Entities.New("Example").AddProperty("Moment", typeof(DateTime)).Properties["Moment"];
            DateTime value = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234);
            Assert.That(property.GetStoredType(), Is.Null);
            Assert.That(property.NormalizeOnAssignment(value), Is.EqualTo(value));

            RunScript(model, () => ((IRefactorGlobal)model).RegisterStorageConversion(new DateTimeToLongStorageConversion()));
            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(long?)));
            Assert.That(property.NormalizeOnAssignment(value), Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            RunScript(model, () => property.Refactor.RegisterStorageConversion(new DateTimeToStringStorageConversion()));
            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(property.NormalizeOnAssignment(value), Is.EqualTo(value));
            Assert.That(property.ConvertFromStoredType(property.ConvertToStoredType(value)), Is.EqualTo(value));
        }

        [Test]
        public void PropertyConversionCacheIsPublishedOnlyAfterSuccessfulModelExecution()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("Example").AddProperty("Secret", typeof(string), storageConversion: new PrefixStringStorageConversion())
                .AddProperty("OtherSecret", typeof(string), storageConversion: new PrefixStringStorageConversion());
            Property property = entity.Properties["Secret"];
            Property otherProperty = entity.Properties["OtherSecret"];
            FieldInfo cache = typeof(Property).GetField("cachedStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.That(property.ConvertToStoredType("before"), Is.EqualTo("stored:before"));
            Assert.That(otherProperty.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(cache.GetValue(property), Is.Null);
            Assert.That(cache.GetValue(otherProperty), Is.Null);

            model.Execute(false);
            System.Threading.Tasks.Parallel.For(0, 32, index =>
            {
                Assert.That(property.ConvertToStoredType("value"), Is.EqualTo("stored:value"));
            });
            object cached = cache.GetValue(property)!;
            Assert.That(cached, Is.Not.Null);
            Assert.That(property.ConvertFromStoredType("stored:value"), Is.EqualTo("value"));
            Assert.That(cache.GetValue(property), Is.SameAs(cached));
            Assert.That(otherProperty.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(cache.GetValue(otherProperty), Is.Not.Null);
        }

        [Test]
        public void PropertyConversionFailuresIncludePropertyValueAndOriginalException()
        {
            var model = new MockModel();
            Property property = model.Entities.New("Example").AddProperty("Secret", typeof(string), storageConversion: new PrefixStringStorageConversion()).Properties["Secret"];
            PersistenceException failure = Assert.Throws<PersistenceException>(() => property.ConvertFromStoredType("unprefixed"))!;
            Assert.That(failure.Message, Does.Contain("Example.Secret").And.Contain("unprefixed").And.Contain("model representation"));
            Assert.That(failure.Data["Value"], Is.EqualTo("unprefixed"));
            Assert.That(failure.InnerException, Is.TypeOf<FormatException>());
        }

        [Test]
        public void MigrationRejectsNullResultsAndReportsSourceProperty()
        {
            var model = new MockModel();
            Property property = model.Entities.New("Example").AddProperty("Secret", typeof(string)).Properties["Secret"];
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
        public void DynamicMappingReportsConversionFailuresWithPropertyContext()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("Example").AddProperty("Secret", typeof(string), storageConversion: new PrefixStringStorageConversion());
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
            var converter = new DecimalToLongStorageConversion();

            Assert.That(converter.ToStorage(12.345678914m), Is.EqualTo(1234567891L));
            Assert.That(converter.FromStorage(1234567891L), Is.EqualTo(12.34567891m));
        }

        [Test]
        public void GuidConverterPreservesBraceFormattedRepresentation()
        {
            var converter = new GuidToStringStorageConversion();
            Guid guid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            string stored = "{c5d601e0-8312-4aa3-9c44-c804720a950b}";

            Assert.That(converter.ToStorage(guid), Is.EqualTo(stored));
            Assert.That(converter.FromStorage(stored), Is.EqualTo(guid));
        }

        [Test]
        public void PairedConversionsAreProviderScopedAndHandleNullableCollections()
        {
            PersistenceProvider first = new MockModel().PersistenceProvider;
            PersistenceProvider second = new MockModel().PersistenceProvider;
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
        public void RegisteredCollectionMappingsDoNotRequireDirectionalCollectionConverters()
        {
            var provider = new MockModel().PersistenceProvider;
            typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(provider, new object[] { new GuidToStringStorageConversion() });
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
        public void CustomPairedConversionsAreProviderScopedAndRoundTripCollections()
        {
            PersistenceProvider provider = new MockModel().PersistenceProvider;
            PersistenceProvider other = new MockModel().PersistenceProvider;
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            register.Invoke(provider, new object[] { new UriToStringStorageConversion() });
            register.Invoke(provider, new object[] { new PrefixStringStorageConversion() });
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
            var dictionary = new Dictionary<Uri, string?> { [uri] = "value" };
            object? stored = provider.ConvertToStoredType(dictionary);
            Assert.That(provider.GetStoredType(dictionary.GetType()), Is.EqualTo(typeof(string)));
            Assert.That(provider.ConvertFromStoredType<Dictionary<Uri, string?>>(stored), Is.EquivalentTo(dictionary));
        }

        [TestCase(typeof(Guid))]
        [TestCase(typeof(Guid?))]
        [TestCase(typeof(List<Guid?>))]
        [TestCase(typeof(Dictionary<Guid, string>))]
        [TestCase(typeof(Dictionary<string, Guid?>))]
        public void ExistingEntityPropertiesCanMigrateToGuidStorageConversion(Type propertyType)
        {
            var model = new MockModel();
            Property property = model.Entities.New("Existing").AddProperty("Value", Nullable.GetUnderlyingType(propertyType) ?? propertyType, true).Properties["Value"];
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;

            Assert.DoesNotThrow(() => register.Invoke(model.PersistenceProvider, new object[] { new GuidToStringStorageConversion() }));
            Assert.That(model.PersistenceProvider.GetStoredType(property), Is.Not.Null);
            if (!property.SystemReturnType!.IsGenericType)
            {
                Guid value = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
                Assert.That(model.PersistenceProvider.ConvertToStoredType(property, value), Is.EqualTo(value.ToString("B")));
            }
        }

        [Test]
        public void RegistrationRejectsExistingRelationshipPropertiesButNotFrameworkTimestamps()
        {
            var model = new MockModel();
            Entity first = model.Entities.New("First").AddProperty("Version", typeof(DateTime), false).SetRowVersionField("Version");
            Entity second = model.Entities.New("Second");
            Relationship relationship = model.Relations.New(first, second, "CONNECTED").SetInProperty("Connections", PropertyType.Collection).AddTimeDependence();
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            register.Invoke(model.PersistenceProvider, new object[] { new DateTimeToLongStorageConversion() });
            relationship.AddProperty("Amount", typeof(Dictionary<string, decimal?>));

            Assert.DoesNotThrow(() => register.Invoke(model.PersistenceProvider, new object[] { new DecimalToLongStorageConversion() }));
            Property amount = relationship.Properties["Amount"];
            Assert.That(model.PersistenceProvider.GetStoredType(amount), Is.EqualTo(typeof(string)));
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            foreach (Property property in new Property[] { first.RowVersion!, relationship.Properties[relationship.CreationDate], relationship.Properties[relationship.StartDate], relationship.Properties[relationship.EndDate] })
            {
                Assert.That(model.PersistenceProvider.ConvertToStoredType(property, date), Is.EqualTo(1577934245000L));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(property, 1577934245000L), Is.EqualTo(date));
                Assert.That(model.PersistenceProvider.ConvertToStoredType(property, null), Is.Null);
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(property, null), Is.Null);
            }
        }

        [Test]
        public void NonTemporalRelationshipStartDateIsAnOrdinaryProperty()
        {
            var model = new MockModel();
            Entity first = model.Entities.New("First");
            Entity second = model.Entities.New("Second");
            Relationship relationship = model.Relations.New(first, second, "CONNECTED")
                .SetInProperty("Connections", PropertyType.Collection)
                .AddProperty("StartDate", typeof(Guid));
            Guid value = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            PersistenceException failure = Assert.Throws<PersistenceException>(() => model.PersistenceProvider.ConvertToStoredType(relationship.Properties["StartDate"], value))!;
            Assert.That(failure.InnerException, Is.TypeOf<NotSupportedException>());
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.DoesNotThrow(() => register.Invoke(model.PersistenceProvider, new object[] { new GuidToStringStorageConversion() }));
            Assert.That(model.PersistenceProvider.GetStoredType(relationship.Properties["StartDate"]), Is.EqualTo(typeof(string)));
        }

        [Test]
        public void GenericConversionsUseTheSelectedProvidersCaches()
        {
            PersistenceProvider first = new MockModel().PersistenceProvider;
            PersistenceProvider second = new MockModel().PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            toCache[typeof(int)] = null;
            fromCache[typeof(int)] = null;

            Assert.That(first.ConvertToStoredType(42), Is.TypeOf<int>());
            Assert.That(second.ConvertToStoredType(42), Is.TypeOf<long>().And.EqualTo(42L));
            Assert.That(first.ConvertFromStoredType<int>(42), Is.EqualTo(42));
            Assert.That(second.ConvertFromStoredType<int>(42L), Is.EqualTo(42));
            Assert.That(first.GetStoredType<int>(), Is.EqualTo(typeof(int)));
            Assert.That(second.GetStoredType<int>(), Is.EqualTo(typeof(long)));
        }

        [Test]
        public void ListElementsUseTheOwningProvidersScalarMapping()
        {
            PersistenceProvider first = new MockModel().PersistenceProvider;
            PersistenceProvider second = new MockModel().PersistenceProvider;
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
        public void DictionaryKeysUseTheOwningProvidersScalarMapping()
        {
            PersistenceProvider first = new MockModel().PersistenceProvider;
            PersistenceProvider second = new MockModel().PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            toCache[typeof(Guid)] = null;
            fromCache[typeof(Guid)] = null;
            RegisterStorageConversion(second, new GuidToStringStorageConversion());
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
        public void DictionaryEntriesUseTheOwningProvidersScalarMapping()
        {
            PersistenceProvider first = new MockModel().PersistenceProvider;
            PersistenceProvider second = new MockModel().PersistenceProvider;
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
            RegisterStorageConversion(second, new DecimalToLongStorageConversion());
            var numbers = new Dictionary<int, decimal?> { [1] = 12.5m, [2] = null };
            string storedNumbers = (string)second.ConvertToStoredType(numbers)!;
            Assert.That(storedNumbers, Is.EqualTo(Conversion<Dictionary<int, decimal?>, string>.Convert(numbers)));
            Assert.That(second.ConvertFromStoredType<Dictionary<int, decimal?>>(storedNumbers), Is.EqualTo(numbers));
        }

        [Test]
        public void DictionaryStorageRemainsCompatibleWithDirectionalConverters()
        {
            PersistenceProvider provider = new MockModel().PersistenceProvider;
            RegisterStorageConversion(provider, new GuidToStringStorageConversion());
            RegisterStorageConversion(provider, new DateTimeToLongStorageConversion());
            RegisterStorageConversion(provider, new DecimalToLongStorageConversion());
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
        public void ReflectionMappingUsesTheSelectedProvider()
        {
            PersistenceProvider first = new MockModel().PersistenceProvider;
            PersistenceProvider second = new MockModel().PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(first)!;
            toCache[typeof(DateTime)] = null;
            fromCache[typeof(DateTime)] = null;

            Type detailType = typeof(Data).GetNestedType("PropertyDetail", BindingFlags.NonPublic)!;
            PropertyInfo property = typeof(Datastore.Manipulation.Sync.Person.PersonData).GetProperty("LastModifiedOn")!;
            Property modelProperty = MockModel.Model.Entities["Person"].RowVersion!;
            object firstDetail = Activator.CreateInstance(detailType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { first, modelProperty, property }, null)!;
            object secondDetail = Activator.CreateInstance(detailType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { second, modelProperty, property }, null)!;
            FieldInfo getField = detailType.GetField("GetValue")!;
            FieldInfo setField = detailType.GetField("SetValue")!;
            var firstGet = (Func<Data, object?>)getField.GetValue(firstDetail)!;
            var secondGet = (Func<Data, object?>)getField.GetValue(secondDetail)!;
            var firstSet = (Action<Data, object?>)setField.GetValue(firstDetail)!;
            var secondSet = (Action<Data, object?>)setField.GetValue(secondDetail)!;
            Data firstData = new Datastore.Manipulation.Sync.Person.PersonData();
            Data secondData = new Datastore.Manipulation.Sync.Person.PersonData();
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            firstSet(firstData, 1577934245000L);
            secondSet(secondData, 1577934245000L);
            Assert.That(firstGet(firstData), Is.EqualTo(1577934245000L));
            Assert.That(secondGet(secondData), Is.EqualTo(1577934245000L));
        }

        [Test]
        public void ReflectedPropertyUsesRegisteredMappingWithoutStaticTypeEntry()
        {
            var model = new MockModel();
            MethodInfo register = typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            register.Invoke(model.PersistenceProvider, new object[] { new DateTimeToLongStorageConversion() });
            Property property = model.Entities.New("Example").AddProperty("LastModifiedOn", typeof(DateTime)).Properties["LastModifiedOn"];
            var mappings = (List<TypeMapping>)model.PersistenceProvider.SupportedTypeMappings;
            _ = model.PersistenceProvider.GetStoredType(typeof(int));
            int index = mappings.FindIndex(item => item.ReturnType == typeof(DateTime));
            mappings.RemoveAt(index);

            Type detailType = typeof(Data).GetNestedType("PropertyDetail", BindingFlags.NonPublic)!;
            PropertyInfo info = typeof(Datastore.Manipulation.Sync.Person.PersonData).GetProperty("LastModifiedOn")!;
            object detail = Activator.CreateInstance(detailType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { model.PersistenceProvider, property, info }, null)!;
            var get = (Func<Data, object?>)detailType.GetField("GetValue")!.GetValue(detail)!;
            var set = (Action<Data, object?>)detailType.GetField("SetValue")!.GetValue(detail)!;
            var data = new Datastore.Manipulation.Sync.Person.PersonData();
            set(data, 1577934245000L);
            Assert.That(data.LastModifiedOn, Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            Assert.That(get(data), Is.EqualTo(1577934245000L));
        }

        [Test]
        public void ReflectedPropertyUsesPropertyOnlyStorageConversion()
        {
            var model = new MockModel();
            Property property = model.Entities.New("Example")
                .AddProperty("LastModifiedOn", typeof(DateTime), storageConversion: new DateTimeToStringStorageConversion())
                .Properties["LastModifiedOn"];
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

        [Test]
        public void ReflectedPropertyDetailsAreSharedOnlyWithinEachGeneratedDataType()
        {
            var person = new Datastore.Manipulation.Sync.Person.PersonData { Name = "Ada", LastModifiedOn = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc) };
            var otherPerson = new Datastore.Manipulation.Sync.Person.PersonData { Name = "Grace" };
            var asyncPerson = new Datastore.Manipulation.Async.Person.PersonData { Name = "Lin" };
            var city = new Datastore.Manipulation.Sync.City.CityData { Name = "Paris", Country = "France" };
            person.Initialize((OGM)FormatterServices.GetUninitializedObject(typeof(Datastore.Manipulation.Sync.Person)));
            otherPerson.Initialize((OGM)FormatterServices.GetUninitializedObject(typeof(Datastore.Manipulation.Sync.Person)));
            asyncPerson.Initialize((OGM)FormatterServices.GetUninitializedObject(typeof(Datastore.Manipulation.Async.Person)));
            city.Initialize((OGM)FormatterServices.GetUninitializedObject(typeof(Datastore.Manipulation.Sync.City)));

            PropertyInfo details = typeof(Data).GetProperty("PropertyDetails", BindingFlags.Instance | BindingFlags.NonPublic)!;
            object personDetails = details.GetValue(person)!;
            object asyncDetails = details.GetValue(asyncPerson)!;
            Assert.That(details.GetValue(otherPerson), Is.SameAs(personDetails));
            Assert.That(asyncDetails, Is.Not.SameAs(personDetails));
            Assert.That(details.GetValue(city), Is.Not.SameAs(personDetails));
            Assert.That(((System.Collections.IDictionary)personDetails).Contains("Documents"), Is.False);
            Assert.That(((System.Collections.IDictionary)asyncDetails).Contains("Documents"), Is.False);
            Assert.That(person.GetValue("Name"), Is.EqualTo("Ada"));
            Assert.That(otherPerson.GetValue("Name"), Is.EqualTo("Grace"));
            Assert.That(asyncPerson.GetValue("Name"), Is.EqualTo("Lin"));
            Assert.That(city.GetValue("Country"), Is.EqualTo("France"));
            Assert.That(((System.Collections.IDictionary)personDetails).Contains("Country"), Is.False);
            Assert.That(person.GetValue("LastModifiedOn"), Is.EqualTo(1577934245000L));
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

        [TestCase(false)]
        [TestCase(true)]
        public void GeneratedOgmKeysUseStorageRepresentationOnlyAtTheBoundary(bool asyncFlavor)
        {
            PersistenceProvider provider = MockModel.Model.PersistenceProvider;
            var toCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;
            Conversion? oldTo = toCache[typeof(string)];
            Conversion? oldFrom = fromCache[typeof(string)];
            Guid stored = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
            string modelKey = stored.ToString("B");
            try
            {
                toCache[typeof(string)] = GetDirectionalConversion(typeof(string), typeof(Guid));
                fromCache[typeof(string)] = GetDirectionalConversion(typeof(Guid), typeof(string));
                Type wrapperType = asyncFlavor ? typeof(Datastore.Manipulation.Async.Person) : typeof(Datastore.Manipulation.Sync.Person);
                var wrapper = (OGM)FormatterServices.GetUninitializedObject(wrapperType);
                Data data = asyncFlavor ? new Datastore.Manipulation.Async.Person.PersonData() : new Datastore.Manipulation.Sync.Person.PersonData();
                wrapperType.BaseType!.GetField("innerData", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(wrapper, data);
                data.Initialize(wrapper);
                data.GetType().GetProperty("Uid")!.SetValue(data, modelKey);

                Assert.That(data.GetType().GetMethod("GetKey")!.Invoke(data, null), Is.EqualTo(modelKey));
                Assert.That(wrapper.GetKey(), Is.TypeOf<Guid>().And.EqualTo(stored));
                if (asyncFlavor)
                {
                    wrapper.SetKey(stored);
                    Assert.That(data.GetType().GetProperty("Uid")!.GetValue(data), Is.EqualTo(modelKey));
                    Assert.That(wrapper.GetKey(), Is.EqualTo(stored));
                }
            }
            finally
            {
                toCache[typeof(string)] = oldTo;
                fromCache[typeof(string)] = oldFrom;
            }
        }

        [Test]
        public void DynamicRowVersionUsesFrameworkTimestampConversion()
        {
            var model = new MockModel();
            Entity person = model.Entities.New("Person")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                .SetKey("Uid")
                .AddProperty("LastModifiedOn", typeof(DateTime))
                .SetRowVersionField("LastModifiedOn");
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
        public void DynamicStaticDataKeyUsesItsModelsProvider()
        {
            var model = new MockModel();
            Entity person = model.Entities.New("Person")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                .SetKey("Uid");
            var dynamicEntity = (OGM)Activator.CreateInstance(typeof(Blueprint41.Dynamic.DynamicEntity), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object?[] { null, person, false, null }, null)!;
            var cache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            Conversion? old = cache[typeof(string)];
            try
            {
                dynamicEntity.SetKey("person-1");
                Assert.That(dynamicEntity.GetKey(), Is.EqualTo("person-1"));
                cache[typeof(string)] = cache[typeof(int)];
                PersistenceException failure = Assert.Throws<PersistenceException>(() => dynamicEntity.GetKey())!;
                Assert.That(failure.InnerException, Is.TypeOf<InvalidCastException>());
            }
            finally
            {
                cache[typeof(string)] = old;
            }
        }

        [Test]
        public void TypedQueryResultsUseTheirModelsProvider()
        {
            var firstModel = new MockModel();
            var secondModel = new MockModel();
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
        public void PropertyStorageConversionsOverrideModelDefaultsForEntityAndRelationshipProperties()
        {
            var model = new MockModel();
            Uri uri = new Uri("https://example.test/secret");
            var uriConversion = new UriToStringStorageConversion();
            var stringConversion = new PrefixStringStorageConversion();
            Entity entity = model.Entities.New("Converted")
                .AddProperty("Address", typeof(Uri), storageConversion: uriConversion)
                .AddProperty("Secret", typeof(string), nullable: true, storageConversion: stringConversion);
            Property address = entity.Properties["Address"];
            Property secret = entity.Properties["Secret"];

            Assert.That(model.PersistenceProvider.GetStoredType(address), Is.EqualTo(typeof(string)));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(address, uri), Is.EqualTo(uri.AbsoluteUri));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(address, uri.AbsoluteUri), Is.EqualTo(uri));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(secret, "value"), Is.EqualTo("stored:value"));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(secret, "stored:value"), Is.EqualTo("value"));
            Assert.That(model.PersistenceProvider.ConvertToStoredType("value"), Is.EqualTo("value"));

            model.Entities.New("Source");
            model.Entities.New("Target");
            Relationship relationship = model.Relations.New(model.Entities["Source"], model.Entities["Target"], "SOURCE_TARGET", "SOURCE_TARGET")
                .SetInProperty("Targets", PropertyType.Collection)
                .AddProperty("Secret", typeof(string), storageConversion: new PrefixStringStorageConversion());
            Property relationshipSecret = relationship.Properties["Secret"];
            Assert.That(model.PersistenceProvider.ConvertToStoredType(relationshipSecret, "value"), Is.EqualTo("stored:value"));
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(relationshipSecret, "stored:value"), Is.EqualTo("value"));
        }

        [Test]
        public void QueryTypeMappingsUsePropertyStorageTypesForCustomClrTypes()
        {
            var model = new MockModel();
            Property address = model.Entities.New("Converted").AddProperty("Address", typeof(Uri), storageConversion: new UriToStringStorageConversion()).Properties["Address"];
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
        public void PropertyStorageConversionDoesNotOverrideDefaultQueryMapping()
        {
            var model = new MockModel();
            Property property = model.Entities.New("Converted").AddProperty("CreatedAt", typeof(DateTime), storageConversion: new DateTimeToStringStorageConversion()).Properties["CreatedAt"];
            object translator = typeof(PersistenceProvider).GetProperty("Translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var state = (CompileState)Activator.CreateInstance(typeof(CompileState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { model.PersistenceProvider.QueryTypeMappings, translator }, null)!;

            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(state.TypeMappings[typeof(DateTime)].PersistedType, Is.EqualTo(typeof(long)));
        }

        [Test]
        public void PropertyRefactorStorageConversionOnlyAllowsNewPropertiesInCurrentScript()
        {
            var model = new MockModel();
            EntityProperty? configuredProperty = null;
            RunScript(model, () =>
            {
                Entity entity = model.Entities.New("ScriptAdded").AddProperty("Secret", typeof(string));
                configuredProperty = entity.Properties["Secret"];
                configuredProperty.Refactor.RegisterStorageConversion(new PrefixStringStorageConversion());
            });

            Assert.That(model.PersistenceProvider.ConvertToStoredType(configuredProperty!, "value"), Is.EqualTo("stored:value"));
            Assert.DoesNotThrow(() =>
                RunScript(model, () => configuredProperty!.Refactor.RegisterStorageConversion(new PrefixStringStorageConversion())));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(configuredProperty!, "other"), Is.EqualTo("stored:other"));
            var invalid = Assert.Throws<InvalidOperationException>(() =>
                RunScript(model, () => configuredProperty!.Refactor.RegisterStorageConversion(new UriToStringStorageConversion())));
            Assert.That(invalid!.InnerException, Is.TypeOf<ArgumentException>());
            Assert.That(model.PersistenceProvider.ConvertToStoredType(configuredProperty!, "other"), Is.EqualTo("stored:other"));

            Entity timestampEntity = model.Entities.New("Timestamped").AddProperty("Modified", typeof(DateTime));
            timestampEntity.SetRowVersionField("Modified");
            Assert.Throws<InvalidOperationException>(() =>
                timestampEntity.Properties["Modified"].Refactor.RegisterStorageConversion(new DateTimeToLongStorageConversion()));
            Assert.Throws<ArgumentException>(() =>
                model.Entities.New("Invalid").AddProperty("Value", typeof(string), storageConversion: new UriToStringStorageConversion()));
        }

        [Test]
        public void StorageConversionsCanBeRemovedFromPropertiesAndNativeModelTypes()
        {
            var model = new MockModel();
            EntityProperty property = model.Entities.New("NativeOrExplicit").AddProperty("Secret", typeof(string), storageConversion: new PrefixStringStorageConversion()).Properties["Secret"];

            Assert.DoesNotThrow(() => RunScript(model, () => property.Refactor.RemoveStorageConversion()));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(property, "value"), Is.EqualTo("value"));

            var modelWide = new MockModel();
            Property nativeProperty = null!;
            RunScript(modelWide, () =>
            {
                ((IRefactorGlobal)modelWide).RegisterStorageConversion(new PrefixStringStorageConversion());
                nativeProperty = modelWide.Entities.New("ModelWide").AddProperty("Secret", typeof(string)).Properties["Secret"];
            });
            Assert.DoesNotThrow(() => RunScript(modelWide, () => ((IRefactorGlobal)modelWide).RemoveStorageConversion(typeof(string))));
            Assert.That(modelWide.PersistenceProvider.ConvertToStoredType(nativeProperty, "value"), Is.EqualTo("value"));

            var unsupported = new MockModel();
            RunScript(unsupported, () => ((IRefactorGlobal)unsupported).RegisterStorageConversion(new GuidToStringStorageConversion()));
            InvalidOperationException unsupportedRemoval = Assert.Throws<InvalidOperationException>(() => RunScript(unsupported, () =>
                ((IRefactorGlobal)unsupported).RemoveStorageConversion(typeof(Guid))))!;
            Assert.That(unsupportedRemoval.InnerException, Is.TypeOf<NotSupportedException>());
        }

        [Test]
        public void CustomModelWideConversionsCanBeRegisteredInUpgradeScripts()
        {
            var model = new MockModel();
            var other = new MockModel();
            Uri address = new Uri("https://example.test/profile");
            Property property = null!;
            RunScript(model, () =>
            {
                ((IRefactorGlobal)model).RegisterStorageConversion(new UriToStringStorageConversion());
                property = model.Entities.New("Converted").AddProperty("Address", typeof(Uri)).Properties["Address"];
            });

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
            var model = new MockModel();
            var other = new MockModel();
            IRefactorGlobal refactor = (IRefactorGlobal)model;
            Assert.Throws<InvalidOperationException>(() => refactor.RegisterStorageConversion(new GuidToStringStorageConversion()));

            RunScript(model, () => refactor.RegisterStorageConversion(new GuidToStringStorageConversion()));
            Assert.That(model.PersistenceProvider.ConvertToStoredType(Guid.Empty), Is.EqualTo(Guid.Empty.ToString("B")));
            var conversions = (Dictionary<Type, StorageConversion>)typeof(PersistenceProvider)
                .GetField("storageConversions", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(other.PersistenceProvider)!;
            Assert.That(conversions, Does.Not.ContainKey(typeof(Guid)));
            Assert.DoesNotThrow(() =>
                RunScript(model, () => refactor.RegisterStorageConversion(new GuidToStringStorageConversion())));

            var lateModel = new MockModel();
            Property existing = lateModel.Entities.New("Existing").AddProperty("Value", typeof(Guid)).Properties["Value"];
            Assert.DoesNotThrow(() =>
                RunScript(lateModel, () => ((IRefactorGlobal)lateModel).RegisterStorageConversion(new GuidToStringStorageConversion())));
            Assert.That(lateModel.PersistenceProvider.GetStoredType(existing), Is.EqualTo(typeof(string)));

            var dataMigrationModel = new MockModel();
            InvalidOperationException dataMigration = Assert.Throws<InvalidOperationException>(() => RunScript(dataMigrationModel, () =>
            {
                typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dataMigrationModel, true);
                try { ((IRefactorGlobal)dataMigrationModel).RegisterStorageConversion(new DecimalToLongStorageConversion()); }
                finally { typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dataMigrationModel, false); }
            }))!;
            Assert.That(dataMigration.InnerException!.Message, Does.Contain("data migration"));
        }

        private static void RegisterStorageConversion(PersistenceProvider provider, StorageConversion conversion)
        {
            typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(provider, new object[] { conversion });
        }

        private static Conversion? GetDirectionalConversion(Type fromType, Type toType)
        {
            return (Conversion?)typeof(Conversion).GetMethod("GetConverter", BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, new object[] { fromType, toType });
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
        public void SameTypeCustomConversionAppliesToQueryParametersAndResults()
        {
            MockModel model = MockModel.Model;
            var conversions = (Dictionary<Type, StorageConversion>)typeof(PersistenceProvider)
                .GetField("storageConversions", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var current = (System.Threading.AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var transaction = (Blueprint41.Blocking.Transaction)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            conversions.Add(typeof(string), new PrefixStringStorageConversion());
            current.Value = new Stack<TransactionBase>(new[] { transaction });
            try
            {
                var query = Cypher.Match(Datastore.Query.Node.Person.Alias(out var person))
                    .Where((person.Name == Parameter.New("name", "Ada")) & person.Name.In(Parameter.New<string>("names")))
                    .Return(person.Name).Compile();
                var context = query.GetExecutionContext();
                var bindings = (Dictionary<string, Property>)typeof(CompiledQueryInfo)
                    .GetProperty("PropertyParameters", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(query.CompiledQuery)!;
                Assert.That(bindings["name"], Is.SameAs(model.Entities["Person"].Properties["Name"]));
                Assert.That(bindings["names"], Is.SameAs(model.Entities["Person"].Properties["Name"]));
                Assert.That(((IQueryExecutionContext)context).GetParameters()["name"], Is.EqualTo("stored:Ada"));
                context.SetParameter("name", "Grace");
                context.SetParameter("names", new[] { "Ada", "Grace" });
                Assert.That(((IQueryExecutionContext)context).GetParameters()["name"], Is.EqualTo("stored:Grace"));
                Assert.That(((IQueryExecutionContext)context).GetParameters()["names"], Is.EqualTo(new[] { "stored:Ada", "stored:Grace" }));
                Assert.Throws<ArgumentException>(() => context.SetParameter("name", new Uri("https://example.test/mismatched")));

                var constantQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var constantPerson))
                    .Where(constantPerson.Name == "Ada").Return(constantPerson.Name).Compile();
                CompiledQueryInfo compiledConstant = constantQuery.Query.CompiledQuery!;
                Parameter constant = compiledConstant.ConstantValues.Single();
                Assert.That(compiledConstant.QueryText, Does.Contain("$" + constant.Name));
                Assert.That(compiledConstant.ToString(), Is.EqualTo(compiledConstant.QueryText.Replace("$" + constant.Name, "'stored:Ada'")));
                Assert.That(constantQuery.GetExecutionContext().ToString(), Is.EqualTo(compiledConstant.ToString()));

                Property rowVersion = model.Entities["Person"].RowVersion!;
                var id = new DateTimeResult(person, rowVersion.Name, model.Entities["Person"], rowVersion);
                var shared = Parameter.New<string>("shared");
                QueryException conflict = Assert.Throws<QueryException>(() => Cypher.Match(Datastore.Query.Node.Person.Alias(out var conflictPerson))
                    .Where((person.Name == shared) & (id == shared)).Return(person.Name).Compile())!;
                Assert.That(conflict.ErrorMessages, Has.Some.Contains("different storage conversions"));
                QueryException namedConflict = Assert.Throws<QueryException>(() => Cypher.Match(Datastore.Query.Node.Person.Alias(out var namedConflictPerson))
                    .Where((person.Name == Parameter.New<string>("same")) & (id == Parameter.New<string>("same"))).Return(person.Name).Compile())!;
                Assert.That(namedConflict.ErrorMessages, Has.Some.Contains("different storage conversions"));

                person.Name.As("nameAlias", out var alias);
                Type fieldType = typeof(CompiledQueryInfo).GetNestedType("FieldInfo", BindingFlags.NonPublic)!;
                foreach (AsResult result in new[] { person.Name.As("name"), alias.As("alias") })
                {
                    object field = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, result }, null)!;
                    var convert = (Func<object?, object?>)fieldType.GetProperty("ConvertMethod")!.GetValue(field)!;
                    Assert.That(convert("stored:Ada"), Is.EqualTo("Ada"));
                }
            }
            finally
            {
                current.Value = previous;
                conversions.Remove(typeof(string));
            }
        }

        [Test]
        public void FrameworkTimestampQueryParametersAndResultsUseFixedRepresentation()
        {
            MockModel model = MockModel.Model;
            var cache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertToStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var fromCache = (Dictionary<Type, Conversion?>)typeof(PersistenceProvider)
                .GetProperty("ConvertFromStoredTypeCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            Conversion? old = cache[typeof(DateTime)];
            Conversion? oldNullable = cache[typeof(DateTime?)];
            Conversion? oldFrom = fromCache[typeof(DateTime)];
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var current = (System.Threading.AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var transaction = (Blueprint41.Blocking.Transaction)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            current.Value = new Stack<TransactionBase>(new[] { transaction });
            try
            {
                cache[typeof(DateTime)] = null;
                cache[typeof(DateTime?)] = null;
                fromCache[typeof(DateTime)] = null;
                {
                    var parameter = Parameter.New("moment", date);
                    var query = Cypher.Match(Datastore.Query.Node.Person.Alias(out var person))
                        .Where((person.LastModifiedOn == parameter) & person.LastModifiedOn.In(new[] { date }))
                        .Return(person.LastModifiedOn, person.LastModifiedOn.ConvertMinToNull())
                        .Compile();
                    var context = query.GetExecutionContext();
                    var values = ((IQueryExecutionContext)context).GetParameters();
                    Assert.That(values["moment"], Is.EqualTo(1577934245000L));
                    Assert.That(values.Values, Has.Some.EqualTo(new object?[] { 1577934245000L }));
                    Assert.That(values.Values, Has.Some.EqualTo(Conversion<DateTime, long>.Convert(DateTime.MinValue)));
                    context.SetParameter("moment", date.AddSeconds(1));
                    Assert.That(((IQueryExecutionContext)context).GetParameters()["moment"], Is.EqualTo(1577934246000L));
                    context.SetParameter("moment", null);
                    Assert.That(((IQueryExecutionContext)context).GetParameters()["moment"], Is.Null);

                    var dates = Parameter.New("dates", new List<DateTime?> { date, null });
                    var listQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var listPerson))
                        .Where(new QueryCondition(listPerson.LastModifiedOn, Operator.In, dates))
                        .Return(listPerson.LastModifiedOn).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)listQuery).GetParameters()["dates"], Is.EqualTo(new object?[] { 1577934245000L, null }));
                    listQuery.SetParameter("dates", new DateTime?[] { null, date.AddSeconds(1) });
                    Assert.That(((IQueryExecutionContext)listQuery).GetParameters()["dates"], Is.EqualTo(new object?[] { null, 1577934246000L }));

                    var setParameter = Parameter.New<DateTime?>("assigned", date);
                    var assignment = Cypher.Match(Datastore.Query.Node.Person.Alias(out var assignedPerson))
                        .Set(new[] { new Assignment(assignedPerson.LastModifiedOn, (JsNotation<DateTime?>)setParameter) })
                        .Return(assignedPerson.LastModifiedOn).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)assignment).GetParameters()["assigned"], Is.EqualTo(1577934245000L));

                    var aliasQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var aliasedPerson))
                        .With(aliasedPerson.LastModifiedOn.As("stamp", out var stamp))
                        .Where(stamp == Parameter.New("aliasDate", date)).Return(stamp).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)aliasQuery).GetParameters()["aliasDate"], Is.EqualTo(1577934245000L));
                    var nullQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var nullPerson))
                        .Where(nullPerson.LastModifiedOn == (DateTime?)null).Return(nullPerson).Compile();
                    Assert.That(nullQuery.CompiledQuery!.QueryText, Does.Contain("IS NULL"));

                    Entity ordinaryEntity = model.Entities.New("Ordinary")
                        .AddProperty("Date", typeof(DateTime), storageConversion: new DateTimeToLongStorageConversion());
                    var ordinary = new DateTimeResult(person, "Date", ordinaryEntity, ordinaryEntity.Properties["Date"]);
                    var ordinaryQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var unused))
                        .Where(ordinary == Parameter.New("ordinaryDate", date)).Return(ordinary).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)ordinaryQuery).GetParameters()["ordinaryDate"], Is.EqualTo(1577934245000L));
                    QueryException conflict = Assert.Throws<QueryException>(() => Cypher.Match(Datastore.Query.Node.Person.Alias(out var ignored))
                        .Where((ordinary == Parameter.New("shared", date)) & (person.LastModifiedOn == Parameter.New("shared", date)))
                        .Return(ordinary).Compile())!;
                    Assert.That(conflict.ErrorMessages, Has.Some.Contains("both framework and model timestamps"));

                    Entity amounts = model.Entities.New("Amounts")
                        .AddProperty("Amount", typeof(decimal), storageConversion: new DecimalToLongStorageConversion());
                    var amount = new NumericResult(person, "Amount", amounts, amounts.Properties["Amount"]);
                    NumericResult computed = amount + 1.25m;
                    var computedQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var computedPerson))
                        .Where(computed == Parameter.New("computedValue", 2.5m)).Return(computed).Compile();
                    var computedContext = computedQuery.GetExecutionContext();
                    var computedValues = ((IQueryExecutionContext)computedContext).GetParameters();
                    Assert.That(computedValues["computedValue"], Is.TypeOf<decimal>().And.EqualTo(2.5m));
                    Assert.That(computedValues.Values, Has.Some.EqualTo(1.25m));
                    computedContext.SetParameter("computedValue", 3.5m);
                    Assert.That(((IQueryExecutionContext)computedContext).GetParameters()["computedValue"], Is.TypeOf<decimal>().And.EqualTo(3.5m));
                    var directQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var directPerson))
                        .Where(amount == Parameter.New("amountValue", 2.5m)).Return(amount).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)directQuery).GetParameters()["amountValue"], Is.EqualTo(250000000L));
                    var amountsParameter = new Parameter("amounts", new decimal?[] { 1.25m, null }, typeof(decimal));
                    var amountsQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var amountsPerson))
                        .Where(amount.In(amountsParameter)).Return(amount).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)amountsQuery).GetParameters()["amounts"], Is.EqualTo(new object?[] { 125000000L, null }));
                    amountsQuery.SetParameter("amounts", new[] { 2.5m, 3.5m });
                    Assert.That(((IQueryExecutionContext)amountsQuery).GetParameters()["amounts"], Is.EqualTo(new object?[] { 250000000L, 350000000L }));
                    Assert.Throws<ArgumentException>(() => amountsQuery.SetParameter("amounts", 2.5m));
                    Guid guid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
                    Entity identifiers = model.Entities.New("Identifiers")
                        .AddProperty("Id", typeof(Guid), storageConversion: new GuidToStringStorageConversion());
                    var identifier = new MiscResult(person, "Id", identifiers, identifiers.Properties["Id"]);
                    var keysQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var keysPerson))
                        .Where(identifier.In(new Parameter("keys", new[] { guid }, typeof(Guid))))
                        .Return(identifier).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)keysQuery).GetParameters()["keys"], Is.EqualTo(new[] { guid.ToString("B") }));
                    keysQuery.SetParameter("keys", new[] { guid });
                    Assert.That(((IQueryExecutionContext)keysQuery).GetParameters()["keys"], Is.EqualTo(new[] { guid.ToString("B") }));
                    QueryException shapeConflict = Assert.Throws<QueryException>(() => Cypher.Match(Datastore.Query.Node.Person.Alias(out var shapePerson))
                        .Where(amount.In(Parameter.New<decimal>("shape")) & (amount == Parameter.New<decimal>("shape")))
                        .Return(amount).Compile())!;
                    Assert.That(shapeConflict.ErrorMessages, Has.Some.Contains("both a collection and a scalar"));
                    Entity numbers = new MockModel().Entities.New("Numbers").AddProperty("Small", typeof(int)).AddProperty("Large", typeof(long));
                    var small = new NumericResult(person, "Small", numbers, numbers.Properties["Small"]);
                    var large = new NumericResult(person, "Large", numbers, numbers.Properties["Large"]);
                    var sharedNumber = Parameter.New<int>("number", 42);
                    var compatibleNumbers = Cypher.Match(Datastore.Query.Node.Person.Alias(out var numberPerson))
                        .Where((small == sharedNumber) & (large == sharedNumber)).Return(small).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)compatibleNumbers).GetParameters()["number"], Is.EqualTo(42L));
                    var rawList = Cypher.Match(Datastore.Query.Node.Person.Alias(out var rawListPerson))
                        .Where(computed.In(Parameter.New<decimal>("rawList"))).Return(computed).Compile().GetExecutionContext();
                    rawList.SetParameter("rawList", new[] { 1.25m, 2.5m });
                    Assert.That(((IQueryExecutionContext)rawList).GetParameters()["rawList"], Is.EqualTo(new[] { 1.25m, 2.5m }));
                    var computedAliasQuery = Cypher.Match(Datastore.Query.Node.Person.Alias(out var aliasPerson))
                        .With(computed.As("total", out var total))
                        .Where(total == Parameter.New("aliasAmount", 2.5m)).Return(total).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)computedAliasQuery).GetParameters()["aliasAmount"], Is.TypeOf<decimal>().And.EqualTo(2.5m));
                    QueryException mixed = Assert.Throws<QueryException>(() => Cypher.Match(Datastore.Query.Node.Person.Alias(out var ignoredPerson))
                        .Where((amount == Parameter.New("mixed", 2.5m)) & (computed == Parameter.New("mixed", 2.5m)))
                        .Return(amount).Compile())!;
                    Assert.That(mixed.ErrorMessages, Has.Some.Contains("both a computed expression and a property"));

                    Relationship relationship = model.Relations["PERSON_LIVES_IN"];
                    var pattern = Datastore.Query.Node.Person.Alias(out var manualPerson).In.PERSON_LIVES_IN.Alias(out var relationAlias).Out.City;
                    var manualTimestamp = new RelationFieldResult(relationship.Properties[relationship.StartDate], relationAlias);
                    var manualQuery = Cypher.Match(pattern)
                        .Where(manualTimestamp == Parameter.New("manualDate", date)).Return(manualTimestamp).Compile().GetExecutionContext();
                    Assert.That(((IQueryExecutionContext)manualQuery).GetParameters()["manualDate"], Is.EqualTo(1577934245000L));
                    var manualAliasQuery = Cypher.Match(pattern)
                        .With(manualTimestamp.As("manualAlias", out var manualAlias))
                        .Where(manualAlias == Parameter.New("manualAliasDate", date)).Return(manualAlias).Compile();
                    Assert.That(manualAliasQuery.CompiledQuery!.QueryText, Does.Not.Contain("manualAlias."));
                    Assert.That(((IQueryExecutionContext)manualAliasQuery.GetExecutionContext()).GetParameters()["manualAliasDate"], Is.EqualTo(1577934245000L));
                    Assert.Throws<ArgumentException>(() => new RelationFieldResult(relationship.Properties["AddressLine1"], relationAlias));
                    var timestamp = new DateTimeResult(null!, relationship.StartDate, relationship, relationship.Properties[relationship.StartDate]);
                    Type fieldType = typeof(CompiledQueryInfo).GetNestedType("FieldInfo", BindingFlags.NonPublic)!;
                    object manualField = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, manualAlias.As("manualResult") }, null)!;
                    var manualConvert = (Func<object?, object?>)fieldType.GetProperty("ConvertMethod")!.GetValue(manualField)!;
                    Assert.That(manualConvert(1577934245000L), Is.EqualTo(date));
                    object field = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, timestamp.As("start") }, null)!;
                    var convert = (Func<object?, object?>)fieldType.GetProperty("ConvertMethod")!.GetValue(field)!;
                    Assert.That(convert(1577934245000L), Is.EqualTo(date));

                    object directField = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, amount.As("amount") }, null)!;
                    var convertAmount = (Func<object?, object?>)fieldType.GetProperty("ConvertMethod")!.GetValue(directField)!;
                    Assert.That(convertAmount(125000000L), Is.EqualTo(1.25m));
                    amount.As("directAlias", out var directAlias);
                    object aliasField = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, directAlias.As("amountAlias") }, null)!;
                    var convertAlias = (Func<object?, object?>)fieldType.GetProperty("ConvertMethod")!.GetValue(aliasField)!;
                    Assert.That(convertAlias(125000000L), Is.EqualTo(1.25m));
                    computed.As("computedAlias", out var computedAlias);
                    foreach (AsResult expression in new[] { computed.As("sum"), computedAlias.As("sumAlias"), timestamp.Min().As("min"), timestamp.Collect().As("dates") })
                    {
                        object expressionField = Activator.CreateInstance(fieldType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { transaction, expression }, null)!;
                        Assert.That(fieldType.GetProperty("ConvertMethod")!.GetValue(expressionField), Is.Null, expression.GetFieldName());
                    }
                }
            }
            finally
            {
                current.Value = previous;
                cache[typeof(DateTime)] = old;
                cache[typeof(DateTime?)] = oldNullable;
                fromCache[typeof(DateTime)] = oldFrom;
            }
        }

        [Test]
        public void NonGenericContractConvertsValuesAndPropagatesNull()
        {
            StorageConversion converter = new DecimalToLongStorageConversion();

            Assert.That(converter.ToStorageObject(1.25m), Is.EqualTo(125000000L));
            Assert.That(converter.FromStorageObject(125000000L), Is.EqualTo(1.25m));
            Assert.That(converter.ToStorageObject(null), Is.Null);
            Assert.That(converter.FromStorageObject(null), Is.Null);
            Assert.Throws<InvalidCastException>(() => converter.ToStorageObject("not a decimal"));
            Assert.Throws<InvalidCastException>(() => converter.FromStorageObject("not a long"));
        }

        [Test]
        public void GenericStorageConversionRejectsNullResultsForNonNullValues()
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
