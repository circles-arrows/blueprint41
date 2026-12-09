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
            Assert.That(source, Does.Contain("var normalized = Members.Name.NormalizeOnAssignment(value); if (LazySet(Members.Name, InnerData.Name, normalized)) InnerData.Name = normalized;"));
            Assert.That(source, Does.Not.Contain("LazySet(Members.Name, InnerData.Name, value)"));
        }

        [Test]
        public void AttributeValuesRemainInModelFormWhenNormalizationIsDisabled()
        {
            var model = new MockModel();
            Property property = null!;
            RunScript(model, () => property = model.Entities.New("NormalizationTest")
                .AddProperty("Moment", typeof(DateTime), storageConversion: new TestStorageConversion.DateTimeToStringStorageConversion())
                .Properties["Moment"]);
            DateTime input = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc).AddTicks(4567);
            Assert.That(property.NormalizeOnAssignment(input), Is.EqualTo(input));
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
            Assert.That(source, Does.Contain("var normalized = Members.LastModifiedOn.NormalizeOnAssignment(value); if (LazySet(Members.LastModifiedOn, InnerData.LastModifiedOn, normalized)) InnerData.LastModifiedOn = normalized;"));
            Assert.That(source, Does.Contain("Entity.RowVersion.ConvertToStoredType(LastModifiedOn)"));
            Assert.That(source, Does.Contain("LastModifiedOn = (System.DateTime)Entity.RowVersion.ConvertFromStoredType(value)"));
            DateTime input = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc).AddTicks(4567);
            DateTime expected = new DateTime(2025, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc);
            Assert.That(MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"].NormalizeOnAssignment(input), Is.EqualTo(expected));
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
            Entity entity = null!;
            RunScript(model, () => entity = model.Entities.New("NormalizationTest")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                .SetKey("Uid")
                .AddProperty("State", new[] { "Mild", "Strong" }, nullable: false)
                .AddProperty("OptionalState", new[] { "Mild", "Strong" }));
            GeneratorBase template = GeneratorBase.Get(flavor, "Domain_Data_Entity")!;
            var settings = new GeneratorSettings(string.Empty);
            template.Settings = flavor == EntityGenerationFlavor.Blocking ? settings.Blocking! : settings.Async!;
            template.DALModel = entity;
            template.Datastore = model;
            string source = template.TransformText();
            Assert.That(source, Does.Contain("var normalized = Members.Uid.NormalizeOnAssignment(value); KeySet(() => InnerData.Uid = normalized);"));
            Assert.That(source, Does.Contain("var normalized = Members.State.NormalizeOnAssignment(value.ToString()); if (LazySet(Members.State, InnerData.State, normalized)) InnerData.State = normalized;"));
            Assert.That(source, Does.Contain("var normalized = Members.OptionalState.NormalizeOnAssignment(value?.ToString()); if (LazySet(Members.OptionalState, InnerData.OptionalState, normalized)) InnerData.OptionalState = normalized;"));
        }

        private static void RunScript(DatastoreModel model, Action action)
        {
            Type scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", BindingFlags.NonPublic)!;
            object script = Activator.CreateInstance(scriptType, new object[] { action, 0L, 0L, 0L, "normalization test" })!;
            try
            {
                typeof(DatastoreModel).GetMethod("RunScriptChecked", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(model, new[] { script });
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                throw error.InnerException;
            }
        }
    }
}
