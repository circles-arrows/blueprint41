using System;
using System.Diagnostics;

using Blueprint41.Core;

namespace Blueprint41
{
    /// <summary>
    /// Fluent API for a value property on an entity, returned by <see cref="Entity.AddProperty(string, Type, IndexType)"/>.
    /// A value property holds data on the node itself: a scalar, an enumeration or a value collection such as <c>List&lt;string&gt;</c>.
    /// It offers the modifiers for the added property and passes all entity modifiers through to the entity.
    /// </summary>
    /// <remarks>
    /// See <see cref="RelationshipPropertyBuilder"/> for value properties on a relationship and <see cref="RelationshipEndBuilder"/>
    /// for the lookup and collection properties that a relationship adds to its entities.
    /// </remarks>
    [DebuggerDisplay("EntityPropertyBuilder: {property.Parent.Name}.{property.Name}")]
    public sealed class EntityPropertyBuilder
    {
        internal EntityPropertyBuilder(EntityProperty property)
        {
            this.property = property;
        }
        private readonly EntityProperty property;

        /// <summary>
        /// The value property that was added to the entity
        /// </summary>
        public static explicit operator EntityProperty(EntityPropertyBuilder builder) => builder.property;

        private Entity Entity => property.Parent;

        public static implicit operator Entity(EntityPropertyBuilder builder) => builder.Entity;

        #region Property Modifiers

        /// <summary>
        /// Makes the added property the key of the entity
        /// </summary>
        public EntityPropertyBuilder SetKey()
        {
            property.SetKey();
            return this;
        }

        /// <summary>
        /// Makes the added property the node type property of the entity
        /// </summary>
        public EntityPropertyBuilder SetNodeType()
        {
            property.SetNodeType();
            return this;
        }

        /// <summary>
        /// Makes the added property the row version property of the entity
        /// </summary>
        /// <param name="hideSetter">Whether to hide the setter</param>
        public EntityPropertyBuilder SetRowVersionField(bool hideSetter = true)
        {
            property.SetRowVersionField(hideSetter);
            return this;
        }

        /// <summary>
        /// Indexes the added property for full text search
        /// </summary>
        public EntityPropertyBuilder SetFullTextProperty()
        {
            property.SetFullTextProperty();
            return this;
        }

        /// <summary>
        /// Sets the conversion that controls how the values of the added property are stored in the database.
        /// It overrides any model-wide conversion registered for the property type. Without it, the model-wide conversion is used,
        /// or the native representation if none is registered. To change the conversion of a property added in an earlier upgrade script,
        /// use <see cref="IRefactorProperty.RegisterStorageConversion(StorageConversion)"/>, which also migrates the stored values.
        /// </summary>
        /// <param name="conversion">The property-specific storage conversion</param>
        public EntityPropertyBuilder WithStorageConversion(StorageConversion conversion)
        {
            property.SetStorageConversion(conversion);
            return this;
        }

        #endregion

        #region Entity Modifiers

        /// <summary>
        /// Add a property to the entity
        /// </summary>
        /// <param name="name">The property name</param>
        /// <param name="type">The property type</param>
        /// <param name="indexType">The index type</param>
        public EntityPropertyBuilder AddProperty(string name, Type type, IndexType indexType = IndexType.None) => Entity.AddProperty(name, type, indexType);

        /// <summary>
        /// Add an enumeration property to the entity
        /// </summary>
        /// <param name="name">The property name</param>
        /// <param name="enumeration">The possible enumeration values the property can hold</param>
        /// <param name="nullable">Whether the property can be null, defaults to true</param>
        /// <param name="indexType">The index type, defaults to 'None'</param>
        public EntityPropertyBuilder AddProperty(string name, string[] enumeration, bool nullable = true, IndexType indexType = IndexType.None) => Entity.AddProperty(name, enumeration, nullable, indexType);

        /// <summary>
        /// Add an enumeration property to the entity
        /// </summary>
        /// <param name="name">The property name</param>
        /// <param name="enumeration">The possible enumeration values the property can hold</param>
        /// <param name="nullable">Whether the property can be null, defaults to true</param>
        /// <param name="indexType">The index type, defaults to 'None'</param>
        public EntityPropertyBuilder AddProperty(string name, Enumeration enumeration, bool nullable = true, IndexType indexType = IndexType.None) => Entity.AddProperty(name, enumeration, nullable, indexType);

        /// <summary>
        /// Add a property to the entity
        /// </summary>
        /// <param name="name">The property name</param>
        /// <param name="type">The property type</param>
        /// <param name="nullable">Whether the property can be null, defaults to true</param>
        /// <param name="indexType">The index type</param>
        public EntityPropertyBuilder AddProperty(string name, Type type, bool nullable, IndexType indexType = IndexType.None) => Entity.AddProperty(name, type, nullable, indexType);

        /// <summary>
        /// Add a Dictionary&lt;sting, object&gt; to the entity to support dynamic properties that are not part of the schema
        /// </summary>
        /// <param name="name">The property name used to access the Dictionary</param>
        public Entity AddUnidentifiedProperties(string name) => Entity.AddUnidentifiedProperties(name);

        /// <summary>
        /// Remove the support for UnidentifiedProperties (aka dynamic properties that are not part of the schema)
        /// </summary>
        public Entity RemoveUnidentifiedProperties() => Entity.RemoveUnidentifiedProperties();

        /// <summary>
        /// Marks if the entity is abstract. Abstract entities must be inherited
        /// </summary>
        /// <param name="isAbstract">Whether the entity is abstract</param>
        public Entity Abstract(bool isAbstract = true) => Entity.Abstract(isAbstract);

        /// <summary>
        /// Marks if the entity is virtual. Virtual entities will not save their name as a label in the data-store
        /// </summary>
        /// <param name="isVirtual">Whether the entity is virtual</param>
        public Entity Virtual(bool isVirtual = true) => Entity.Virtual(isVirtual);

        /// <summary>
        /// The description of the entity (not of the added property)
        /// </summary>
        /// <param name="summary">The summary</param>
        public Entity Summary(string summary) => Entity.Summary(summary);

        /// <summary>
        /// An optional example for the need of the entity (not of the added property)
        /// </summary>
        /// <param name="example">The example</param>
        public Entity Example(string example) => Entity.Example(example);

        /// <summary>
        /// Sets whether the entity will contain static data
        /// </summary>
        /// <param name="containsStaticData">Whether the entity will contain static data</param>
        public Entity HasStaticData(bool containsStaticData = true) => Entity.HasStaticData(containsStaticData);

        #endregion
    }
}
