using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Threading.Tasks;

using Force.Crc32;

using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Refactoring;
using Blueprint41.Refactoring.Schema;

using model = Blueprint41.Model;
using Blueprint41.Blocking;

namespace Blueprint41
{
    public abstract partial class DatastoreModel : IRefactorGlobal, IDatastoreUnitTesting
    {
        protected DatastoreModel()
        {
            Parser = new Parser(this);
            Entities = new EntityCollection(this);
            Relations = new RelationshipCollection(this);
            Interfaces = new InterfaceCollection(this);
            Enumerations = new EnumerationCollection(this);
            FunctionalIds = new FunctionalIdCollection(this);
            SubModels = new SubModelCollection(this);

            Labels = new model.LabelCollection();
            RelationshipTypes = new model.RelationshipTypeCollection();
        }

        /// <summary>
        /// The persistence provider registered with this data-store
        /// </summary>
        public abstract PersistenceProvider PersistenceProvider { get; }

        public abstract GDMS DatastoreTechnology { get; }
        internal Parser Parser { get; private set; }


        /// <summary>
        /// All entities in the data-store
        /// </summary>
        public EntityCollection       Entities      { get; private set; }

        /// <summary>
        /// All relationships in the data-store
        /// </summary>
        public RelationshipCollection Relations     { get; private set; }

        /// <summary>
        /// All interfaces in the data-store
        /// </summary>
        public InterfaceCollection    Interfaces    { get; private set; }

        /// <summary>
        /// All enumerations in the data-store
        /// </summary>
        public EnumerationCollection  Enumerations  { get; private set; }

        /// <summary>
        /// All functional ids in the data-store
        /// </summary>
        public FunctionalIdCollection FunctionalIds { get; private set; }

        /// <summary>
        /// All sub-models in the data-store
        /// </summary>
        public SubModelCollection     SubModels     { get; private set; }

        /// <summary>
        /// All registered models
        /// </summary>
        public static List<DatastoreModel> RegisteredModels { get; } = new List<DatastoreModel>();

        public bool IsExecuting
        {
            get
            {
                return Volatile.Read(ref isExecuting) != 0;
            }
        }

        /// <summary>
        /// True when all scripts have been executed
        /// </summary>
        public bool HasExecuted
        {
            get
            {
                return executed;
            }
        }

        /// <summary>
        /// True when the data-store has been upgraded
        /// </summary>
        public bool IsUpgraded
        {
            get
            {
                return executed && didUpgradeDataStore;
            }
        }

        /// <summary>
        /// True when the data-store is in data-migration mode
        /// </summary>
        public bool IsDataMigration
        {
            get
            {
                return datamigration;
            }
        }

        internal model.LabelCollection Labels { get; private set; }

        internal model.RelationshipTypeCollection RelationshipTypes { get; private set; }

        #region Execute

        private bool executed = false; // true when all scripts finished executing
        private bool didUpgradeDataStore = false; // true when "Execute(true)"
        private bool datamigration = false; // true when [DataMigration]
        private readonly HashSet<Property> propertiesAddedInCurrentUpgradeScript = new HashSet<Property>();

        internal List<UpgradeScript> GetUpgradeScripts(MethodInfo? unitTestScript)
        {
            List<UpgradeScript> scripts = new List<UpgradeScript>();

            foreach (MethodInfo info in GetType().GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance))
            {
                VersionAttribute? attr = info.GetCustomAttribute<VersionAttribute>();
                bool batched = info.IsDefined(typeof(BatchedAttribute), false);
                bool dataMigration = info.IsDefined(typeof(DataMigrationAttribute), false);
                if (batched || dataMigration)
                {
                    if (attr is null)
                        throw new InvalidOperationException($"Upgrade script '{info.Name}' must have a Version attribute.");
                    if (batched && dataMigration)
                        throw new InvalidOperationException($"Upgrade script '{info.Name}' cannot be both batched and a data migration.");
                }
                if (attr is not null)
                {
                    if (info.IsDefined(typeof(AsyncStateMachineAttribute), false))
                        throw new NotSupportedException($"Upgrade script '{info.Name}' must be synchronous; async methods cannot be committed safely with the script version.");
                    Action method = (Action)Delegate.CreateDelegate(typeof(Action), this, info);
                    scripts.Add(new UpgradeScript(method, attr.Major, attr.Minor, attr.Patch, info.Name));
                }
            }
            scripts.Sort();

            UpgradeScript? prev = null;
            foreach (UpgradeScript item in scripts)
            {
                if (prev is not null && prev.Equals(item)) // don't use prev == item !!!!
                    throw new NotSupportedException($"There are two methods ({prev.Name} & {item.Name}) with the same script version ({item.Major}.{item.Minor}.{item.Patch}).");

                prev = item;
            }


