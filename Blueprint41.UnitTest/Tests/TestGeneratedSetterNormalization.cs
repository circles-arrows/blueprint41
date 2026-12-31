using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Blueprint41.Core;
using Blueprint41.DatastoreTemplates;
using Blueprint41.Persistence;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal sealed class TestGeneratedSetterNormalization
    {
        [TestCase(EntityGenerationFlavor.Blocking)]
        [TestCase(EntityGenerationFlavor.Async)]
        public void AttributeSettersNormalizeBeforeChangeTracking(EntityGenerationFlavor flavor)
        {
            string source = Generator.Execute<MockModel>(new GeneratorSettings(string.Empty)).EntityResult.Items(flavor)["Person"];
            Assert.That(source, Does.Contain("var normalized = value; if (LazySet(Members.Name, InnerData.Name, ref normalized)) InnerData.Name = normalized;"));
            Assert.That(source, Does.Not.Contain("LazySet(Members.Name, InnerData.Name, value)"));
        }

        [Test]
        public void AttributeValuesRemainInModelFormWhenNormalizationIsDisabled()
        {
            var model = new MockModel();
            ExecuteModel(model, nameof(CreateMomentModel));
            Property property = model.Entities["NormalizationTest"].Properties["Moment"];
            DateTime input = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc).AddTicks(4567);
            Assert.That(TestStorageConversion.NormalizeOnAssignment(property, input), Is.EqualTo(input));
            Assert.That(property.ConvertToStoredType(input), Is.TypeOf<string>());

            var blocking = new Datastore.Manipulation.Sync.Person.PersonData { Name = "  unchanged  ", LastModifiedOn = input };
            var asynchronous = new Datastore.Manipulation.Async.Person.PersonData { Name = "  unchanged  ", LastModifiedOn = input };
            Assert.That(blocking.Name, Is.EqualTo("  unchanged  "));
            Assert.That(asynchronous.Name, Is.EqualTo("  unchanged  "));
            Assert.That(blocking.LastModifiedOn, Is.EqualTo(input));
            Assert.That(asynchronous.LastModifiedOn, Is.EqualTo(input));
        }

        [TestCase(EntityGenerationFlavor.Blocking)]
        [TestCase(EntityGenerationFlavor.Async)]
        public void RowVersionSettersApplyFrameworkNormalization(EntityGenerationFlavor flavor)
        {
            string source = Generator.Execute<MockModel>(new GeneratorSettings(string.Empty)).EntityResult.Items(flavor)["Person"];
            Assert.That(source, Does.Contain("var normalized = value; if (LazySet(Members.LastModifiedOn, InnerData.LastModifiedOn, ref normalized)) InnerData.LastModifiedOn = normalized;"));
            Assert.That(source, Does.Contain("Entity.RowVersion.ConvertToStoredType(LastModifiedOn)"));
            Assert.That(source, Does.Contain("LastModifiedOn = (System.DateTime)Entity.RowVersion.ConvertFromStoredType(value)"));
            DateTime input = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc).AddTicks(4567);
            DateTime expected = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc);
            Assert.That(TestStorageConversion.NormalizeOnAssignment(MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"], input), Is.EqualTo(expected));
        }

        [TestCase(EntityGenerationFlavor.Blocking)]
        [TestCase(EntityGenerationFlavor.Async)]
        public void GeneratedRowVersionSetterNormalizesBeforeComparingAndChangingState(EntityGenerationFlavor flavor)
        {
            Type wrapperType = flavor == EntityGenerationFlavor.Blocking
                ? typeof(Datastore.Manipulation.Sync.Person) : typeof(Datastore.Manipulation.Async.Person);
            Type dataType = flavor == EntityGenerationFlavor.Blocking
                ? typeof(Datastore.Manipulation.Sync.Person.PersonData) : typeof(Datastore.Manipulation.Async.Person.PersonData);
            var wrapper = (OGM)FormatterServices.GetUninitializedObject(wrapperType);
            var data = (Data)Activator.CreateInstance(dataType)!;
            wrapperType.BaseType!.GetField("innerData", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(wrapper, data);
            PropertyInfo dateProperty = wrapperType.GetProperty("LastModifiedOn")!;
            PropertyInfo dataDateProperty = dataType.GetProperty("LastModifiedOn")!;
            DateTime expected = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc);
            dataDateProperty.SetValue(data, expected);

            var current = (System.Threading.AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var transaction = (TransactionBase)FormatterServices.GetUninitializedObject(typeof(Blueprint41.Blocking.Transaction));
            typeof(TransactionBase).GetProperty(nameof(TransactionBase.InTransaction))!.SetValue(transaction, true);
            current.Value = new Stack<TransactionBase>(new[] { transaction });
            try
            {
                dateProperty.SetValue(wrapper, expected.AddTicks(4567));
                Assert.That(dataDateProperty.GetValue(data), Is.EqualTo(expected));
                Assert.That(data.PersistenceState, Is.EqualTo(PersistenceState.New));

                dateProperty.SetValue(wrapper, expected.AddMilliseconds(1).AddTicks(4567));
                Assert.That(dataDateProperty.GetValue(data), Is.EqualTo(expected.AddMilliseconds(1)));
                Assert.That(data.PersistenceState, Is.EqualTo(PersistenceState.NewAndChanged));
            }
            finally
            {
                current.Value = previous;
            }
        }

        [TestCase(EntityGenerationFlavor.Blocking)]
        [TestCase(EntityGenerationFlavor.Async)]
        public void KeyAndEnumStringSettersNormalizeBeforeAssignment(EntityGenerationFlavor flavor)
        {
            var model = new MockModel();
            ExecuteModel(model, nameof(CreateEnumModel));
            Entity entity = model.Entities["NormalizationTest"];
            GeneratorBase template = GeneratorBase.Get(flavor, "Domain_Data_Entity")!;
            var settings = new GeneratorSettings(string.Empty);
            template.Settings = flavor == EntityGenerationFlavor.Blocking ? settings.Blocking! : settings.Async!;
            template.DALModel = entity;
            template.Datastore = model;
            string source = template.TransformText();
            Assert.That(source, Does.Contain("KeySet(Members.Uid, value, normalized => InnerData.Uid = normalized);"));
            Assert.That(source, Does.Contain("var normalized = Members.State.FormatEnum<"));
            Assert.That(source, Does.Contain(">(value); if (LazySet(Members.State, InnerData.State, ref normalized)) InnerData.State = normalized;"));
            Assert.That(source, Does.Contain("var normalized = Members.OptionalState.FormatEnum<"));
            Assert.That(source, Does.Contain(">(value); if (LazySet(Members.OptionalState, InnerData.OptionalState, ref normalized)) InnerData.OptionalState = normalized;"));
            Assert.That(source, Does.Contain("return Members.State.ParseEnum<"));
            Assert.That(source, Does.Contain("return Members.OptionalState.ParseEnum<"));
        }

        private static void CreateMomentModel(DatastoreModel model) => model.Entities.New("NormalizationTest")
            .AddProperty("Moment", typeof(DateTime), nullable: false).WithStorageConversion(new TestStorageConversion.DateTimeToStringStorageConversion());

        private static void CreateEnumModel(DatastoreModel model)
        {
            model.FunctionalIds.Default = null;
            model.Entities.New("NormalizationTest")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("State", new[] { "Mild", "Strong" }, nullable: false)
                .AddProperty("OptionalState", new[] { "Mild", "Strong" });
        }

        private static void ExecuteModel(MockModel model, string script)
        {
            _ = MockModel.Model;
            MethodInfo method = typeof(TestGeneratedSetterNormalization).GetMethod(script, BindingFlags.Static | BindingFlags.NonPublic)!;
            ((IDatastoreUnitTesting)model).Execute(false, method);
        }
    }
}
