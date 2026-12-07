using System;
using System.Collections.Generic;
using System.Reflection;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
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