            if (unitTestScript is not null)
            {
                if (unitTestScript.IsDefined(typeof(AsyncStateMachineAttribute), false))
                    throw new NotSupportedException("Injected upgrade scripts must be synchronous; async methods cannot be committed safely with the script version.");
                bool injectedBatched = unitTestScript.IsDefined(typeof(BatchedAttribute), false);
                bool injectedDataMigration = unitTestScript.IsDefined(typeof(DataMigrationAttribute), false);
                if (injectedBatched && injectedDataMigration)
                    throw new InvalidOperationException("An injected upgrade script cannot be both batched and a data migration.");
                UpgradeScript? prevScript = scripts.LastOrDefault();
                long major = prevScript?.Major ?? 0;
                long minor = prevScript?.Minor ?? 0;
                long patch = prevScript?.Patch ?? 0;

                Action<DatastoreModel> method = (Action<DatastoreModel>)Delegate.CreateDelegate(typeof(Action<DatastoreModel>), null, unitTestScript);
                UpgradeScript injectedScript = new UpgradeScript(new Action(() => method(this)), major, minor, patch + 1, "InjectedUnitTestMethod")
                {
                    IsDataMigration = injectedDataMigration,
                    IsBatched = injectedBatched,
                    IdentityMethod = unitTestScript
                };
                scripts.Add(injectedScript);
            }

            return scripts;
        }

        /// <summary>
        /// Execute the data-store
        /// </summary>
        /// <param name="upgradeDatastore">Whether or not the data-store should be upgraded</param>
        public void Execute(bool upgradeDatastore)
        {
            Execute(upgradeDatastore, null);
        }

        /// <summary>
        /// Execute the data-store and subsequently execute a unit-test script if provided
        /// </summary>
        /// <param name="upgradeDatastore">Whether or not the data-store should be upgraded</param>
        /// <param name="unitTestScript">The unit-test script</param>
        void IDatastoreUnitTesting.Execute(bool upgradeDatastore, MethodInfo? unitTestScript)
        {
            Execute(upgradeDatastore, unitTestScript);
        }
        internal void Execute(bool upgradeDatastore, MethodInfo? unitTestScript)
        {
            if (Interlocked.CompareExchange(ref isExecuting, 1, 0) != 0)
                throw new InvalidOperationException("The model is already executing; nested or concurrent calls to 'Execute' are not allowed.");

            try
            {
                if (executed)
                    throw new InvalidOperationException("This model has already been executed.");
                List<UpgradeScript> scripts = GetUpgradeScripts(unitTestScript);
                didUpgradeDataStore = upgradeDatastore;

                StorageOptions storageOptions = InitialStorageConversions();
                string storageSignature = storageOptions.GetSignature();
                PersistenceProvider.SetInitialStorageConversions(storageOptions.GetConversions());

                lock (RegisteredModels)
                {
                    if (!RegisteredModels.Any(item => item.GetType() == GetType()))
                        RegisteredModels.Add(this);
                }

                UpgradeLock? upgradeLock = upgradeDatastore && !PersistenceProvider.IsVoidProvider ? new UpgradeLock(this) : null;
                try
                {
                    upgradeLock?.Acquire();
                    if (upgradeLock is not null)
                    {
                        Parser.InitializeVersion();
                        Parser.VerifyInitialStorageConversions(storageSignature);
                    }
                    Execute(upgradeDatastore, unitTestScript, item => true, true, scripts);
                    upgradeLock?.Complete();
                    executed = true;
                }
                catch
                {
                    executed = false;
                    throw;
                }
                finally
                {
                    upgradeLock?.Detach();
                }
            }
            finally
            {
                Volatile.Write(ref isExecuting, 0);
            }
        }
        private int isExecuting = 0;

