using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Core;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [SetUpFixture]
    internal class TypeConversionSetup
    {
        [OneTimeSetUp]
        public void RegisterCustomConversion()
        {
            Conversion.Register(new TestTypeConversion());
        }
    }

    [TestFixture]
    internal class TestTypeConversion : Conversion<int, Guid>
    {
        protected override Guid Converter(int value) => new Guid(value, 0, 0, new byte[8]);

        [Test]
        public void ExplicitRegistrationWorksForGenericRuntimeAndNullableConversions()
        {
            Guid expected = new Guid(42, 0, 0, new byte[8]);
            Assert.That(Conversion<int, Guid>.Convert(42), Is.EqualTo(expected));
            Assert.That(Conversion.Convert(typeof(int), typeof(Guid), 42), Is.EqualTo(expected));
            Assert.That(Conversion<int?, Guid?>.Convert(42), Is.EqualTo(expected));
            Assert.That(Conversion<int?, Guid?>.Convert(null), Is.Null);
        }

        [Test]
        public void RegistrationAfterConversionIsRejected()
        {
            Conversion<int, Guid>.Convert(42);
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Conversion.Register(new TestTypeConversion()));
            Assert.That(error.Message, Does.Contain("before any conversion is used"));
        }

        [Test]
        public void BuiltInStorageConversionsRemainAvailable()
        {
            DateTime date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            long timestamp = 1577934245000L;
            Guid guid = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");

            Assert.That(Conversion<DateTime, long>.Convert(date), Is.EqualTo(timestamp));
            Assert.That(Conversion<long, DateTime>.Convert(timestamp), Is.EqualTo(date));
            Assert.That(Conversion<decimal, long>.Convert(12.34567891m), Is.EqualTo(1234567891L));
            Assert.That(Conversion<long, decimal>.Convert(1234567891L), Is.EqualTo(12.34567891m));
            Assert.That(Conversion<Guid, string>.Convert(guid), Is.EqualTo(guid.ToString("B")));
            Assert.That(Conversion<string, Guid>.Convert(guid.ToString("B")), Is.EqualTo(guid));
        }

        [Test]
        public void NullConversionRegistrationIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => Conversion.Register(null!));
        }

        [Test]
        public void DuplicateConversionRegistrationIsRejected()
        {
            Assert.Throws<InvalidOperationException>(() => Conversion.Register(new TestTypeConversion()));
        }

        [Test]
        public void BuiltInStorageConvertersRoundTripValues()
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Guid identifier = Guid.Empty;

            var date = new Blueprint41.TypeConversion.DateTimeToLongStorageConversion();
            var amount = new Blueprint41.TypeConversion.DecimalToLongStorageConversion();
            var guid = new Blueprint41.TypeConversion.GuidToStringStorageConversion(GuidStorage.BracedLower);

            Assert.That(date.FromStorage(date.ToStorage(epoch)), Is.EqualTo(epoch));
            Assert.That(amount.FromStorage(amount.ToStorage(1.25m)), Is.EqualTo(1.25m));
            Assert.That(guid.FromStorage(guid.ToStorage(identifier)), Is.EqualTo(identifier));
        }

        [Test]
        public void EveryBuiltInConverterIsRegisteredForRuntimeLookup()
        {
            Type[] converterTypes = typeof(Conversion).Assembly.GetTypes()
                .Where(type => type.Namespace == "Blueprint41.TypeConversion" && !type.IsAbstract && typeof(Conversion).IsAssignableFrom(type))
                .ToArray();
            Assert.That(converterTypes.Length, Is.GreaterThan(700));
            MethodInfo getConverter = typeof(Conversion).GetMethod("GetConverter", BindingFlags.NonPublic | BindingFlags.Static)!;

            foreach (Type converterType in converterTypes)
            {
                var expected = (Conversion)Activator.CreateInstance(converterType, true)!;
                object? actual = getConverter.Invoke(null, new object[] { expected.FromType, expected.ToType });
                Assert.That(actual, Is.InstanceOf(converterType), converterType.FullName);
            }
        }

        [Test]
        public void GeneratedListAndDictionaryConversionsRemainAvailable()
        {
            var dates = new List<DateTime?> { new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), null };
            List<object?>? storedDates = Conversion<List<DateTime?>, List<object?>>.Convert(dates);
            Assert.That(storedDates, Is.EqualTo(new object?[] { 1577934245000L, null }));
            Assert.That(Conversion<List<object?>, List<DateTime?>>.Convert(storedDates), Is.EqualTo(dates));

            var values = new Dictionary<string, decimal?> { ["amount"] = 12.5m, ["missing"] = null };
            string? storedValues = Conversion<Dictionary<string, decimal?>, string>.Convert(values);
            Assert.That(storedValues, Is.Not.Null);
            Assert.That(Conversion<string, Dictionary<string, decimal?>>.Convert(storedValues), Is.EqualTo(values));
        }
    }
}
