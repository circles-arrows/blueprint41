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
        /// <param name="type">The type of the property</param>
        /// <param name="storageConversion">The property-specific storage conversion</param>
        public RelationshipPropertyBuilder AddProperty(string name, Type type, StorageConversion storageConversion) => Relationship.AddProperty(name, type, storageConversion);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="enumeration">The possible values the property can have</param>
        /// <param name="nullable">Whether the property can be null</param>
        /// <param name="indexType">The type of the index</param>
        /// <param name="storageConversion">The optional property-specific storage conversion</param>
        public RelationshipPropertyBuilder AddProperty(string name, string[] enumeration, bool nullable = true, IndexType indexType = IndexType.None, StorageConversion? storageConversion = null) => Relationship.AddProperty(name, enumeration, nullable, indexType, storageConversion);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="enumeration">The possible values the property can have</param>
        /// <param name="nullable">Whether the property can be null</param>
        /// <param name="indexType">The type of the index</param>
        /// <param name="storageConversion">The optional property-specific storage conversion</param>
        public RelationshipPropertyBuilder AddProperty(string name, Enumeration enumeration, bool nullable = true, IndexType indexType = IndexType.None, StorageConversion? storageConversion = null) => Relationship.AddProperty(name, enumeration, nullable, indexType, storageConversion);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        /// <param name="indexType">The type of the index</param>
        /// <param name="storageConversion">The optional property-specific storage conversion</param>
        public RelationshipPropertyBuilder AddProperty(string name, Type type, IndexType indexType, StorageConversion? storageConversion = null) => Relationship.AddProperty(name, type, indexType, storageConversion);

        /// <summary>
        /// Add a new property
        /// </summary>
        /// <param name="name">The name of the property</param>
        /// <param name="type">The type of the property</param>
        /// <param name="nullable">Whether the property can be null</param>
        /// <param name="indexType">The type of the index</param>
        /// <param name="storageConversion">The optional property-specific storage conversion</param>
        public RelationshipPropertyBuilder AddProperty(string name, Type type, bool nullable, IndexType indexType = IndexType.None, StorageConversion? storageConversion = null) => Relationship.AddProperty(name, type, nullable, indexType, storageConversion);

        #endregion
    }
}