        internal void Execute(bool upgradeDatastore, MethodInfo? unitTestScript, Predicate<UpgradeScript> predicate, bool standAloneScript, List<UpgradeScript>? discoveredScripts = null)
        {
#pragma warning disable CS0618 // Type or member is obsolete

            if (executed && standAloneScript)
                throw new InvalidOperationException();

            List<UpgradeScript> scripts = discoveredScripts ?? GetUpgradeScripts(unitTestScript);

            bool anyScriptRan = false;
            foreach (UpgradeScript script in scripts.Where(item => predicate.Invoke(item)))
            {
                bool isDataMigration = script.IsDataMigration;
                bool upgradingDatabase = upgradeDatastore && !PersistenceProvider.IsVoidProvider;
                bool alreadyApplied = upgradingDatabase && Parser.HasScript(script);
                if (isDataMigration && (!upgradingDatabase || alreadyApplied))
                    continue;

                bool scriptCommitted = false;
                if (upgradingDatabase)
                {
                    UpgradeLock? currentLock = UpgradeLock.CurrentFor(this);
                    if (!alreadyApplied && currentLock is not null && currentLock.Recovery.HasConversionProgress)
                    {
                        var identity = PersistenceProvider.GetConversionScriptIdentity(script);
                        currentLock.Recovery.ValidateConversionScriptIdentity(identity.Version, identity.Fingerprint);
                    }
                    if (PersistenceProvider.IsMemgraph && !isDataMigration && !script.IsBatched && !alreadyApplied)
                    {
                        // In Memgraph constraints cannot be manipulated during transactions.
                        // If any refactor action conflicts with a constraint (e.g. Rename property with NOT NULL constraint).
                        // Memgraph will hang on a lock taken during removal of the constraint and the lock taken during renaming the property.
                        ClearMemgraphSchema();
                    }

                    if (!alreadyApplied)
                    {
                        Parser.Log("Running script: {0}.{1}.{2} ({3})", script.Major, script.Minor, script.Patch, script.Name);
                        Stopwatch sw = Stopwatch.StartNew();

                        
                        if (script.IsBatched)
                        {
                            if (PersistenceProvider.IsNeo4j && PersistenceProvider.Major < 5)
                                throw new NotSupportedException("Batched upgrade scripts are not supported on Neo4j versions earlier than 5.");
                            if (currentLock is null)
                                throw new InvalidOperationException("A batched upgrade script requires an active upgrade lock.");
                            var identity = PersistenceProvider.GetConversionScriptIdentity(script);
                            currentLock.Recovery.BeginBatchedScript(identity.Version, identity.Fingerprint);
                            if (PersistenceProvider.IsMemgraph)
                                ClearMemgraphSchema(batched: true);
                            ApplyBatchedFunctionalIds();
                            RunScriptChecked(script);
                            InvalidateSchemaInfo();
                            ApplyBatchedFunctionalIds();
                        }

                        IsRunningBatchedUpgradeScript = script.IsBatched;
                        try
                        {
                            using (PersistenceProvider.NewTransaction(ReadWriteMode.ReadWrite))
                            {
                                if (!script.IsBatched)
                                {
                                    Refactor.ApplyFunctionalIds();
                                    RunScriptChecked(script);
                                    InvalidateSchemaInfo();
                                    Refactor.ApplyFunctionalIds();
                                }
                                if (currentLock is not null && (currentLock.Recovery.HasConversionProgress || script.IsBatched))
                                {
                                    var identity = PersistenceProvider.GetConversionScriptIdentity(script);
                                    currentLock.Recovery.ValidateConversionReplay(identity.Version, identity.Fingerprint);
                                }
                                Parser.CommitScript(script);
                                Transaction.Commit();
                            }
                        }
                        finally
                        {
                            IsRunningBatchedUpgradeScript = false;
                        }

                        UpgradeLock? completedLock = UpgradeLock.CurrentFor(this);
                        if (completedLock is not null && completedLock.Recovery.HasConversionProgress)
                            completedLock.Recovery.ReconcileConversionProgress(requireCommitted: true);

                        anyScriptRan = true;
                        scriptCommitted = true;
                        sw.Stop();
                        Parser.Log("Finished script in {0} ms.", sw.ElapsedMilliseconds);
                    }
                    else
                    {
                        RunScriptChecked(script);
                    }
                }
                else
                {
                    RunScriptChecked(script);
                }

                if (upgradeDatastore && scriptCommitted)
                {
                    Parser.ForceScript(delegate ()
                    {
                        Refactor.ApplyConstraints();
                    });
                }
            }

            if (upgradeDatastore && !PersistenceProvider.IsVoidProvider)
            {
                if (UpgradeLock.CurrentFor(this)?.Recovery.HasConversionProgress == true)
                    throw new InvalidOperationException("The upgrade has incomplete conversion progress but no matching uncommitted script was replayed.");
                Parser.ForceScript(delegate ()
                {
                    Refactor.ApplyConstraints();
                });

                if (!anyScriptRan && Parser.ShouldRefreshFunctionalIds())
                {
                    Refactor.ApplyFunctionalIds();
                    Parser.SetLastRun();
                }
            }
            SubscribeEventHandlers();

#pragma warning restore CS0618 // Type or member is obsolete

            if (!PersistenceProvider.IsVoidProvider)
            {
                bool shouldRun = !Refactor.HasFullTextSearchIndexes() && Entities.Any(entity => entity.FullTextIndexProperties.Count > 0);
                Refactor.ApplyFullTextSearchIndexes(shouldRun);
            }
        }

