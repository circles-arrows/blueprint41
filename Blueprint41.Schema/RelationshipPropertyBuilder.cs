using System;
using System.Diagnostics;

using Blueprint41.Core;

namespace Blueprint41
{
    /// <summary>
    /// Fluent API for a value property on a relationship, returned by <see cref="Relationship.AddProperty(string, Type)"/>.
    /// A value property holds data on the relationship itself: a scalar, an enumeration or a value collection such as <c>List&lt;string&gt;</c>.
    /// It offers the modifiers for the added property and passes all relationship modifiers through to the relationship.
    /// </summary>
    /// <remarks>
    /// See <see cref="EntityPropertyBuilder"/> for value properties on an entity and <see cref="RelationshipEndBuilder"/>
    /// for the lookup and collection properties that a relationship adds to its entities.
    /// </remarks>
    [DebuggerDisplay("RelationshipPropertyBuilder: {property.Parent.Name}.{property.Name}")]
    public sealed class RelationshipPropertyBuilder
    {
        internal RelationshipPropertyBuilder(RelationshipProperty property)
        {
            this.property = property;
        }
        private readonly RelationshipProperty property;

        /// <summary>
        /// The value property that was added to the relationship
        /// </summary>
        public static explicit operator RelationshipProperty(RelationshipPropertyBuilder builder) => builder.property;

        private Relationship Relationship => property.Parent;

        public static implicit operator Relationship(RelationshipPropertyBuilder builder) => builder.Relationship;

        #region Property Modifiers

        /// <summary>
        /// Indexes the added property for full text search
        /// </summary>
        public RelationshipPropertyBuilder SetFullTextProperty()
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
        public RelationshipPropertyBuilder WithStorageConversion(StorageConversion conversion)
        {
            property.SetStorageConversion(conversion);
            return this;
        }

        #endregion

        #region Relationship Modifiers

        /// <summary>
        /// Add time dependence support
        /// </summary>
        public Relationship AddTimeDependence() => Relationship.AddTimeDependence();

        /// <summary>
        /// Set the in-property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        /// <param name="nullable">Whether the property can be null</param>
        public RelationshipEndBuilder SetInProperty(string name, PropertyType type, bool nullable = true) => Relationship.SetInProperty(name, type, nullable);

        /// <summary>
        /// Set the out-property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        /// <param name="nullable">Whether the property can be null</param>
        public RelationshipEndBuilder SetOutProperty(string name, PropertyType type, bool nullable = true) => Relationship.SetOutProperty(name, type, nullable);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        public RelationshipPropertyBuilder AddProperty(string name, Type type) => Relationship.AddProperty(name, type);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="enumeration">The possible values the property can have</param>
        /// <param name="nullable">Whether the property can be null</param>
        /// <param name="indexType">The type of the index</param>
        public RelationshipPropertyBuilder AddProperty(string name, string[] enumeration, bool nullable = true, IndexType indexType = IndexType.None) => Relationship.AddProperty(name, enumeration, nullable, indexType);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="enumeration">The possible values the property can have</param>
        /// <param name="nullable">Whether the property can be null</param>
        /// <param name="indexType">The type of the index</param>
        public RelationshipPropertyBuilder AddProperty(string name, Enumeration enumeration, bool nullable = true, IndexType indexType = IndexType.None) => Relationship.AddProperty(name, enumeration, nullable, indexType);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        /// <param name="indexType">The type of the index</param>
        public RelationshipPropertyBuilder AddProperty(string name, Type type, IndexType indexType) => Relationship.AddProperty(name, type, indexType);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        /// <param name="nullable">Whether the property can be null</param>
        /// <param name="indexType">The type of the index</param>
        public RelationshipPropertyBuilder AddProperty(string name, Type type, bool nullable, IndexType indexType = IndexType.None) => Relationship.AddProperty(name, type, nullable, indexType);

        #endregion
    }
}
