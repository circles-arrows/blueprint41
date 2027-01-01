using System;
using System.Globalization;
using System.Reflection;
using Blueprint41.Core;
using Blueprint41.Dynamic;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestConversionCulture : IConvertible
    {
        private bool throwOnConversion;

        [TestCase("fr-FR")]
        [TestCase("ar-SA")]
        public void DynamicEntityAssignmentsUseInvariantCulture(string cultureName)
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo caller = CultureInfo.GetCultureInfo(cultureName);
            try
            {
                CultureInfo.CurrentCulture = caller;
                _ = MockModel.Model;
                MockModel model = new MockModel();
                ((IDatastoreUnitTesting)model).Execute(false, typeof(TestConversionCulture).GetMethod(nameof(CheckDynamicAssignments), BindingFlags.Static | BindingFlags.NonPublic));
                Assert.That(CultureInfo.CurrentCulture, Is.SameAs(caller));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        private static void CheckDynamicAssignments(DatastoreModel model)
        {
            Entity entity = model.Entities.New("CultureAssignments")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("Number", typeof(double))
                .AddProperty("Amount", typeof(decimal))
                .AddProperty("Text", typeof(string))
                .HasStaticData();
            DynamicEntity node = (DynamicEntity)entity.Refactor.CreateNode(new { Uid = "1", Number = "1.5", Amount = "2.5", Text = 3.5 });
            Assert.That(node.GetDynamicEntityValues()["Number"], Is.EqualTo(1.5));
            Assert.That(node.GetDynamicEntityValues()["Amount"], Is.EqualTo(2.5m));
            Assert.That(node.GetDynamicEntityValues()["Text"], Is.EqualTo("3.5"));

            dynamic dynamicNode = node;
            dynamicNode.Number = "4.5";
            Assert.That(node.GetDynamicEntityValues()["Number"], Is.EqualTo(4.5));
            Assert.That(node.TrySetMember("Text", 6.5), Is.True);
            Assert.That(node.GetDynamicEntityValues()["Text"], Is.EqualTo("6.5"));
            Assert.Throws<InvalidCastException>(() => node.TrySetMember("Number", "invalid"));
            Assert.That(node.GetDynamicEntityValues()["Number"], Is.EqualTo(4.5));
        }

        [TestCase("fr-FR")]
        [TestCase("ar-SA")]
        public void GeneratedCastsUseInvariantCultureAndRestoreCallerCulture(string cultureName)
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo caller = CultureInfo.GetCultureInfo(cultureName);
            try
            {
                CultureInfo.CurrentCulture = caller;
                DateTime date = new DateTime(2020, 1, 2, 3, 4, 5);

                Assert.That(Conversion<double, CompressedString>.Convert(1.5)!.Value, Is.EqualTo("1.5"));
                Assert.That(Conversion<decimal, CompressedString>.Convert(1.5m)!.Value, Is.EqualTo("1.5"));
                Assert.That(Conversion<float, CompressedString>.Convert(1.5f)!.Value, Is.EqualTo("1.5"));
                Assert.That(Conversion<DateTime, CompressedString>.Convert(date)!.Value, Is.EqualTo("2020-01-02 03:04:05"));
                Assert.That(Conversion<CompressedString, double>.Convert(new CompressedString("1.5")), Is.EqualTo(1.5));
                Assert.That(Conversion<CompressedString, decimal>.Convert(new CompressedString("1.5")), Is.EqualTo(1.5m));
                Assert.That(Conversion<CompressedString, float>.Convert(new CompressedString("1.5")), Is.EqualTo(1.5f));
                Assert.That(Conversion<CompressedString, DateTime>.Convert(new CompressedString("2020-01-02 03:04:05")), Is.EqualTo(date));
                Assert.That(((CompressedString)Conversion.Convert(typeof(double), typeof(CompressedString), 1.5)!).Value, Is.EqualTo("1.5"));
                Assert.That(Conversion.Convert(typeof(CompressedString), typeof(decimal), new CompressedString("1.5")), Is.EqualTo(1.5m));
                Assert.That(CultureInfo.CurrentCulture, Is.SameAs(caller));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Test]
        public void NullableGeneratedCastsUseInvariantCultureAndPreserveNull()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo caller = CultureInfo.GetCultureInfo("fr-FR");
            try
            {
                CultureInfo.CurrentCulture = caller;
                Assert.That(Conversion<double?, CompressedString>.Convert(1.5)!.Value, Is.EqualTo("1.5"));
                Assert.That(Conversion<double?, CompressedString>.Convert(null), Is.Null);
                Assert.That(Conversion<CompressedString, double?>.Convert(new CompressedString("1.5")), Is.EqualTo(1.5));
                Assert.That(Conversion<CompressedString, double?>.Convert(null), Is.Null);
                Assert.That(CultureInfo.CurrentCulture, Is.SameAs(caller));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Test]
        public void GeneratedConversionsRestoreCultureWhenTheyThrow()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo caller = CultureInfo.GetCultureInfo("fr-FR");
            try
            {
                CultureInfo.CurrentCulture = caller;
                Assert.Throws<FormatException>(() => Conversion<CompressedString, double>.Convert(new CompressedString("invalid")));
                Assert.That(CultureInfo.CurrentCulture, Is.SameAs(caller));

                throwOnConversion = true;
                Assert.Throws<InvalidOperationException>(() => Conversion<TestConversionCulture, string>.Convert(this));
                Assert.That(CultureInfo.CurrentCulture, Is.SameAs(caller));
            }
            finally
            {
                throwOnConversion = false;
                CultureInfo.CurrentCulture = original;
            }
        }

        [Test]
        public void IConvertibleReceivesInvariantProviderAndCurrentCulture()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo caller = CultureInfo.GetCultureInfo("fr-FR");
            try
            {
                CultureInfo.CurrentCulture = caller;
                Assert.That(Conversion<TestConversionCulture, string>.Convert(this), Is.EqualTo("1.5"));
                Assert.That(Conversion.Convert(typeof(TestConversionCulture), typeof(string), this), Is.EqualTo("1.5"));
                Assert.That(CultureInfo.CurrentCulture, Is.SameAs(caller));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        string IConvertible.ToString(IFormatProvider? provider)
        {
            if (throwOnConversion)
                throw new InvalidOperationException("Test conversion failed.");
            if (!ReferenceEquals(provider, CultureInfo.InvariantCulture))
                throw new InvalidOperationException("The invariant provider was not supplied.");
            return 1.5.ToString();
        }

        TypeCode IConvertible.GetTypeCode() => TypeCode.Object;
        bool IConvertible.ToBoolean(IFormatProvider? provider) => throw new NotSupportedException();
        byte IConvertible.ToByte(IFormatProvider? provider) => throw new NotSupportedException();
        char IConvertible.ToChar(IFormatProvider? provider) => throw new NotSupportedException();
        DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new NotSupportedException();
        decimal IConvertible.ToDecimal(IFormatProvider? provider) => throw new NotSupportedException();
        double IConvertible.ToDouble(IFormatProvider? provider) => throw new NotSupportedException();
        short IConvertible.ToInt16(IFormatProvider? provider) => throw new NotSupportedException();
        int IConvertible.ToInt32(IFormatProvider? provider) => throw new NotSupportedException();
        long IConvertible.ToInt64(IFormatProvider? provider) => throw new NotSupportedException();
        sbyte IConvertible.ToSByte(IFormatProvider? provider) => throw new NotSupportedException();
        float IConvertible.ToSingle(IFormatProvider? provider) => throw new NotSupportedException();
        object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => throw new NotSupportedException();
        ushort IConvertible.ToUInt16(IFormatProvider? provider) => throw new NotSupportedException();
        uint IConvertible.ToUInt32(IFormatProvider? provider) => throw new NotSupportedException();
        ulong IConvertible.ToUInt64(IFormatProvider? provider) => throw new NotSupportedException();
    }
}
