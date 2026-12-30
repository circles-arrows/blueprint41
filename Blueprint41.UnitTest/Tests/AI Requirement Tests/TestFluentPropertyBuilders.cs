using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Core;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for the fluent schema API:
    /// - AddProperty, SetInProperty and SetOutProperty return a builder for the declared property. The builder's
    ///   property modifiers apply to that property and return the builder.
    /// - Every builder passes all host (entity or relationship) modifiers through, so a chain never has to be broken.
    ///   Host modifiers return the host; AddProperty/SetInProperty/SetOutProperty return a builder for the new property.
    /// - Property modifiers do not exist on the host with a property name parameter; they live on the property.
    /// - A property-specific storage conversion is set with WithStorageConversion on the value-property builders,
    ///   not with an AddProperty parameter. Relationship ends (lookups and collections) have no storage conversion.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestFluentPropertyBuilders
    {
        // Public methods on the host that return the host type, but are queries rather than modifiers.
        private static readonly string[] HostQueries = { nameof(Entity.InheritedUnidentifiedProperties) };

        private static readonly string[] PropertyModifierNames = { "SetKey", "SetNodeType", "SetRowVersionField", "SetFullTextProperty", "RemoveFullTextProperty" };

        [Test]
        public void EntityPropertyBuilderPassesAllEntityModifiersThrough()
        {
            AssertPassesHostModifiersThrough(typeof(Entity), typeof(EntityPropertyBuilder), typeof(Entity), typeof(EntityPropertyBuilder));
        }

        [Test]
        public void RelationshipBuildersPassAllRelationshipModifiersThrough()
        {
            Type[] fluentTypes = { typeof(Relationship), typeof(RelationshipEndBuilder), typeof(RelationshipPropertyBuilder) };
            AssertPassesHostModifiersThrough(typeof(Relationship), typeof(RelationshipEndBuilder), fluentTypes);
            AssertPassesHostModifiersThrough(typeof(Relationship), typeof(RelationshipPropertyBuilder), fluentTypes);
        }

        [Test]
        public void HostsDoNotOfferPropertyModifiersByName()
        {
            foreach (Type host in new[] { typeof(Entity), typeof(Relationship), typeof(IEntity) })
            {
                string[] byName = host.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => PropertyModifierNames.Contains(m.Name))
                    .Select(Signature)
                    .ToArray();
                Assert.That(byName, Is.Empty, $"{host.Name} should not offer property modifiers by property name.");
            }
        }

        [Test]
        public void EntityPropertyModifiersApplyToTheDeclaredProperty() => ExecuteModel(EntityPropertyModifiersScript);

        private static void EntityPropertyModifiersScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("FluentEntity")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("NodeType", typeof(string)).SetNodeType()
                .AddProperty("Modified", typeof(DateTime), false).SetRowVersionField()
                .AddProperty("Name", typeof(string)).SetFullTextProperty()
                .AddProperty("Other", typeof(string));

            Assert.That(entity.Properties.Where(p => p.IsKey).Select(p => p.Name), Is.EqualTo(new[] { "Uid" }));
            Assert.That(entity.Properties.Where(p => p.IsNodeType).Select(p => p.Name), Is.EqualTo(new[] { "NodeType" }));
            Assert.That(entity.Properties.Where(p => p.IsRowVersion).Select(p => p.Name), Is.EqualTo(new[] { "Modified" }));
            Assert.That(entity.FullTextIndexProperties.Select(p => p.Name), Is.EqualTo(new[] { "Name" }));
        }

        [Test]
        public void EntityPropertyBuilderReturnsTheExpectedChainTargets() => ExecuteModel(EntityPropertyBuilderChainScript);

        private static void EntityPropertyBuilderChainScript(DatastoreModel model)
        {
            EntityPropertyBuilder uid = model.Entities.New("FluentChain").AddProperty("Uid", typeof(string), false, IndexType.Unique);
            Entity entity = uid;

            Assert.That((EntityProperty)uid, Is.SameAs(entity.Properties["Uid"]));
            Assert.That(uid.SetKey(), Is.SameAs(uid));

            EntityPropertyBuilder name = uid.AddProperty("Name", typeof(string));
            Assert.That((EntityProperty)name, Is.SameAs(entity.Properties["Name"]));

            Assert.That(name.Summary("Summary"), Is.SameAs(entity));
            Assert.That(name.Example("Example"), Is.SameAs(entity));
            Assert.That(name.Abstract(false), Is.SameAs(entity));
            Assert.That(name.Virtual(false), Is.SameAs(entity));
            Assert.That(name.HasStaticData(false), Is.SameAs(entity));
            Assert.That(name.AddUnidentifiedProperties("Extra"), Is.SameAs(entity));
            Assert.That(name.RemoveUnidentifiedProperties(), Is.SameAs(entity));
        }

        [Test]
        public void RelationshipBuildersReturnTheExpectedChainTargets() => ExecuteModel(RelationshipBuilderChainScript);

        private static void RelationshipBuilderChainScript(DatastoreModel model)
        {
            Entity source = model.Entities.New("FluentSource");
            Entity target = model.Entities.New("FluentTarget");

            RelationshipEndBuilder inEnd = model.Relations.New(source, target, "FLUENT_RELATION").SetInProperty("Targets", PropertyType.Collection);
            Relationship relation = inEnd;
            Assert.That((EntityProperty)inEnd, Is.SameAs(relation.InProperty));

            RelationshipEndBuilder outEnd = inEnd.SetOutProperty("Sources", PropertyType.Collection);
            Assert.That((EntityProperty)outEnd, Is.SameAs(relation.OutProperty));

            RelationshipPropertyBuilder value = outEnd.AddProperty("Value", typeof(string));
            Assert.That((RelationshipProperty)value, Is.SameAs(relation.Properties["Value"]));
            Assert.That(value.SetFullTextProperty(), Is.SameAs(value));
            Assert.That(relation.FullTextIndexProperties.Select(p => p.Name), Is.EqualTo(new[] { "Value" }));

            RelationshipPropertyBuilder other = value.AddProperty("Other", typeof(string));
            Assert.That((RelationshipProperty)other, Is.SameAs(relation.Properties["Other"]));
            Assert.That((Relationship)other, Is.SameAs(relation));
            Assert.That(other.AddTimeDependence(), Is.SameAs(relation));
        }

        [Test]
        public void StorageConversionIsAFluentModifierOfValueProperties()
        {
            foreach (Type type in new[] { typeof(Entity), typeof(Relationship), typeof(EntityPropertyBuilder), typeof(RelationshipEndBuilder), typeof(RelationshipPropertyBuilder) })
            {
                string[] withConversion = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.Name == nameof(Entity.AddProperty) && m.GetParameters().Any(p => typeof(StorageConversion).IsAssignableFrom(p.ParameterType)))
                    .Select(Signature)
                    .ToArray();
                Assert.That(withConversion, Is.Empty, $"{type.Name}.AddProperty should not take a storage conversion.");
            }

            Assert.That(typeof(EntityPropertyBuilder).GetMethod(nameof(EntityPropertyBuilder.WithStorageConversion), new[] { typeof(StorageConversion) })?.ReturnType, Is.EqualTo(typeof(EntityPropertyBuilder)));
            Assert.That(typeof(RelationshipPropertyBuilder).GetMethod(nameof(RelationshipPropertyBuilder.WithStorageConversion), new[] { typeof(StorageConversion) })?.ReturnType, Is.EqualTo(typeof(RelationshipPropertyBuilder)));
            Assert.That(typeof(RelationshipEndBuilder).GetMethods().Select(m => m.Name), Has.No.Member(nameof(EntityPropertyBuilder.WithStorageConversion)));
        }

        [Test]
        public void WithStorageConversionAppliesToTheDeclaredProperty() => ExecuteModel(WithStorageConversionScript);

        private static void WithStorageConversionScript(DatastoreModel model)
        {
            EntityPropertyBuilder secret = model.Entities.New("FluentConverted")
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("Secret", typeof(string), false);
            Assert.That(secret.WithStorageConversion(new TestStorageConversion.PrefixStringStorageConversion()), Is.SameAs(secret));

            Entity entity = secret.AddProperty("Plain", typeof(string));
            AssertStoredWithPrefix(entity.Properties["Secret"], expected: true);
            AssertStoredWithPrefix(entity.Properties["Plain"], expected: false);
            AssertStoredWithPrefix(entity.Properties["Uid"], expected: false);

            RelationshipPropertyBuilder value = model.Relations.New(entity, entity, "FLUENT_CONVERTED")
                .SetOutProperty("Related", PropertyType.Collection)
                .AddProperty("Secret", typeof(string));
            Assert.That(value.WithStorageConversion(new TestStorageConversion.PrefixStringStorageConversion()), Is.SameAs(value));

            Relationship relation = value.AddProperty("Plain", typeof(string));
            AssertStoredWithPrefix(relation.Properties["Secret"], expected: true);
            AssertStoredWithPrefix(relation.Properties["Plain"], expected: false);
        }

        private static void AssertStoredWithPrefix(Property property, bool expected)
        {
            Assert.That(property.ConvertToStoredType("value"), Is.EqualTo(expected ? "stored:value" : "value"), $"{property.Parent.Name}.{property.Name}");
        }

        private static void ExecuteModel(Action<DatastoreModel> script)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)new MockModel()).Execute(false, script.Method);
        }

        private static void AssertPassesHostModifiersThrough(Type host, Type builder, params Type[] fluentTypes)
        {
            IEnumerable<MethodInfo> modifiers = host.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => !m.IsSpecialName && fluentTypes.Contains(m.ReturnType) && !HostQueries.Contains(m.Name));

            string[] missing = modifiers
                .Where(m => builder.GetMethod(m.Name, BindingFlags.Public | BindingFlags.Instance, null, m.GetParameters().Select(p => p.ParameterType).ToArray(), null)?.ReturnType != m.ReturnType)
                .Select(Signature)
                .ToArray();

            Assert.That(modifiers, Is.Not.Empty, $"Precondition: {host.Name} has fluent modifiers.");
            Assert.That(missing, Is.Empty, $"{builder.Name} should pass these {host.Name} modifiers through with the same signature and return type.");
        }

        private static string Signature(MethodInfo method) => $"{method.ReturnType.Name} {method.Name}({string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name))})";
    }
}
