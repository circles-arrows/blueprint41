using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using Blueprint41.Core;
using Blueprint41.Dynamic;
using Blueprint41.Events;
using Blueprint41.Refactoring;
using Blueprint41.Persistence;

namespace Blueprint41
{
    [DebuggerDisplay("{Parent.Name}.{Name}")]
    public abstract partial class Property : IRefactorProperty, IPropertyCondition
    {
        private protected Property(IEntity parent, PropertyType storage, string name, Entity entityType, bool nullable, IndexType indexType) : this()
        {
            Parent = parent;
            PropertyType = storage;
            Name = name;
            SystemReturnType = null;
            EntityReturnType = entityType;
            Nullable = nullable;
            IndexType = indexType;
            Reference = null;
            Guid = parent.Parent.GenerateGuid(string.Concat(parent.Guid, ".", name));
            Enumeration = null;
        }
        private protected Property(IEntity parent, PropertyType storage, string name, EntityProperty reference) : this()
        {
            Parent = parent;
            PropertyType = storage;
            Name = name;
            SystemReturnType = null;
            EntityReturnType = null;
            Nullable = true;
            IndexType = IndexType.None;
            Reference = reference;
            Guid = parent.Parent.GenerateGuid(string.Concat(parent.Guid, ".", name));
            Enumeration = null;
        }
        private protected Property(IEntity parent, PropertyType storage, string name, Type systemType, bool nullable, IndexType indexType, string[]? enumeration = null) : this()
        {
            Parent = parent;
            PropertyType = storage;
            Name = name;
            SystemReturnType = systemType;
            EntityReturnType = null;
            Nullable = nullable;
            IndexType = indexType;
            Reference = null; 
            Guid = parent.Parent.GenerateGuid(string.Concat(parent.Guid, ".", name));
            Enumeration = (enumeration is null || enumeration.Length == 0) ? null : new Enumeration(this, enumeration);
        }
        private protected Property(IEntity parent, PropertyType storage, string name, Type systemType, bool nullable, IndexType indexType, Enumeration enumeration) : this()
        {
            Parent = parent;
            PropertyType = storage;
            Name = name;
            SystemReturnType = systemType;
            EntityReturnType = null;
            Nullable = nullable;
            IndexType = indexType;
            Reference = null;
            Guid = parent.Parent.GenerateGuid(string.Concat(parent.Guid, ".", name));
            Enumeration = enumeration;
            Enumeration.PropertyReference = this;
        }
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        private Property()
        {
            innerReturnType = new RuntimeRegistered<string>(delegate(EntityFlavor flavor)
            {
                StringBuilder sb = new StringBuilder();

                if (PropertyType == PropertyType.Collection || PropertyType == PropertyType.Lookup)
                {
                    if (Relationship?.IsTimeDependent ?? false)
                        sb.Append(flavor == EntityFlavor.Blocking ? "EntityTimeCollection<" : "EntityTimeCollectionAsync<");
                    else
                        sb.Append(flavor == EntityFlavor.Blocking ? "EntityCollection<" : "EntityCollectionAsync<");
                }

                if (UsesEnumTextList)
                    sb.Append($"InnerEnumList<{SystemReturnType!.GetGenericArguments()[0].ToCSharp()}>");
                else if (SystemReturnType is not null && SystemReturnType.IsEnum && UsesEnumText)
                    sb.Append("string");
                else if (SystemReturnType is not null)
                    sb.Append(SystemReturnType.ToCSharp() + (this.Nullable && this.SystemReturnType.IsValueType ? "?" : ""));
                else if (EntityReturnType is not null)
                    sb.Append(EntityReturnType.ClassName);
                else
                    sb.Append(Reference!.InnerReturnType);

                if (PropertyType == PropertyType.Collection || PropertyType == PropertyType.Lookup)
                    sb.Append(">");

                return sb.ToString();
            });
            outerReturnType = new RuntimeRegistered<string>(delegate (EntityFlavor flavor)
            {
                StringBuilder sb = new StringBuilder();

                if (PropertyType == PropertyType.Collection)
                {
                    if (Relationship?.IsTimeDependent ?? false)
                        sb.Append(flavor == EntityFlavor.Blocking ? "EntityTimeCollection<" : "EntityTimeCollectionAsync<");
                    else
                        sb.Append(flavor == EntityFlavor.Blocking ? "EntityCollection<" : "EntityCollectionAsync<");
                }

                if (SystemReturnType == typeof(string) && EnumValues is not null)
                    sb.Append($"{this.Parent!.Name}.{this.Name}Enum" + (this.Nullable ? "?" : ""));
                else if (SystemReturnType is not null)
                    sb.Append(SystemReturnType.ToCSharp() + (this.Nullable && this.SystemReturnType.IsValueType ? "?" : ""));
                else if (EntityReturnType is not null)
                    sb.Append(EntityReturnType.ClassName);
                else
                    sb.Append(Reference!.OuterReturnType);

                if (PropertyType == PropertyType.Collection)
                    sb.Append(">");

                return sb.ToString();
            });
            outerReturnTypeReadOnly = new RuntimeRegistered<string>(delegate (EntityFlavor flavor)
            {
                StringBuilder sb = new StringBuilder();

                if (PropertyType == PropertyType.Collection)
                {
                    if (PropertyType == PropertyType.Collection)
                    {
                        sb.Append("IEnumerable<");
                    }
                }

                if (SystemReturnType == typeof(string) && EnumValues is not null)
                    sb.Append($"{this.Parent!.Name}.{this.Name}Enum" + (this.Nullable ? "?" : ""));
                else if (SystemReturnType is not null)
                    sb.Append(SystemReturnType.ToCSharp() + (this.Nullable && this.SystemReturnType.IsValueType ? "?" : ""));
                else if (EntityReturnType is not null)
                    sb.Append(EntityReturnType.ClassName);
                else
                    sb.Append(Reference!.OuterReturnType);

                if (PropertyType == PropertyType.Collection)
                    sb.Append(">");

                return sb.ToString();
            });
        }
#pragma warning restore CS8618

        #region Properties

        /// <summary>
        /// The parent entity or relationship
        /// </summary>
        public IEntity Parent { get; protected internal set; }

        /// <summary>
        /// The type of the property
        /// </summary>
        public PropertyType PropertyType { get; protected internal set; }

        /// <summary>
        /// The name of the property
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// If this is an enumeration property, the values the property can hold
        /// </summary>
        public IReadOnlyList<EnumerationValue>? EnumValues
        {
            get
            {
                if (Enumeration is null || Enumeration.Values.Count == 0)
                    return null;

                return Enumeration.Values;
            }
        }

        /// <summary>
        /// The enumeration this property is constrained by
        /// </summary>
        public Enumeration? Enumeration { get; private set; }

        /// <summary>
        /// The return type of the property (without nullability)
        /// </summary>
        public Type? SystemReturnType { get; private set; }

        /// <summary>
        /// The return type of the property (with nullability)
        /// </summary>
        public Type? SystemReturnTypeWithNullability
        {
            get
            {
                if (SystemReturnType is null)
                    return null;

                if (!Nullable)
                    return SystemReturnType;

                if (!SystemReturnType.IsValueType)
                    return SystemReturnType;

                return typeof(Nullable<>).MakeGenericType(SystemReturnType);  //Caching this type?...
            }
        }

        /// <summary>
        /// If the property represents a relationship, entity return type of the property
        /// </summary>
        public Entity? EntityReturnType { get; private set; }

        /// <summary>
        /// Whether the property is nullable
        /// </summary>
        public bool Nullable { get; protected internal set; }

        /// <summary>
        /// The index type of the property
        /// </summary>
        public IndexType IndexType { get; internal set; }

        /// <summary>
        /// Whether the property is the primary key
        /// </summary>
        public bool IsKey { get; internal set; }

        /// <summary>
        /// Whether the property will return the concrete type of the node
        /// </summary>
        public bool IsNodeType { get; internal set; }

        /// <summary>
        /// Whether the property is used as the row version for optimistic locking
        /// </summary>
        public bool IsRowVersion { get; internal set; }
        internal bool HideSetter { get; set; }
        internal StorageConversion? ExplicitStorageConversion { get; private set; }

        /// <summary>
        /// Indexes this property for full text search
        /// </summary>
        public abstract void SetFullTextProperty();

        /// <summary>
        /// Removes this property from the full text search index
        /// </summary>
        public abstract void RemoveFullTextProperty();

        public Property? Reference { get; private set; }

        /// <summary>
        /// A unique identifier for the property
        /// </summary>
        public Guid Guid { get; private set; }

        private readonly RuntimeRegistered<string> innerReturnType;
        public string InnerReturnType => innerReturnType.Blocking;
        public string InnerReturnTypeAsync => innerReturnType.Async;

        private readonly RuntimeRegistered<string> outerReturnType;
        public string OuterReturnType => outerReturnType.Blocking;
        public string OuterReturnTypeAsync => outerReturnType.Async;

