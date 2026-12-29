using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Dynamic;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestDataMigrationModelGuards
    {
        private static void ExecuteModel(string script) => ExecuteModel(new MockModel(), script);

        private static void ExecuteModel(DatastoreModel model, string script)
        {
            _ = MockModel.Model;
            MethodInfo method = typeof(TestDataMigrationModelGuards).GetMethod(script, BindingFlags.Static | BindingFlags.NonPublic)!;
            ((IDatastoreUnitTesting)model).Execute(false, method);
        }

        [Test]
        public void FluentAndRefactorMutationsAreRejectedBeforeChangingModel()
        {
            ExecuteModel(nameof(CheckFluentAndRefactorMutations));
        }

        private static void CheckFluentAndRefactorMutations(DatastoreModel model)
        {
            Entity entity = model.Entities.New("GuardEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("Name", typeof(string)).AddProperty("Choice", new[] { "One" });
            Entity other = model.Entities.New("GuardOther");
            Relationship relation = model.Relations.New(entity, other, "GUARD_REL")
                .SetInProperty("Others", PropertyType.Collection).AddProperty("Value", typeof(string));
            Enumeration enumeration = model.Enumerations.New("GuardEnum").AddValue("One");
            Enumeration adhoc = entity.Properties["Choice"].Enumeration!;
            Interface group = model.Interfaces.New("GuardInterface").AddEntity(entity);
            SubModel submodel = model.SubModels.New("GuardSubModel").AddEntity(entity);
            FunctionalId id = model.FunctionalIds.New("GuardId", "G");
            FieldInfo flag = typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!;
            flag.SetValue(model, true);
            try
            {
                Action[] changes = {
                    () => entity.AddProperty("Extra", typeof(string)),
                    () => entity.AddProperty("Extra", new[] { "A" }),
                    () => entity.AddProperty("Extra", enumeration),
                    () => entity.Properties["Name"].SetFullTextProperty(), () => entity.Properties["Name"].RemoveFullTextProperty(),
                    () => entity.AddUnidentifiedProperties("Extra"), () => entity.RemoveUnidentifiedProperties(),
                    () => entity.Abstract(), () => entity.Virtual(), () => entity.Properties["Uid"].SetKey(),
                    () => entity.Properties["Name"].SetNodeType(), () => entity.Properties["Name"].SetRowVersionField(),
                    () => entity.Summary("Changed"), () => entity.Example("Changed"), () => entity.HasStaticData(),
                    () => relation.AddTimeDependence(), () => relation.AddProperty("Extra", typeof(string)),
                    () => relation.AddProperty("Extra", new[] { "A" }), () => relation.AddProperty("Extra", enumeration),
                    () => relation.Properties["Value"].SetFullTextProperty(), () => relation.Properties["Value"].RemoveFullTextProperty(),
                    () => enumeration.AddValue("Two"), () => enumeration.AddValues("Two"),
                    () => enumeration.Refactor.RemoveValue("One"), () => enumeration.Refactor.RemoveValues("One"),
                    () => enumeration.Refactor.Rename("Other"), () => enumeration.Refactor.Deprecate(),
                    () => adhoc.AddValues("Two"), () => adhoc.Refactor.RemoveValue("One"),
                    () => group.AddEntity(other), () => group.AddEntities(other),
                    () => group.Refactor.RemoveEntity(entity), () => group.Refactor.RemoveEntities(entity),
                    () => group.Refactor.Rename("Other"), () => group.Refactor.Deprecate(),
                    () => submodel.AddEntity(other), () => submodel.AddEntities(other),
                    () => submodel.SetEntities(other), () => submodel.RemoveEntity(entity),
                    () => submodel.RemoveEntities(entity), () => submodel.Rename("Other"),
                    () => submodel.SetChapter(99), () => submodel.SetStatus(false, true),
                    () => submodel.SetExplanation("Changed"),
                    () => entity.Properties["Name"].MandatoryDefaultValue = "changed",
                    () => entity.Properties["Name"].Refactor.Remove(),
                };
                foreach (Action change in changes)
                    Assert.That(Assert.Throws<InvalidOperationException>(() => change())!.Message, Does.Contain("cannot be used inside a data migration"));

                Assert.That(entity.Properties.Contains("Extra"), Is.False);
                Assert.That(entity.Properties.Contains("Name"), Is.True);
                Assert.That(entity.IsAbstract, Is.False);
                Assert.That(relation.IsTimeDependent, Is.False);
                Assert.That(enumeration.Values.Count, Is.EqualTo(1));
                Assert.That(adhoc.Values.Count, Is.EqualTo(1));
                Assert.That(group.Entities, Is.EqualTo(new[] { entity }));
                Assert.That(submodel.Entities, Is.EqualTo(new[] { entity }));
            }
            finally { flag.SetValue(model, false); }
        }

        [Test]
        public void MigrationCanCreateDynamicDataButCannotEditTrackedStaticData()
        {
            ExecuteModel(nameof(CheckMigrationStaticData));
        }

        private static void CheckMigrationStaticData(DatastoreModel model)
        {
            Entity entity = model.Entities.New("GuardEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("Name", typeof(string));
            DynamicEntity staticNode = entity.Refactor.CreateNode(new { Uid = "static", Name = "Original" });
            FieldInfo flag = typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!;
            flag.SetValue(model, true);
            try
            {
                Assert.Throws<InvalidOperationException>(() => staticNode.TrySetMember("Name", "Changed"));
                Assert.Throws<InvalidOperationException>(() => ((Blueprint41.Core.OGM)staticNode).SetKey("changed"));
                Assert.Throws<InvalidOperationException>(() => staticNode.Delete());
                Assert.Throws<NotSupportedException>(() => ((IDictionary<string, object?>)staticNode.GetDynamicEntityValues()).Clear());
                DynamicEntity dynamicNode = entity.Refactor.CreateNode(new { Uid = "dynamic", Name = "New" });
                Assert.That(dynamicNode.TrySetMember("Name", "Updated"), Is.True);
                Assert.That(dynamicNode.GetDynamicEntityValues()["Name"], Is.EqualTo("Updated"));
                Assert.That(entity.StaticData.Count, Is.EqualTo(1));
                Assert.That(staticNode.GetDynamicEntityValues()["Name"], Is.EqualTo("Original"));
            }
            finally { flag.SetValue(model, false); }
        }
    }
}
