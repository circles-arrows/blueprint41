using System;
using System.Collections.Generic;
using System.Linq;
using Blueprint41.Core;
using Blueprint41.Refactoring;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for List and Dictionary properties:
    /// - The included conversions never normalize a collection on assignment; the caller's reference and items stay untouched.
    ///   Collection items are converted one by one during save and load only.
    /// - Custom whole-collection conversions are allowed model-wide and per property. When such a conversion opts in to
    ///   NormalizeOnAssignment, the framework honors it, even though that replaces the assigned collection.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestCollectionStorageConversion : TestBase
    {
        internal sealed class LinesStorageConversion : StorageConversion<List<string>, string>
        {
            public override string ReplayIdentity => "test:lines";
            public override bool NormalizeOnAssignment => true;
            public override string ToStorage(List<string> value) => string.Join("\n", value);
            public override List<string> FromStorage(string value) => value.Split('\n').ToList();
        }

        internal sealed class PairsStorageConversion : StorageConversion<Dictionary<string, string>, string>
        {
            public override string ReplayIdentity => "test:pairs";
            public override string ToStorage(Dictionary<string, string> value) => string.Join(";", value.Select(item => item.Key + "=" + item.Value));
            public override Dictionary<string, string> FromStorage(string value) => value.Split(';').Select(item => item.Split('=')).ToDictionary(item => item[0], item => item[1]);
        }

        private static void ExecuteModel(Action<DatastoreModel> script)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)new MockModel()).Execute(false, script.Method);
        }

        [Test]
        public void IncludedConversionsDoNotNormalizeCollectionsOnAssignment() => ExecuteModel(IncludedConversionsDoNotNormalizeCollectionsOnAssignmentScript);

        private static void IncludedConversionsDoNotNormalizeCollectionsOnAssignmentScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new DateTimeToLongStorageConversion());
            Entity entity = model.Entities.New("CollectionConversionCalendar")
                .AddProperty("Moment", typeof(DateTime))
                .AddProperty("Moments", typeof(List<DateTime>))
                .AddProperty("Named", typeof(Dictionary<string, DateTime>));
            Property moment = entity.Properties["Moment"];
            Property moments = entity.Properties["Moments"];
            Property named = entity.Properties["Named"];

            DateTime whole = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            DateTime precise = whole.AddTicks(1234);
            Assert.That(TestStorageConversion.NormalizeOnAssignment(moment, precise), Is.EqualTo(whole), "Precondition: the element conversion opts in to normalization.");

            var list = new List<DateTime> { precise };
            Assert.That(TestStorageConversion.NormalizeOnAssignment(moments, list), Is.SameAs(list));
            Assert.That(list, Is.EqualTo(new[] { precise }));

            var dictionary = new Dictionary<string, DateTime> { ["moment"] = precise };
            Assert.That(TestStorageConversion.NormalizeOnAssignment(named, dictionary), Is.SameAs(dictionary));
            Assert.That(dictionary["moment"], Is.EqualTo(precise));

            Assert.That(moments.GetStoredType(), Is.EqualTo(typeof(List<object>)));
            object? storedList = moments.ConvertToStoredType(list);
            Assert.That(storedList, Is.EqualTo(new object[] { 1577934245000L }));
            Assert.That(moments.ConvertFromStoredType(storedList), Is.EqualTo(new[] { whole }));

            Assert.That(named.GetStoredType(), Is.EqualTo(typeof(string)));
            object? storedDictionary = named.ConvertToStoredType(dictionary);
            Assert.That(named.ConvertFromStoredType(storedDictionary), Is.EqualTo(new Dictionary<string, DateTime> { ["moment"] = whole }));
        }

        [Test]
        public void CustomWholeCollectionConversionCanBeRegisteredModelWide() => ExecuteModel(CustomWholeCollectionConversionCanBeRegisteredModelWideScript);

        private static void CustomWholeCollectionConversionCanBeRegisteredModelWideScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new LinesStorageConversion());
            Property property = (EntityProperty)model.Entities.New("CollectionConversionModelWide").AddProperty("Lines", typeof(List<string>));

            var lines = new List<string> { "first", "second" };
            Assert.That(property.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(property.ConvertToStoredType(lines), Is.EqualTo("first\nsecond"));
            Assert.That(property.ConvertFromStoredType("first\nsecond"), Is.EqualTo(lines));

            List<string> normalized = TestStorageConversion.NormalizeOnAssignment(property, lines);
            Assert.That(normalized, Is.Not.SameAs(lines), "A custom conversion that opts in to normalization is honored, even for collections.");
            Assert.That(normalized, Is.EqualTo(lines));
        }

        [Test]
        public void CustomWholeCollectionConversionCanBeSetOnSingleProperty() => ExecuteModel(CustomWholeCollectionConversionCanBeSetOnSinglePropertyScript);

        private static void CustomWholeCollectionConversionCanBeSetOnSinglePropertyScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("CollectionConversionPerProperty")
                .AddProperty("Lines", typeof(List<string>), nullable: true).WithStorageConversion(new LinesStorageConversion())
                .AddProperty("Plain", typeof(List<string>))
                .AddProperty("Settings", typeof(Dictionary<string, string>));
            Property lines = entity.Properties["Lines"];
            Property plain = entity.Properties["Plain"];
            Property settings = entity.Properties["Settings"];
            Assert.DoesNotThrow(() => ((EntityProperty)settings).Refactor.RegisterStorageConversion(new PairsStorageConversion()));

            var values = new List<string> { "first", "second" };
            Assert.That(lines.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(lines.ConvertToStoredType(values), Is.EqualTo("first\nsecond"));
            Assert.That(lines.ConvertFromStoredType("first\nsecond"), Is.EqualTo(values));

            Assert.That(plain.GetStoredType(), Is.EqualTo(typeof(List<object>)));
            Assert.That(plain.ConvertToStoredType(values), Is.EqualTo(new object[] { "first", "second" }));
            Assert.That(TestStorageConversion.NormalizeOnAssignment(plain, values), Is.SameAs(values));

            var pairs = new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" };
            Assert.That(settings.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(settings.ConvertToStoredType(pairs), Is.EqualTo("a=1;b=2"));
            Assert.That(settings.ConvertFromStoredType("a=1;b=2"), Is.EqualTo(pairs));
            Assert.That(TestStorageConversion.NormalizeOnAssignment(settings, pairs), Is.SameAs(pairs));
        }
    }
}
