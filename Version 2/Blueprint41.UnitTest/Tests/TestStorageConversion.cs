using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Query;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestStorageConversion
    {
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
            object firstDetail = Activator.CreateInstance(detailType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { first, property }, null)!;
            object secondDetail = Activator.CreateInstance(detailType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { second, property }, null)!;
            FieldInfo getField = detailType.GetField("GetValue")!;
            FieldInfo setField = detailType.GetField("SetValue")!;
            var firstGet = (Func<Data, object?>)getField.GetValue(firstDetail)!;
            var secondGet = (Func<Data, object?>)getField.GetValue(secondDetail)!;
            var firstSet = (Action<Data, object?>)setField.GetValue(firstDetail)!;
            var secondSet = (Action<Data, object?>)setField.GetValue(secondDetail)!;
            Data firstData = new Datastore.Manipulation.Sync.Person.PersonData();
            Data secondData = new Datastore.Manipulation.Sync.Person.PersonData();
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            firstSet(firstData, date);
            secondSet(secondData, 1577934245000L);
            Assert.That(firstGet(firstData), Is.EqualTo(date));
            Assert.That(secondGet(secondData), Is.EqualTo(1577934245000L));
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
                DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
                data.MapFrom(new Dictionary<string, object?> { ["Name"] = "Ada", ["Uid"] = "1", ["LastModifiedOn"] = 1577934245000L });
                Assert.That(data.MapTo()["LastModifiedOn"], Is.EqualTo(1577934245000L));

                toCache[typeof(DateTime)] = null;
                fromCache[typeof(DateTime)] = null;
                data.MapFrom(new Dictionary<string, object?> { ["Name"] = "Ada", ["Uid"] = "1", ["LastModifiedOn"] = date });

                IDictionary<string, object?> stored = data.MapTo();
                Assert.That(stored["Name"], Is.EqualTo("Ada"));
                Assert.That(stored["Uid"], Is.EqualTo("1"));
                Assert.That(stored["LastModifiedOn"], Is.EqualTo(date));
            }
            finally
            {
                toCache[typeof(DateTime)] = oldTo;
                fromCache[typeof(DateTime)] = oldFrom;
            }
        }

        [Test]
        public void QueryParametersRetainTheirStoredValuesForExecutionAndDisplay()
        {
            var compiled = (CompiledQueryInfo)FormatterServices.GetUninitializedObject(typeof(CompiledQueryInfo));
            typeof(CompiledQueryInfo).GetProperty(nameof(CompiledQueryInfo.QueryText))!.SetValue(compiled, "RETURN $date, {date}, $missing");
            var context = (QueryExecutionContext)FormatterServices.GetUninitializedObject(typeof(QueryExecutionContext));
            context.CompiledQuery = compiled;
            typeof(QueryExecutionContext).GetProperty("QueryParameters", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(context,
                new Dictionary<string, (object? value, bool isConstant)> { ["date"] = (1577934245000L, true), ["missing"] = (null, false) });

            Dictionary<string, object?> parameters = ((IQueryExecutionContext)context).GetParameters();
            Assert.That(parameters["date"], Is.TypeOf<long>().And.EqualTo(1577934245000L));
            Assert.That(parameters["missing"], Is.Null);
            Assert.That(context.ToString(), Is.EqualTo("RETURN 1577934245000, 1577934245000, $missing"));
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
    }
}