        private readonly RuntimeRegistered<string> outerReturnTypeReadOnly;
        public string OuterReturnTypeReadOnly => outerReturnTypeReadOnly.Blocking;
        public string OuterReturnTypeReadOnlyAsync => outerReturnTypeReadOnly.Async;

        public Relationship? Relationship { get; internal set; } = null;
        public DirectionEnum Direction { get; internal set; } = DirectionEnum.None;

        public Entity? ForeignEntity
        {
            get
            {
                if (Relationship is null)
                    return null;

                switch (Direction)
                {
                    case DirectionEnum.In:
                        return Relationship.OutEntity;
                    case DirectionEnum.Out:
                        return Relationship.InEntity;
                    default:
                        return null;
                }
            }
        }
        public EntityProperty? ForeignProperty
        {
            get
            {
                if (Relationship is null)
                    return null;

                switch (Direction)
                {
                    case DirectionEnum.In:
                        return Relationship.OutProperty;
                    case DirectionEnum.Out:
                        return Relationship.InProperty;
                    default:
                        return null;
                }
            }
        }

        private Tuple<StorageConversion?>? cachedStorageConversion;

        private StorageConversion? ResolveStorageConversion()
        {
            DatastoreModel model = Parent.Parent;
            if (!model.IsExecuting && model.HasExecuted && !model.IsRunningUpgradeScript)
            {
                Tuple<StorageConversion?>? cached = Volatile.Read(ref cachedStorageConversion);
                if (cached is not null)
                    return cached.Item1;

                var resolved = Tuple.Create(model.PersistenceProvider.GetStorageConversion(this));
                return (Interlocked.CompareExchange(ref cachedStorageConversion, resolved, null) ?? resolved).Item1;
            }

            return model.PersistenceProvider.GetStorageConversion(this);
        }

        /// <summary>Returns the effective storage type for this property, or null if unsupported.</summary>
        public Type? GetStoredType()
        {
            Type modelType = SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{Name}' has no CLR type.");
            if (PersistenceProvider.IsFrameworkTimestamp(this))
                return Nullable ? typeof(long?) : typeof(long);

            StorageConversion? conversion = ResolveStorageConversion();
            if (conversion is null)
                return Parent.Parent.PersistenceProvider.GetStoredType(modelType);

            Type storageType = conversion.StorageType;
            if (Nullable && SystemReturnType!.IsValueType && storageType.IsValueType)
                return typeof(Nullable<>).MakeGenericType(storageType);
            return storageType;
        }

        /// <summary>Converts a model value to this property's storage representation.</summary>
        public object? ConvertToStoredType(object? value)
        {
            try
            {
                if (PersistenceProvider.IsFrameworkTimestamp(this))
                    return value is null ? null : Conversion<DateTime, long>.Convert((DateTime)value);
                StorageConversion? policy = ResolveStorageConversion();
                if (policy is not null)
                    return policy.ToStorageObject(value);
                return Parent.Parent.PersistenceProvider.ConvertToStoredType(SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{Name}' has no CLR type."), value);
            }
            catch (Exception error)
            {
                throw ConversionFailure("to its stored representation", value, error);
            }
        }

        /// <summary>Converts a stored value to this property's model representation.</summary>
        public object? ConvertFromStoredType(object? value)
        {
            try
            {
                if (PersistenceProvider.IsFrameworkTimestamp(this))
                    return value is null ? null : Conversion<long, DateTime>.Convert((long)value);
                StorageConversion? policy = ResolveStorageConversion();
                if (policy is not null)
                    return policy.FromStorageObject(value);
                return Parent.Parent.PersistenceProvider.ConvertFromStoredType(SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{Name}' has no CLR type."), value);
            }
            catch (Exception error)
            {
                throw ConversionFailure("to its model representation", value, error);
            }
        }

        internal PersistenceException ConversionFailure(string direction, object? value, Exception error)
        {
            string description;
            Exception? formattingError = null;
            try
            {
                description = value?.ToString() ?? "<null>";
            }
            catch (Exception exception)
            {
                description = "<value could not be formatted>";
                formattingError = exception;
            }

            var failure = new PersistenceException($"Cannot convert {Parent.Name}.{Name} ({value?.GetType().FullName ?? "null"}) value '{description}' {direction}.", error);
            if (value is not null)
                failure.Data["Value"] = value;
            if (formattingError is not null)
                failure.Data["ValueFormattingException"] = formattingError;
            return failure;
        }

        /// <summary>Round-trips an assigned value when the effective conversion opts in to normalization.</summary>
        internal T NormalizeOnAssignment<T>(T value)
        {
            if (!PersistenceProvider.IsFrameworkTimestamp(this) && !(ResolveStorageConversion()?.NormalizeOnAssignment ?? false))
                return value;
            return (T)ConvertFromStoredType(ConvertToStoredType(value))!;
        }

        /// <summary>
        /// How this attribute property's value is stored. With a storage conversion, a conversion that stores a <c>List</c> makes it <see cref="PropertyValueKind.List"/>
        /// and one that stores byte[] makes it <see cref="PropertyValueKind.Blob"/>. Otherwise it is <see cref="PropertyValueKind.Scalar"/> when the conversion
        /// is both <see cref="StorageConversion.IsImmutable"/> and <see cref="StorageConversion.IsDeterministic"/>, and <see cref="PropertyValueKind.Blob"/> when it isn't.
        /// Without one, a <c>List</c> is <see cref="PropertyValueKind.List"/>, a string or value type (including enums) is <see cref="PropertyValueKind.Scalar"/>,
        /// and anything else (dictionaries, byte arrays, compressed strings) is <see cref="PropertyValueKind.Blob"/>.
        /// </summary>
        public PropertyValueKind ValueKind
        {
            get
            {
                if (PropertyType != PropertyType.Attribute || SystemReturnType is null)
                    throw new InvalidOperationException($"Property '{Parent.Name}.{Name}' is not an attribute property with a CLR type.");
                if (PersistenceProvider.IsFrameworkTimestamp(this))
                    return PropertyValueKind.Scalar;

                StorageConversion? conversion = ResolveStorageConversion();
                if (conversion is not null)
                {
                    Type storageType = conversion.StorageType;
                    if (storageType.IsGenericType && storageType.GetGenericTypeDefinition() == typeof(List<>))
                        return PropertyValueKind.List;
                    if (storageType == typeof(byte[]))
                        return PropertyValueKind.Blob;
                    return conversion.IsImmutable && conversion.IsDeterministic ? PropertyValueKind.Scalar : PropertyValueKind.Blob;
                }

                Type type = System.Nullable.GetUnderlyingType(SystemReturnType) ?? SystemReturnType;
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                    return PropertyValueKind.List;
                if (type == typeof(string) || type.IsValueType)
                    return PropertyValueKind.Scalar;
                return PropertyValueKind.Blob;
            }
        }

        /// <summary>
        /// Whether the property stores enum text without a storage conversion: a registered enumeration, or an enum type.
        /// Generated code then keeps the text as read and maps it to the enum only when the property is read or assigned.
        /// </summary>
        public bool UsesEnumText
        {
            get
            {
                if (PropertyType != PropertyType.Attribute || SystemReturnType is null)
                    return false;
                bool isEnum = SystemReturnType == typeof(string) ? EnumValues is not null : Conversion.IsTextEnum(SystemReturnType);
                return isEnum && !PersistenceProvider.IsFrameworkTimestamp(this) && ResolveStorageConversion() is null;
            }
        }

        /// <summary>
        /// Whether the property is a <c>List</c> of an enum type whose items are stored as text without a storage conversion.
        /// Generated code then keeps the text in an <c>InnerEnumList</c> and maps it to the enum only when the property is read or assigned.
        /// </summary>
        public bool UsesEnumTextList
        {
            get
            {
                if (PropertyType != PropertyType.Attribute || SystemReturnType is null || !SystemReturnType.IsGenericType ||
                    SystemReturnType.GetGenericTypeDefinition() != typeof(List<>) || ResolveStorageConversion() is not null)
                    return false;
                Type elementType = SystemReturnType.GetGenericArguments()[0];
                return elementType.IsEnum && Conversion.IsTextEnum(elementType) && !Parent.Parent.PersistenceProvider.HasRegisteredStorageConversion(elementType);
            }
        }

        /// <summary>Keeps a stored value as text without validating it, so loading never fails on an unknown enum value.</summary>
        public string? ReadStoredEnumText(object? stored)
        {
            return stored is null or string ? (string?)stored : System.Convert.ToString(stored, CultureInfo.InvariantCulture);
        }

        /// <summary>Maps stored enum text to <typeparamref name="TEnum"/>; throws a <see cref="PersistenceException"/> when the text is not a value or alias.</summary>
        public TEnum? ParseEnum<TEnum>(string? text)
            where TEnum : struct, Enum
        {
            if (text is null)
                return null;
            if (Conversion.TryParseEnumText(typeof(TEnum), text, out object? value))
                return (TEnum)value!;

            var failure = new PersistenceException($"Cannot read {Parent.Name}.{Name} value '{text}': it is not a value or alias of enum '{typeof(TEnum).FullName}'.");
            failure.Data["Value"] = text;
            throw failure;
        }

