using System;
using Blueprint41.Dynamic;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for a model after it has been executed:
    /// - Schema changes are rejected; they must be made in an upgrade script.
    /// - Static data cannot be changed anymore, but it remains readable through Refactor.MatchNode.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestExecutedModelIsImmutable
    {
        private static DatastoreModel ExecutedModel()
        {
            _ = MockModel.Model;
            MockModel model = new MockModel();
            ((IDatastoreUnitTesting)model).Execute(false, typeof(TestExecutedModelIsImmutable).GetMethod(nameof(CreateModel), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
            Assert.That(model.HasExecuted, Is.True, "Precondition: the model has executed.");
            return model;
        }

        private static void CreateModel(DatastoreModel model)
        {
            Entity entity = model.Entities.New("ImmutableLookup")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                .AddProperty("Name", typeof(string))
                .HasStaticData();
            entity.Refactor.CreateNode(new { Uid = "1", Name = "First" });
        }

        [Test]
        public void SchemaChangesAreRejectedAfterExecution()
        {
            DatastoreModel model = ExecutedModel();
            Entity entity = model.Entities["ImmutableLookup"];

            Assert.Throws<InvalidOperationException>(() => entity.AddProperty("Extra", typeof(string)));
            Assert.Throws<InvalidOperationException>(() => model.Entities.New("ImmutableOther"));
            Assert.Throws<InvalidOperationException>(() => entity.Properties["Name"].Refactor.Rename("Renamed"));
            Assert.Throws<InvalidOperationException>(() => entity.Refactor.CreateNode(new { Uid = "2", Name = "Second" }));

            Assert.That(entity.Properties.Contains("Extra"), Is.False);
            Assert.That(entity.Properties.Contains("Name"), Is.True);
        }

        [Test]
        public void StaticDataIsReadableButNotChangeableAfterExecution()
        {
            DatastoreModel model = ExecutedModel();
            Entity entity = model.Entities["ImmutableLookup"];

            DynamicEntity node = (DynamicEntity?)entity.Refactor.MatchNode("1")
                ?? throw new AssertionException("Expected the static node created by the upgrade script.");
            Assert.That(node.GetDynamicEntityValues()["Name"], Is.EqualTo("First"));

            Assert.Throws<InvalidOperationException>(() => node.TrySetMember("Name", "Changed"));
            Assert.That(node.GetDynamicEntityValues()["Name"], Is.EqualTo("First"));
        }
    }
}
