using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Refactoring;
using Blueprint41.Refactoring.Schema;
using Blueprint41.Config;
using Blueprint41.Persistence;

namespace Blueprint41.Persistence
{
    public partial class PersistenceProvider
    {
        // Precision (roughly) 10.8
        internal const decimal DECIMAL_FACTOR = 100000000m;
        private const int MAX_CONNECTION_POOL_SIZE = 400;
        private const int DEFAULT_READWRITESIZE = 65536;
        private const int DEFAULT_READWRITESIZE_MAX = 655360;

        public TransactionLogger? TransactionLogger { get; private set; }

        public Uri? Uri { get; private set; }

/* Unmerged change from project 'Blueprint41.Schema (net6.0)'
Before:
        public AuthToken? AuthToken { get; private set; }
        public string? Database { get; private set; }
After:
        public Blueprint41.AuthToken? AuthToken { get; private set; }
        public string? Database { get; private set; }
*/
        public AuthToken? AuthToken { get; private set; }
        public string? Database { get; private set; }
        public AdvancedConfig? AdvancedConfig { get; private set; }
        private Driver? _driver = null;
        public Driver Driver
        {
            get
            {
                if (IsVoidProvider)
                    throw new NotSupportedException("Cannot use driver when the connection is not specified.");

                if (_driver is null)
                {
                    lock (typeof(Driver))
                    {
                        if (_driver is null)
                        {
                            _driver = Driver.Get(Uri!, AuthToken!, delegate (ConfigBuilder o)
                            {
                                o.WithFetchSize(ConfigBuilder.Infinite);
                                o.WithMaxConnectionPoolSize(MAX_CONNECTION_POOL_SIZE);
                                o.WithDefaultReadBufferSize(DEFAULT_READWRITESIZE);
                                o.WithDefaultWriteBufferSize(DEFAULT_READWRITESIZE);
                                o.WithMaxReadBufferSize(DEFAULT_READWRITESIZE_MAX);
                                o.WithMaxWriteBufferSize(DEFAULT_READWRITESIZE_MAX);
                                o.WithMaxTransactionRetryTime(TimeSpan.Zero);

                                //if (AdvancedConfig?.DNSResolverHook is not null)
                                //    o.WithResolver(new ServerAddressResolver(AdvancedConfig));
                            });
                        }
                    }
                }

                return _driver;
            }
        }

#pragma warning disable IDE0200

        internal protected PersistenceProvider(DatastoreModel model, Uri? uri, AuthToken? authToken, string? database, AdvancedConfig? advancedConfig = null)
        {
            DatastoreModel = model;

            Uri = uri;
            AuthToken = authToken;
            Database = database;
            AdvancedConfig = advancedConfig;
            TransactionLogger = advancedConfig?.GetLogger();

            _nodePropertyFeatures = new Lazy<FeatureSupport>(() => new FeatureSupport()
            {
                Index = true,
                Exists = IsEnterpriseEdition || IsMemgraph,
                Unique = true,
                Key = !IsMemgraph && IsEnterpriseEdition && VersionGreaterOrEqual(5, 7),
                Type = !IsMemgraph && IsEnterpriseEdition && VersionGreaterOrEqual(5, 9),
            });
            _relationshipPropertyFeatures = new Lazy<FeatureSupport>(() => new FeatureSupport()
            {
                Index = IsMemgraph || VersionGreaterOrEqual(4, 3),
                Exists = !IsMemgraph && IsEnterpriseEdition,
                Unique = !IsMemgraph && VersionGreaterOrEqual(5, 7),
                Key = !IsMemgraph && IsEnterpriseEdition && VersionGreaterOrEqual(5, 7),
                Type = !IsMemgraph && IsEnterpriseEdition && VersionGreaterOrEqual(5, 9),
            });

            //WARNING: do not refactor warning IDE0200, the wrong translator will be returned
            convertToStoredType = new Lazy<Dictionary<Type, Conversion?>>(
                    delegate ()
                    {
                        return FilterSupportedTypeMappings(GetSupportedTypeMappings()).ToDictionary(item => item.ReturnType, item => ContainsBuiltInStorageType(item.ReturnType)
                            ? null
                            : Conversion.GetConverter(item.ReturnType, item.PersistedType));
                    },
                    true
                );

            convertFromStoredType = new Lazy<Dictionary<Type, Conversion?>>(
                    delegate ()
                    {
                        return FilterSupportedTypeMappings(GetSupportedTypeMappings()).ToDictionary(item => item.ReturnType, item => ContainsBuiltInStorageType(item.ReturnType)
                            ? null
                            : Conversion.GetConverter(item.PersistedType, item.ReturnType));
                    },
                    true
                );

            nativeStorageTypes = new Lazy<HashSet<Type>>(
                    () => new HashSet<Type>(FilterSupportedTypeMappings(GetSupportedTypeMappings())
                        .Where(item => item.ReturnType == item.PersistedType)
                        .Select(item => Nullable.GetUnderlyingType(item.ReturnType) ?? item.ReturnType)),
                    true
                );
        }
#pragma warning restore IDE0200

        internal void Initialize()
        {
            if (IsVoidProvider)
                return;

            if (DatastoreTechnology == GDMS.Neo4j)
            {
                using (NewTransaction(ReadWriteMode.ReadOnly))
                {
                    var components = Transaction.Run("call dbms.components() yield name, versions, edition unwind versions as version return name, version, edition").First();

                    string d = components["name"].As<string>();
                    // Test and throw instead of just retrieving it???

                    Version = components["version"].As<string>();
                    IsEnterpriseEdition = components["edition"].As<string>().ToLowerInvariant() == "enterprise";

                    ParseVersion(Version);
                    LoadDbmsFunctions();
                    LoadDbmsProcedures();
                }
            }
        }

        public GDMS DatastoreTechnology => DatastoreModel.DatastoreTechnology;
        public string Version { get; internal set; } = "0.0.0";
        public int Major { get; internal set; } = 0;
        public int Minor { get; internal set; } = 0;
        public int? Revision { get; internal set; } = null;
        public bool IsAura { get; set; } = false;
        public bool IsEnterpriseEdition { get; set; } = false;

        public virtual FeatureSupport NodePropertyFeatures => _nodePropertyFeatures.Value;
        private readonly Lazy<FeatureSupport> _nodePropertyFeatures;

        public virtual FeatureSupport RelationshipPropertyFeatures => _relationshipPropertyFeatures.Value;
        private readonly Lazy<FeatureSupport> _relationshipPropertyFeatures;

        public bool VersionGreaterOrEqual(int major, int minor = 0, int revision = 0)
        {
            if (Major > major) return true;
            if (Major == major && Minor > minor) return true;
            if (Major == major && Minor == minor && Revision >= revision) return true;

            return false;
        }

        public bool HasFunction(string function)
        {
            return functions.Contains(function);
        }
        protected HashSet<string> functions = new HashSet<string>();

        public bool HasProcedure(string procedure)
        {
            return procedures.Contains(procedure);
        }
        protected HashSet<string> procedures = new HashSet<string>();

        private void FetchDatabaseInfo()
        {
            if (IsVoidProvider)
                return;

            if (DatastoreTechnology == GDMS.Neo4j)
            {
                using (NewTransaction(ReadWriteMode.ReadOnly))
                {
                    var record = Transaction.Run("call dbms.components() yield name, versions, edition unwind versions as version return name, version, edition").First();

                    //DBMSName = components["name"].As<string>();
                    // Test and throw instead of just retrieving it???

                    Version = record["version"].As<string>();
                    IsEnterpriseEdition = record["edition"].As<string>().ToLowerInvariant() == "enterprise";

                    ParseVersion(Version);
                    LoadDbmsFunctions();
                    LoadDbmsProcedures();
                }
            }
        }

        private void ParseVersion(string version)
        {
            string[] parts = version.Split(new[] { '.' });
            Major = int.Parse(parts[0]);
            Minor = int.Parse(parts[1].Replace("-aura", ""));
            IsAura = parts[1].Contains("-aura");

            if (parts.Length > 2) Revision = int.Parse(parts[2]);
        }

        private void LoadDbmsFunctions()
        {
            functions = new HashSet<string>(Transaction.Run(GetFunctions(DatastoreTechnology, Major)).ToList(item => item["name"].As<string>()));
        }
        private void LoadDbmsProcedures()
        {
            procedures = new HashSet<string>(Transaction.Run(GetProcedures(DatastoreTechnology, Major)).ToList(item => item["name"].As<string>()));
        }

        private QueryTranslator DetermineTranslator()
        {
            if (DatastoreTechnology == GDMS.Memgraph)
                return new MemgraphQueryTranslatorV1(DatastoreModel);

            return Major switch
            {
                4 => new Neo4jQueryTranslatorV4(DatastoreModel),
                5 => new Neo4jQueryTranslatorV5(DatastoreModel),
                _ => throw new NotSupportedException($"Neo4j v{Version} is not supported by this version of Blueprint41, please upgrade to a later version.")
            };
        }
        static string GetFunctions(GDMS datastoreTechnology, int version)
        {
            if (datastoreTechnology == GDMS.Neo4j)
            {
                return version switch
                {
                    < 5 => "call dbms.functions() yield name return name",
                    >= 5 => "show functions yield name return name",
                };
            }
            else if (datastoreTechnology == GDMS.Memgraph)
            {
                return "call mg.functions() yield name return name";
            }
            else
            {
                return string.Empty;
            }
        }
        static string GetProcedures(GDMS datastoreTechnology, int version)
        {
            if (datastoreTechnology == GDMS.Neo4j)
            {
                return version switch
                {
                    < 5 => "call dbms.procedures() yield name as name",
                    >= 5 => "show procedures yield name return name",
                };
            }
            else if (datastoreTechnology == GDMS.Memgraph)
            {
                return "call mg.procedures() yield name return name";
            }
            else
            {
                return string.Empty;
            }
        }