        /// <summary>Maps <paramref name="value"/> to the text that is stored; throws an <see cref="ArgumentException"/> for an undefined member.</summary>
        public string? FormatEnum<TEnum>(TEnum? value)
            where TEnum : struct, Enum
        {
            return value.HasValue ? Conversion.GetEnumText(typeof(TEnum), value.Value) : null;
        }

        /// <summary>
        /// Checks that a default value that a refactor action writes is a value of the property's enumeration or enum type, so no invalid value reaches the database.
        /// Enum text (a value or alias) is returned as the enum member. Values of other properties are returned unchanged.
        /// </summary>
        internal object? ValidateDefaultValue(object? value)
        {
            if (value is null || PropertyType != PropertyType.Attribute || SystemReturnType is null)
                return value;

            if (SystemReturnType == typeof(string))
            {
                if (EnumValues is null || (value is string name && EnumValues.Any(item => item.Name == name)))
                    return value;
                throw new ArgumentException($"The default value '{value}' of property '{Parent.Name}.{Name}' is not a value of its enumeration.", nameof(value));
            }

            Type enumType = System.Nullable.GetUnderlyingType(SystemReturnType) ?? SystemReturnType;
            if (!enumType.IsEnum)
                return value;
            if (value is string text)
            {
                if (Conversion.IsTextEnum(enumType) && Conversion.TryParseEnumText(enumType, text, out object? member))
                    return member;
            }
            else if (value.GetType() == enumType && (enumType.IsDefined(typeof(FlagsAttribute), false) || Enum.IsDefined(enumType, value)))
            {
                return value;
            }
            throw new ArgumentException($"The default value '{value}' of property '{Parent.Name}.{Name}' is not a member, value or alias of enum '{enumType.FullName}'.", nameof(value));
        }

        /// <summary>Moves a mandatory default that names a removed enumeration value to its replacement.</summary>
        internal void ReplaceRemovedEnumerationDefault(string name, string? replacement)
        {
            if (m_MandatoryDefaultValue is string text && text == name)
                m_MandatoryDefaultValue = replacement;
        }

        internal void SetParentEntity(Entity parent)
        {
            Parent = parent;
        }
        internal void SetStorageConversion(StorageConversion conversion)
        {
            Parent.Parent.EnsureSchemaMigration(allowBatchedOperation: true);
            if (conversion is null)
                throw new ArgumentNullException(nameof(conversion));
            Parent.Parent.PersistenceProvider.ValidatePropertyStorageConversion(this, conversion);
            ExplicitStorageConversion = conversion;
            ReindexTransactionKey();
        }
        internal void ReindexTransactionKey()
        {
            if (IsKey && Parent.Parent.IsRunningUpgradeScript && TransactionBase.Current is TransactionBase transaction && ReferenceEquals(transaction.Model, Parent.Parent))
                transaction.ReindexKey(this);
        }
        internal void SetReturnTypeEntity(Entity returnType)
        {
            EntityReturnType = returnType;
        }

        internal void ConvertToAdhocEnum()
        {
            if (Enumeration is null)
                return;

            if (Enumeration.Values.Count == 0)
                Enumeration = null;
            else
                Enumeration = new Enumeration(this, Enumeration.Values.Select(item => item.Name));
        }

        private object? m_MandatoryDefaultValue;

        public object? MandatoryDefaultValue
        {
            get
            {
                if (!Nullable)
                    return m_MandatoryDefaultValue;

                return null;
            }
            set
            {
                Parent.Parent.EnsureSchemaMigration();
                m_MandatoryDefaultValue = value;
            }
        }

        #endregion

        #region Refactor Actions

        /// <summary>
        /// Removes the property from the data model, but leaves the current data in the database.
        /// (Use Refactor.Deprecate() if you also want the data to be deleted)
        /// </summary>
        void IRefactorProperty.Remove()
        {
            Parent.Parent.EnsureSchemaMigration();

            if (!Parent.Properties.Any(item => item.Name == Name))
                throw new NotSupportedException($"Property to remove with name '{Name}' does not exist.");
            
            // No changes in DB needed for this action!!!
            Parent.Properties.Remove(Name);
        }

        /// <summary>
        /// Renames the property
        /// </summary>
        /// <param name="newName">The new name</param>
        void IRefactorProperty.Rename(string newName)
        {
            if (string.IsNullOrEmpty(newName))
                throw new ArgumentNullException(nameof(newName));

            List<string> propertyNames = Parent.GetBaseTypesAndSelf().SelectMany(item => item.Properties.Select(p => p.Name)).ToList();
            if (propertyNames.Any(item => item == newName))
                throw new InvalidOperationException($"There is an existing property with name '{newName}'.");


            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType == PropertyType.Attribute)
            {
                RemoveIndexesAndContraints();

                foreach (var entity in Parent.GetConcreteClasses())
                {
                    Parent.Parent.PersistenceProvider.Templates.RenameProperty(template =>
                    {
                        template.Caller = entity; // ConcreteParent
                        template.From = this;
                        template.To = newName;
                    }).RunBatched();
                }
            }

            string oldName = Name;

            Parent.Properties.Remove(oldName);
            Parent.Properties.Add(newName, this);
            Name = newName;

            // StaticData
            Parent.DynamicEntityPropertyRenamed(oldName, this);
        }

        private void RemoveIndexesAndContraints()
        {
            Parent.Parent.EnsureSchemaMigration();
            if (!Parent.Parent.Parser.ShouldExecute)
                return;

            Parent.Parent.GetSchemaInfo().RemoveIndexesAndContraints(this);
        }

        /// <summary>
        /// Merges two properties according to the chosen algorithm
        /// </summary>
        /// <param name="target">The target property</param>
        /// <param name="mergeAlgorithm">The merge algorithm</param>
        void IRefactorProperty.Merge(Property target, MergeAlgorithm mergeAlgorithm)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType != PropertyType.Attribute)
                throw new NotImplementedException();
            if (Parent.Parent.PersistenceProvider.HasIncompatibleStorageConversions(this, target))
                throw new NotSupportedException("Properties with different storage conversions cannot be merged without migrating their stored values.");

            if (!Parent.IsSelfOrSubclassOf(target.Parent))
                throw new ArgumentException(string.Format("Target entity {0} is not a base type of {1}", target.Parent.Name, Parent.Name), "baseType");

            if (PropertyType != target.PropertyType)
                throw new NotSupportedException("Merging is not supported for properties that have a different StorageModel.");

            Parent.Properties.Remove(Name); // remove this property

            MergeProperty(target, mergeAlgorithm);

            //switch (target.StorageModel)
            //{
            //    case StorageModel.Lookup:
            //    case StorageModel.Collection:
            //        string format = string.Format("MATCH (in:{0})-[rel:{1}]-(out:{2}) MERGE (in)-[:LANGUAGE_FOR]->(out) DELETE rel",
            //            this.Relationship.InEntity.Label.Name,
            //            this.Relationship.Name,
            //            this.Relationship.OutEntity.Label.Name,

            //            )
            //        break;
            //    case StorageModel.Attribute:
            //        break;
            //    case StorageModel.Blob:
            //        throw new NotImplementedException();
            //    case StorageModel.Cloned:
            //        throw new NotImplementedException();
            //    default:
            //        throw new NotImplementedException();
            //}

            // StaticData
            Parent.DynamicEntityPropertyRenamed(Name, target, mergeAlgorithm);
        }

        protected internal void Reroute(string pattern, string newPropertyName, string newRelationshipName, string newNeo4jRelationshipType, bool strict)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (Relationship is null || EntityReturnType is null)
                throw new NotSupportedException("This operation can only be done on an relationship property");

            if (string.IsNullOrWhiteSpace(pattern))
                throw new FormatException("The pattern cannot be empty.");

            string oldname = Name;

            NodePattern decoded = new NodePattern(Parent.Parent, pattern);
            decoded.Validate(EntityReturnType, strict);

            Entity original = (Entity)Parent;
            Entity? target = decoded.GetToEntity();

            string left = (Direction == DirectionEnum.Out) ? "<-" : "-";
            string right = (Direction == DirectionEnum.In) ? "->" : "-";
            string cypher = $"MATCH (anchor:{original.Label.Name}){left}[{Relationship.Neo4JRelationshipType}]{right}{decoded.Compile()} MERGE (anchor){left}[:{newNeo4jRelationshipType}]{right}(to)";

            Parent.Parent.Parser.Execute(cypher, null);

            Entity? inEntity = Relationship.InEntity;
            Property? inProperty = Relationship.InProperty;
            Entity? outEntity = Relationship.OutEntity;
            Property? outProperty = Relationship.OutProperty;
            switch (Direction)
            {
                case DirectionEnum.In:
                    outEntity = target;
                    break;
                case DirectionEnum.Out:
                    inEntity = target;
                    break;
            }

            Relationship.Refactor.Deprecate();

            this.Name = newPropertyName;

