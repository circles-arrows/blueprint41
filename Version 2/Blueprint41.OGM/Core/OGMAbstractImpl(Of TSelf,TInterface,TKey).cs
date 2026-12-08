using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Blueprint41.Events;
using Blueprint41.Persistence;
using driver = Blueprint41.Persistence;

namespace Blueprint41.Core
{
    public abstract class OGMAbstractImpl<TSelf, TInterface, TKey>
        where TSelf : OGMAbstractImpl<TSelf, TInterface, TKey>
        where TInterface : class, OGM
    {
        protected const string Param0 = "P0";
        protected const string Param1 = "P1";
        protected const string Param2 = "P2";
        protected const string Param3 = "P3";
        protected const string Param4 = "P4";
        protected const string Param5 = "P5";
        protected const string Param6 = "P6";
        protected const string Param7 = "P7";
        protected const string Param8 = "P8";
        protected const string Param9 = "P9";

        protected static TInterface? Load(TKey key)
        {
            EnsureStaticFlavor(false);
            ValidateKey();

            if (key is null)
                return default;

            object? storedKey = Entity.Parent.PersistenceProvider.ConvertToStoredType(Entity.Key!, key);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TInterface>(Entity, string.Format("{{0}}.{0} = $key", Entity.Key!.Name), new IParameter[] { new KeyParameter(storedKey) }, 0, -1, true).FirstOrDefault();
        }

        protected static async Task<TInterface?> LoadAsync(TKey key)
        {
            EnsureStaticFlavor(true);
            ValidateKey();

            if (key is null)
                return default;

            object? storedKey = Entity.Parent.PersistenceProvider.ConvertToStoredType(Entity.Key!, key);
            var items = await TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TInterface>(Entity, string.Format("{{0}}.{0} = $key", Entity.Key!.Name), new IParameter[] { new KeyParameter(storedKey) }, 0, -1, true).ConfigureAwait(false);
            return items.FirstOrDefault();
        }

        private static void ValidateKey()
        {
            if (Entity.Key is null)
                throw new InvalidOperationException("No key has been defined for this entity.");

            if (Entity.Key.IndexType != IndexType.Unique)
                throw new NotSupportedException("The key is not marked unique for the abstract base type, please load the entity via its concrete sub type instead.");
        }

        protected static TInterface? LoadByProperty(Property property, object? value)
        {
            EnsureStaticFlavor(false);
            object? storedValue = Entity.Parent.PersistenceProvider.ConvertToStoredType(property, value);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TInterface>(Entity, string.Format("{{0}}.{0} = $key", property.Name), new IParameter[] { new KeyParameter(storedValue) }, 0, -1, true).FirstOrDefault();
        }

        protected static async Task<TInterface?> LoadByPropertyAsync(Property property, object? value)
        {
            EnsureStaticFlavor(true);
            object? storedValue = Entity.Parent.PersistenceProvider.ConvertToStoredType(property, value);
            var items = await TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TInterface>(Entity, string.Format("{{0}}.{0} = $key", property.Name), new IParameter[] { new KeyParameter(storedValue) }, 0, -1, true).ConfigureAwait(false);
            return items.FirstOrDefault();
        }

        internal static OGM? Map(driver.NodeResult node, string cypher, Dictionary<string, object?>? parameters, NodeMapping mappingMode, EntityFlavor flavor)
        {
            Entity? entity = Entity.Parent.GetEntity(node.Labels);
            if (entity is null)
                return null;

            if (entity.Key is null)
                throw new InvalidOperationException("No key has been defined for this entity.");

            object? key = null;
            if (!node.Properties.TryGetValue(entity.Key.Name, out key))
                throw new ArgumentException($"The node does not contain key '{entity.Key.Name}' for entity '{entity.Name}'.");

            if (key is null)
                throw new ArgumentException($"The node contains null key '{entity.Key.Name}' for entity '{entity.Name}'.");

            TransactionBase trans = TransactionBase.RunningTransaction;

            TInterface? instance = (TInterface?)trans.GetEntityByKey(entity.Name, key, flavor);
            if (!(instance is null))
                return instance;

            instance = (TInterface)entity.Activator(flavor);
            instance.SetKey(key);
            OGM ogm = instance as OGM;

            Dictionary<string, object?> properties = (Dictionary<string, object?>)node.Properties;

            if (instance.PersistenceState == PersistenceState.HasUid || instance.PersistenceState == PersistenceState.Loaded)
            {
                ogm.SetData(properties);
                instance.PersistenceState = (mappingMode == NodeMapping.AsWritableEntity) ? PersistenceState.Loaded : PersistenceState.OutOfScope;
                instance.OriginalPersistenceState = instance.PersistenceState;
            }

            if (flavor == EntityFlavor.Async)
                trans.Register(entity.Name, flavor, (OGM)instance, true);

            return instance;
        }

        protected static List<TInterface> GetAll()
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAll<TInterface>(Entity);
        }
        protected static List<TInterface> GetAll(int page, int pageSize, params Property[] orderBy) => GetAll(page, pageSize, true, orderBy);
        protected static List<TInterface> GetAll(int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAll<TInterface>(Entity, page, pageSize, ascending, orderBy);
        }
        protected static Task<List<TInterface>> GetAllAsync()
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAllAsync<TInterface>(Entity);
        }
        protected static Task<List<TInterface>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => GetAllAsync(page, pageSize, true, orderBy);
        protected static Task<List<TInterface>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAllAsync<TInterface>(Entity, page, pageSize, ascending, orderBy);
        }

        internal static List<TInterface> LoadWhere(string conditions, IParameter[] parameters)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TInterface>(Entity, conditions, parameters, 0, 0);
        }
        internal static List<TInterface> LoadWhere(string conditions, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => LoadWhere(conditions, parameters, page, pageSize, true, orderBy);
        internal static List<TInterface> LoadWhere(string conditions, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TInterface>(Entity, conditions, parameters, page, pageSize, ascending, orderBy);
        }
        protected static List<TInterface> LoadWhere(ICompiledQuery query) => LoadWhere(query, new IParameter[0]);
        protected static List<TInterface> LoadWhere(ICompiledQuery query, params IParameter[] parameters)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TInterface>(Entity, query, parameters);
        }
        protected static Task<List<TInterface>> LoadWhereAsync(ICompiledQuery query) => LoadWhereAsync(query, new IParameter[0]);
        protected static Task<List<TInterface>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TInterface>(Entity, query, parameters);
        }

        protected static List<TInterface> Search(string text, params Property[] properties)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.Search<TInterface>(Entity, text, properties);
        }
        protected static List<TInterface> Search(string text, int page = 0, int pageSize = 0, params Property[] properties) => Search(text, page, pageSize, true, properties);
        protected static List<TInterface> Search(string text, int page, int pageSize, bool ascending, params Property[] properties)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.Search<TInterface>(Entity, text, properties, page, pageSize, ascending, properties);
        }
        protected static Task<List<TInterface>> SearchAsync(string text, params Property[] properties)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.SearchAsync<TInterface>(Entity, text, properties);
        }
        protected static Task<List<TInterface>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => SearchAsync(text, page, pageSize, true, properties);
        protected static Task<List<TInterface>> SearchAsync(string text, int page, int pageSize, bool ascending, params Property[] properties)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.SearchAsync<TInterface>(Entity, text, properties, page, pageSize, ascending, properties);
        }

        protected static void ForceDelete(TKey key)
        {
            TInterface? instance = Load(key);
            instance?.Delete(true);
        }
        protected static async Task ForceDeleteAsync(TKey key)
        {
            TInterface? instance = await LoadAsync(key).ConfigureAwait(false);
            instance?.Delete(true);
        }

        protected static Entity? entity = null;
        public static Entity Entity
        {

            get
            {
                if (entity is null)
                    entity = Instance.GetEntity();

                return entity;
            }
        }

        internal static readonly TSelf Instance = (TSelf)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(TSelf));
        protected internal abstract Entity GetEntity();
        protected abstract EntityFlavor Flavor { get; }

        private static void EnsureStaticFlavor(bool async, [System.Runtime.CompilerServices.CallerMemberName] string? member = null)
        {
            EntityFlavor flavor = Instance.Flavor;
            if (async && flavor != EntityFlavor.Async)
                throw new NotSupportedException($"{member} is async and not supported on a {flavor} entity.");
            if (!async && flavor == EntityFlavor.Async)
                throw new NotSupportedException($"{member} is sync and not supported on an Async entity.");
        }

        #region Stored Queries

        private static IDictionary<string, ICompiledQuery>? StoredQueries = null;
        private static bool IsInitialized = false;

        protected virtual void RegisterStoredQueries() { }
        protected abstract void RegisterGeneratedStoredQueries();

        public static void RegisterQuery(string name, ICompiledQuery query)
        {
            InitializeStoredQueries();

            StoredQueries!.Add(name, query);
        }
        protected static List<TInterface> FromQuery(string name, params IParameter[] parameters)
        {
            EnsureStaticFlavor(false);
            InitializeStoredQueries();

            ICompiledQuery query = StoredQueries![name];
            return LoadWhere(query, parameters);
        }
        protected static Task<List<TInterface>> FromQueryAsync(string name, params IParameter[] parameters)
        {
            EnsureStaticFlavor(true);
            InitializeStoredQueries();

            ICompiledQuery query = StoredQueries![name];
            return LoadWhereAsync(query, parameters);
        }

        private static void InitializeStoredQueries()
        {
            if (StoredQueries is not null && IsInitialized)
                return;

            lock (typeof(TInterface))
            {
                if (StoredQueries is null)
                {
                    StoredQueries = new AtomicDictionary<string, ICompiledQuery>();
                    Instance.RegisterGeneratedStoredQueries();
                    Instance.RegisterStoredQueries();
                    IsInitialized = true;
                }
            }
        }

        #endregion
    }
}
