using System;
using System.Diagnostics;

using Blueprint41.Core;

namespace Blueprint41
{
    /// <summary>
    /// Fluent API for a relationship end, returned by <see cref="Relationship.SetInProperty(string, PropertyType, bool)"/> and
    /// <see cref="Relationship.SetOutProperty(string, PropertyType, bool)"/>. A relationship end is the lookup or collection property
    /// that the relationship adds to its in- or out-entity, for example <c>Person.ActedInMovies</c>. The property belongs to the entity,
    /// but can only be declared through the relationship. This builder is the place for modifiers of that end and passes all
    /// relationship modifiers through to the relationship.
    /// </summary>
    /// <remarks>
    /// See <see cref="EntityPropertyBuilder"/> and <see cref="RelationshipPropertyBuilder"/> for value properties on an entity or a relationship.
    /// </remarks>
    [DebuggerDisplay("RelationshipEndBuilder: {property.Parent.Name}.{property.Name}")]
    public sealed class RelationshipEndBuilder
    {
        internal RelationshipEndBuilder(EntityProperty property)
        {
            this.property = property;
        }
        private readonly EntityProperty property;

        /// <summary>
        /// The lookup or collection property that the relationship added to its in- or out-entity
        /// </summary>
        public static explicit operator EntityProperty(RelationshipEndBuilder builder) => builder.property;

        private Relationship Relationship => property.Relationship!;

        public static implicit operator Relationship(RelationshipEndBuilder builder) => builder.Relationship;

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