            Relationship rel = Parent.Parent.Relations.New(inEntity, outEntity, newRelationshipName, newNeo4jRelationshipType ?? newRelationshipName);
            if (inProperty is not null)
                rel.SetInProperty(inProperty.Name, inProperty.PropertyType, inProperty.Nullable);
            if (outProperty is not null)
                rel.SetOutProperty(outProperty.Name, outProperty.PropertyType, outProperty.Nullable);

            // StaticData
            Property? targetProperty = null;
            switch (Direction)
            {
                case DirectionEnum.In:
                    targetProperty = rel.OutProperty;
                    break;
                case DirectionEnum.Out:
                    targetProperty = rel.InProperty;
                    break;
            }
            original.DynamicEntityPropertyRerouted(oldname, target, targetProperty!);
        }

        ///// <summary>
        /////
        ///// </summary>
        ///// <param name="baseProperty"></param>
        ///// <param name="mergeAlgorithm">(source, target) => source ?? target</param>
        //void IRefactorProperty.Merge(Property target, Func<object, object, object> mergeAlgorithm)
        //{
        //    if (PropertyType != PropertyType.Attribute)
        //        throw new NotImplementedException();

        //    throw new NotSupportedException();

        //    //// StaticData
        //    //Parent.DynamicEntityPropertyRenamed(Name, target, mergeAlgorithm);
        //}

        private void MergeProperty(Property target, MergeAlgorithm mergeAlgorithm)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType != PropertyType.Attribute)
                throw new NotImplementedException();

            if (mergeAlgorithm == MergeAlgorithm.ThrowOnConflict)
            {
                foreach (var entity in Parent.GetConcreteClasses())
                {
                    long conflicts = Parent.Parent.PersistenceProvider.Templates.MergeProperty(template =>
                    {
                        template.From = this;
                        template.To = target;
                        template.Caller = entity; // ConcreteParent
                        template.MergeAlgorithm = mergeAlgorithm;
                    }).Run();

                    if (conflicts > 0)
                        throw new InvalidOperationException($"MergeProperty detected {conflicts} conflicts.");
                }
                mergeAlgorithm = MergeAlgorithm.NotApplicable;
            }

            foreach (var entity in Parent.GetConcreteClasses())
            {
                Parent.Parent.PersistenceProvider.Templates.MergeProperty(template =>
                {
                    template.From = this;
                    template.To = target;
                    template.Caller = entity; // ConcreteParent
                    template.MergeAlgorithm = mergeAlgorithm;
                }).RunBatched();
            }
        }

        void IRefactorProperty.RegisterStorageConversion(StorageConversion conversion)
        {
            Parent.Parent.EnsureSchemaMigration(allowBatchedOperation: true);
            if (!Parent.Parent.IsRunningUpgradeScript)
                throw new InvalidOperationException("Property storage conversions can only be registered inside an upgrade script.");

            Parent.Parent.PersistenceProvider.ValidatePropertyStorageConversion(this, conversion);
            if (Parent.Parent.WasPropertyAddedInCurrentUpgradeScript(this))
            {
                SetStorageConversion(conversion);
                return;
            }

            StorageConversion? oldConversion = ExplicitStorageConversion ?? Parent.Parent.PersistenceProvider.GetStorageConversion(this);
            Parent.Parent.PersistenceProvider.MigratePropertyStorageConversion(this, oldConversion, conversion);
            SetStorageConversion(conversion);
        }

        void IRefactorProperty.RemoveStorageConversion()
        {
            Parent.Parent.EnsureSchemaMigration(allowBatchedOperation: true);
            if (!Parent.Parent.IsRunningUpgradeScript)
                throw new InvalidOperationException("Property storage conversions can only be removed inside an upgrade script.");
            if (ExplicitStorageConversion is null)
                throw new InvalidOperationException($"Property '{Parent.Name}.{Name}' does not have a property-specific storage conversion.");

            StorageConversion oldConversion = ExplicitStorageConversion;
            StorageConversion? modelConversion = Parent.Parent.PersistenceProvider.GetModelStorageConversion(SystemReturnType);
            if (modelConversion is null && !Parent.Parent.PersistenceProvider.HasDefaultStorage(SystemReturnType))
                throw new NotSupportedException($"Removing the property-specific conversion from '{Parent.Name}.{Name}' would leave an unsupported CLR type without an explicit storage conversion.");

            Parent.Parent.PersistenceProvider.MigratePropertyStorageConversion(this, oldConversion, modelConversion);
            ExplicitStorageConversion = null;
            ReindexTransactionKey();
        }

        void IRefactorProperty.Convert(Type target) => ConvertTo(target, null);

        void IRefactorProperty.Convert(Type target, StorageConversion targetStorageConversion) =>
            ConvertTo(target, targetStorageConversion ?? throw new ArgumentNullException(nameof(targetStorageConversion)));

        void IRefactorProperty.Convert<TFrom, TTo>(Func<TFrom, TTo> customConversionLogic) => ConvertTo(null, customConversionLogic);

        void IRefactorProperty.Convert<TFrom, TTo>(StorageConversion targetStorageConversion, Func<TFrom, TTo> customConversionLogic) =>
            ConvertTo(targetStorageConversion ?? throw new ArgumentNullException(nameof(targetStorageConversion)), customConversionLogic);

        private void ConvertTo(Type? target, StorageConversion? targetStorageConversion)
        {
            if (target is null)
                throw new ArgumentNullException(nameof(target));
            Type from = EnsureTypeCanBeConverted();
            if (from == target)
                throw new NotSupportedException(targetStorageConversion is null
                    ? "The property is already of this type."
                    : "The property is already of this type; use RegisterStorageConversion to change only its storage conversion.");

            Conversion conversion = Conversion.GetConverter(from, target)
                ?? throw new NotSupportedException($"A refactor conversion from '{from.Name}' to '{target.Name}' is not supported.");
            ApplyTypeConversion(target, targetStorageConversion, conversion.Convert, conversion.GetReplayIdentity);
        }

        private void ConvertTo<TFrom, TTo>(StorageConversion? targetStorageConversion, Func<TFrom, TTo> customConversionLogic)
        {
            if (customConversionLogic is null)
                throw new ArgumentNullException(nameof(customConversionLogic));
            Type from = EnsureTypeCanBeConverted();
            if ((System.Nullable.GetUnderlyingType(typeof(TFrom)) ?? typeof(TFrom)) != from)
                throw new ArgumentException($"The conversion logic expects '{typeof(TFrom)}', but property '{Parent.Name}.{Name}' is of type '{from}'.", nameof(customConversionLogic));

            // The delegate's method identifies the custom logic, so an interrupted batched conversion only resumes with the same build.
            MethodInfo method = customConversionLogic.Method;
            ApplyTypeConversion(System.Nullable.GetUnderlyingType(typeof(TTo)) ?? typeof(TTo), targetStorageConversion, value => customConversionLogic((TFrom)value),
                () => string.Join(":", "custom", Conversion.GetStableTypeName(typeof(TFrom)) + "->" + Conversion.GetStableTypeName(typeof(TTo)),
                    method.Module.ModuleVersionId.ToString("N"), method.MetadataToken.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        private Type EnsureTypeCanBeConverted()
        {
            Parent.Parent.EnsureSchemaMigration(allowBatchedOperation: true);

            if (PropertyType != PropertyType.Attribute || SystemReturnType is null)
                throw new NotSupportedException("Only primitive properties can have their return type converted.");
            if (PersistenceProvider.IsFrameworkTimestamp(this))
                throw new NotSupportedException("Framework timestamp properties cannot be converted to another CLR type.");

            return SystemReturnType;
        }

        /// <summary>
        /// Converts the stored values and static data of the property to <paramref name="target"/>: decode with the current storage conversion,
        /// apply <paramref name="convert"/>, and encode with the target storage conversion, which becomes the property's conversion.
        /// <paramref name="replayIdentity"/> identifies <paramref name="convert"/> in batched scripts.
        /// </summary>
        private void ApplyTypeConversion(Type target, StorageConversion? targetStorageConversion, Func<object, object?> convert, Func<string> replayIdentity, int batchSize = 100)
        {
            Type from = SystemReturnType!;
            PersistenceProvider provider = Parent.Parent.PersistenceProvider;

            if (targetStorageConversion is not null)
                provider.ValidatePropertyStorageConversion(this, targetStorageConversion, target);

            StorageConversion? sourceStorage = provider.GetStorageConversion(this);
            StorageConversion? targetStorage = targetStorageConversion ?? provider.GetModelStorageConversion(target);
            Type? unmapped = sourceStorage is null && provider.GetStoredType(from) is null ? from
                : targetStorage is null && provider.GetStoredType(target) is null ? target
                : null;
            if (unmapped is not null)
                throw new NotSupportedException($"A refactor conversion from '{from.Name}' to '{target.Name}' is not supported, because '{unmapped.Name}' has no storage mapping on this database.");

            provider.MigratePropertyType(this, from, target, sourceStorage, targetStorage, convert, replayIdentity, batchSize);

            // StaticData
            Parent.DynamicEntityPropertyConverted(this, convert);

            SystemReturnType = target;
            ExplicitStorageConversion = targetStorageConversion;
            ReindexTransactionKey();
        }

        /// <summary>
        /// Removes the property from the data model and deletes the existing data in the database
        /// </summary>
        void IRefactorProperty.Deprecate()
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType == PropertyType.Attribute || Relationship is null)
            {
                RemoveIndexesAndContraints();
                RemoveFullTextProperty();

                foreach (var entity in Parent.GetConcreteClasses())
                {
                    Parent.Parent.PersistenceProvider.Templates.RemoveProperty(template =>
                    {
                        template.Name = Name;
                        template.Caller = entity; // ConcreteParent
                    }).RunBatched();
                }
            }
            else
            {
                Relationship.ResetProperty(Direction);
            }
            Parent.Properties.Remove(Name);

            // StaticData
            Parent.DynamicEntityPropertyRemoved(this);
        }

        /// <summary>
        /// Sets the indexing for the property
        /// </summary>
        /// <param name="indexType">The index type</param>
        void IRefactorProperty.SetIndexType(IndexType indexType)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType != PropertyType.Attribute)
                throw new NotImplementedException();

            if (IndexType == indexType)
                return;

            IndexType = indexType;
            // commit to db is automatic after any script ran during upgrade...
        }

        /// <summary>
        /// Make the property nullable
        /// </summary>
        void IRefactorProperty.MakeNullable()
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType == PropertyType.Collection)
                throw new NotSupportedException("A collection cannot be made nullable, it already is nullable by default.");

            if (Nullable == true)
                throw new NotSupportedException("The property is already nullable.");

            Nullable = true;
        }

        /// <summary>
        /// Make the property mandatory, throw an error if there are any instances where the value is currently NULL
        /// </summary>
        void IRefactorProperty.MakeMandatory()
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType == PropertyType.Collection)
                throw new NotSupportedException("A collection cannot be made mandatory.");

            if (!Nullable)
                throw new NotSupportedException("The property is already mandatory.");

            Nullable = false;

            if (Parent.Parent.Parser.ShouldExecute)
            {
                if (Parent is Entity entity)
                {
                    string cypher = $"MATCH (n:{entity.Label.Name}) WHERE n.{Name} IS NULL RETURN count(n) as count";
                    Parent.Parent.Parser.Execute(cypher, null, true, delegate(ResultCursor result)
                    {
                        Record? record = result.First();
                        bool hasNullProperty = record["count"].As<long>() > 0;
                        if (hasNullProperty)
                            throw new NotSupportedException(string.Format("Some nodes in the database contains null values for {0}.{1}.", entity.Name, Name));

                    });
                }
                else if (Parent is Relationship relationship)
                {
                    string cypher = $"MATCH (:{relationship.InEntity.Label.Name})-[r:{relationship.Neo4JRelationshipType}]->(:{relationship.OutEntity.Label.Name}) WHERE r.{Name} IS NULL RETURN count(r) as count";
                    Parent.Parent.Parser.Execute(cypher, null, true, delegate (Persistence.ResultCursor result)
                    {
                        Record? record = result.First();
                        bool hasNullProperty = record["count"].As<long>() > 0;
                        if (hasNullProperty)
                            throw new NotSupportedException(string.Format("Some nodes in the database contains null values for {0}.{1}.", relationship.Name, Name));
                    });
                }
                else
                {
                    throw new NotSupportedException();
                }
            }
        }

        /// <summary>
        /// Make the property mandatory and set the default value for instances where the value is currently NULL
        /// </summary>
        /// <param name="defaultValue">The default value</param>
        void IRefactorProperty.MakeMandatory(object defaultValue)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (!Nullable)
                throw new NotSupportedException("The property is already mandatory.");

            if (PropertyType == PropertyType.Attribute && !(SystemReturnType is null))
            {
                defaultValue = ValidateDefaultValue(defaultValue)!;
                Nullable = false;
                foreach (var entity in Parent.GetConcreteClasses())
                {
                    Parent.Parent.PersistenceProvider.Templates.SetDefaultConstantValue(template =>
                    {
                        template.Caller = entity;
                        template.Property = this;
                        template.Value = Parent.Parent.PersistenceProvider.ConvertToStoredType(this, defaultValue);
                    }).RunBatched();

                    MandatoryDefaultValue = defaultValue;
                }
            }
            else
            {
                if (PropertyType == PropertyType.Collection || ForeignEntity is null)
                    throw new NotSupportedException("A collection cannot be made mandatory.");

                if (defaultValue is null || defaultValue.GetType() != ForeignEntity.Key?.SystemReturnType)
                    throw new ArgumentException("The supplied default value does not match the type of the entity its primary key field.");

                Nullable = false;

                Parent.Parent.PersistenceProvider.Templates.SetDefaultLookupValue(template =>
                {
                    template.Caller = Parent;
                    template.Property = this;
                    template.Value = (string)defaultValue;
                }).RunBatched();

                MandatoryDefaultValue = defaultValue;
            }
        }

        /// <summary>
        /// Set the default value for instances where the value is currently NULL
        /// </summary>
        /// <param name="defaultValue">The default value</param>
        void IRefactorProperty.SetDefaultValue(object defaultValue)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType == PropertyType.Attribute && !(SystemReturnType is null))
            {
                defaultValue = ValidateDefaultValue(defaultValue)!;
                foreach (var entity in Parent.GetConcreteClasses())
                {
                    Parent.Parent.PersistenceProvider.Templates.SetDefaultConstantValue(template =>
                    {
                        template.Caller = entity;
                        template.Property = this;
                        template.Value = Parent.Parent.PersistenceProvider.ConvertToStoredType(this, defaultValue);
                    }).RunBatched();
                }
            }
            else
            {
                if (PropertyType == PropertyType.Collection || ForeignEntity is null)
                    throw new NotSupportedException("A collection cannot have default value.");

                if (defaultValue is null || defaultValue.GetType() != ForeignEntity.Key?.SystemReturnType)
                    throw new ArgumentException("The supplied default value does not match the type of the entity its primary key field.");

                Parent.Parent.PersistenceProvider.Templates.SetDefaultLookupValue(template =>
                {
                    template.Property = this;
                    template.Value = (string)defaultValue;
                }).RunBatched();
            }
        }

        private class NodePattern
        {
            #region Construction

            public NodePattern(DatastoreModel model, string pattern)
            {
                Model = model;

                int pOpen = pattern.IndexOf("(");
                int pClose = pattern.IndexOf(")");
                if (pOpen == -1 || pClose == -1 || pClose < pOpen)
                    throw new FormatException("A node was expected (node)");

                Pattern = pattern.Substring(pOpen, pClose - pOpen + 1);

                string next = pattern.Substring(pClose + 1);

                string[] innerPattern = Pattern.TrimStart(new[] { '(' }).TrimEnd(new[] { ')' }).Split(new[] { ':' });
                if (innerPattern.Length == 0)
                {
                    EntityAlias = "";
                    EntityName = "";
                }
                else if (innerPattern.Length == 1)
                {
                    EntityAlias = "";
                    EntityName = innerPattern[0].Trim();
                }
                else if (innerPattern.Length == 2)
                {
                    EntityAlias = innerPattern[0].Trim().ToLowerInvariant();
                    EntityName = innerPattern[1].Trim();
                }
                else
                    throw new FormatException("The node cannot have multiple aliases");

                Entity = model.Entities.FirstOrDefault(item => item.Name == EntityName) ?? throw new FormatException($"The node '{EntityName}' does not seem to exist");

                if (!string.IsNullOrWhiteSpace(next))
                    Next = new RelationshipPattern(model, next);
            }

            #endregion

            #region Properties

            private DatastoreModel Model { get; set; }
            private string Pattern { get; set; }
            public string EntityAlias { get; private set; }
            public string EntityName { get; private set; }
            public Entity Entity { get; private set; }

            public RelationshipPattern? Next { get; set; }

            #endregion

            #region Validation

            public void Validate(Entity fromEntity, bool strict)
            {
                ValidateRecursive(fromEntity, strict);

                if (EntityAlias !=  "from")
                    throw new FormatException("The pattern should start with the 'from' entity");

                if (HasAlias("from") != 1 || HasAlias("to") != 1)
                    throw new FormatException("The pattern needs to have 1 'from' and 1 'to' node alias");
            }
            internal void ValidateRecursive(Entity fromEntity, bool strict)
            {
                if (EntityAlias != "" && EntityAlias != "from" && EntityAlias != "to")
                    throw new FormatException("The pattern can only have a 'from' and 'to' node alias");

                if (EntityName == "")
                    throw new FormatException("The node name must be specified");

                 if (EntityAlias == "from" && Entity != fromEntity)
                    throw new FormatException($"The property return type is '{fromEntity.Name}' while the pattern is (from:{EntityName})");

                if (Next is not null)
                    Next.ValidateRecursive(fromEntity, this, strict);
            }
            internal int HasAlias(string alias)
            {
                int count = Next?.HasAlias(alias) ?? 0;

                if (EntityAlias == alias)
                    count++;

                return count;
            }

            #endregion

            public string Compile()
            {
                if (Entity is null)
                {
                    if (Next is null)
                        return $"({EntityAlias})";

                    return $"({EntityAlias})";
                }
                else
                {
                    if (Next is null)
                        return $"({EntityAlias}:{Entity.Label.Name})";

                    return $"({EntityAlias}:{Entity.Label.Name}){Next.Compile()}";
                }
            }
            public Entity GetToEntity()
            {
                if (EntityAlias == "to")
                    return Entity;

                return Next?.GetToEntity() ?? throw new FormatException("The pattern must have a 'to' node specified.");
            }
        }
        private class RelationshipPattern
        {
            #region Construction

            public RelationshipPattern(DatastoreModel model, string pattern)
            {
                Model = model;

                int dOpen = pattern.IndexOf("<-[");
                if (dOpen == -1)
                    dOpen = pattern.IndexOf("-[");

                int plus = 3;
                int dClose = pattern.IndexOf("]->");
                if (dClose == -1)
                {
                    plus = 2;
                    dClose = pattern.IndexOf("]-");
                }

                if (dOpen == -1 || dClose == -1 || dClose < dOpen)
                    throw new FormatException("A relationship was expected [relationship]");

                Pattern = pattern.Substring(dOpen, dClose - dOpen + plus);

                string next = pattern.Substring(dClose + plus);

                RelationDirection = DirectionPattern.Unknown;
                if (Pattern.StartsWith("<"))
                    RelationDirection = DirectionPattern.Left;
                else if (Pattern.EndsWith(">"))
                    RelationDirection = DirectionPattern.Right;

                string[] innerPattern = Pattern.TrimStart(new[] { '<', '-', '[' }).TrimEnd(new[] { '>', '-', ']' }).Split(new[] { ':' });
                if (innerPattern.Length == 0)
                {
                    RelationAlias = "";
                    RelationName = "";
                }
                else if (innerPattern.Length == 1)
                {
                    RelationAlias = "";
                    RelationName = innerPattern[0].Trim();
                }
                else if (innerPattern.Length == 2)
                {
                    RelationAlias = innerPattern[0].Trim().ToLowerInvariant();
                    RelationName = innerPattern[1].Trim();
                }
                else
                    throw new FormatException("The node cannot have multiple aliases");

                Relation = model.Relations.FirstOrDefault(item => item.Name == RelationName);

                if (!string.IsNullOrWhiteSpace(next))
                    Next = new NodePattern(model, next);
            }

            #endregion

            #region Properties

            private DatastoreModel Model { get; set; }
            private string Pattern { get; set; }
            public DirectionPattern RelationDirection { get; private set; }
            public string RelationAlias { get; private set; }
            public string RelationName { get; private set; }
            public Relationship? Relation { get; private set; }

            public NodePattern? Next { get; set; }

            #endregion

            #region Validation

            internal void ValidateRecursive(Entity fromEntity, NodePattern node, bool strict)
            {
                if (RelationAlias != "")
                    throw new FormatException("A relationship cannot have an alias");

                if (Next is null)
                    throw new FormatException($"The pattern cannot end in a relationship");

                if (Relation is null)
                {
                    bool found = false;
                    foreach (Relationship relation in node.Entity.GetRelationshipsRecursive())
                    {
                        if (RelationDirection.Test(relation, node.Entity, Next.Entity, strict))
                            found = true;
                    }

                    if (!found)
                        if (strict)
                            throw new FormatException($"When applying the pattern '({node.EntityName}){(RelationDirection == DirectionPattern.Left ? "<" : "")}-[]-{(RelationDirection == DirectionPattern.Right ? ">" : "")}({Next.EntityName})' it cannot be guaranteed that you will not lose information. If you are sure about this pattern, set the 'strict' argument to 'false' to override this warning.");
                        else
                            throw new FormatException($"The relationship '({node.EntityName}){(RelationDirection == DirectionPattern.Left ? "<" : "")}-[]-{(RelationDirection == DirectionPattern.Right ? ">" : "")}({Next.EntityName})' does not exist");
                }
                else
                {
                    if (!RelationDirection.Test(Relation, node.Entity, Next.Entity, strict))
                        if (strict)
                            throw new FormatException($"When applying the pattern '({node.EntityName}){(RelationDirection == DirectionPattern.Left ? "<" : "")}-[{Relation.Name}]-{(RelationDirection == DirectionPattern.Right ? ">" : "")}({Next.EntityName})' it cannot be guaranteed that you will lose information. If you are sure about this pattern, set the 'strict' argument to 'false' to override this warning.");
                        else
                            throw new FormatException($"The relationship '{Relation.Name}' does not attach to the specified node types");
                }

                Next.ValidateRecursive(fromEntity, strict);
            }
            internal int HasAlias(string alias)
            {
                return Next?.HasAlias(alias) ?? 0;
            }

            #endregion
            public string Compile()
            {
                if (Next is null)
                    throw new FormatException($"The pattern cannot end in a relationship");

                return $"{(RelationDirection == DirectionPattern.Left ? "<" : "")}-[{Relation?.Neo4JRelationshipType ?? ""}]-{(RelationDirection == DirectionPattern.Right ? ">" : "")}{Next.Compile()}";
            }
            public Entity GetToEntity()
            {
                if (Next is null)
                    throw new FormatException($"The pattern cannot end in a relationship");

                return Next.GetToEntity();
            }
        }
        private abstract class DirectionPattern
        {
            public static readonly DirectionPattern Unknown = new DirectionUnknown();
            public static readonly DirectionPattern Left = new DirectionLeft();
            public static readonly DirectionPattern Right = new DirectionRight();

            public abstract bool Test(Relationship relation, Entity left, Entity right, bool strict);

            private sealed class DirectionUnknown : DirectionPattern
            {
                public override bool Test(Relationship relation, Entity left, Entity right, bool strict)
                {
                    if (Left.Test(relation, left, right, strict) || Right.Test(relation, left, right, strict))
                        return true;

                    return false;
                }
            }
            private sealed class DirectionLeft : DirectionPattern
            {
                public override bool Test(Relationship relation, Entity left, Entity right, bool strict)
                {
                    bool leave = right.IsSelfOrSubclassOf(relation.InEntity);
                    bool enter = relation.OutEntity.IsSelfOrSubclassOf(left);

                    if (!strict)
                    {
                        leave = leave || relation.InEntity.IsSelfOrSubclassOf(right);
                        enter = enter || left.IsSelfOrSubclassOf(relation.OutEntity);
                    }

                    return (leave && enter);
                }
            }
            private sealed class DirectionRight : DirectionPattern
            {
                public override bool Test(Relationship relation, Entity left, Entity right, bool strict)
                {
                    bool leave = left.IsSelfOrSubclassOf(relation.InEntity);
                    bool enter = relation.OutEntity.IsSelfOrSubclassOf(right);

                    if (!strict)
                    {
                        leave = leave || relation.InEntity.IsSelfOrSubclassOf(left);
                        enter = enter || right.IsSelfOrSubclassOf(relation.OutEntity);
                    }

                    return (leave && enter);
                }
            }
        }

        // (from:PCSModel)<-[rel:XYZ]-(to:SERVICECATEGORY)

        #endregion

        #region Conditions

        public IPropertyCondition Condition { get { return this; } }

        string IPropertyCondition.Contains(string text)
        {
            return string.Format("{{0}}.{0} CONTAINS '{1}'", Name, text);
        }

        #endregion

        #region Reflection

        /// <summary>
        /// Gets the value of the property
        /// </summary>
        /// <param name="instance">The instance to get the value from</param>
        /// <param name="moment">The moment, if the property holds time dependent data</param>
        /// <returns>The property value</returns>
        public object GetValue(OGM instance, DateTime? moment = null)
        {
            if (instance.Flavor == EntityFlavor.Async && (PropertyType == PropertyType.Lookup || PropertyType == PropertyType.Collection))
                return null!; // Async relationships have no synchronous accessor, use GetValueAsync.

            if (Parent is Entity entity)
            {
                if (PropertyType == PropertyType.Lookup && (Relationship?.IsTimeDependent ?? false))
                {
                    Func<OGM, DateTime?, object>? method = getValueWithMoment.GetOrSet(instance.Flavor, delegate (EntityFlavor flavor)
                    {
                        Type? type = entity.RuntimeReturnType.Get(instance.Flavor);
                        if (type is null)
                            return null;

                        string name = string.Concat("Get", Name);
                        MethodInfo? method = type.GetMethods().FirstOrDefault(item => item.Name == name);
                        if (method is null)
                            throw new NotSupportedException("No get accessor exists");

                        return DelegateHelper.CreateOpenInstanceDelegate<Func<OGM, DateTime?, object>>(method, DelegateHelper.CreateOptions.Downcasting);

                    });
                    if (method is null)
                        throw new NotSupportedException($"{instance.Flavor} code not generated.");

                    return method.Invoke(instance, moment ?? DateTime.UtcNow);
                }
                else
                {
                    Func<OGM, object>? method = getValue.GetOrSet(instance.Flavor, delegate (EntityFlavor flavor)
                    {
                        Type? type = entity.RuntimeReturnType.Get(instance.Flavor);
                        if (type is null)
                            return null;

                        MethodInfo? method = type.GetProperties().FirstOrDefault(item => item.Name == Name)?.GetGetMethod();
                        if (method is null)
                            throw new NotSupportedException("No get accessor exists");

                        return DelegateHelper.CreateOpenInstanceDelegate<Func<OGM, object>>(method, DelegateHelper.CreateOptions.Downcasting);
                    });
                    if (method is null)
                        throw new NotSupportedException($"{instance.Flavor} code not generated.");
                    
                    return method.Invoke(instance);
                }
            }
            else
            {
                throw new NotSupportedException("There is no OGM mapping generated for relationships or their properties.");
            }
        }
        internal async Task<object?> GetValueAsync(OGM instance, DateTime? moment = null)
        {
            if (instance.Flavor != EntityFlavor.Async || PropertyType != PropertyType.Lookup)
                return GetValue(instance, moment);

            string name = string.Concat("Get", Name, "Async");
            MethodInfo? method = instance.GetType().GetMethods().FirstOrDefault(item => item.Name == name && item.GetParameters().Length == ((Relationship?.IsTimeDependent ?? false) ? 1 : 0));
            if (method is null)
                return null;

            object?[] args = method.GetParameters().Length == 0 ? Array.Empty<object?>() : new object?[] { moment ?? DateTime.UtcNow };
            Task task = (Task)method.Invoke(instance, args)!;
            await task.ConfigureAwait(false);
            return task.GetType().GetProperty("Result")?.GetValue(task);
        }
        private readonly RuntimeRegistered<Func<OGM, object>?> getValue = new RuntimeRegistered<Func<OGM, object>?>();
        private readonly RuntimeRegistered<Func<OGM, DateTime?, object>?> getValueWithMoment = new RuntimeRegistered<Func<OGM, DateTime?, object>?>();

        /// <summary>
        /// Sets the value of the property
        /// </summary>
        /// <param name="instance">The instance to set the value on</param>
        /// <param name="value">The property value to set</param>
        /// <param name="moment">The moment, if the property holds time dependent data</param>
        /// <exception cref="NotSupportedException"></exception>
        public void SetValue(OGM instance, object? value, DateTime? moment = null)
        {
            if (Parent is Entity entity)
            {
                if (PropertyType == PropertyType.Lookup && (Relationship?.IsTimeDependent ?? false))
                {
                    Action<OGM, object?, DateTime?>? method = setValueWithMoment.GetOrSet(instance.Flavor, delegate (EntityFlavor flavor)
                    {
                        Type? type = entity.RuntimeReturnType.Get(instance.Flavor);
                        if (type is null)
                            return null;

                        string name = string.Concat("Set", Name);
                        MethodInfo? method = type.GetMethods().FirstOrDefault(item => item.Name == name);
                        if (method is null)
                            throw new NotSupportedException("No set accessor exists");

                        return DelegateHelper.CreateOpenInstanceDelegate<Action<OGM, object?, DateTime?>>(method, DelegateHelper.CreateOptions.Downcasting);
                    });

                    if (method is null)
                        throw new NotSupportedException($"{instance.Flavor} code not generated.");

                    method.Invoke(instance, value, moment);
                }
                else
                {
                    Action<OGM, object?>? method = setValue.GetOrSet(instance.Flavor, delegate (EntityFlavor flavor)
                    {
                        Type? type = entity.RuntimeReturnType.Get(instance.Flavor);
                        if (type is null)
                            return null;

                        MethodInfo? method = type.GetProperties().First(item => item.Name == Name).GetSetMethod(true);
                        if (method is null)
                        {
                            if (IsRowVersion)
                                method = typeof(OGM).GetMethod("SetRowVersion");

                            if (method is null)
                                throw new NotSupportedException("No set accessor exists");
                        }
                        return DelegateHelper.CreateOpenInstanceDelegate<Action<OGM, object?>>(method, DelegateHelper.CreateOptions.Downcasting);
                    });

                    if (method is null)
                        throw new NotSupportedException($"{instance.Flavor} code not generated.");

                    method.Invoke(instance, value);
                }
            }
            else
            {
                throw new NotSupportedException("There is no OGM mapping generated for relationships or their properties.");
            }
        }
        private RuntimeRegistered<Action<OGM, object?>?> setValue = new RuntimeRegistered<Action<OGM, object?>?>();
        private RuntimeRegistered<Action<OGM, object?, DateTime?>?> setValueWithMoment = new RuntimeRegistered<Action<OGM, object?, DateTime?>?>();

        internal void ClearLookup(OGM instance, DateTime? moment = null)
        {
            Type type = instance.GetType();
            Action<OGM, DateTime?>? clearLookup;

            if (PropertyType == PropertyType.Lookup && instance is not DynamicEntity)
            {
                if (!clearLookupCache.TryGetValue(type, out clearLookup))
                {
                    lock (this)
                    {
                        if (!clearLookupCache.TryGetValue(type, out clearLookup))
                        {
                            string name = string.Concat("Clear", Name);
                            MethodInfo method = type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.InvokeMethod).First(item => item.Name == name);
                            clearLookup = DelegateHelper.CreateOpenInstanceDelegate<Action<OGM, DateTime?>>(method, DelegateHelper.CreateOptions.Downcasting);
                            clearLookupCache.Add(type, clearLookup);
                        }
                    }
                }
                clearLookup.Invoke(instance, moment);
            }
        }
        private Dictionary<Type, Action<OGM, DateTime?>> clearLookupCache = new Dictionary<Type, Action<OGM, DateTime?>>();

        internal Task ClearLookupAsync(OGM instance, DateTime? moment = null)
        {
            if (PropertyType != PropertyType.Lookup || instance is DynamicEntity)
                return Task.CompletedTask;

            Func<OGM, DateTime?, Task>? clearLookup = GetClearLookupAsync(instance.GetType());
            if (clearLookup is null)
            {
                ClearLookup(instance, moment);
                return Task.CompletedTask;
            }

            return clearLookup.Invoke(instance, moment);
        }
        private Func<OGM, DateTime?, Task>? GetClearLookupAsync(Type type)
        {
            lock (clearLookupAsyncCache)
            {
                if (!clearLookupAsyncCache.TryGetValue(type, out Func<OGM, DateTime?, Task>? clearLookup))
                {
                    string name = string.Concat("Clear", Name, "Async");
                    MethodInfo? method = type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.InvokeMethod).FirstOrDefault(item => item.Name == name);
                    clearLookup = (method is null) ? null : DelegateHelper.CreateOpenInstanceDelegate<Func<OGM, DateTime?, Task>>(method, DelegateHelper.CreateOptions.Downcasting);
                    clearLookupAsyncCache.Add(type, clearLookup);
                }
                return clearLookup;
            }
        }
        private Dictionary<Type, Func<OGM, DateTime?, Task>?> clearLookupAsyncCache = new Dictionary<Type, Func<OGM, DateTime?, Task>?>();

        #endregion
    }

    public class EntityProperty : Property, IRefactorEntityProperty
    {
        /// <summary>
        /// The refactor actions
        /// </summary>
        public IRefactorEntityProperty Refactor { get { return this; } }

        #region Modeling Actions

        /// <summary>
        /// Makes this property the key of its entity
        /// </summary>
        public void SetKey()
        {
            Parent.Parent.EnsureSchemaMigration();
            if (Parent.GetPropertiesOfBaseTypesAndSelf().Any(x => x.Name != Name && x.IsKey))
                throw new NotSupportedException("Multiple key not allowed.");

            if (IndexType != IndexType.Unique)
                throw new NotSupportedException("You cannot make a non-unique field the key.");

            IsKey = true;
        }

        /// <summary>
        /// Makes this property the node type property of its entity
        /// </summary>
        public void SetNodeType()
        {
            Parent.Parent.EnsureSchemaMigration();
            if (Parent.GetPropertiesOfBaseTypesAndSelf().Any(x => x.Name != Name && x.IsNodeType))
                throw new NotSupportedException("Multiple node type not allowed.");

            IsNodeType = true;
        }

        /// <summary>
        /// Makes this property the row version property of its entity
        /// </summary>
        /// <param name="hideSetter">Whether to hide the setter</param>
        public void SetRowVersionField(bool hideSetter = true)
        {
            Parent.Parent.EnsureSchemaMigration();
            if (Parent.GetPropertiesOfBaseTypesAndSelf().Any(x => x.Name != Name && x.IsRowVersion))
                throw new NotSupportedException("Multiple row version fields are not allowed.");

            if (SystemReturnType != typeof(DateTime))
                throw new NotSupportedException("You cannot make a non-datetime field the row version.");

            if (ExplicitStorageConversion is not null)
                throw new InvalidOperationException("A framework row-version property cannot have a property-specific storage conversion.");

            IsRowVersion = true;

            if (Nullable)
                Refactor.MakeMandatory(DateTime.MinValue);

            HideSetter = hideSetter;
        }

        /// <summary>
        /// Indexes this property for full text search
        /// </summary>
        public override void SetFullTextProperty()
        {
            Parent.Parent.EnsureSchemaMigration();
            Parent.AddFullTextIndexProperty(this);
        }

        /// <summary>
        /// Removes this property from the full text search index
        /// </summary>
        public override void RemoveFullTextProperty()
        {
            Parent.Parent.EnsureSchemaMigration();
            Parent.RemoveFullTextIndexProperty(this);
        }

        #endregion

        #region Refactoring Entity Properties

        /// <summary>
        /// Move a relationship property to another node and migrate the existing relations according to the supplied pattern
        /// </summary>
        /// <param name="pattern">A pattern in the format: (from:SourceNode)-[:RELATION]-(to:TargetNode)</param>
        /// <param name="newPropertyName">The new property name</param>
        /// <param name="strict">Whether potential loss of data/relationships is allowed</param>
        void IRefactorEntityProperty.Reroute(string pattern, string newPropertyName, bool strict)
        {
            if (Relationship is null || EntityReturnType is null)
                throw new NotSupportedException("This operation can only be done on an relationship property");

            Reroute(pattern, newPropertyName, Relationship.Name, Relationship.Neo4JRelationshipType, strict);
        }

        /// <summary>
        /// Move a relationship property to another node and migrate the existing relations according to the supplied pattern
        /// (You can rename the relationship at the same time)
        /// </summary>
        /// <param name="pattern">A pattern in the format: (from:SourceNode)-[:RELATION]-(to:TargetNode)</param>
        /// <param name="newPropertyName">The new property name</param>
        /// <param name="newRelationshipName">The new relationship name</param>
        /// <param name="newNeo4jRelationshipType">The new neo4j relationship type</param>
        /// <param name="strict">Whether potential loss of data/relationships is allowed</param>
        void IRefactorEntityProperty.Reroute(string pattern, string newPropertyName, string newRelationshipName, string? newNeo4jRelationshipType, bool strict)
        {
            Reroute(pattern, newPropertyName, newRelationshipName, newNeo4jRelationshipType ?? newRelationshipName, strict);
        }

        /// <summary>
        /// Moves the property to a base or sub-class
        /// </summary>
        /// <param name="target">The target class</param>
        void IRefactorEntityProperty.Move(Entity target)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType != PropertyType.Attribute)
                throw new NotSupportedException("Consider using the refactor action 'SetInEntity' or 'SetOutEntity' on the relationship.");

            if (Parent.IsSubsclassOf(target) && !this.Nullable)
                throw new ArgumentException("If we move the property to a base type, it should be checked the property is at least nullable.");

            if (!Parent.IsSubsclassOf(target) && !target.IsSubsclassOf(Parent))
                throw new ArgumentException(string.Format("Target {0} is not a base-type or sub-type of {1}", target.Name, Parent.Name), "baseType");

            if (target.IsSubsclassOf(Parent))
            {
                foreach (var subClass in Parent.GetSubclasses())
                {
                    if (subClass == target)
                        continue;

                    subClass.Properties.Remove(Name);
                }
            }

            Parent.Properties.Remove(Name);
            target.Properties.Add(Name, this);
            base.Parent = target;
        }

        /// <summary>
        /// Moves/duplicates the property to every sub-class of the current class
        /// </summary>
        void IRefactorEntityProperty.MoveToSubClasses()
        {
            Parent.Parent.EnsureSchemaMigration();

            if (PropertyType != PropertyType.Attribute)
                throw new NotSupportedException("Consider using the refactor action 'SetInEntity' or 'SetOutEntity' on the relationship.");

            Parent.Properties.Remove(Name);
            foreach (var subClass in Parent.GetSubclasses())
            {
                subClass.Properties.Add(Name, this);
                base.Parent = subClass;
            }
        }

        /// <summary>
        /// Convert a Lookup to a Collection
        /// </summary>
        void IRefactorEntityProperty.ConvertToCollection()
        {
            Parent.Parent.EnsureSchemaMigration();

            PropertyType = PropertyType.Collection;
            Nullable = true;
        }

        /// <summary>
        /// Convert a Lookup to a Collection
        /// </summary>
        /// <param name="newName">The new property name</param>
        void IRefactorEntityProperty.ConvertToCollection(string newName)
        {
            Refactor.ConvertToCollection();
            Refactor.Rename(newName);
        }

        /// <summary>
        /// Convert a Collection to a Lookup
        /// </summary>
        void IRefactorEntityProperty.ConvertToLookup(ConvertAlgorithm conversionAlgorithm)
        {
            Parent.Parent.EnsureSchemaMigration();

            PropertyType = PropertyType.Lookup;
            Nullable = true;

            throw new NotImplementedException("Apply the conversion algorithm");
        }

        /// <summary>
        /// Convert a Collection to a Lookup
        /// </summary>
        /// <param name="newName">The new property name</param>
        /// <param name="conversionAlgorithm">The conversion algorithm</param>
        void IRefactorEntityProperty.ConvertToLookup(string newName, ConvertAlgorithm conversionAlgorithm)
        {
            Refactor.ConvertToLookup(conversionAlgorithm);
            Refactor.Rename(newName);
        }

        /// <summary>
        /// Make the property mandatory and set the default lookup value for instances where the value is currently NULL
        /// </summary>
        /// <param name="defaultValue">The default value</param>
        void IRefactorEntityProperty.MakeMandatory(DynamicEntity defaultValue)
        {
            Parent.Parent.EnsureSchemaMigration();

            if (Nullable == false)
                throw new NotSupportedException("The property is already mandatory.");

            if (PropertyType == PropertyType.Collection)
                throw new NotSupportedException("A collection cannot be made mandatory.");

            if (PropertyType == PropertyType.Attribute || ForeignEntity is null)
                throw new ArgumentException("The property type does not match the type of the supplied 'defaultValue'.");

            if (defaultValue.GetEntity().Name != ForeignEntity.Name)
                throw new ArgumentException("The supplied default value does not match the entity type of the property.");

            Nullable = false;

            Parent.Parent.PersistenceProvider.Templates.SetDefaultLookupValue(template =>
            {
                template.Caller = Parent;
                template.Property = this;
                template.Value = (string?)defaultValue.GetKey();
            }).RunBatched();
        }

        #endregion

        internal EntityProperty(Entity parent, PropertyType storage, string name, Entity entityType, bool nullable, IndexType indexType) 
            : base(parent, storage, name, entityType, nullable, indexType)
        {
        }
        internal EntityProperty(Entity parent, PropertyType storage, string name, EntityProperty reference)
            : base(parent, storage, name, reference)
        {
        }
        internal EntityProperty(Entity parent, PropertyType storage, string name, Type systemType, bool nullable, IndexType indexType, string[]? enumeration = null) 
            : base (parent, storage, name, systemType, nullable, indexType, enumeration)
        {
        }
        internal EntityProperty(Entity parent, PropertyType storage, string name, Type systemType, bool nullable, IndexType indexType, Enumeration enumeration) 
            : base(parent, storage, name, systemType, nullable, indexType, enumeration)
        {
        }

        /// <summary>
        /// The parent entity
        /// </summary>
        new public Entity Parent => (Entity)base.Parent;
    }
    public class RelationshipProperty : Property
    {
        /// <summary>
        /// The refactor actions
        /// </summary>
        public IRefactorProperty Refactor { get { return this; } }

        /// <summary>
        /// Indexes this property for full text search
        /// </summary>
        public override void SetFullTextProperty()
        {
            Parent.Parent.EnsureSchemaMigration();
            Parent.AddFullTextIndexProperty(this);
        }

        /// <summary>
        /// Removes this property from the full text search index
        /// </summary>
        public override void RemoveFullTextProperty()
        {
            Parent.Parent.EnsureSchemaMigration();
            Parent.RemoveFullTextIndexProperty(this);
        }

        internal RelationshipProperty(Relationship parent, PropertyType storage, string name, Entity entityType, bool nullable, IndexType indexType)
            : base(parent, storage, name, entityType, nullable, indexType)
        {
        }
        internal RelationshipProperty(Relationship parent, PropertyType storage, string name, EntityProperty reference)
            : base(parent, storage, name, reference)
        {
        }
        internal RelationshipProperty(Relationship parent, PropertyType storage, string name, Type systemType, bool nullable, IndexType indexType, string[]? enumeration = null)
            : base(parent, storage, name, systemType, nullable, indexType, enumeration)
        {
        }
        internal RelationshipProperty(Relationship parent, PropertyType storage, string name, Type systemType, bool nullable, IndexType indexType, Enumeration enumeration)
            : base(parent, storage, name, systemType, nullable, indexType, enumeration)
        {
        }

        /// <summary>
        /// The parent relationship
        /// </summary>
        new public Relationship Parent => (Relationship)base.Parent;
    }

    public interface IPropertyCondition
    {
        string Contains(string text);
    }
}