        private void ClearMemgraphSchema(bool batched = false)
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            TimeSpan timeout = PersistenceProvider.AdvancedConfig?.UpgradeLockWaitTimeout ?? TimeSpan.FromHours(1);
            while (true)
            {
                try
                {
                    const string query = "CALL schema.assert({}, {BP41DbUpgradeLock: [['key']]}, {}, true) YIELD label, key RETURN *";
                    if (batched)
                    {
                        UpgradeLock upgradeLock = UpgradeLock.CurrentFor(this)
                            ?? throw new InvalidOperationException("Clearing schema for a batched upgrade requires its active upgrade lock.");
                        upgradeLock.Renew();
                        try
                        {
                            using (DriverSession session = PersistenceProvider.Driver.Session(config =>
                            {
                                if (PersistenceProvider.Database is not null)
                                    config.WithDatabase(PersistenceProvider.Database);
                                config.WithDefaultAccessMode(AccessMode.Write);
                            }))
                                session.Run(query).Consume();
                        }
                        finally
                        {
                            InvalidateSchemaInfo();
                        }
                    }
                    else
                    {
                        using (PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                            Session.Run(query).Consume();
                    }
                    return;
                }
                catch (Exception ex) when (ex.GetBaseException().Message.IndexOf("Cannot get unique access to the storage", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (elapsed.Elapsed >= timeout)
                        throw new TimeoutException("Timed out waiting to clear the Memgraph schema during the upgrade.", ex);
                    Thread.Sleep(100);
                }
            }
        }

        internal bool IsRunningUpgradeScript { get; private set; }
        internal bool IsRunningBatchedUpgradeScript { get; private set; }
        internal bool IsRunningBatchedInfrastructure { get; private set; }
        internal UpgradeScript? CurrentUpgradeScript { get; private set; }

        private void ApplyBatchedFunctionalIds()
        {
            IsRunningBatchedInfrastructure = true;
            try
            {
                Refactor.ApplyFunctionalIds();
            }
            finally
            {
                IsRunningBatchedInfrastructure = false;
            }
        }

        internal void EnsureStatementAllowed(bool async)
         {
            if (IsRunningBatchedInfrastructure && TransactionBase.Current is TransactionBase transaction && transaction.IsInTransactionEvent)
                throw new InvalidOperationException("Database statements in batched upgrade transaction callbacks must be issued by an explicitly idempotent framework operation.");
            if (!IsRunningBatchedUpgradeScript)
                return;

            if (async)
                throw new InvalidOperationException("Asynchronous statements are not supported in batched upgrade scripts.");

            foreach (StackFrame frame in new StackTrace().GetFrames() ?? Array.Empty<StackFrame>())
            {
                MethodBase? method = frame.GetMethod();
                if (method is null)
                    continue;
                if ((method.DeclaringType == typeof(DatastoreModel) && method.Name == nameof(RunScriptChecked)) ||
                    method.IsDefined(typeof(VersionAttribute), false))
                    break;
                if (method.DeclaringType?.Assembly == typeof(DatastoreModel).Assembly &&
                    method.IsDefined(typeof(IdempotentAttribute), false) &&
                    (method.GetMethodImplementationFlags() & MethodImplAttributes.NoInlining) != 0)
                    return;
            }
            throw new InvalidOperationException("Database statements in batched upgrade scripts must be issued by an explicitly idempotent framework operation.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void RunScriptChecked(UpgradeScript script)
        {
            propertiesAddedInCurrentUpgradeScript.Clear();
            try
            {
                IsRunningUpgradeScript = true;
                CurrentUpgradeScript = script;
                IsRunningBatchedUpgradeScript = script.IsBatched;
                datamigration = script.IsDataMigration;
                script.Method.Invoke();
                EnsureAddedPropertiesCanBeStored();
                EnsureIndexedPropertiesAreScalar();
            }
            catch (Exception e)
            {
                int line = 0;

                StackTrace stack = new StackTrace(e, true);
                for (int frameIndex = 0; frameIndex < stack.FrameCount; frameIndex++)
                {
                    StackFrame? frame = stack.GetFrame(frameIndex);
                    MethodBase? method = frame?.GetMethod();
                    if (method is null)
                        continue;

                    VersionAttribute? attr = method.GetCustomAttribute<VersionAttribute>();
                    if (attr is not null)
                    {
                        line = frame?.GetFileLineNumber() ?? 0;
                        break;
                    }
                }

                throw new InvalidOperationException($"Error in script version {script.Major}.{script.Minor}.{script.Patch}, line {line} -> {e.Message}", e);
            }
            finally
            {
                datamigration = false;
                IsRunningBatchedUpgradeScript = false;
                CurrentUpgradeScript = null;
                IsRunningUpgradeScript = false;
                propertiesAddedInCurrentUpgradeScript.Clear();
            }
        }

        internal void RecordPropertyAddedInCurrentUpgradeScript(Property property)
        {
            if (IsRunningUpgradeScript)
                propertiesAddedInCurrentUpgradeScript.Add(property);
        }

        internal bool WasPropertyAddedInCurrentUpgradeScript(Property property)
        {
            return propertiesAddedInCurrentUpgradeScript.Contains(property);
        }

        /// <summary>
        /// Runs when the script finishes rather than in AddProperty, because a property-specific conversion is set after AddProperty returns.
        /// </summary>
        private void EnsureAddedPropertiesCanBeStored()
        {
            if (propertiesAddedInCurrentUpgradeScript.Count == 0)
                return;

            IEnumerable<Property> properties = Entities.SelectMany(entity => entity.Properties.Cast<Property>())
                .Concat(Relations.SelectMany(relationship => relationship.Properties.Cast<Property>()));
            foreach (Property property in properties.Where(propertiesAddedInCurrentUpgradeScript.Contains))
            {
                if (property.PropertyType != PropertyType.Attribute || property.SystemReturnType is null)
                    continue;
                if (property.GetStoredType() is null)
                {
                    if (property.SystemReturnType.IsEnum && property.SystemReturnType.IsDefined(typeof(FlagsAttribute), false))
                        throw new NotSupportedException($"Property '{property.Parent.Name}.{property.Name}' has the [Flags] enum type '{property.SystemReturnType}', which cannot be stored as text. " +
                            "Register a model-wide storage conversion for the type, or set one for the property with WithStorageConversion(...).");
                    throw new NotSupportedException($"Property '{property.Parent.Name}.{property.Name}' of type '{property.SystemReturnType}' has no storage mapping on this database. " +
                        "Register a model-wide storage conversion for the type, or set one for the property with WithStorageConversion(...).");
                }
                if (property.SystemReturnType.IsEnum && property.UsesEnumText)
                {
                    try
                    {
                        Conversion.ValidateTextEnum(property.SystemReturnType);
                    }
                    catch (NotSupportedException error)
                    {
                        throw new NotSupportedException($"Property '{property.Parent.Name}.{property.Name}' cannot be stored as text: {error.Message}", error);
                    }
                }
            }
        }

        /// <summary>
        /// Only a <see cref="PropertyValueKind.Scalar"/> property can have an index or a unique constraint or be a key: comparing lists or opaque values in
        /// the database isn't meaningful. Runs when the script finishes because an index and a storage conversion can be set in any order.
        /// </summary>
        private void EnsureIndexedPropertiesAreScalar()
        {
            IEnumerable<Property> properties = Entities.SelectMany(entity => entity.Properties.Cast<Property>())
                .Concat(Relations.SelectMany(relationship => relationship.Properties.Cast<Property>()));
            foreach (Property property in properties)
            {
                if (property.PropertyType != PropertyType.Attribute || property.SystemReturnType is null || (!property.IsKey && property.IndexType == IndexType.None))
                    continue;
                PropertyValueKind kind = property.ValueKind;
                if (kind == PropertyValueKind.Scalar)
                    continue;

                string usage = property.IsKey ? "a key" : property.IndexType == IndexType.Unique ? "unique" : "indexed";
                throw new NotSupportedException($"Property '{property.Parent.Name}.{property.Name}' is stored as {kind}, so it can't be {usage}. " +
                    $"Only {nameof(PropertyValueKind.Scalar)} properties can have an index or a unique constraint or be a key. A property with a storage conversion is " +
                    $"{nameof(PropertyValueKind.Scalar)} only when the conversion stores a single value and is both {nameof(StorageConversion.IsImmutable)} and {nameof(StorageConversion.IsDeterministic)}.");
            }
        }

        /// <summary>
        /// Subscribes to the event handlers in the overridden method
        /// </summary>
        protected abstract void SubscribeEventHandlers();

        /// <summary>
        /// The storage representations this model starts with, for example <c>StorageOptions.UseV1Conversions()</c> for a database created with Blueprint41 version 1.
        /// <para>They are applied before the first upgrade script runs, recorded in the database on the first upgrade and checked on every later upgrade.
        /// Do not change the result once the database has been upgraded; change representations with <c>Refactor.RegisterStorageConversion</c> in an upgrade script instead.</para>
        /// </summary>
        protected abstract StorageOptions InitialStorageConversions();

        [DebuggerDisplay("UpgradeScript: {Major}.{Minor}.{Patch} ({Name})")]
        internal class UpgradeScript : IComparable<UpgradeScript>
        {
            public UpgradeScript(Action method, long major, long minor, long patch, string name)
            {
                Method = method;
                Major = major;
                Minor = minor;
                Patch = patch;
                Name = name;
                IdentityMethod = method.Method;
                IsDataMigration = method.Method.IsDefined(typeof(DataMigrationAttribute), false);
                IsBatched = method.Method.IsDefined(typeof(BatchedAttribute), false);
            }

            internal bool IsDataMigration { get; set; }
            internal bool IsBatched { get; set; }
            internal MethodInfo IdentityMethod { get; set; }
            public Action Method { get; private set; }
            public long Major { get; private set; }
            public long Minor { get; private set; }
            public long Patch { get; private set; }
            public string Name { get; private set; }

            int IComparable<UpgradeScript>.CompareTo(UpgradeScript? other)
            {
                if (other is null)
                    return -1;

                int result = this.Major.CompareTo(other.Major);
                if (result != 0)
                    return result;

                result = this.Minor.CompareTo(other.Minor);
                if (result != 0)
                    return result;

                result = this.Patch.CompareTo(other.Patch);
                if (result != 0)
                    return result;

                return this.Name.CompareTo(other.Name);
            }

            public override bool Equals(object? obj)
            {
                if (obj is not UpgradeScript other)
                    return false;

                return (Patch == other.Patch && Minor == other.Minor && Major == other.Major);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(Patch, Minor, Major, Name);
            }
        }

        #endregion

        /// <summary>
        /// Get the schema info for the data-store
        /// </summary>
        /// <returns>The schema info</returns>
        SchemaInfo IDatastoreUnitTesting.GetSchemaInfo() => GetSchemaInfo();
        internal abstract SchemaInfo GetSchemaInfo();
        internal abstract void InvalidateSchemaInfo();

        /// <summary>
        /// The refactor actions
        /// </summary>
        protected IRefactorGlobal Refactor { get { return this; } }

        void IRefactorGlobal.RegisterStorageConversion(StorageConversion conversion)
        {
            EnsureSchemaMigration(allowBatchedOperation: true);
            if (!IsRunningUpgradeScript)
                throw new InvalidOperationException("Storage conversions can only be registered inside an upgrade script.");

            if (conversion is null)
                throw new ArgumentNullException(nameof(conversion));

            PersistenceProvider.RegisterStorageConversion(conversion);
        }

        void IRefactorGlobal.RemoveStorageConversion(Type modelType)
        {
            EnsureSchemaMigration(allowBatchedOperation: true);
            if (!IsRunningUpgradeScript)
                throw new InvalidOperationException("Storage conversions can only be removed inside an upgrade script.");
            if (modelType is null)
                throw new ArgumentNullException(nameof(modelType));

            PersistenceProvider.RemoveStorageConversion(modelType);
        }

        /// <summary>
        /// (Re-)Create FunctionalId definitions in the database and set the initial seed to the max value found in the database.
        /// </summary>
        void IRefactorGlobal.ApplyFunctionalIds()
        {
            EnsureSchemaMigration();

            //This will cause that the code to refresh function id every 12 hours to not be triggered.
            //if (!Parser.ShouldExecute) 
            //    return;
            if (PersistenceProvider.Translator.HasBlueprint41FunctionalidFnNext.Value)
                GetSchemaInfo().UpdateFunctionalIds();
        }

        /// <summary>
        /// Apply any missing constraint or index to the database
        /// </summary>
        void IRefactorGlobal.ApplyConstraints()
        {
            EnsureSchemaMigration();
            if (!Parser.ShouldExecute)
                return;

            GetSchemaInfo().UpdateConstraints();
            InvalidateSchemaInfo();
        }

        /// <summary>
        /// Apply any missing full-text-index to the database
        /// </summary>

        void IRefactorGlobal.ApplyFullTextSearchIndexes()
        {
            Refactor.ApplyFullTextSearchIndexes(false);
        }

        /// <summary>
        /// Apply any missing full-text-index to the database
        /// (force apply when shouldRun = true)
        /// </summary>
        void IRefactorGlobal.ApplyFullTextSearchIndexes(bool shouldRun)
        {
            EnsureSchemaMigration();
            if (!Parser.ShouldExecute || !shouldRun)
                return;

            PersistenceProvider.Translator.ApplyFullTextSearchIndexes(Entities);
        }

        /// <summary>
        /// Scans the data model if any full-text-indexes exist
        /// </summary>
        bool IRefactorGlobal.HasFullTextSearchIndexes()
        {
            return PersistenceProvider.Translator.HasFullTextSearchIndexes();
        }

        /// <summary>
        /// Executes a hard-coded data-migration Cypher query against the graph
        /// <para>Be aware that the parameters will be automatically converted from Blueprint41 supported DOT NET types to Neo4j types. However, it returns a raw Neo4j response and no type conversions will be executed on the data it contains.</para>
        /// </summary>
        /// <param name="cypher">The query</param>
        /// <param name="parameters">Any parameters used in the query</param>
        /// <returns>An ExecuteResult object</returns>
        public ResultCursor ExecuteCypher(string cypher, Dictionary<string, object?>? parameters = null)
        {
            EnsureDataMigration();
            Dictionary<string, object?> convertedParams;

            if (parameters is null)
                convertedParams = new Dictionary<string, object?>();
            else
                convertedParams = parameters.ToDictionary(item => item.Key, item => (item.Value is null) ? null : PersistenceProvider.ConvertToStoredType(item.Value.GetType(), item.Value));

            return Transaction.Run(cypher, convertedParams);
        }

        internal void EnsureSchemaMigration([CallerMemberName] string callerMethodName = "", bool allowBatchedOperation = false)
        {
            if (HasExecuted)
                throw new InvalidOperationException($"The method '{callerMethodName}' cannot change the model after it has been executed; make schema changes in an upgrade script.");
            if (IsDataMigration)
                throw new InvalidOperationException($"The method '{callerMethodName}' cannot be used inside a data migration block.");
            if (IsRunningBatchedUpgradeScript && Parser.ShouldExecute && !allowBatchedOperation)
                throw new InvalidOperationException($"The method '{callerMethodName}' is not supported in a batched upgrade script; only replayable conversions and label operations are allowed.");
        }
        internal void EnsureDataMigration([CallerMemberName] string callerMethodName = "")
        {
            if (!IsDataMigration)
                throw new InvalidOperationException($"The method '{callerMethodName}' can only be used in a [DataMigration] script.");
        }

        internal Guid GenerateGuid(string name)
        {
            byte[] b1 = Encoding.UTF8.GetBytes(name);
            byte[] b2 = new byte[b1.Length];
            for (int read = 0, write = b1.Length - 1; write >= 0; read++, write--)
                b2[write] = b1[read];

            Guid hash = GetHash(b1, b2);

            while (knownGuids.Contains(hash))
            {
                for (int index = 0; index < 8; index++)
                {
                    b1[index]++;
                    if (b1[index] != 0)
                        break;
                }
                hash = GetHash(b1, b2);
            }

            knownGuids.Add(hash);
            return hash;
        }

        private static Guid GetHash(byte[] b1, byte[] b2)
        {
            uint i1 = Crc32Algorithm.Compute(b1);
            uint i2 = Crc32CAlgorithm.Compute(b2);
            byte[] i3 = BitConverter.GetBytes(Crc32Algorithm.Compute(b1));
            byte[] i4 = BitConverter.GetBytes(Crc32CAlgorithm.Compute(b2));

            return new Guid(i1, (ushort)i2, (ushort)(i2 >> 16), i3[0], i3[1], i3[2], i3[3], i4[0], i4[1], i4[2], i4[3]);
        }
        private readonly HashSet<Guid> knownGuids = new HashSet<Guid>();

        private readonly AtomicDictionary<string, Entity?> entityByLabel = new AtomicDictionary<string, Entity?>();
        internal Entity? GetEntity(IEnumerable<string> labels)
        {
            Entity? entity = null;
            foreach (string label in labels)
            {
                entity = entityByLabel.TryGetOrAdd(label, key => Entities.FirstOrDefault(item => item.Label.Name == label));
                if (!entity?.IsAbstract ?? false)
                    return entity;
            }
            return null;
        }

        /// <summary>
        /// True if runtime-types have been registered on the entities
        /// </summary>
        public readonly RuntimeRegistered<bool> TypesRegistered = new RuntimeRegistered<bool>(false, false);

        internal const string GeneratedFlavorMetadataKey = "Blueprint41.GeneratedFlavor";

        /// <summary>
        /// True if the flavor was generated for this model. Known either from runtime registration of an entity class, or from the
        /// assembly metadata that the generated register class emits, so it is also known before any generated entity initializes.
        /// Only already loaded assemblies are inspected; both flavors are expected to be generated into a single assembly.
        /// </summary>
        internal bool IsFlavorGenerated(EntityFlavor flavor)
        {
            if (Entities.Any(entity => entity.RuntimeClassType.IsSet(flavor)))
                return true;

            return IsFlavorDeclared(flavor);
        }

        private bool IsFlavorDeclared(EntityFlavor flavor)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

            lock (declaredFlavors)
            {
                if (assemblies.Length == scannedAssemblyCount)
                    return declaredFlavors.Contains(flavor);

                string value = GetType().FullName + "|";
                foreach (Assembly assembly in assemblies)
                {
                    if (assembly.IsDynamic || !scannedAssemblies.Add(assembly))
                        continue;

                    try
                    {
                        foreach (AssemblyMetadataAttribute metadata in assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), false))
                        {
                            if (metadata.Key == GeneratedFlavorMetadataKey && metadata.Value is not null && metadata.Value.StartsWith(value, StringComparison.Ordinal) &&
                                Enum.TryParse(metadata.Value.Substring(value.Length), out EntityFlavor declared))
                            {
                                declaredFlavors.Add(declared);
                            }
                        }
                    }
                    catch (Exception)
                    {
                        // Assemblies whose attributes cannot be read cannot declare generated flavors.
                    }
                }
                scannedAssemblyCount = assemblies.Length;
                return declaredFlavors.Contains(flavor);
            }
        }
        private readonly HashSet<EntityFlavor> declaredFlavors = new HashSet<EntityFlavor>();
        private readonly HashSet<Assembly> scannedAssemblies = new HashSet<Assembly>();
        private int scannedAssemblyCount = -1;
    }

    public abstract class DatastoreModel<TSelf> : DatastoreModel
        where TSelf : DatastoreModel<TSelf>, new()
    {
        public DatastoreModel()
        {
            PersistenceProvider.Initialize();
        }
        public static void Connect(Uri uri, AuthToken authToken, string? database = null, AdvancedConfig? advancedConfig = null)
        {
            if (_uri is not null || _authToken is not null || _database is not null)
            {
                if (_uri?.AbsoluteUri != uri.AbsoluteUri || _authToken?.ToJson() != authToken.ToJson() || _database != database)
                    throw new InvalidOperationException($"You can only connect the data-model once. Please use 'new {typeof(TSelf).Name}();' instead.");
            }

            _uri            = uri;
            _authToken      = authToken;
            _database       = database;
            _advancedConfig = advancedConfig;

            TSelf m = new TSelf();
            m.Execute(true);
        }
        protected static TSelf ConnectForUnitTest(Uri uri, AuthToken authToken, string? database = null, AdvancedConfig? advancedConfig = null)
        {
            if (_uri is not null || _authToken is not null || _database is not null)
            {
                if (_uri?.AbsoluteUri != uri.AbsoluteUri || _authToken?.ToJson() != authToken.ToJson() || _database != database)
                    throw new InvalidOperationException($"You can only connect the data-model once. Please use 'new {typeof(TSelf).Name}();' instead.");
            }

            _uri            = uri;
            _authToken      = authToken;
            _database       = database;
            _advancedConfig = advancedConfig;

            return new TSelf();
        }

        public override PersistenceProvider PersistenceProvider
        {
            get
            {
                if (_persistenceProvider is null)
                    _persistenceProvider = new PersistenceProvider(this, _uri, _authToken, _database, _advancedConfig);
 
                return _persistenceProvider;
            }
        }
        private PersistenceProvider? _persistenceProvider = null;

        internal override SchemaInfo GetSchemaInfo()
        {
            if (_schemaInfo is null)
                _schemaInfo = PersistenceProvider.GetSchemaInfo();

            return _schemaInfo;
        }
        internal override void InvalidateSchemaInfo()
        {
            _schemaInfo = null;
        }

#pragma warning disable S2743

        private static SchemaInfo? _schemaInfo = null;

        private static Uri?             _uri            = null;
        private static AuthToken?       _authToken      = null;
        private static string?          _database       = null;
        private static AdvancedConfig?  _advancedConfig = null;

#pragma warning restore S2743

        private static TSelf? model = null;

        /// <summary>
        /// Get the main model instance
        /// <para>This method will not wait for the model to execute</para>
        /// </summary>
        /// <returns></returns>
        public static TSelf GetMainInstance()
        {
            if (model is null)
            {
                lock (typeof(TSelf))
                {
                    if (model is null)
                    {
                        model = (TSelf?)RegisteredModels.FirstOrDefault(item => item.GetType() == typeof(TSelf));
                        if (model is null)
                        {
                            model = new TSelf();
                            model.PersistenceProvider.Initialize();
                            model.Execute(false);
                        }
                    }
                }
            }
            else if (!model.IsExecuting && !model.HasExecuted)
            {
                model.Execute(false);
            }
            return model;
        }

        /// <summary>
        /// The main model instance
        /// </summary>
        public static TSelf Model
        {
            get
            {
                while (!GetMainInstance().HasExecuted)
                    Thread.Sleep(100);

                return GetMainInstance();
            }
        }

        /// <summary>
        /// Whether or not queries should be logged to the console
        /// </summary>
        public bool LogToConsole { get => Parser.LogToConsole; set => Parser.LogToConsole = value; }

        /// <summary>
        /// Whether or not queries should be logged to the debugger
        /// </summary>
        public bool LogToDebugger { get => Parser.LogToDebugger; set => Parser.LogToDebugger= value; }
    }
}