        public virtual Session NewSession(ReadWriteMode mode, OptimizeFor optimize = OptimizeFor.PartialSubGraphAccess)
        {
            Session session = Session.Get(DatastoreModel, mode, optimize, AdvancedConfig?.GetLogger());
            return session;
        }
        public virtual AsyncSession NewAsyncSession(ReadWriteMode mode, OptimizeFor optimize = OptimizeFor.PartialSubGraphAccess)
        {
            AsyncSession session = AsyncSession.Get(DatastoreModel, mode, optimize, AdvancedConfig?.GetLogger());
            return session;
        }
        public virtual Transaction NewTransaction(ReadWriteMode mode, OptimizeFor optimize = OptimizeFor.PartialSubGraphAccess)
        {
            Transaction trans = Transaction.Get(DatastoreModel, mode, optimize, AdvancedConfig?.GetLogger());
            return trans;
        }
        public virtual AsyncTransaction NewAsyncTransaction(ReadWriteMode mode, OptimizeFor optimize = OptimizeFor.PartialSubGraphAccess)
        {
            AsyncTransaction trans = AsyncTransaction.Get(DatastoreModel, mode, optimize, AdvancedConfig?.GetLogger());
            return trans;
        }

        public bool IsNeo4j => (DatastoreModel.DatastoreTechnology == GDMS.Neo4j);
        public bool IsMemgraph => (DatastoreModel.DatastoreTechnology == GDMS.Memgraph);
        internal bool IsVoidProvider => Uri is null;

        public string[] ToToken(Bookmarks consistency) => consistency.Values;
        public Bookmarks FromToken(string[] consistencyToken) => new Bookmarks(Driver.BOOKMARKS.From(consistencyToken));

        public IReadOnlyList<TypeMapping> SupportedTypeMappings
        {
            get
            {
                List<TypeMapping> mappings = FilterSupportedTypeMappings(GetSupportedTypeMappings())
                        .Where(IsStorageTypeMappingAvailable).ToList();
                foreach (StorageConversion conversion in storageConversions.Values)
                {
                    AddOrReplaceTypeMapping(mappings, conversion.ModelType, conversion.StorageType);
                    if (conversion.ModelType.IsValueType)
                    {
                        Type nullableModelType = typeof(Nullable<>).MakeGenericType(conversion.ModelType);
                        Type nullableStorageType = conversion.StorageType.IsValueType
                            ? typeof(Nullable<>).MakeGenericType(conversion.StorageType)
                            : conversion.StorageType;
                        AddOrReplaceTypeMapping(mappings, nullableModelType, nullableStorageType);
                    }
                }
                return mappings;
            }
        }

        public IReadOnlyList<TypeMapping> QueryTypeMappings
        {
            get
            {
                List<TypeMapping> mappings = FilterSupportedTypeMappings(GetSupportedTypeMappings()).ToList();
                foreach (StorageConversion conversion in storageConversions.Values)
                {
                    AddOrReplaceTypeMapping(mappings, conversion.ModelType, conversion.StorageType);
                    if (conversion.ModelType.IsValueType)
                    {
                        Type nullableModelType = typeof(Nullable<>).MakeGenericType(conversion.ModelType);
                        Type nullableStorageType = conversion.StorageType.IsValueType
                            ? typeof(Nullable<>).MakeGenericType(conversion.StorageType)
                            : conversion.StorageType;
                        AddOrReplaceTypeMapping(mappings, nullableModelType, nullableStorageType);
                    }
                }
                return mappings;
            }
        }

        private bool IsStorageTypeMappingAvailable(TypeMapping mapping)
        {
            return !ContainsBuiltInStorageType(mapping.ReturnType) || HasRegisteredBuiltInStorageConversions(mapping.ReturnType);
        }

        private bool HasRegisteredBuiltInStorageConversions(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(DateTime) || type == typeof(decimal) || type == typeof(Guid))
                return storageConversions.ContainsKey(type);
            if (!type.IsGenericType)
                return true;
            Type definition = type.GetGenericTypeDefinition();
            return (definition == typeof(List<>) || definition == typeof(Dictionary<,>)) &&
                type.GetGenericArguments().All(HasRegisteredBuiltInStorageConversions);
        }

        private static void AddOrReplaceTypeMapping(List<TypeMapping> mappings, Type modelType, Type storageType)
        {
            Type underlyingStorageType = Nullable.GetUnderlyingType(storageType) ?? storageType;
            TypeMapping storageMapping = mappings.FirstOrDefault(item => item.ReturnType == storageType) ??
                mappings.FirstOrDefault(item => item.ReturnType == underlyingStorageType) ??
                throw new NotSupportedException($"The storage type '{storageType}' has no supported type mapping.");
            var mapping = new TypeMapping(modelType, storageType, storageMapping.ComparisonGroup);
            int index = mappings.FindIndex(item => item.ReturnType == modelType);
            if (index >= 0)
                mappings[index] = mapping;
            else
                mappings.Add(mapping);
        }

        private protected virtual IEnumerable<TypeMapping> FilterSupportedTypeMappings(IEnumerable<TypeMapping> mappings)
        {
            if (IsNeo4j)
            {
                return mappings;
            }
            else if (IsMemgraph)
            {
                return mappings.Where(item => !item.ShortReturnType.Contains(nameof(CompressedString)) && item.ReturnType != typeof(byte[]));
            }
            throw new NotSupportedException();
        }

        internal Dictionary<Type, Conversion?> ConvertToStoredTypeCache
        { get { return convertToStoredType.Value; } }
        private readonly Lazy<Dictionary<Type, Conversion?>> convertToStoredType;

        internal Dictionary<Type, Conversion?> ConvertFromStoredTypeCache
        { get { return convertFromStoredType.Value; } }
        private readonly Lazy<Dictionary<Type, Conversion?>> convertFromStoredType;
        private readonly Lazy<HashSet<Type>> nativeStorageTypes;
        private readonly Dictionary<Type, StorageConversion> storageConversions = new Dictionary<Type, StorageConversion>();

        #region Conversion

        /// <summary>
        /// Installs the conversions selected by <see cref="DatastoreModel.InitialStorageConversions"/> before any upgrade script runs.
        /// No properties exist yet, so nothing is migrated or reindexed.
        /// </summary>
        internal void SetInitialStorageConversions(IEnumerable<StorageConversion> conversions)
        {
            foreach (StorageConversion conversion in conversions)
            {
                ValidateStorageConversion(conversion, nameof(conversions));
                ClaimReplayIdentity(conversion);
                storageConversions[conversion.ModelType] = conversion;
            }
        }

        internal void RegisterStorageConversion(StorageConversion conversion)
        {
            ValidateStorageConversion(conversion, nameof(conversion));
            ClaimReplayIdentity(conversion);
            storageConversions.TryGetValue(conversion.ModelType, out StorageConversion? oldConversion);

            IEnumerable<Property> properties = DatastoreModel.Entities.SelectMany(entity => entity.Properties.Cast<Property>())
                .Concat(DatastoreModel.Relations.SelectMany(relationship => relationship.Properties.Cast<Property>()));
            Property[] affected = properties.Where(property => property.PropertyType == PropertyType.Attribute &&
                !IsFrameworkTimestamp(property) && IsStoredThroughModelConversion(property, conversion.ModelType)).ToArray();
            foreach (Property property in affected)
            {
                Type propertyType = Nullable.GetUnderlyingType(property.SystemReturnType!) ?? property.SystemReturnType!;
                if (propertyType != conversion.ModelType)
                    EnsureItemConversionSupported(propertyType, conversion.ModelType, conversion);
            }
            PreflightBatchedStorageConversions(affected, oldConversion, conversion);
            foreach (Property property in affected)
            {
                MigratePropertyStorageConversion(property, oldConversion, conversion);
            }

            storageConversions[conversion.ModelType] = conversion;
            foreach (Property property in properties.Where(property => property.IsKey && IsStoredThroughModelConversion(property, conversion.ModelType)))
                property.ReindexTransactionKey();
        }

        /// <summary>
        /// Whether <paramref name="property"/> is stored through the model-wide conversion for <paramref name="modelType"/>: it has that type, or it is a
        /// <c>List</c> or <c>Dictionary</c> of it without a conversion of its own.
        /// </summary>
        private bool IsStoredThroughModelConversion(Property property, Type modelType)
        {
            if (property.ExplicitStorageConversion is not null || !UsesModelType(property.SystemReturnType, modelType))
                return false;
            Type type = Nullable.GetUnderlyingType(property.SystemReturnType!) ?? property.SystemReturnType!;
            return type == modelType || !storageConversions.ContainsKey(type);
        }

