using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Blueprint41.Dynamic;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestDataMigrationModelGuards
    {
        private class MarkedModel : MockModel
        {
            public Action Callback = null!;
            [Version(0, 0, 0), DataMigration]
            public void Migrate() => Callback();
        }

        private static void RunMarked(MarkedModel model, Action callback)
        {
            model.Callback = callback;
            Type scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", BindingFlags.NonPublic)!;
            object script = Activator.CreateInstance(scriptType, new object[] { new Action(model.Migrate), 0L, 0L, 0L, "Migrate" })!;
            var run = typeof(DatastoreModel).GetMethod("RunScriptChecked", BindingFlags.Instance | BindingFlags.NonPublic)!;
            try { run.Invoke(model, new[] { script }); }
            catch (TargetInvocationException error) { throw error.InnerException!; }
        }

        [Test]
        public void CypherHelperRequiresDataMigrationAndPrefixCanChangeDuringModelConstruction()
        {
            var model = new MockModel();
            var scope = (DatastoreModel.DataMigrationScope)typeof(DatastoreModel)
                .GetProperty("DataMigration", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model)!;
            Assert.That(Assert.Throws<InvalidOperationException>(() => scope.ExecuteCypher("RETURN 1"))!.Message, Does.Contain("[DataMigration]"));
            FunctionalId id = model.FunctionalIds.New("Id", "A");
            id.SetPrefix(scope, "B");
            Assert.That(id.Prefix, Is.EqualTo("B"));
        }

        [Test]
        public async Task CapturedDataMigrationContextCannotExecuteAfterScriptScopeEnds()
        {
            var model = new MarkedModel();
            Entity entity = model.Entities.New("CapturedMigrationNode")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
            entity.Refactor.CreateNode(new { Uid = "static" });
            var otherModel = new MockModel();
            Entity otherEntity = otherModel.Entities.New("CapturedMigrationOther");
            var scope = (DatastoreModel.DataMigrationScope)typeof(DatastoreModel)
                .GetProperty("DataMigration", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model)!;
            MethodInfo statementGuard = typeof(DatastoreModel).GetMethod("EnsureStatementAllowed", BindingFlags.Instance | BindingFlags.NonPublic)!;
            string? GetStatementGuardError(bool async)
            {
                try
                {
                    statementGuard.Invoke(model, new object[] { async });
                    return null;
                }
                catch (TargetInvocationException error)
                {
                    return error.InnerException?.Message;
                }
            }
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<string?[]> child = null!;

            RunMarked(model, () =>
            {
                child = Task.Run(async () =>
                {
                    await release.Task.ConfigureAwait(false);
                    string? cypherError = null;
                    string? matchError = null;
                    string? blockingStatementError = GetStatementGuardError(async: false);
                    string? asyncStatementError = GetStatementGuardError(async: true);
                    string? mutationError = null;
                    try { scope.ExecuteCypher("RETURN 1").Consume(); }
                    catch (InvalidOperationException error) { cypherError = error.Message; }
                    try { entity.Refactor.MatchNode("static"); }
                    catch (InvalidOperationException error) { matchError = error.Message; }
                    try { otherEntity.AddProperty("Forbidden", typeof(string)); }
                    catch (InvalidOperationException error) { mutationError = error.Message; }
                    return new[] { cypherError, matchError, blockingStatementError, asyncStatementError, mutationError };
                });
            });

            release.SetResult(true);
            string?[] errors = await child.ConfigureAwait(false);

            Assert.That(errors[0], Does.Contain("[DataMigration]"));
            Assert.That(errors[1], Does.Contain("data migration"));
            Assert.That(errors[2], Does.Contain("after its script has ended"));
            Assert.That(errors[3], Does.Contain("after its script has ended"));
            Assert.That(errors[4], Does.Contain("data migration"));
            Assert.That(otherEntity.Properties.Contains("Forbidden"), Is.False);
            Assert.That(model.IsDataMigration, Is.False);
        }

        [Test]
        public void FluentAndRefactorMutationsAreRejectedBeforeChangingModel()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("GuardEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                .AddProperty("Name", typeof(string)).AddProperty("Choice", new[] { "One" });
            Entity other = model.Entities.New("GuardOther");
            Relationship relation = model.Relations.New(entity, other, "GUARD_REL")
                .SetInProperty("Others", PropertyType.Collection).AddProperty("Value", typeof(string));
            Enumeration enumeration = model.Enumerations.New("GuardEnum").AddValue("One");
            Enumeration adhoc = entity.Properties["Choice"].Enumeration!;
            Interface group = model.Interfaces.New("GuardInterface").AddEntity(entity);
            SubModel submodel = model.SubModels.New("GuardSubModel").AddEntity(entity);
            FunctionalId id = model.FunctionalIds.New("GuardId", "G");
            var migration = (DatastoreModel.DataMigrationScope)typeof(DatastoreModel)
                .GetProperty("DataMigration", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model)!;
            FieldInfo flag = typeof(DatastoreModel).GetField("datamigration", BindingFlags.Instance | BindingFlags.NonPublic)!;
            flag.SetValue(model, true);
            try
            {
                Action[] changes = {
                    () => entity.AddProperty("Extra", typeof(string)),
                    () => entity.AddProperty("Extra", new[] { "A" }),
                    () => entity.AddProperty("Extra", enumeration),
                    () => entity.SetFullTextProperty("Name"), () => entity.RemoveFullTextProperty("Name"),
                    () => entity.AddUnidentifiedProperties("Extra"), () => entity.RemoveUnidentifiedProperties(),
                    () => entity.Abstract(), () => entity.Virtual(), () => entity.SetKey("Uid"),
                    () => entity.SetNodeType("Name"), () => entity.SetRowVersionField("Name"),
                    () => entity.Summary("Changed"), () => entity.Example("Changed"), () => entity.HasStaticData(),
                    () => relation.AddTimeDependence(), () => relation.AddProperty("Extra", typeof(string)),
                    () => relation.AddProperty("Extra", new[] { "A" }), () => relation.AddProperty("Extra", enumeration),
                    () => relation.SetFullTextProperty("Value"), () => relation.RemoveFullTextProperty("Value"),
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
                    () => id.SetPrefix(migration, "changed")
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
                Assert.That(id.Prefix, Is.EqualTo("G"));
            }
            finally { flag.SetValue(model, false); }
        }

        [Test]
        public void ExposedModelListsCannotBeCastBackToMutableLists()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("GuardEntity").AddProperty("Name", typeof(string));
            Entity other = model.Entities.New("GuardOther");
            Relationship relation = model.Relations.New(entity, other, "GUARD_REL")
                .SetInProperty("Others", PropertyType.Collection).AddProperty("Value", typeof(string));
            var enumeration = model.Enumerations.New("GuardEnum").AddValue("One");
            var group = model.Interfaces.New("GuardInterface").AddEntity(entity);
            var submodel = model.SubModels.New("GuardSubModel").AddEntity(entity);
            Assert.Throws<NotSupportedException>(() => ((ICollection<Entity>)group.Entities).Clear());
            Assert.Throws<NotSupportedException>(() => ((ICollection<Entity>)submodel.Entities).Clear());
            Assert.Throws<NotSupportedException>(() => ((ICollection<EnumerationValue>)enumeration.Values).Clear());
            Assert.Throws<NotSupportedException>(() => ((ICollection<EntityProperty>)entity.FullTextIndexProperties).Clear());
            Assert.Throws<NotSupportedException>(() => ((ICollection<RelationshipProperty>)relation.FullTextIndexProperties).Clear());
        }

        [Test]
        public void MigrationCanCreateDynamicDataButCannotEditTrackedStaticData()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("GuardEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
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

        [Test]
        public void MigrationContextRejectsCrossModelChangesAndRestoresAfterFailure()
        {
            var model = new MarkedModel();
            var other = new MarkedModel();
            Entity dynamicType = model.Entities.New("DynamicEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid");
            Entity entity = other.Entities.New("OtherEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                .AddProperty("Name", typeof(string));
            Entity target = other.Entities.New("Target");
            other.Relations.New(entity, target, "RELATED").SetInProperty("Targets", PropertyType.Collection);
            DynamicEntity staticNode = entity.Refactor.CreateNode(new { Uid = "one", Name = "Original" });
            Assert.That(staticNode.TryGetMember("Targets", out object? relationships), Is.True);
            var internalList = (Blueprint41.Core.IInternalListAccess)relationships!;
            var failure = Assert.Throws<InvalidOperationException>(() => RunMarked(model, () =>
            {
                Assert.That(model.IsDataMigration, Is.True);
                Assert.That(other.IsDataMigration, Is.False);
                Assert.Throws<InvalidOperationException>(() => other.Entities.New("Forbidden"));
                Assert.Throws<InvalidOperationException>(() => entity.AddProperty("Forbidden", typeof(string)));
                Assert.Throws<InvalidOperationException>(() => entity.Refactor.CreateNode(new { Uid = "two" }));
                Assert.Throws<InvalidOperationException>(() => entity.Refactor.DeleteNode("one"));
                Assert.Throws<InvalidOperationException>(() => staticNode.TrySetMember("Name", "Changed"));
                Assert.Throws<InvalidOperationException>(() => internalList.RemoveAt(0));
                Assert.Throws<InvalidOperationException>(() => RunMarked(other, () => { }));
                Task.Run(() => Assert.Throws<InvalidOperationException>(() => entity.Abstract())).GetAwaiter().GetResult();
                DynamicEntity dynamicNode = dynamicType.Refactor.CreateNode(new { Uid = "dynamic" });
                Assert.That(dynamicNode.GetDynamicEntityValues()["Uid"], Is.EqualTo("dynamic"));
                Assert.That(dynamicType.StaticData.Count, Is.Zero);
                throw new ApplicationException("expected failure");
            }));
            Assert.That(failure!.InnerException, Is.TypeOf<ApplicationException>());
            Assert.That(model.IsDataMigration, Is.False);
            Assert.DoesNotThrow(() => RunMarked(model, () => { }));
            Assert.That(entity.StaticData.Count, Is.EqualTo(1));
            Assert.That(staticNode.GetDynamicEntityValues()["Name"], Is.EqualTo("Original"));
            Assert.DoesNotThrow(() => entity.AddProperty("Allowed", typeof(string)));
        }

        [Test]
        public void StaticCollectionValuesRemainAliasedAcrossMigrationReads()
        {
            var model = new MarkedModel();
            Entity entity = model.Entities.New("StaticCollections")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey("Uid")
                .AddProperty("Tags", typeof(List<string>))
                .AddProperty("Labels", typeof(Dictionary<string, string>));
            var tags = new List<string> { "before" };
            var labels = new Dictionary<string, string> { ["key"] = "before" };
            DynamicEntity node = entity.Refactor.CreateNode(new { Uid = "one", Tags = tags, Labels = labels });
            RunMarked(model, () =>
            {
                Assert.That(node.TryGetMember("Tags", out object? value), Is.True);
                Assert.That(value, Is.SameAs(tags));
                Assert.That(node.GetDynamicEntityValues()["Labels"], Is.SameAs(labels));
                tags.Add("during migration");
                labels["key"] = "during migration";
            });
            Assert.That(((List<string>)node.GetDynamicEntityValues()["Tags"]!).Count, Is.EqualTo(2));
            Assert.That(((Dictionary<string, string>)node.GetDynamicEntityValues()["Labels"]!)["key"], Is.EqualTo("during migration"));
        }
    }
}
