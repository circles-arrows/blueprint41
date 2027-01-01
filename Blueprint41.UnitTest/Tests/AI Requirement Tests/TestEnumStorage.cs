using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Query;
using Blueprint41.UnitTest.DataStore;
using Datastore.Manipulation.Sync;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for enum properties without a storage conversion (registered string[] enumerations and C# enum types):
    /// - The stored value is text: the member name, or the first value of its <see cref="EnumValueAttribute"/>. Aliases are only accepted when reading.
    ///   A member with the attribute is not matched by its member name, and a number is only a value when it is a value or alias.
    /// - Loading never fails on an unknown value; reading the property throws a <see cref="PersistenceException"/>, also for relationship items.
    /// - Assigning an undefined member throws an <see cref="ArgumentException"/>.
    /// - [Flags] enums, members sharing a numeric value and duplicate values or aliases are rejected, unless a storage conversion applies.
    /// - Query equality and membership on an enum with aliases match the value and all its aliases.
    /// - Removing an enumeration value rewrites the database and static data, to the replacement or to null, also in batched scripts; a mandatory property needs a replacement.
    ///   Removing an unknown value throws, also for ad-hoc (property-only) enumerations, and a mandatory default that names the removed value moves to the replacement.
    /// - A default value that a refactor action writes must be a value (or, for an enum type, a member, value or alias) of the property's enumeration.
    /// - Registered names that are not valid C# identifiers get a valid member name, and member names must be unique.
    /// - A List of an enum stores the item texts: loading never fails, reading throws a <see cref="PersistenceException"/> for an unknown item,
    ///   and the list instance is kept, so in-place changes are saved.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestEnumStorage : TestBase
    {
        public enum Grade
        {
            [EnumValue("A+", "Excellent")] APlus,
            B,
            [EnumValue("c-grade")] C,
            [EnumValue("10")] Ten,
        }

        [Flags]
        public enum Permissions
        {
            None = 0,
            Read = 1,
            Write = 2,
        }

        public enum SharedValue
        {
            First = 1,
            Second = 1,
        }

        public enum ClashingTexts
        {
            [EnumValue("x")] A,
            [EnumValue("y", "x")] B,
        }

        private sealed class PermissionsStorageConversion : StorageConversion<Permissions, long>
        {
            public override string ReplayIdentity => "test:enum-permissions";
            public override long ToStorage(Permissions value) => (long)value;
            public override Permissions FromStorage(long value) => (Permissions)value;
        }

        private class EnumStorageModel : DatastoreModelEx<EnumStorageModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("EnumStorage")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Grade", typeof(Grade))
                    .AddProperty("Status", new[] { "Active", "Old Value", "Retired" })
                    .AddProperty("Level", new[] { "Low", "High", "Legacy" }, nullable: false);
                Entities["EnumStorage"].Refactor.CreateNode(new { Uid = "static", Grade = Grade.APlus, Status = "Old Value", Level = "Legacy" });
                if (TransactionBase.Current is not null)
                    Transaction.Run("UNWIND range(1, 105) AS i CREATE (:EnumStorage {Uid: toString(i), Grade: 'Excellent', " +
                        "Status: CASE WHEN i % 2 = 0 THEN 'Old Value' ELSE 'Active' END, Level: CASE WHEN i % 3 = 0 THEN 'Legacy' ELSE 'High' END})").Consume();
            }

            [Version(0, 0, 1)]
            public void RemoveValues()
            {
                Entity entity = Entities["EnumStorage"];
                Enumeration level = entity.Properties["Level"].Enumeration!;
                Assert.Throws<InvalidOperationException>(() => level.Refactor.RemoveValue("Legacy"));

                level.Refactor.RemoveValue("Legacy", "Low");
                entity.Properties["Status"].Enumeration!.Refactor.RemoveValue("Old Value");
            }
        }

        private class BatchedEnumModel : DatastoreModelEx<BatchedEnumModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("BatchedEnum")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Status", new[] { "Active", "Old Value" });
            }

            [Version(0, 0, 1), DataMigration]
            public void CreateData() => ExecuteCypher("UNWIND range(1, 105) AS i CREATE (:BatchedEnum {Uid: toString(i), Status: CASE WHEN i % 2 = 0 THEN 'Old Value' ELSE 'Active' END})").Consume();
        }

        private class EnumRefactorModel : DatastoreModelEx<EnumRefactorModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("EnumRefactor")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Color", new[] { "Red", "Green", "Blue", "Black" })
                    .AddProperty("Size", new[] { "Small", "Medium", "Large" })
                    .AddProperty("Grade", typeof(Grade));
                if (TransactionBase.Current is not null)
                    Transaction.Run("UNWIND range(1, 6) AS i CREATE (:EnumRefactor {Uid: toString(i), Color: CASE i % 3 WHEN 0 THEN 'Red' WHEN 1 THEN 'Green' ELSE 'Blue' END})").Consume();
            }

            [Version(0, 0, 1)]
            public void Refactor()
            {
                Entity entity = Entities["EnumRefactor"];
                Enumeration color = entity.Properties["Color"].Enumeration!;
                Assert.Throws<ArgumentException>(() => color.Refactor.RemoveValue("Purple"));
                Assert.Throws<ArgumentException>(() => color.Refactor.RemoveValues("Red", "Purple"));
                Assert.That(color.Values.Select(value => value.Name), Is.EqualTo(new[] { "Red", "Green", "Blue", "Black" }), "A failing RemoveValues removes nothing.");
                color.Refactor.RemoveValues("Red", "Black");

                var size = (EntityProperty)entity.Properties["Size"];
                Assert.Throws<ArgumentException>(() => size.Refactor.SetDefaultValue("Huge"));
                Assert.Throws<ArgumentException>(() => size.Refactor.MakeMandatory("Huge"));
                Assert.Throws<ArgumentException>(() => entity.Refactor.SetDefaultValue(values => values.Size = "Huge"));
                size.Refactor.MakeMandatory("Large");
                size.Enumeration!.Refactor.RemoveValue("Large", "Medium");

                var grade = (EntityProperty)entity.Properties["Grade"];
                Assert.Throws<ArgumentException>(() => grade.Refactor.SetDefaultValue("APlus"), "A member with an EnumValueAttribute is not matched by its member name.");
                Assert.Throws<ArgumentException>(() => grade.Refactor.SetDefaultValue((Grade)42));
                Assert.Throws<ArgumentException>(() => grade.Refactor.SetDefaultValue(RatingComponent.Mild));
                grade.Refactor.MakeMandatory("Excellent");
            }
        }

        [Batched]
        public static void BatchedRemoveValue(DatastoreModel model) =>
            model.Entities["BatchedEnum"].Properties["Status"].Enumeration!.Refactor.RemoveValue("Old Value", "Active");

        [Batched]
        public static void BatchedRemoveValueWithoutReplacement(DatastoreModel model) =>
            model.Entities["BatchedEnum"].Properties["Status"].Enumeration!.Refactor.RemoveValue("Old Value");

        private static void CreateFlagsListModel(DatastoreModel model) => model.Entities.New("EnumFlagsList").AddProperty("Permissions", typeof(List<Permissions>));

        private static void CreateGradeModel(DatastoreModel model) => model.Entities.New("EnumGrade")
            .AddProperty("Grade", typeof(Grade))
            .AddProperty("Rating", typeof(RatingComponent));

        private static void CreateFlagsModel(DatastoreModel model) => model.Entities.New("EnumFlags").AddProperty("Permissions", typeof(Permissions));
        private static void CreateSharedValueModel(DatastoreModel model) => model.Entities.New("EnumShared").AddProperty("Shared", typeof(SharedValue));
        private static void CreateClashingTextsModel(DatastoreModel model) => model.Entities.New("EnumClash").AddProperty("Clash", typeof(ClashingTexts));
        private static void CreateConvertedFlagsModel(DatastoreModel model) => model.Entities.New("EnumFlags")
            .AddProperty("Permissions", typeof(Permissions)).WithStorageConversion(new PermissionsStorageConversion());

        private static void CreateRegisteredNamesModel(DatastoreModel model) => model.Entities.New("EnumNames")
            .AddProperty("Kind", new[] { "first value", "class", "1st", "Plain" });
        private static void CreateCollidingNamesModel(DatastoreModel model) => model.Entities.New("EnumNames")
            .AddProperty("Kind", new[] { "a b", "a_b" });

        [Test]
        public void EnumValueAttributeSetsStoredTextAndReadOnlyAliases()
        {
            MockModel model = ExecuteScript(nameof(CreateGradeModel));
            Property property = model.Entities["EnumGrade"].Properties["Grade"];

            Assert.That(property.UsesEnumText, Is.True);
            Assert.That(model.PersistenceProvider.GetStoredType(property), Is.EqualTo(typeof(string)));

            Assert.That(property.FormatEnum<Grade>(Grade.APlus), Is.EqualTo("A+"));
            Assert.That(property.FormatEnum<Grade>(Grade.B), Is.EqualTo("B"));
            Assert.That(property.FormatEnum<Grade>(Grade.Ten), Is.EqualTo("10"));
            Assert.That(property.FormatEnum<Grade>(null), Is.Null);
            Assert.That(property.ConvertToStoredType(Grade.C), Is.EqualTo("c-grade"));

            Assert.That(property.ParseEnum<Grade>("A+"), Is.EqualTo(Grade.APlus));
            Assert.That(property.ParseEnum<Grade>("Excellent"), Is.EqualTo(Grade.APlus), "An alias is accepted when reading.");
            Assert.That(property.ParseEnum<Grade>("c-grade"), Is.EqualTo(Grade.C));
            Assert.That(property.ParseEnum<Grade>("10"), Is.EqualTo(Grade.Ten), "Text that looks like a number is a value when the enum defines it.");
            Assert.That(property.ParseEnum<Grade>(null), Is.Null);
            Assert.That(model.PersistenceProvider.ConvertFromStoredType(property, "Excellent"), Is.EqualTo(Grade.APlus));

            Assert.Throws<PersistenceException>(() => property.ParseEnum<Grade>("APlus"), "A member with an EnumValueAttribute is not matched by its member name.");
            Assert.Throws<PersistenceException>(() => property.ParseEnum<Grade>("1"), "The numeric value of a member is not a value.");
            Assert.Throws<PersistenceException>(() => property.ParseEnum<Grade>("Unknown"));
            Assert.Throws<ArgumentException>(() => property.FormatEnum<Grade>((Grade)42));

            Assert.That(property.ReadStoredEnumText("Unknown"), Is.EqualTo("Unknown"), "Loading keeps the stored text without validating it.");
            Assert.That(property.ReadStoredEnumText(10L), Is.EqualTo("10"));
            Assert.That(property.ConvertToStoredType("Unknown"), Is.EqualTo("Unknown"), "Text that was read is written back unchanged.");
        }

        [Test]
        public void EnumsThatCannotBeStoredAsTextAreRejectedUnlessAStorageConversionApplies()
        {
            Assert.That(Assert.Catch(() => ExecuteScript(nameof(CreateFlagsModel)))!.ToString(), Does.Contain("[Flags]"));
            Assert.That(Assert.Catch(() => ExecuteScript(nameof(CreateSharedValueModel)))!.ToString(), Does.Contain("distinct numeric values"));
            Assert.That(Assert.Catch(() => ExecuteScript(nameof(CreateClashingTextsModel)))!.ToString(), Does.Contain("must be unique"));
            Assert.That(Assert.Catch(() => ExecuteScript(nameof(CreateFlagsListModel)))!.ToString(), Does.Contain("Permissions"));

            MockModel model = ExecuteScript(nameof(CreateConvertedFlagsModel));
            Property property = model.Entities["EnumFlags"].Properties["Permissions"];
            Assert.That(property.UsesEnumText, Is.False);
            Assert.That(model.PersistenceProvider.GetStoredType(property), Is.EqualTo(typeof(long?)));
            Assert.That(property.ConvertToStoredType(Permissions.Read | Permissions.Write), Is.EqualTo(3L));
        }

        [Test]
        public void QueryComparisonsMatchTheValueAndItsAliases()
        {
            MockModel model = ExecuteScript(nameof(CreateGradeModel));
            Entity entity = model.Entities["EnumGrade"];
            var grade = new StringResult(null!, "Grade", entity, entity.Properties["Grade"]);
            var rating = new StringResult(null!, "Rating", entity, entity.Properties["Rating"]);

            Parameter excellent = Parameter.Constant(Grade.APlus);
            (string text, CompiledQueryInfo compiled) = CompileCondition(model, new QueryCondition(grade, Operator.Equals, excellent));
            Assert.That(text, Does.Contain(" IN $"));
            Assert.That(ConvertParameter(model, compiled, excellent), Is.EqualTo(new[] { "A+", "Excellent" }));

            Parameter notB = Parameter.Constant(Grade.B);
            (text, compiled) = CompileCondition(model, new QueryCondition(grade, Operator.NotEquals, notB));
            Assert.That(text, Does.StartWith("(NOT(").And.Contain(" IN $"));
            Assert.That(ConvertParameter(model, compiled, notB), Is.EqualTo(new[] { "B" }));

            Parameter grades = Parameter.New("grades", new[] { Grade.APlus, Grade.B }, typeof(Grade[]));
            (text, compiled) = CompileCondition(model, new QueryCondition(grade, Operator.In, grades));
            Assert.That(text, Does.Contain(" IN $"));
            Assert.That(ConvertParameter(model, compiled, grades), Is.EqualTo(new[] { "A+", "Excellent", "B" }));

            (text, compiled) = CompileCondition(model, new QueryCondition(grade, Operator.Equals, Grade.APlus));
            Assert.That(text, Does.Contain(" IN $"), "A plain enum operand is compared like a parameter.");
            Assert.That(ConvertParameter(model, compiled, compiled.ConstantValues.Single()), Is.EqualTo(new[] { "A+", "Excellent" }));

            Parameter mild = Parameter.Constant(RatingComponent.Mild);
            (text, compiled) = CompileCondition(model, new QueryCondition(rating, Operator.Equals, mild));
            Assert.That(text, Does.Not.Contain(" IN "), "An enum without aliases keeps a plain comparison.");
            Assert.That(ConvertParameter(model, compiled, mild), Is.EqualTo("Mild"));
        }

        [Test]
        public void RemovingAnEnumerationValueRewritesTheDatabaseAndStaticData()
        {
            EnumStorageModel model = Connect<EnumStorageModel>().ExecuteModel(true);
            AssertRemovedValues(model);

            Assert.That(Count(model, "MATCH (n:EnumStorage) WHERE n.Uid <> 'static' AND (n.Status = 'Old Value' OR n.Level = 'Legacy') RETURN count(n) AS count"), Is.Zero);
            Assert.That(Count(model, "MATCH (n:EnumStorage) WHERE n.Uid <> 'static' AND n.Status IS NULL RETURN count(n) AS count"), Is.EqualTo(52));
            Assert.That(Count(model, "MATCH (n:EnumStorage) WHERE n.Uid <> 'static' AND n.Status = 'Active' RETURN count(n) AS count"), Is.EqualTo(53));
            Assert.That(Count(model, "MATCH (n:EnumStorage) WHERE n.Uid <> 'static' AND n.Level = 'Low' RETURN count(n) AS count"), Is.EqualTo(35));
            Assert.That(Count(model, "MATCH (n:EnumStorage) WHERE n.Uid <> 'static' AND n.Grade = 'Excellent' RETURN count(n) AS count"), Is.EqualTo(105), "Aliases are not rewritten.");

            Record stored = Run(model, "MATCH (n:EnumStorage {Uid: 'static'}) RETURN n.Grade AS grade, n.Status AS status, n.Level AS level").Single();
            Assert.That(stored["grade"].As<string>(), Is.EqualTo("A+"));
            Assert.That(stored["status"].As<string?>(), Is.Null);
            Assert.That(stored["level"].As<string>(), Is.EqualTo("Low"));

            EnumStorageModel reconstructed = Connect<EnumStorageModel>(teardown: false).ExecuteModel(true);
            AssertRemovedValues(reconstructed);
        }

        [Test]
        public void RemovingAnEnumerationValueWorksInBatchedScripts()
        {
            BatchedEnumModel model = Connect<BatchedEnumModel>();
            ((IDatastoreUnitTesting)model).Execute(true, typeof(TestEnumStorage).GetMethod(nameof(BatchedRemoveValue)));

            Assert.That(model.Entities["BatchedEnum"].Properties["Status"].EnumValues!.Select(value => value.Name), Is.EqualTo(new[] { "Active" }));
            Assert.That(Count(model, "MATCH (n:BatchedEnum) WHERE n.Status = 'Active' RETURN count(n) AS count"), Is.EqualTo(105));
            Assert.That(Run(model, "MATCH (n:RefactorVersion) RETURN n.Patch AS patch").Single()["patch"].As<long>(), Is.EqualTo(2));
        }

        [Test]
        public void RemovingAnEnumerationValueWithoutReplacementWorksInBatchedScripts()
        {
            BatchedEnumModel model = Connect<BatchedEnumModel>();
            ((IDatastoreUnitTesting)model).Execute(true, typeof(TestEnumStorage).GetMethod(nameof(BatchedRemoveValueWithoutReplacement)));

            Assert.That(model.Entities["BatchedEnum"].Properties["Status"].EnumValues!.Select(value => value.Name), Is.EqualTo(new[] { "Active" }));
            Assert.That(Count(model, "MATCH (n:BatchedEnum) WHERE n.Status IS NULL RETURN count(n) AS count"), Is.EqualTo(52));
            Assert.That(Count(model, "MATCH (n:BatchedEnum) WHERE n.Status = 'Active' RETURN count(n) AS count"), Is.EqualTo(53));
            List<string> keys = Run(model, "MATCH (n:BatchedEnum) UNWIND keys(n) AS key RETURN DISTINCT key").Select(record => record["key"].As<string>()).ToList();
            Assert.That(keys, Is.EquivalentTo(new[] { "Uid", "Status" }), "No progress properties are left behind.");
        }

        [Test]
        public void EnumerationRefactorsOnlyWriteValidValues()
        {
            EnumRefactorModel model = Connect<EnumRefactorModel>().ExecuteModel(true);
            AssertRefactoredSchema(model);

            Assert.That(Count(model, "MATCH (n:EnumRefactor) WHERE n.Color IS NULL RETURN count(n) AS count"), Is.EqualTo(2), "Ad-hoc enumerations support RemoveValues.");
            Assert.That(Count(model, "MATCH (n:EnumRefactor) WHERE n.Color IN ['Green', 'Blue'] RETURN count(n) AS count"), Is.EqualTo(4));
            Assert.That(Count(model, "MATCH (n:EnumRefactor) WHERE n.Size = 'Medium' RETURN count(n) AS count"), Is.EqualTo(6));
            Assert.That(Count(model, "MATCH (n:EnumRefactor) WHERE n.Grade = 'A+' RETURN count(n) AS count"), Is.EqualTo(6), "An alias default is written as the value.");

            EnumRefactorModel reconstructed = Connect<EnumRefactorModel>(teardown: false).ExecuteModel(true);
            AssertRefactoredSchema(reconstructed);
        }

        private static void AssertRefactoredSchema(DatastoreModel model)
        {
            Entity entity = model.Entities["EnumRefactor"];
            Assert.That(entity.Properties["Color"].EnumValues!.Select(value => value.Name), Is.EqualTo(new[] { "Green", "Blue" }));
            Assert.That(entity.Properties["Size"].EnumValues!.Select(value => value.Name), Is.EqualTo(new[] { "Small", "Medium" }));
            Assert.That(entity.Properties["Size"].MandatoryDefaultValue, Is.EqualTo("Medium"), "The mandatory default moves to the replacement.");
            Assert.That(entity.Properties["Grade"].MandatoryDefaultValue, Is.EqualTo(Grade.APlus));
        }

        [Test]
        public void ListOfEnumKeepsTheListInstanceAndReadsLeniently()
        {
            List<RatingComponent> assigned = new List<RatingComponent> { RatingComponent.Mild };
            using (Transaction.Begin<MockModel>())
            {
                Movie movie = new Movie { Title = "Enum List" };
                movie.ContentWarnings = assigned;
                Assert.That(movie.ContentWarnings, Is.SameAs(assigned), "The assigned list is returned.");
                assigned.Add(RatingComponent.Severe);
                Assert.Throws<ArgumentException>(() => movie.ContentWarnings = new List<RatingComponent> { (RatingComponent)42 });
                Rating rating = new Rating { Code = "EL", Name = "Enum List", Description = "Enum list test rating." };
                Transaction.Flush();
                movie.SetCertification(rating, Profanity: RatingComponent.Mild);
                Transaction.Commit();
            }
            Assert.That(StoredWarnings(), Is.EqualTo(new[] { "Mild", "Severe" }), "In-place changes are saved.");

            using (Transaction.Begin<MockModel>())
            {
                Movie movie = Movie.LoadByTitle("Enum List");
                List<RatingComponent> loaded = movie.ContentWarnings;
                Assert.That(loaded, Is.EqualTo(new[] { RatingComponent.Mild, RatingComponent.Severe }));
                Assert.That(movie.ContentWarnings, Is.SameAs(loaded), "The list is not recreated on every read.");
                Assert.That(movie.OriginalVersion.ContentWarnings, Is.EqualTo(loaded));
            }

            Run(MockModel.Model, "MATCH (m:Movie {Title: 'Enum List'}) SET m.ContentWarnings = ['Severe', 'Unspeakable']");
            Run(MockModel.Model, "MATCH (:Movie {Title: 'Enum List'})-[r:CERTIFICATION]->(:Rating) SET r.Advisories = ['Moderate', 'Unspeakable']");
            using (Transaction.Begin<MockModel>())
            {
                Movie movie = Movie.LoadByTitle("Enum List");
                PersistenceException error = Assert.Throws<PersistenceException>(() => _ = movie.ContentWarnings)!;
                Assert.That(error.Message, Does.Contain("Unspeakable"));

                MOVIE_CERTIFICATION certification = movie.CertificationRelation();
                Assert.That(certification, Is.Not.Null, "An unknown stored item does not prevent loading a relationship.");
                Assert.Throws<PersistenceException>(() => _ = certification.Advisories);

                movie.ContentWarnings = new List<RatingComponent> { RatingComponent.Moderate };
                Transaction.Commit();
            }
            Assert.That(StoredWarnings(), Is.EqualTo(new[] { "Moderate" }));

            Run(MockModel.Model, "MATCH (:Movie {Title: 'Enum List'})-[r:CERTIFICATION]->(:Rating) SET r.Advisories = ['Moderate', 'Severe']");
            using (Transaction.Begin<MockModel>())
            {
                MOVIE_CERTIFICATION certification = Movie.LoadByTitle("Enum List").CertificationRelation();
                List<RatingComponent> advisories = certification.Advisories;
                Assert.That(advisories, Is.EqualTo(new[] { RatingComponent.Moderate, RatingComponent.Severe }));
                Assert.That(certification.Advisories, Is.SameAs(advisories));
            }

            static List<string> StoredWarnings() =>
                Run(MockModel.Model, "MATCH (m:Movie {Title: 'Enum List'}) RETURN m.ContentWarnings AS warnings").Single()["warnings"].As<List<string>>();
        }

        private static void AssertRemovedValues(DatastoreModel model)
        {
            Entity entity = model.Entities["EnumStorage"];
            Assert.That(entity.Properties["Status"].EnumValues!.Select(value => value.Name), Is.EqualTo(new[] { "Active", "Retired" }));
            Assert.That(entity.Properties["Level"].EnumValues!.Select(value => value.Name), Is.EqualTo(new[] { "Low", "High" }));

            var staticData = ((Dynamic.DynamicEntity)entity.StaticData.Single()).GetDynamicEntityValues();
            Assert.That(staticData.TryGetValue("Status", out object? status) ? status : null, Is.Null);
            Assert.That(staticData["Level"], Is.EqualTo("Low"));
        }

        [Test]
        public void RelationshipItemsLoadUnknownEnumTextAndOnlyThePropertyThrows()
        {
            using (Transaction.Begin<MockModel>())
            {
                Movie movie = new Movie { Title = "Enum Storage" };
                Rating rating = new Rating { Code = "ES", Name = "Enum Storage", Description = "Enum storage test rating." };
                Transaction.Flush();
                movie.SetCertification(rating, FrighteningIntense: RatingComponent.Mild, Profanity: RatingComponent.Severe);
                Transaction.Commit();
            }

            Record written = Run(MockModel.Model, "MATCH (:Movie {Title: 'Enum Storage'})-[r:CERTIFICATION]->(:Rating) RETURN r.FrighteningIntense AS frightening, r.Profanity AS profanity").Single();
            Assert.That(written["frightening"].As<string>(), Is.EqualTo("Mild"));
            Assert.That(written["profanity"].As<string>(), Is.EqualTo("Severe"));
            Run(MockModel.Model, "MATCH (:Movie {Title: 'Enum Storage'})-[r:CERTIFICATION]->(:Rating) SET r.Profanity = 'Unspeakable'");

            using (Transaction.Begin<MockModel>())
            {
                Movie movie = Movie.LoadByTitle("Enum Storage");
                MOVIE_CERTIFICATION certification = movie.CertificationRelation();
                Assert.That(certification, Is.Not.Null, "An unknown stored value does not prevent loading.");
                Assert.That(certification.FrighteningIntense, Is.EqualTo(RatingComponent.Mild));
                PersistenceException error = Assert.Throws<PersistenceException>(() => _ = certification.Profanity)!;
                Assert.That(error.Message, Does.Contain("Unspeakable"));

                Assert.That(MOVIE_CERTIFICATION.Where(FrighteningIntense: RatingComponent.Mild).Count, Is.EqualTo(1));
                certification.Assign(Profanity: RatingComponent.Moderate);
                Transaction.Commit();
            }

            Record assigned = Run(MockModel.Model, "MATCH (:Movie {Title: 'Enum Storage'})-[r:CERTIFICATION]->(:Rating) RETURN r.Profanity AS profanity").Single();
            Assert.That(assigned["profanity"].As<string>(), Is.EqualTo("Moderate"));
        }

        [Test]
        public void RegisteredEnumerationNamesGetValidUniqueMemberNames()
        {
            MockModel model = ExecuteScript(nameof(CreateRegisteredNamesModel));
            IReadOnlyList<EnumerationValue> values = model.Entities["EnumNames"].Properties["Kind"].EnumValues!;

            Assert.That(values.Select(value => value.Name), Is.EqualTo(new[] { "first value", "class", "1st", "Plain" }));
            Assert.That(values.Select(value => value.MemberName), Is.EqualTo(new[] { "first_value", "@class", "_1st", "Plain" }));
            Assert.That(values.Select(value => value.NeedsEnumValueAttribute), Is.EqualTo(new[] { true, false, true, false }));

            Assert.That(Assert.Catch(() => ExecuteScript(nameof(CreateCollidingNamesModel)))!.ToString(), Does.Contain("would both generate the C# member 'a_b'"));
        }

        private static MockModel ExecuteScript(string script)
        {
            _ = MockModel.Model;
            var model = new MockModel();
            MethodInfo method = typeof(TestEnumStorage).GetMethod(script, BindingFlags.Static | BindingFlags.NonPublic)!;
            ((IDatastoreUnitTesting)model).Execute(false, method);
            return model;
        }

        private static (string Text, CompiledQueryInfo Compiled) CompileCondition(MockModel model, QueryCondition condition)
        {
            object translator = typeof(PersistenceProvider).GetProperty("Translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            var state = (CompileState)Activator.CreateInstance(typeof(CompileState), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { model.PersistenceProvider.QueryTypeMappings, translator }, null)!;
            typeof(QueryCondition).GetMethod("Compile", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(condition, new object[] { state });
            Assert.That(state.Errors, Is.Empty);

            var compiled = (CompiledQueryInfo)Activator.CreateInstance(typeof(CompiledQueryInfo), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { state, Array.Empty<AsResult>() }, null)!;
            return (state.Text.ToString(), compiled);
        }

        private static object? ConvertParameter(MockModel model, CompiledQueryInfo compiled, Parameter parameter)
        {
            MethodInfo convert = typeof(CompiledQueryInfo).GetMethod("ConvertParameter", BindingFlags.Instance | BindingFlags.NonPublic)!;
            return convert.Invoke(compiled, new object?[] { model.PersistenceProvider, parameter.Name, parameter.Type, parameter.Value });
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

        private static long Count(DatastoreModel model, string cypher) => Run(model, cypher).Single()["count"].As<long>();
    }
}
