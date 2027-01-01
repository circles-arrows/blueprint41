using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.DatastoreTemplates;
using Blueprint41.Persistence;
using Blueprint41.Refactoring;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using Datastore.Manipulation.Sync;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for <see cref="PropertyValueKind"/>:
    /// - With a storage conversion, the property is Scalar when the conversion is both IsImmutable and IsDeterministic (both default to false), otherwise Blob.
    ///   The included conversions are both.
    /// - Without a conversion: a List is List, a string or value type (including enums) is Scalar, anything else (Dictionary, byte[], CompressedString) is Blob.
    /// - A List of enums with a conversion for the whole list does not keep enum text.
    /// - Generated Where and GetIf methods only have parameters for Scalar properties; Assign, Set and Add have one for every attribute property.
    /// - Values passed to generated Set and Add methods are stored through the property's conversion.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestPropertyValueKind : TestBase
    {
        private sealed class ScalarCodeStorageConversion : StorageConversion<Uri, string>
        {
            public override string ReplayIdentity => "test:value-kind-scalar-uri";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override string ToStorage(Uri value) => value.ToString();
            public override Uri FromStorage(string value) => new Uri(value);
        }

        private sealed class ImmutableOnlyStorageConversion : StorageConversion<Uri, string>
        {
            public override string ReplayIdentity => "test:value-kind-immutable-uri";
            public override bool IsImmutable => true;
            public override string ToStorage(Uri value) => value.ToString();
            public override Uri FromStorage(string value) => new Uri(value);
        }

        private sealed class DeterministicOnlyStorageConversion : StorageConversion<Uri, string>
        {
            public override string ReplayIdentity => "test:value-kind-deterministic-uri";
            public override bool IsDeterministic => true;
            public override string ToStorage(Uri value) => value.ToString();
            public override Uri FromStorage(string value) => new Uri(value);
        }

        private sealed class RatingListStorageConversion : StorageConversion<List<RatingComponent>, string>
        {
            public override string ReplayIdentity => "test:value-kind-rating-list";
            public override string ToStorage(List<RatingComponent> value) => string.Join(",", value);
            public override List<RatingComponent> FromStorage(string value) =>
                value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(item => (RatingComponent)Enum.Parse(typeof(RatingComponent), item)).ToList();
        }

        private static void ExecuteModel(Action<DatastoreModel> script)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)new MockModel()).Execute(false, script.Method);
        }

        [Test]
        public void ValueKindFollowsTheStorageConversionOrTheClrType() => ExecuteModel(ValueKindFollowsTheStorageConversionOrTheClrTypeScript);

        private static void ValueKindFollowsTheStorageConversionOrTheClrTypeScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("ValueKindSubject")
                .AddProperty("Count", typeof(long))
                .AddProperty("Name", typeof(string))
                .AddProperty("Rating", typeof(RatingComponent))
                .AddProperty("Status", new[] { "Active", "Retired" })
                .AddProperty("Ratings", typeof(List<RatingComponent>))
                .AddProperty("Tags", typeof(List<string>))
                .AddProperty("Settings", typeof(Dictionary<string, string>))
                .AddProperty("Moment", typeof(DateTime)).WithStorageConversion(new DateTimeToLongStorageConversion())
                .AddProperty("Amount", typeof(decimal)).WithStorageConversion(new DecimalToStringStorageConversion())
                .AddProperty("Id", typeof(Guid)).WithStorageConversion(new GuidToStringStorageConversion(GuidStorage.CanonicalLower))
                .AddProperty("Address", typeof(Uri)).WithStorageConversion(new TestStorageConversion.UriToStringStorageConversion())
                .AddProperty("Code", typeof(Uri)).WithStorageConversion(new ScalarCodeStorageConversion())
                .AddProperty("ImmutableOnly", typeof(Uri)).WithStorageConversion(new ImmutableOnlyStorageConversion())
                .AddProperty("DeterministicOnly", typeof(Uri)).WithStorageConversion(new DeterministicOnlyStorageConversion())
                .AddProperty("Lines", typeof(List<string>)).WithStorageConversion(new TestCollectionStorageConversion.LinesStorageConversion())
                .AddProperty("RatingText", typeof(List<RatingComponent>)).WithStorageConversion(new RatingListStorageConversion());
            // Memgraph doesn't store byte arrays.
            if (!model.PersistenceProvider.IsMemgraph)
                entity.AddProperty("Bytes", typeof(byte[]));

            var expected = new Dictionary<string, PropertyValueKind>
            {
                ["Count"] = PropertyValueKind.Scalar,
                ["Name"] = PropertyValueKind.Scalar,
                ["Rating"] = PropertyValueKind.Scalar,
                ["Status"] = PropertyValueKind.Scalar,
                ["Ratings"] = PropertyValueKind.List,
                ["Tags"] = PropertyValueKind.List,
                ["Settings"] = PropertyValueKind.Blob,
                ["Moment"] = PropertyValueKind.Scalar,
                ["Amount"] = PropertyValueKind.Scalar,
                ["Id"] = PropertyValueKind.Scalar,
                ["Address"] = PropertyValueKind.Blob,
                ["Code"] = PropertyValueKind.Scalar,
                ["ImmutableOnly"] = PropertyValueKind.Blob,
                ["DeterministicOnly"] = PropertyValueKind.Blob,
                ["Lines"] = PropertyValueKind.Blob,
                ["RatingText"] = PropertyValueKind.Blob,
            };
            if (!model.PersistenceProvider.IsMemgraph)
                expected["Bytes"] = PropertyValueKind.Blob;
            Assert.That(expected.ToDictionary(item => item.Key, item => entity.Properties[item.Key].ValueKind), Is.EqualTo(expected));

            StorageConversion defaults = new TestStorageConversion.UriToStringStorageConversion();
            Assert.That(defaults.IsImmutable, Is.False, "A storage conversion is not immutable unless it says so.");
            Assert.That(defaults.IsDeterministic, Is.False, "A storage conversion is not deterministic unless it says so.");
            Assert.That(entity.Properties["Ratings"].UsesEnumTextList, Is.True);
            Assert.That(entity.Properties["RatingText"].UsesEnumTextList, Is.False, "A conversion for the whole list replaces the enum text list.");
            Assert.That(entity.Properties["Count"].IsComparableArgument(), Is.True);
            Assert.That(entity.Properties["Ratings"].IsComparableArgument(), Is.False);
            Assert.That(entity.Properties["Ratings"].IsAssignableArgument(), Is.True);
            Assert.That(entity.Properties["Settings"].IsAssignableArgument(), Is.True);
        }

        [Test]
        public void ValueKindOfANonAttributePropertyThrows()
        {
            Property certification = MockModel.Model.Entities["Movie"].Properties["Certification"];
            Assert.Throws<InvalidOperationException>(() => _ = certification.ValueKind);
            Assert.That(certification.IsAssignableArgument(), Is.False);
            Assert.That(certification.IsComparableArgument(), Is.False);
        }

        [Test]
        public void GeneratedWhereOnlyComparesScalarsAndAssignmentsAcceptEveryAttribute()
        {
            Assert.That(ParameterNames(typeof(MOVIE_CERTIFICATION), "Where"), Does.Not.Contain("Advisories").And.Contain("Profanity"));
            Assert.That(ParameterNames(typeof(MOVIE_CERTIFICATION), "Assign"), Does.Contain("Advisories"));
            Assert.That(ParameterNames(typeof(Movie), "GetCertificationIf"), Does.Not.Contain("Advisories").And.Contain("Profanity"));
            Assert.That(ParameterNames(typeof(Movie), "SetCertification"), Does.Contain("Advisories"));
            Assert.That(ParameterNames(typeof(Datastore.Query.MovieNode), "Where"), Does.Not.Contain("ContentWarnings").And.Contain("Title"));
            Assert.That(ParameterNames(typeof(Datastore.Query.MovieNode), "Assign"), Does.Contain("ContentWarnings"));
            Assert.That(ParameterNames(typeof(Datastore.Query.MOVIE_CERTIFICATION_ALIAS), "Assign"), Does.Contain("Advisories"));

            static string[] ParameterNames(Type type, string method) =>
                type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Where(item => item.Name == method && item.DeclaringType == type)
                    .SelectMany(item => item.GetParameters()).Select(parameter => parameter.Name!).Distinct().ToArray();
        }

        [Test]
        public void ListPropertiesCanBeSetAndAssignedOnRelationships()
        {
            using (Transaction.Begin<MockModel>())
            {
                Movie movie = new Movie { Title = "Value Kind" };
                Rating rating = new Rating { Code = "VK", Name = "Value Kind", Description = "Value kind test rating." };
                Transaction.Flush();
                movie.SetCertification(rating, Advisories: new List<RatingComponent> { RatingComponent.Mild, RatingComponent.Severe });
                Transaction.Commit();
            }
            Assert.That(StoredAdvisories(), Is.EqualTo(new[] { "Mild", "Severe" }));

            using (Transaction.Begin<MockModel>())
            {
                MOVIE_CERTIFICATION certification = Movie.LoadByTitle("Value Kind").CertificationRelation();
                Assert.That(certification.Advisories, Is.EqualTo(new[] { RatingComponent.Mild, RatingComponent.Severe }));
                certification.Assign(Advisories: new List<RatingComponent> { RatingComponent.Moderate });
                Transaction.Commit();
            }
            Assert.That(StoredAdvisories(), Is.EqualTo(new[] { "Moderate" }));

            using (Transaction.Begin<MockModel>())
            {
                MOVIE_CERTIFICATION certification = Movie.LoadByTitle("Value Kind").CertificationRelation();
                Assert.That(certification.Advisories, Is.EqualTo(new[] { RatingComponent.Moderate }));
            }

            static List<string> StoredAdvisories() =>
                Run(MockModel.Model, "MATCH (:Movie {Title: 'Value Kind'})-[r:CERTIFICATION]->(:Rating) RETURN r.Advisories AS advisories").Single()["advisories"].As<List<string>>();
        }

        [Test]
        public void ValuesPassedToAddAreStoredThroughThePropertyConversion()
        {
            const decimal fee = 12.34m;
            string uid;
            using (Transaction.Begin<MockModel>())
            {
                Person person = new Person { Name = "Value Kind Subscriber" };
                StreamingService service = new StreamingService { Name = "Value Kind Streaming" };
                Transaction.Flush();
                uid = person.Uid;
                person.AddStreamingServiceSubscription(service, null, MonthlyFee: fee);
                Transaction.Commit();
            }

            object stored = Run(MockModel.Model, $"MATCH (:Person {{Uid: '{uid}'}})-[r:SUBSCRIBED_TO]->(:StreamingService) RETURN r.MonthlyFee AS fee").Single()["fee"];
            Property monthlyFee = MockModel.Model.Relations["SUBSCRIBED_TO_STREAMING_SERVICE"].Properties["MonthlyFee"];
            Assert.That(stored, Is.EqualTo(monthlyFee.ConvertToStoredType(fee)));

            using (Transaction.Begin<MockModel>())
            {
                Person person = Person.Load(uid)!;
                Assert.That(person.StreamingServiceSubscriptionsWhere(MonthlyFee: fee).Single().MonthlyFee, Is.EqualTo(fee));
            }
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
    }
}