        private static bool ContainsBuiltInStorageType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(DateTime) || type == typeof(decimal) || type == typeof(Guid))
                return true;
            if (!type.IsGenericType)
                return false;
            Type definition = type.GetGenericTypeDefinition();
            return (definition == typeof(List<>) || definition == typeof(Dictionary<,>)) &&
                type.GetGenericArguments().Any(ContainsBuiltInStorageType);
        }

        internal void RemoveStorageConversion(Type modelType)
        {
            if (modelType is null)
                throw new ArgumentNullException(nameof(modelType));
            modelType = Nullable.GetUnderlyingType(modelType) ?? modelType;
            if (!storageConversions.TryGetValue(modelType, out StorageConversion? oldConversion))
                throw new InvalidOperationException($"No model-wide storage conversion is registered for '{modelType}'.");
            if (!HasDefaultStorage(modelType))
                throw new NotSupportedException($"The CLR type '{modelType}' has no supported native storage representation and cannot be migrated to an identity mapping.");

            IEnumerable<Property> properties = DatastoreModel.Entities.SelectMany(entity => entity.Properties.Cast<Property>())
                .Concat(DatastoreModel.Relations.SelectMany(relationship => relationship.Properties.Cast<Property>()));
            Property[] affected = properties.Where(property => property.PropertyType == PropertyType.Attribute &&
                !IsFrameworkTimestamp(property) && IsStoredThroughModelConversion(property, modelType)).ToArray();
            PreflightBatchedStorageConversions(affected, oldConversion, null);
            foreach (Property property in affected)
            {
                MigratePropertyStorageConversion(property, oldConversion, null);
            }

            storageConversions.Remove(modelType);
            foreach (Property property in properties.Where(property => property.IsKey && IsStoredThroughModelConversion(property, modelType)))
                property.ReindexTransactionKey();
        }

        internal StorageConversion? GetModelStorageConversion(Type? modelType)
        {
            if (modelType is null)
                return null;
            modelType = Nullable.GetUnderlyingType(modelType) ?? modelType;
            storageConversions.TryGetValue(modelType, out StorageConversion? conversion);
            return conversion;
        }

        /// <summary>Whether this database stores <paramref name="modelType"/> as itself, that is, a supported type mapping maps it to itself.</summary>
        internal bool IsNativeStorageType(Type? modelType)
        {
            if (modelType is null)
                return false;
            return nativeStorageTypes.Value.Contains(Nullable.GetUnderlyingType(modelType) ?? modelType);
        }

        /// <summary>Whether <paramref name="type"/> is a supported <c>List</c> whose items this database stores as themselves, so it is stored as a native list.</summary>
        internal bool IsNativeListStorageType(Type type)
        {
            if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(List<>) || !ConvertFromStoredTypeCache.ContainsKey(type))
                return false;
            Type itemType = type.GetGenericArguments()[0];
            return Nullable.GetUnderlyingType(itemType) is null && IsNativeStorageType(itemType);
        }

        /// <summary>Whether <paramref name="storageType"/> can be an item of a natively stored list or of a dictionary stored as JSON.</summary>
        private bool IsItemStorageType(Type storageType)
        {
            Type type = Nullable.GetUnderlyingType(storageType) ?? storageType;
            return type != typeof(byte[]) && IsNativeStorageType(type);
        }

        /// <summary>
        /// A <c>List</c> or <c>Dictionary</c> without a conversion of its own stores each item through the item type's conversion, so that conversion must store a single value.
        /// Blueprint41 doesn't nest lists: the developer registers a conversion for the collection type itself instead.
        /// A <c>Dictionary</c> key must also be Scalar: a key that changes in place or is stored differently for equal values breaks the dictionary.
        /// </summary>
        private void EnsureItemConversionSupported(Type collectionType, Type itemType, StorageConversion itemConversion)
        {
            itemType = Nullable.GetUnderlyingType(itemType) ?? itemType;
            if (!IsItemStorageType(itemConversion.StorageType))
                throw new NotSupportedException($"The type '{collectionType}' stores its items with the storage conversion for '{itemType}', which stores '{itemConversion.StorageType}'. " +
                    "Items of a List or Dictionary must be stored as a single value (bool, long, double or string). " +
                    $"Register a storage conversion for '{collectionType}' itself that stores a native list or a string, for example JSON.");

            Type[] arguments = collectionType.GetGenericArguments();
            bool isKey = collectionType.GetGenericTypeDefinition() == typeof(Dictionary<,>) && (Nullable.GetUnderlyingType(arguments[0]) ?? arguments[0]) == itemType;
            if (isKey && !(itemConversion.IsImmutable && itemConversion.IsDeterministic))
                throw new NotSupportedException($"The type '{collectionType}' uses '{itemType}' as its key, but the storage conversion '{itemConversion.GetType()}' isn't Scalar. " +
                    $"A Dictionary key must be immutable and stored deterministically: override {nameof(StorageConversion.IsImmutable)} and {nameof(StorageConversion.IsDeterministic)} " +
                    $"to return true when both hold, or register a storage conversion for '{collectionType}' itself.");
        }

        /// <summary>Whether <paramref name="modelType"/> can be stored without a storage conversion: a native type, or a non-[Flags] enum stored as text.</summary>
        internal bool HasDefaultStorage(Type? modelType) => IsNativeStorageType(modelType) || Conversion.IsTextEnum(modelType);

        private void ValidateStorageConversion(StorageConversion conversion, string parameterName)
        {
            if (conversion is null)
                throw new ArgumentNullException(parameterName);
            if (Nullable.GetUnderlyingType(conversion.ModelType) is not null)
                throw new ArgumentException("Register the non-nullable model type; nullable values use the same conversion.", parameterName);
            Type storageType = conversion.StorageType;
            bool nativeValue = Nullable.GetUnderlyingType(storageType) is null && IsNativeStorageType(storageType);
            if (!nativeValue && !IsNativeListStorageType(storageType))
                throw new NotSupportedException($"The storage type '{storageType}' is not stored natively by {DatastoreTechnology}. " +
                    "A storage conversion must store a type the database stores as itself, or a List of such a type.");

            Type conversionType = conversion.GetType();
            string identity = conversion.ReplayIdentity;
            if (string.IsNullOrWhiteSpace(identity))
                throw new ArgumentException($"Storage conversion '{conversionType}' must declare a {nameof(StorageConversion.ReplayIdentity)}.", parameterName);
            if (identity.StartsWith(ReservedReplayIdentityPrefix, StringComparison.Ordinal) && conversionType.Assembly != typeof(StorageConversion).Assembly)
                throw new ArgumentException($"Storage conversion '{conversionType}' uses replay identity '{identity}'; identities starting with '{ReservedReplayIdentityPrefix}' are reserved for Blueprint41 conversions.", parameterName);
            if (storageConversionIdentities.TryGetValue(identity, out Type? owner) && owner != conversionType)
                throw new InvalidOperationException($"Storage conversion '{conversionType}' uses replay identity '{identity}', which already belongs to '{owner}'. Each identity belongs to one conversion class.");
        }

        private void ClaimReplayIdentity(StorageConversion conversion) => storageConversionIdentities[conversion.ReplayIdentity] = conversion.GetType();

        private const string ReservedReplayIdentityPrefix = "bp41:";
        private readonly Dictionary<string, Type> storageConversionIdentities = new Dictionary<string, Type>(StringComparer.Ordinal);

        internal void ValidatePropertyStorageConversion(Property property, StorageConversion conversion, Type? modelType = null)
        {
            ValidatePropertyOwner(property);
            if (!ReferenceEquals(property.Parent.Parent, DatastoreModel))
                throw new InvalidOperationException("A property-specific storage conversion must be configured by its owning datastore model.");
            ValidateStorageConversion(conversion, nameof(conversion));
            if (property.PropertyType != PropertyType.Attribute || property.SystemReturnType is null)
                throw new NotSupportedException("Storage conversions can only be assigned to attribute properties.");
            modelType ??= property.SystemReturnType;
            if (modelType != conversion.ModelType)
                throw new ArgumentException($"The conversion model type '{conversion.ModelType}' does not match property '{property.Name}' type '{modelType}'.", nameof(conversion));
            if (IsFrameworkTimestamp(property))
                throw new InvalidOperationException($"Framework timestamp property '{property.Parent.Name}.{property.Name}' has a fixed storage representation.");
            ClaimReplayIdentity(conversion);
        }

        private void ValidatePropertyOwner(Property property)
        {
            if (property is null)
                throw new ArgumentNullException(nameof(property));
            if (!ReferenceEquals(property.Parent.Parent, DatastoreModel) && property.ExplicitStorageConversion is not null)
                throw new InvalidOperationException("The property-specific storage conversion belongs to a different datastore model than this persistence provider.");
        }

        internal StorageConversion? GetStorageConversion(Property property)
        {
            ValidatePropertyOwner(property);
            if (property.ExplicitStorageConversion is not null)
                return property.ExplicitStorageConversion;
            if (property.SystemReturnType is not null &&
                storageConversions.TryGetValue(Nullable.GetUnderlyingType(property.SystemReturnType) ?? property.SystemReturnType, out StorageConversion? conversion))
                return conversion;
            return null;
        }

        internal bool HasStorageConversion(Property property)
        {
            return IsFrameworkTimestamp(property) || GetStorageConversion(property) is not null;
        }

        internal bool HasIncompatibleStorageConversions(Property left, Property right)
        {
            ValidatePropertyOwner(left);
            ValidatePropertyOwner(right);
            bool leftTimestamp = IsFrameworkTimestamp(left);
            bool rightTimestamp = IsFrameworkTimestamp(right);
            if (leftTimestamp != rightTimestamp)
                return true;
            if (leftTimestamp)
                return false;

            StorageConversion? leftConversion = GetStorageConversion(left);
            StorageConversion? rightConversion = GetStorageConversion(right);
            if (left.SystemReturnType != right.SystemReturnType)
                return leftConversion is not null || rightConversion is not null;
            return (leftConversion is not null || rightConversion is not null) && !ReferenceEquals(leftConversion, rightConversion);
        }

        private object? MigrateStoredValue(Property property, Type modelType, object? stored, StorageConversion? oldConversion, StorageConversion? newConversion)
        {
            if (stored is null)
                return null;
            try
            {
                object model = DecodeStoredValue(modelType, stored, oldConversion)
                    ?? throw new InvalidOperationException("A non-null stored value was converted to null.");
                return EncodeModelValue(modelType, model, newConversion)
                    ?? throw new InvalidOperationException("A non-null model value was converted to null.");
            }
            catch (Exception error)
            {
                throw property.ConversionFailure("during storage migration", stored, error);
            }
        }

        private object? DecodeStoredValue(Type modelType, object? stored, StorageConversion? conversion)
        {
            if (stored is null)
                return null;
            Type underlying = Nullable.GetUnderlyingType(modelType) ?? modelType;
            StorageConversion? effective = ResolveConversion(underlying, conversion);
            if (effective is not null)
                return effective.FromStorageObject(stored) ?? throw new InvalidOperationException($"Storage conversion '{effective.GetType().FullName}' returned null for a non-null stored value.");
            if (Conversion.IsTextEnum(underlying))
                return Conversion.ParseEnumText(underlying, stored as string ?? Convert.ToString(stored, CultureInfo.InvariantCulture)!);

            if (underlying.IsGenericType)
            {
                Type definition = underlying.GetGenericTypeDefinition();
                if (definition == typeof(List<>))
                {
                    Type elementType = underlying.GetGenericArguments()[0];
                    StorageConversion? elementConversion = ResolveConversion(elementType, conversion);
                    var result = (IList)Activator.CreateInstance(underlying)!;
                    foreach (object? item in (IEnumerable)stored)
                        result.Add(DecodeStoredValue(elementType, item, elementConversion));
                    return result;
                }
                if (definition == typeof(Dictionary<,>) && stored is string json)
                {
                    Type[] types = underlying.GetGenericArguments();
                    StorageConversion? keyConversion = ResolveConversion(types[0], conversion);
                    StorageConversion? valueConversion = ResolveConversion(types[1], conversion);
                    Type keyStorage = GetDirectionalStoredType(types[0], keyConversion);
                    Type valueStorage = GetDirectionalStoredType(types[1], valueConversion);
                    Type storedDictionaryType = typeof(Dictionary<,>).MakeGenericType(keyStorage, valueStorage);
                    IDictionary? storedDictionary = (IDictionary?)Serializer.Deserialize(json, storedDictionaryType);
                    if (storedDictionary is null)
                        return null;

                    var result = (IDictionary)Activator.CreateInstance(underlying)!;
                    foreach (DictionaryEntry item in storedDictionary)
                    {
                        object? key = DecodeStoredValue(types[0], item.Key, keyConversion);
                        object? value = DecodeStoredValue(types[1], item.Value, valueConversion);
                        result.Add(key!, value);
                    }
                    return result;
                }
            }

            Conversion? converter;
            if (!ConvertFromStoredTypeCache.TryGetValue(underlying, out converter) || converter is null)
                return stored;
            return converter.Convert(stored);
        }

        private object? EncodeModelValue(Type modelType, object? modelValue, StorageConversion? conversion)
        {
            if (modelValue is null)
                return null;
            Type underlying = Nullable.GetUnderlyingType(modelType) ?? modelType;
            StorageConversion? effective = ResolveEncodeConversion(underlying, conversion);
            if (effective is not null)
                return effective.ToStorageObject(modelValue) ?? throw new InvalidOperationException($"Storage conversion '{effective.GetType().FullName}' returned null for a non-null model value.");
            if (Conversion.IsTextEnum(underlying))
                return Conversion.GetEnumText(underlying, modelValue);

            if (underlying.IsGenericType)
            {
                Type definition = underlying.GetGenericTypeDefinition();
                if (definition == typeof(List<>))
                {
                    Type elementType = underlying.GetGenericArguments()[0];
                    StorageConversion? elementConversion = ResolveEncodeConversion(elementType, conversion);
                    var result = new List<object?>();
                    foreach (object? item in (IEnumerable)modelValue)
                        result.Add(EncodeModelValue(elementType, item, elementConversion));
                    return result;
                }
                if (definition == typeof(Dictionary<,>) && modelValue is IDictionary modelDictionary)
                {
                    Type[] types = underlying.GetGenericArguments();
                    StorageConversion? keyConversion = ResolveEncodeConversion(types[0], conversion);
                    StorageConversion? valueConversion = ResolveEncodeConversion(types[1], conversion);
                    var result = new Dictionary<object, object?>();
                    foreach (DictionaryEntry item in modelDictionary)
                        result.Add(EncodeModelValue(types[0], item.Key, keyConversion)!, EncodeModelValue(types[1], item.Value, valueConversion));
                    return result.ToJson();
                }
            }

            Conversion? converter;
            if (!ConvertToStoredTypeCache.TryGetValue(underlying, out converter) || converter is null)
                return modelValue;
            return converter.Convert(modelValue);
        }

        private StorageConversion? ResolveConversion(Type modelType, StorageConversion? overrideConversion)
        {
            Type underlying = Nullable.GetUnderlyingType(modelType) ?? modelType;
            if (overrideConversion is not null && overrideConversion.ModelType == underlying)
                return overrideConversion;
            storageConversions.TryGetValue(underlying, out StorageConversion? registered);
            return registered;
        }

        private StorageConversion? ResolveEncodeConversion(Type modelType, StorageConversion? overrideConversion)
        {
            Type underlying = Nullable.GetUnderlyingType(modelType) ?? modelType;
            return overrideConversion is not null && overrideConversion.ModelType == underlying
                ? overrideConversion
                : null;
        }

        private Type GetDirectionalStoredType(Type modelType, StorageConversion? conversion)
{
            Type underlying = Nullable.GetUnderlyingType(modelType) ?? modelType;
            if (conversion is not null)
            {
                Type storageType = conversion.StorageType;
                return Nullable.GetUnderlyingType(modelType) is not null && storageType.IsValueType
                    ? typeof(Nullable<>).MakeGenericType(storageType)
                    : storageType;
            }
            if (Conversion.IsTextEnum(underlying))
                return typeof(string);
            Conversion? converter;
            if (ConvertFromStoredTypeCache.TryGetValue(underlying, out converter) && converter is not null)
                return Nullable.GetUnderlyingType(modelType) is not null && converter.FromType.IsValueType
                    ? typeof(Nullable<>).MakeGenericType(converter.FromType)
                    : converter.FromType;
            return modelType;
        }

        private static bool UsesModelType(Type? type, Type modelType)
        {
            if (type is null)
                return false;
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == modelType)
                return true;
            if (!type.IsGenericType)
                return false;
            Type definition = type.GetGenericTypeDefinition();
            return (definition == typeof(List<>) || definition == typeof(Dictionary<,>)) &&
                type.GetGenericArguments().Any(argument => UsesModelType(argument, modelType));
        }

        private void PreflightBatchedStorageConversions(IReadOnlyCollection<Property> properties, StorageConversion? oldConversion, StorageConversion? newConversion)
        {
            if (!DatastoreModel.IsRunningBatchedUpgradeScript || !DatastoreModel.Parser.ShouldExecute || IsVoidProvider)
                return;
            if (properties.Count == 0)
                throw new NotSupportedException("A batched model-wide storage conversion must affect at least one property so its operation is replayable.");

            foreach (Property property in properties)
            {
                EnsureBatchedConversionSupported(property);
                Type modelType = property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Parent.Name}.{property.Name}' has no CLR type.");
                GetBatchedConversionSignature(property, modelType, modelType, oldConversion, newConversion, IdentityDirection);
            }

            foreach (Property property in properties)
                PreflightBatchedConversionSchema(property);
        }

        private void PreflightBatchedConversionSchema(Property property)
        {
            if (IsMemgraph && property.Parent is Relationship && (property.IsKey || property.IndexType == IndexType.Unique))
                throw new NotSupportedException("Recoverable Memgraph relationship conversions support indexes only; relationship uniqueness and keys are unsupported.");
            if (IsNeo4j && Major >= 5)
            {
                var features = property.Parent is Entity ? NodePropertyFeatures : RelationshipPropertyFeatures;
                if (property.IsKey && !property.Nullable && features.Key && features.Exists)
                    throw new NotSupportedException("Non-nullable keys cannot safely be reconstructed by current reconciliation.");
            }
            if (property.Parent is Relationship relationship)
                PreflightUniqueRelationshipScope(property, relationship);
        }

        private void RemoveBatchedConversionSchema(Property property, UpgradeLock upgradeLock)
        {
            upgradeLock.Renew();
            DatastoreModel.InvalidateSchemaInfo();
            DatastoreModel.GetSchemaInfo().RemoveIndexesAndContraints(property);
        }

        private void PreflightUniqueRelationshipScope(Property property, Relationship relationship)
        {
            var features = RelationshipPropertyFeatures;
            bool unique = property.IsKey
                ? features.Key || features.Unique
                : property.IndexType == IndexType.Unique && features.Unique;
            if (!unique)
                return;

            (string match, string variable, string condition) = GetMigrationPattern(property);
            string type = relationship.Neo4JRelationshipType.Replace("`", "``");
            string scope = condition.Length == 0 ? string.Empty : " WHERE " + condition;
            using (NewTransaction(ReadWriteMode.ReadOnly))
            {
                long allRelationships = RunConversionStatement($"MATCH ()-[rel:`{type}`]->() RETURN count(rel) AS Count").First()["Count"].As<long>();
                long modeledRelationships = RunConversionStatement($"{match}{scope} RETURN count({variable}) AS Count").First()["Count"].As<long>();
                if (allRelationships != modeledRelationships)
                    throw new NotSupportedException($"Batched conversion for unique relationship property '{relationship.Name}.{property.Name}' cannot safely restore its constraint because only {modeledRelationships} of {allRelationships} relationships of type '{relationship.Neo4JRelationshipType}' are in the modeled endpoint scope.");
            }
        }

        internal void MigratePropertyStorageConversion(Property property, StorageConversion? oldConversion, StorageConversion? newConversion, int batchSize = 100)
        {
            if (property is null)
                throw new ArgumentNullException(nameof(property));
            if (IsFrameworkTimestamp(property) || !DatastoreModel.Parser.ShouldExecute || IsVoidProvider)
                return;

            Type modelType = property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Parent.Name}.{property.Name}' has no CLR type.");
            if (oldConversion is null && newConversion is null)
                return;

            string? signature = DatastoreModel.IsRunningBatchedUpgradeScript
                ? GetBatchedConversionSignature(property, modelType, modelType, oldConversion, newConversion, IdentityDirection)
                : null;
            MigratePropertyValues(property, stored => MigrateStoredValue(property, modelType, stored, oldConversion, newConversion), signature, batchSize);
        }

        /// <summary>
        /// Migrates the stored values of a property to a new CLR type: decode with <paramref name="oldConversion"/>, apply <paramref name="convert"/>
        /// and encode with <paramref name="newConversion"/>. <paramref name="replayIdentity"/> identifies <paramref name="convert"/> in batched scripts.
        /// </summary>
        internal void MigratePropertyType(Property property, Type sourceType, Type targetType, StorageConversion? oldConversion, StorageConversion? newConversion,
            Func<object, object?> convert, Func<string> replayIdentity, int batchSize = 100)
        {
            if (!DatastoreModel.Parser.ShouldExecute || IsVoidProvider)
                return;

            string? signature = DatastoreModel.IsRunningBatchedUpgradeScript
                ? GetBatchedConversionSignature(property, sourceType, targetType, oldConversion, newConversion, replayIdentity())
                : null;
            MigratePropertyValues(property, stored =>
            {
                try
                {
                    object source = DecodeStoredValue(sourceType, stored, oldConversion)
                        ?? throw new InvalidOperationException("A non-null stored value was converted to null.");
                    object converted = convert(source)
                        ?? throw new InvalidOperationException("A non-null model value was converted to null.");
                    return EncodeModelValue(targetType, converted, newConversion)
                        ?? throw new InvalidOperationException("A non-null model value was converted to null.");
                }
                catch (Exception error)
                {
                    throw property.ConversionFailure("during type migration", stored, error);
                }
            }, signature, batchSize);
        }

        /// <summary>
        /// Replaces the stored enumeration value <paramref name="value"/> of <paramref name="property"/> with <paramref name="replacement"/>, or removes it when that is null.
        /// </summary>
        internal void ReplaceStoredEnumerationValue(Property property, string value, string? replacement, int batchSize = 100)
        {
            if (!DatastoreModel.Parser.ShouldExecute || IsVoidProvider)
                return;

            object oldStored = property.ConvertToStoredType(value) ?? throw new InvalidOperationException($"The enumeration value '{value}' has no stored representation.");
            object? newStored = replacement is null ? null : property.ConvertToStoredType(replacement);
            Type modelType = property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Parent.Name}.{property.Name}' has no CLR type.");
            StorageConversion? conversion = GetStorageConversion(property);
            string? signature = DatastoreModel.IsRunningBatchedUpgradeScript
                ? GetBatchedConversionSignature(property, modelType, modelType, conversion, conversion, ComposeMigrationIdentity("bp41:enum-remove", value, replacement ?? string.Empty))
                : null;
            MigratePropertyValues(property, stored => Equals(stored, oldStored) ? newStored : stored, signature, batchSize);
        }

        private void MigratePropertyValues(Property property, Func<object, object?> convert, string? replaySignature, int batchSize)
        {
            Func<object, object?> uncheckedConvert = convert;
            convert = stored =>
            {
                object? migrated = uncheckedConvert(stored);
                if (migrated is null && !property.Nullable)
                    throw property.ConversionFailure("during migration", stored, new InvalidOperationException("The mandatory property cannot be set to null."));
                return migrated;
            };

            string readCypher;
            string writeCypher;
            if (property.Parent is Entity entity)
            {
                string match;
                string condition;
                if (entity.IsVirtual)
                {
                    string[] labels = entity.GetDbNames("node");
                    if (labels.Length == 0)
                        return;
                    match = "MATCH (node)";
                    condition = "(" + string.Join(" OR ", labels) + ") AND ";
                }
                else
                {
                    match = $"MATCH (node:{entity.Label.Name})";
                    condition = string.Empty;
                }
                readCypher = $"{match} WHERE {condition}id(node) > $LastId RETURN id(node) AS Id, node.`{property.Name}` AS Value ORDER BY Id LIMIT {batchSize}";
                writeCypher = $"UNWIND $Batch AS map {match} WHERE {condition}id(node) = map['Id'] SET node.`{property.Name}` = map['New']";
            }
            else if (property.Parent is Relationship relationship)
            {
                string[] inLabels = relationship.InEntity.GetDbNames("source");
                string[] outLabels = relationship.OutEntity.GetDbNames("target");
                if (inLabels.Length == 0 || outLabels.Length == 0)
                    return;
                string match = $"MATCH (source)-[rel:{relationship.Neo4JRelationshipType}]->(target)";
                string condition = $"({string.Join(" OR ", inLabels)}) AND ({string.Join(" OR ", outLabels)})";
                readCypher = $"{match} WHERE {condition} AND id(rel) > $LastId RETURN id(rel) AS Id, rel.`{property.Name}` AS Value ORDER BY Id LIMIT {batchSize}";
                writeCypher = $"UNWIND $Batch AS map {match} WHERE {condition} AND id(rel) = map['Id'] SET rel.`{property.Name}` = map['New']";
            }
            else
            {
                throw new NotSupportedException($"Property '{property.Name}' cannot participate in a storage migration.");
            }

            if (batchSize < 1)
                throw new ArgumentOutOfRangeException(nameof(batchSize));

            if (DatastoreModel.IsRunningBatchedUpgradeScript)
            {
                RunBatchedPropertyValues(property, convert, replaySignature ?? throw new InvalidOperationException("Batched conversion requires a replay signature."), batchSize);
                return;
            }

            TransactionBase transaction = TransactionBase.RunningTransaction;
            if (!ReferenceEquals(transaction.Model, DatastoreModel))
                throw new InvalidOperationException("Storage migration requires the owning model's upgrade transaction.");

            long lastId = -1;
            while (true)
            {
                var batch = new List<Dictionary<string, object?>>();
                long nextLastId = lastId;
                foreach (Record item in Transaction.Run(readCypher, new Dictionary<string, object?> { ["LastId"] = lastId }).ToList())
                {
                    long id = item["Id"].As<long>();
                    nextLastId = Math.Max(nextLastId, id);
                    object? stored = item["Value"]?.As<object>();
                    if (stored is null)
                        continue;
                    object? migrated = convert(stored);
                    if (object.Equals(stored, migrated))
                        continue;
                    batch.Add(new Dictionary<string, object?>
                    {
                        ["Id"] = id,
                        ["New"] = migrated
                    });
                }

                if (nextLastId == lastId)
                    break;

                if (batch.Count > 0)
                    Transaction.Run(writeCypher, new Dictionary<string, object?> { ["Batch"] = batch }).Consume();
                lastId = nextLastId;
            }
        }

        private const string IdentityDirection = "identity";

        private string GetBatchedConversionSignature(Property property, Type sourceType, Type targetType, StorageConversion? oldConversion, StorageConversion? newConversion, string direction)
        {
            (string match, string variable, string condition) = GetMigrationPattern(property);
            var features = property.Parent is Entity ? NodePropertyFeatures : RelationshipPropertyFeatures;
            string[] entities = property.Parent.GetSubclassesOrSelf().Select(entity => ComposeMigrationIdentity(
                entity.Name, entity.Neo4jName, entity.IsAbstract.ToString(), entity.IsVirtual.ToString(),
                entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name).ToString(CultureInfo.InvariantCulture),
                entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name && ReferenceEquals(item, property)).ToString(CultureInfo.InvariantCulture)))
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string schema = ComposeMigrationIdentity(property.Nullable.ToString(), property.IsKey.ToString(), property.IndexType.ToString(),
                features.Index.ToString(), features.Unique.ToString(), features.Exists.ToString(), features.Key.ToString(),
                ComposeMigrationIdentity(entities));
            return ComposeMigrationIdentity("migration-v2", property.Parent.Name, property.Name, match, variable, condition, schema,
                GetStoragePipelineReplayIdentity(sourceType, oldConversion, decode: true),
                direction, GetStoragePipelineReplayIdentity(targetType, newConversion, decode: false));
        }

        private string GetStoragePipelineReplayIdentity(Type modelType, StorageConversion? policy, bool decode)
        {
            Type underlying = Nullable.GetUnderlyingType(modelType) ?? modelType;
            string typeIdentity = Conversion.GetStableTypeName(modelType);
            StorageConversion? effective = decode ? ResolveConversion(underlying, policy) : ResolveEncodeConversion(underlying, policy);
            if (effective is not null)
                return ComposeMigrationIdentity(typeIdentity, effective.ReplayIdentity);
            if (Conversion.IsTextEnum(underlying))
                return ComposeMigrationIdentity(typeIdentity, "bp41:enum-text");

            if (underlying.IsGenericType)
            {
                Type definition = underlying.GetGenericTypeDefinition();
                if (definition == typeof(List<>) || definition == typeof(Dictionary<,>))
                {
                    string[] parts = underlying.GetGenericArguments().Select(argument => GetStoragePipelineReplayIdentity(argument, policy, decode)).ToArray();
                    return ComposeMigrationIdentity(new[] { typeIdentity }.Concat(parts).ToArray());
                }
            }

            Dictionary<Type, Conversion?> cache = decode ? ConvertFromStoredTypeCache : ConvertToStoredTypeCache;
            if (cache.TryGetValue(underlying, out Conversion? converter) && converter is not null)
                return ComposeMigrationIdentity(typeIdentity, converter.GetReplayIdentity());
            return ComposeMigrationIdentity(typeIdentity, "native");
        }

        private static string ComposeMigrationIdentity(params string[] values) => string.Concat(values.Select(value => value.Length.ToString(CultureInfo.InvariantCulture) + ":" + value));

        private (string Version, string Fingerprint) GetCurrentConversionScriptIdentity()
        {
            DatastoreModel.UpgradeScript script = DatastoreModel.CurrentUpgradeScript
                ?? throw new InvalidOperationException("Batched conversion requires an active upgrade script identity.");
            return GetConversionScriptIdentity(script);
        }

        internal (string Version, string Fingerprint) GetConversionScriptIdentity(DatastoreModel.UpgradeScript script)
        {
            string version = string.Join(".", script.Major.ToString(CultureInfo.InvariantCulture), script.Minor.ToString(CultureInfo.InvariantCulture), script.Patch.ToString(CultureInfo.InvariantCulture));
            MethodInfo method = script.IdentityMethod;
            string bodyHash = GetConversionScriptBodyFingerprint(method);
            string methodSignature = ComposeMigrationIdentity(new[] { method.ReturnType.AssemblyQualifiedName ?? method.ReturnType.FullName ?? method.ReturnType.Name }
                .Concat(method.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName ?? parameter.ParameterType.FullName ?? parameter.ParameterType.Name)).ToArray());
            string fingerprint = string.Join("|", script.Name, script.IsBatched, script.IsDataMigration, method.DeclaringType?.AssemblyQualifiedName ?? string.Empty,
                method.Name, methodSignature, method.Module.ModuleVersionId.ToString("N"), method.MetadataToken.ToString(CultureInfo.InvariantCulture), bodyHash);
            return (version, fingerprint);
        }

        internal static string GetConversionScriptBodyFingerprint(MethodInfo method)
        {
            MethodBody body = method.GetMethodBody()
                ?? throw new NotSupportedException("Batched conversion requires an upgrade script with an inspectable method body.");
            byte[] il = body.GetILAsByteArray()
                ?? throw new NotSupportedException("Batched conversion requires an upgrade script with an inspectable method body.");
            var parts = new List<string>
            {
                "il:" + Convert.ToBase64String(il),
                "init-locals:" + body.InitLocals,
                "max-stack:" + body.MaxStackSize.ToString(CultureInfo.InvariantCulture),
                "local-signature:" + body.LocalSignatureMetadataToken.ToString(CultureInfo.InvariantCulture)
            };
            foreach (LocalVariableInfo local in body.LocalVariables)
                parts.Add(ComposeMigrationIdentity("local", local.LocalIndex.ToString(CultureInfo.InvariantCulture),
                    local.LocalType.AssemblyQualifiedName ?? local.LocalType.FullName ?? local.LocalType.Name, local.IsPinned.ToString()));
            foreach (ExceptionHandlingClause clause in body.ExceptionHandlingClauses)
                parts.Add(ComposeMigrationIdentity("exception", ((int)clause.Flags).ToString(CultureInfo.InvariantCulture),
                    clause.TryOffset.ToString(CultureInfo.InvariantCulture), clause.TryLength.ToString(CultureInfo.InvariantCulture),
                    clause.HandlerOffset.ToString(CultureInfo.InvariantCulture), clause.HandlerLength.ToString(CultureInfo.InvariantCulture),
                    (clause.Flags == ExceptionHandlingClauseOptions.Filter ? clause.FilterOffset : -1).ToString(CultureInfo.InvariantCulture),
                    clause.Flags == ExceptionHandlingClauseOptions.Clause ? clause.CatchType?.AssemblyQualifiedName ?? string.Empty : string.Empty));

            using SHA256 sha256 = SHA256.Create();
            byte[] bodyIdentity = Encoding.UTF8.GetBytes(ComposeMigrationIdentity(parts.ToArray()));
            return BitConverter.ToString(sha256.ComputeHash(bodyIdentity)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private void EnsureBatchedConversionSupported(Property property)
        {
            bool supportedNode = property.Parent is Entity && (IsMemgraph || (IsNeo4j && Major >= 5));
            bool supportedRelationship = property.Parent is Relationship && ((IsNeo4j && Major >= 5) || (IsMemgraph && RelationshipPropertyFeatures.Index));
            if (!supportedNode && !supportedRelationship)
                throw new NotSupportedException("Recoverable batched conversion schema handling supports Neo4j 5+ node or relationship properties, and Memgraph node or indexed relationship properties.");
        }

        private void RunBatchedPropertyValues(Property property, Func<object, object?> convert, string signature, int batchSize)
        {
            if (!DatastoreModel.IsRunningBatchedUpgradeScript)
                throw new InvalidOperationException("Batched conversion requires an active batched upgrade script.");
            EnsureBatchedConversionSupported(property);
            if (batchSize < 1)
                throw new ArgumentOutOfRangeException(nameof(batchSize));

            UpgradeLock upgradeLock = UpgradeLock.CurrentFor(DatastoreModel)
                ?? throw new InvalidOperationException("Batched conversion requires the owning model's active upgrade lock.");
            var identity = GetCurrentConversionScriptIdentity();
            var progress = upgradeLock.Recovery.GetConversionProgress(identity.Version, identity.Fingerprint, signature);
            string? phase = progress.Phase;
            if (phase == "Phase2")
                RemoveBatchedConversionSchema(property, upgradeLock);
            PreflightBatchedConversionSchema(property);
            if (progress.IsNew)
            {
                if (HasTemporaryProperty(property, progress.TemporaryProperty))
                    throw new InvalidOperationException("The batched conversion temporary property already exists.");
                upgradeLock.Recovery.StartConversion(progress.OperationKey, identity.Version, identity.Fingerprint, signature);
                phase = "Phase1";
            }
            if (phase == "Phase1")
            {
                RunConversionCopyPhase(property, progress.TemporaryProperty, convert, batchSize);
                ValidateBatchedConversionUniqueness(property, progress.TemporaryProperty);
                RemoveBatchedConversionSchema(property, upgradeLock);
                upgradeLock.Recovery.SetConversionPhase(progress.OperationKey, identity.Version, signature, "Phase2");
                phase = "Phase2";
            }
            if (phase == "Phase2")
            {
                RunConversionPromotionPhase(property, progress.TemporaryProperty, batchSize);
                upgradeLock.Recovery.SetConversionPhase(progress.OperationKey, identity.Version, signature, "Done");
            }
        }

        private void ValidateBatchedConversionUniqueness(Property property, string temporaryProperty)
        {
            IEntity parent = property.Parent;
            var features = parent is Entity ? NodePropertyFeatures : RelationshipPropertyFeatures;
            foreach (IEntity affected in parent.GetSubclassesOrSelf().Where(item => !item.IsVirtual && !item.IsAbstract))
            {
                bool unique = property.IsKey
                    ? features.Key || features.Unique
                    : property.IndexType == IndexType.Unique && features.Unique;
                if (!unique)
                    continue;

                string name = affected.Neo4jName.Replace("`", "``");
                string temporary = temporaryProperty.Replace("`", "``");
                string query = affected is Entity
                    ? $"MATCH (node:`{name}`) WHERE node.`{temporary}` IS NOT NULL WITH node.`{temporary}` AS value RETURN count(*) AS Count, count(DISTINCT value) AS DistinctCount"
                    : $"MATCH ()-[rel:`{name}`]-() WHERE rel.`{temporary}` IS NOT NULL WITH rel.`{temporary}` AS value RETURN count(*) AS Count, count(DISTINCT value) AS DistinctCount";
                using (NewTransaction(ReadWriteMode.ReadOnly))
                {
                    List<Record> records = RunConversionStatement(query).ToList();
                    if (records.Count != 1)
                        throw new InvalidOperationException("The batched conversion uniqueness check did not return exactly one result.");
                    long count = records[0]["Count"].As<long>();
                    long distinctCount = records[0]["DistinctCount"].As<long>();
                    if (count != distinctCount)
                        throw new InvalidOperationException($"Batched conversion for '{property.Parent.Name}.{property.Name}' would violate its unique schema on '{affected.Name}'.");
                }
            }
        }

        private void RunConversionCopyPhase(Property property, string temporaryProperty, Func<object, object?> convert, int batchSize)
        {
            if (batchSize < 1)
                throw new ArgumentOutOfRangeException(nameof(batchSize));
            (string Match, string Variable, string Condition) = GetMigrationPattern(property);
            string source = $"{Variable}.`{property.Name.Replace("`", "``")}`";
            string temporary = $"{Variable}.`{temporaryProperty.Replace("`", "``")}`";
            string copied = $"{Variable}.`{CopiedFlag(temporaryProperty).Replace("`", "``")}`";
            string where = Condition.Length == 0 ? string.Empty : Condition + " AND ";
            string readCypher = $"{Match} WHERE {where}{source} IS NOT NULL AND {copied} IS NULL AND id({Variable}) > $LastId RETURN id({Variable}) AS Id, {source} AS Value ORDER BY Id LIMIT {batchSize}";
            string writeCypher = $"UNWIND $Batch AS map {Match} WHERE {where}id({Variable}) = map['Id'] AND {source} IS NOT NULL AND {copied} IS NULL SET {temporary} = map['New'], {copied} = true";

            long lastId = -1;
            while (true)
            {
                using (NewTransaction(ReadWriteMode.ReadWrite))
                {
                    List<Record> records = RunConversionStatement(readCypher, new Dictionary<string, object?> { ["LastId"] = lastId }).ToList();
                    if (records.Count == 0)
                        break;

                    var batch = new List<Dictionary<string, object?>>();
                    long nextLastId = lastId;
                    foreach (Record item in records)
                    {
                        long id = item["Id"].As<long>();
                        nextLastId = Math.Max(nextLastId, id);
                        object stored = item["Value"].As<object>() ?? throw new InvalidOperationException("A stored source value unexpectedly decoded to null.");
                        object? migrated = convert(stored);
                        batch.Add(new Dictionary<string, object?> { ["Id"] = id, ["New"] = migrated });
                    }

                    RunConversionStatement(writeCypher, new Dictionary<string, object?> { ["Batch"] = batch }).Consume();
                    Transaction.Commit();
                    lastId = nextLastId;
                }
            }
        }

        private void RunConversionPromotionPhase(Property property, string temporaryProperty, int batchSize)
        {
            if (batchSize < 1)
                throw new ArgumentOutOfRangeException(nameof(batchSize));
            (string Match, string Variable, string Condition) = GetMigrationPattern(property);
            string source = $"{Variable}.`{property.Name.Replace("`", "``")}`";
            string temporary = $"{Variable}.`{temporaryProperty.Replace("`", "``")}`";
            string copied = $"{Variable}.`{CopiedFlag(temporaryProperty).Replace("`", "``")}`";
            string where = Condition.Length == 0 ? string.Empty : Condition + " AND ";
            string readCypher = $"{Match} WHERE {where}{copied} IS NOT NULL AND id({Variable}) > $LastId RETURN id({Variable}) AS Id ORDER BY Id LIMIT {batchSize}";
            // A copied null leaves the temporary property absent, so the promotion then removes the source property.
            string promoteCypher = $"UNWIND $Batch AS map {Match} WHERE {where}id({Variable}) = map['Id'] AND {copied} IS NOT NULL SET {source} = {temporary} REMOVE {temporary}, {copied}";

            long lastId = -1;
            while (true)
            {
                using (NewTransaction(ReadWriteMode.ReadWrite))
                {
                    List<Record> records = RunConversionStatement(readCypher, new Dictionary<string, object?> { ["LastId"] = lastId }).ToList();
                    if (records.Count == 0)
                        break;

                    var batch = new List<Dictionary<string, object?>>();
                    long nextLastId = lastId;
                    foreach (Record item in records)
                    {
                        long id = item["Id"].As<long>();
                        nextLastId = Math.Max(nextLastId, id);
                        batch.Add(new Dictionary<string, object?> { ["Id"] = id });
                    }

                    RunConversionStatement(promoteCypher, new Dictionary<string, object?> { ["Batch"] = batch }).Consume();
                    Transaction.Commit();
                    lastId = nextLastId;
                }
            }
        }

        private bool HasTemporaryProperty(Property property, string temporaryProperty)
        {
            (string Match, string Variable, string Condition) = GetMigrationPattern(property);
            string where = Condition.Length == 0 ? string.Empty : Condition + " AND ";
            string temporary = $"{Variable}.`{temporaryProperty.Replace("`", "``")}`";
            string copied = $"{Variable}.`{CopiedFlag(temporaryProperty).Replace("`", "``")}`";
            using (NewTransaction(ReadWriteMode.ReadOnly))
            {
                List<Record> records = RunConversionStatement($"{Match} WHERE {where}({temporary} IS NOT NULL OR {copied} IS NOT NULL) RETURN count({Variable}) > 0 AS Exists").ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("The temporary-property collision check did not return exactly one result.");
                return records[0]["Exists"].As<bool>();
            }
        }

        /// <summary>Marks a row as copied; the temporary property alone cannot, because a value converted to null leaves it absent.</summary>
        private static string CopiedFlag(string temporaryProperty) => temporaryProperty + "_copied";

        private ResultCursor RunConversionStatement(string cypher, Dictionary<string, object?>? parameters = null)
        {
            Transaction transaction = Transaction.RunningTransaction;
            if (!ReferenceEquals(transaction.Model, DatastoreModel))
                throw new InvalidOperationException("Conversion statements require the owning model's transaction.");
            return transaction.RunIdempotentStatement(cypher, parameters);
        }

        private static (string Match, string Variable, string Condition) GetMigrationPattern(Property property)
        {
            if (property.Parent is Entity entity)
            {
                if (!entity.IsVirtual)
                    return ($"MATCH (node:{entity.Label.Name})", "node", string.Empty);
                string[] labels = entity.GetDbNames("node");
                if (labels.Length == 0)
                    return ("MATCH (node)", "node", "false");
                return ("MATCH (node)", "node", "(" + string.Join(" OR ", labels) + ")");
            }

            if (property.Parent is Relationship relationship)
            {
                string[] inLabels = relationship.InEntity.GetDbNames("source");
                string[] outLabels = relationship.OutEntity.GetDbNames("target");
                if (inLabels.Length == 0 || outLabels.Length == 0)
                    return ("MATCH (source)-[rel:" + relationship.Neo4JRelationshipType + "]->(target)", "rel", "false");
                string match = $"MATCH (source)-[rel:{relationship.Neo4JRelationshipType}]->(target)";
                return (match, "rel", $"({string.Join(" OR ", inLabels)}) AND ({string.Join(" OR ", outLabels)})");
            }

            throw new NotSupportedException($"Property '{property.Name}' cannot participate in a storage migration.");
        }

        internal static bool IsFrameworkTimestamp(Property property)
        {
            if (property.IsRowVersion)
                return true;
            return property.Parent is Relationship relationship &&
                (property.Name == relationship.CreationDate ||
                 (relationship.IsTimeDependent && (property.Name == relationship.StartDate || property.Name == relationship.EndDate)));
        }

        public object? ConvertToStoredType(Property property, object? value)
        {
            ValidatePropertyOwner(property);
            if (ReferenceEquals(property.Parent.Parent, DatastoreModel))
                return property.ConvertToStoredType(value);
            if (IsFrameworkTimestamp(property))
                return value is null ? null : Conversion<DateTime, long>.Convert((DateTime)value);
            StorageConversion? conversion = GetStorageConversion(property);
            if (conversion is not null)
                return conversion.ToStorageObject(value);
            return ConvertToStoredType(property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Name}' has no CLR type."), value);
        }

        public object? ConvertFromStoredType(Property property, object? value)
        {
            ValidatePropertyOwner(property);
            if (ReferenceEquals(property.Parent.Parent, DatastoreModel))
                return property.ConvertFromStoredType(value);
            if (IsFrameworkTimestamp(property))
                return value is null ? null : Conversion<long, DateTime>.Convert((long)value);
            StorageConversion? conversion = GetStorageConversion(property);
            if (conversion is not null)
                return conversion.FromStorageObject(value);
            return ConvertFromStoredType(property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Name}' has no CLR type."), value);
        }

        public object? ConvertToStoredType<TValue>(TValue value)
        {
            return ConvertToStoredType(typeof(TValue), value);
        }

        public object? ConvertToStoredType(Type returnType, object? value)
        {
            if (returnType is null)
                return value;

            if (storageConversions.TryGetValue(Nullable.GetUnderlyingType(returnType) ?? returnType, out StorageConversion? storageConversion))
                return storageConversion.ToStorageObject(value);

            // Text that is already stored passes through unchanged, so an unread (possibly invalid) value is written back as it was read.
            if (Conversion.IsTextEnum(returnType))
                return value is null or string ? value : Conversion.GetEnumText(Nullable.GetUnderlyingType(returnType) ?? returnType, value);

            Conversion? converter = null;
            bool mapped = !ContainsBuiltInStorageType(returnType) && ConvertToStoredTypeCache.TryGetValue(returnType, out converter);
            if (!mapped)
                converter = null;
            Type? collectionStorage = mapped ? converter?.ToType : GetRegisteredCollectionStorageType(returnType);
            if (value is null)
                return converter is null ? null : converter.Convert(value);
            if (converter is null && collectionStorage is null)
            {
                if (GetStoredType(returnType) is null)
                    throw new NotSupportedException($"The CLR type '{returnType}' has no registered storage conversion or supported native representation.");
                return value;
            }

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(List<>) && collectionStorage == typeof(List<object>))
            {
                Type elementType = returnType.GetGenericArguments()[0];
                var result = new List<object?>();
                foreach (object? item in (IList)value)
                    result.Add(ConvertToStoredType(elementType, item));
                return result;
            }

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Dictionary<,>) && collectionStorage == typeof(string))
            {
                Type[] types = returnType.GetGenericArguments();
                var result = new Dictionary<object, object?>();
                foreach (DictionaryEntry item in (IDictionary)value)
                    result.Add(ConvertToStoredType(types[0], item.Key)!, ConvertToStoredType(types[1], item.Value));
                return result.ToJson();
            }

            return converter!.Convert(value);
        }

        public TReturnType ConvertFromStoredType<TReturnType>(object? value)
        {
            return (TReturnType)ConvertFromStoredType(typeof(TReturnType), value)!;
        }

        public object? ConvertFromStoredType(Type returnType, object? value)
        {
            if (returnType is null)
                return value;

            if (storageConversions.TryGetValue(Nullable.GetUnderlyingType(returnType) ?? returnType, out StorageConversion? storageConversion))
                return storageConversion.FromStorageObject(value);

            if (Conversion.IsTextEnum(returnType))
                return value is null ? null : Conversion.ParseEnumText(Nullable.GetUnderlyingType(returnType) ?? returnType, value as string ?? Convert.ToString(value, CultureInfo.InvariantCulture)!);

            Conversion? converter = null;
            bool mapped = !ContainsBuiltInStorageType(returnType) && ConvertFromStoredTypeCache.TryGetValue(returnType, out converter);
            if (!mapped)
                converter = null;
            Type? collectionStorage = mapped ? converter?.FromType : GetRegisteredCollectionStorageType(returnType);
            if (value is null)
                return converter is null ? null : converter.Convert(value);
            if (converter is null && collectionStorage is null)
            {
                if (GetStoredType(returnType) is null)
                    throw new NotSupportedException($"The CLR type '{returnType}' has no registered storage conversion or supported native representation.");
                return value;
            }

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(List<>) && collectionStorage == typeof(List<object>))
            {
                Type elementType = returnType.GetGenericArguments()[0];
                var result = (IList)Activator.CreateInstance(returnType)!;
                foreach (object? item in (IEnumerable)value)
                    result.Add(ConvertFromStoredType(elementType, item));
                return result;
            }

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Dictionary<,>) && collectionStorage == typeof(string))
            {
                Type[] types = returnType.GetGenericArguments();
                Type keyStorageType = GetStoredType(types[0]) ?? throw new NotSupportedException($"The dictionary key type '{types[0]}' is not supported by the storage provider.");
                Type valueStorageType = GetStoredType(types[1]) ?? throw new NotSupportedException($"The dictionary value type '{types[1]}' is not supported by the storage provider.");
                Type storedDictionaryType = typeof(Dictionary<,>).MakeGenericType(keyStorageType, valueStorageType);
                var stored = (IDictionary?)Serializer.Deserialize((string)value, storedDictionaryType);
                if (stored is null)
                    return null;

                var result = (IDictionary)Activator.CreateInstance(returnType)!;
                foreach (DictionaryEntry item in stored)
                    result.Add(ConvertFromStoredType(types[0], item.Key)!, ConvertFromStoredType(types[1], item.Value));
                return result;
            }

            return converter!.Convert(value);
        }

        internal bool HasRegisteredStorageConversion(Type returnType)
        {
            return storageConversions.ContainsKey(Nullable.GetUnderlyingType(returnType) ?? returnType);
        }

        internal bool RequiresStorageConversion(Type returnType)
        {
            if (HasRegisteredStorageConversion(returnType) || Conversion.IsTextEnum(returnType))
                return true;
            if (GetRegisteredCollectionStorageType(returnType) is not null)
                return true;
            return (ConvertToStoredTypeCache.TryGetValue(returnType, out Conversion? toStored) && toStored is not null) ||
                (ConvertFromStoredTypeCache.TryGetValue(returnType, out Conversion? fromStored) && fromStored is not null);
        }

        internal bool RequiresStorageConversion(Property property)
        {
            return HasStorageConversion(property) || RequiresStorageConversion(property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Name}' has no CLR type."));
        }

        public Conversion? GetConverterToStoredType(Type returnType)
        {
            if (returnType is null)
                return null;

            Conversion? converter;
            ConvertToStoredTypeCache.TryGetValue(returnType, out converter);

            return converter;
        }

        public Conversion? GetConverterFromStoredType(Type returnType)
        {
            if (returnType is null)
                return null;

            Conversion? converter;
            ConvertFromStoredTypeCache.TryGetValue(returnType, out converter);

            return converter;
        }

        public Type? GetStoredType<TReturnType>()
        {
            return GetStoredType(typeof(TReturnType)) ?? typeof(TReturnType);
        }

        public Type? GetStoredType(Property property)
        {
            ValidatePropertyOwner(property);
            if (ReferenceEquals(property.Parent.Parent, DatastoreModel))
                return property.GetStoredType();
            Type modelType = property.SystemReturnTypeWithNullability ?? throw new InvalidOperationException($"Property '{property.Name}' has no CLR type.");
            if (IsFrameworkTimestamp(property))
                return property.Nullable ? typeof(long?) : typeof(long);

            StorageConversion? conversion = GetStorageConversion(property);
            if (conversion is null)
                return GetStoredType(modelType);

            Type storageType = conversion.StorageType;
            if (property.Nullable && property.SystemReturnType!.IsValueType && storageType.IsValueType)
                return typeof(Nullable<>).MakeGenericType(storageType);
            return storageType;
        }

        public Type? GetStoredType(Type returnType)
        {
            Type? underlyingType = Nullable.GetUnderlyingType(returnType);
            if (storageConversions.TryGetValue(underlyingType ?? returnType, out StorageConversion? storageConversion))
            {
                Type storageType = storageConversion.StorageType;
                return underlyingType is not null && storageType.IsValueType ? typeof(Nullable<>).MakeGenericType(storageType) : storageType;
            }
            if (ContainsBuiltInStorageType(returnType))
                return GetRegisteredCollectionStorageType(returnType);
            if (IsNativeStorageType(returnType))
                return returnType;
            if (Conversion.IsTextEnum(returnType))
                return typeof(string);

            Conversion? converter;
            if (!ConvertFromStoredTypeCache.TryGetValue(returnType, out converter))
                return GetRegisteredCollectionStorageType(returnType);

            return converter?.FromType ?? returnType;
        }

        private Type? GetRegisteredCollectionStorageType(Type type)
        {
            if (!type.IsGenericType)
                return null;
            Type definition = type.GetGenericTypeDefinition();
            if (definition != typeof(List<>) && definition != typeof(Dictionary<,>))
                return null;
            Type[] arguments = type.GetGenericArguments();
            if (!arguments.Any(argument => storageConversions.ContainsKey(Nullable.GetUnderlyingType(argument) ?? argument) || (definition == typeof(List<>) && argument.IsEnum && Conversion.IsTextEnum(argument))))
                return null;
            foreach (Type argument in arguments)
            {
                if (storageConversions.TryGetValue(Nullable.GetUnderlyingType(argument) ?? argument, out StorageConversion? itemConversion))
                    EnsureItemConversionSupported(type, argument, itemConversion);
                Type? stored = GetStoredType(argument);
                if (stored is null || !IsItemStorageType(stored))
                    return null;
            }
            return definition == typeof(List<>) ? typeof(List<object>) : typeof(string);
        }

        #endregion Conversion

        #region Factory

        public DatastoreModel DatastoreModel { get; private set; }

        internal virtual NodePersistenceProvider NodePersistenceProvider => GetOrInit(ref _nodePersistenceProvider, delegate ()
        {
            return new NodePersistenceProvider(DatastoreModel);
        });
        private protected NodePersistenceProvider? _nodePersistenceProvider = null;

        internal virtual RelationshipPersistenceProvider RelationshipPersistenceProvider => GetOrInit(ref _relationshipPersistenceProvider, delegate ()
        {
            return new RelationshipPersistenceProvider(DatastoreModel);
        });
        private protected RelationshipPersistenceProvider? _relationshipPersistenceProvider = null;

        internal virtual RefactorTemplates Templates => GetOrInit(ref _templates, delegate ()
        {
            if (IsNeo4j)
            {
                if (Major >= 5 || IsVoidProvider)
                    return new RefactorTemplates_Neo4jV5(DatastoreModel);
                else if (Major == 4)
                    return new RefactorTemplates_Neo4jV4(DatastoreModel);
            }
            else if (IsMemgraph)
            {
                return new RefactorTemplates_MemgraphV1(DatastoreModel);
            }
            throw new NotSupportedException();
        });
        private protected RefactorTemplates? _templates = null;

        internal virtual SchemaInfo GetSchemaInfo() 
        {
            if (IsNeo4j)
            {
                if (Major >= 5 || IsVoidProvider)
                    return new SchemaInfo_Neo4jV5(DatastoreModel);
                else if (Major == 4)
                    return new SchemaInfo_Neo4jV4(DatastoreModel);
            }
            else if (IsMemgraph)
            {
                return new SchemaInfo_MemgraphV1(DatastoreModel);
            }
            throw new NotSupportedException();
        }

        internal virtual QueryTranslator Translator => GetOrInit(ref _translator, delegate ()
        {
            if (IsNeo4j)
            {
                if (Major >= 5 || IsVoidProvider)
                    return new Neo4jQueryTranslatorV5(DatastoreModel);
                else if (Major == 4)
                    return new Neo4jQueryTranslatorV4(DatastoreModel);
            }
            else if (IsMemgraph)
            {
                return new MemgraphQueryTranslatorV1(DatastoreModel);
            }
            throw new NotSupportedException();
        });
        private protected QueryTranslator? _translator = null;

        private protected T GetOrInit<T>([NotNull] ref T? value, Func<T> initializer)
            where T : class
        {
            if (value is not null)
                return value;

            lock (_syncObject)
            {
                if (value is null)
                    value = initializer.Invoke();
            }
            return value;
        }
        private static readonly object _syncObject = new object();

        #endregion Factory
     }
}