using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Blueprint41.Events;
using driver = Blueprint41.Persistence;
using model = Blueprint41.Model;
using persistence = Blueprint41.Persistence;

namespace Blueprint41.Core
{
    public abstract class OGM<TWrapper, TKey> : OGMImpl
        where TWrapper : OGM<TWrapper, TKey>, new()
    {
        protected OGM() : base() { }

        protected static TWrapper? Load(TKey key) => Load(key, false);
        protected static TWrapper? Load(TKey key, bool locked)
        {
            EnsureStaticFlavor(false);
            if (key is null && locked)
                throw new ArgumentNullException(nameof(key), "The key cannot be null when trying to acquire a lock.");

            if (key is null)
                return null;

            object storedKey = Entity.Parent.PersistenceProvider.ConvertToStoredType(Entity.Key ?? throw new InvalidOperationException("No key has been defined for this entity."), key)!;
            TWrapper? instance = (TWrapper?)TransactionBase.RunningTransaction.GetEntityByKey(Entity.Name, storedKey, EntityFlavor.Blocking);
            if (instance is not null)
                return instance;

            TWrapper item = TransactionBase.Execute(() => new TWrapper(), EventOptions.GraphEvents);
            item.SetKey(key);

            if (locked || item.PersistenceState != PersistenceState.DoesntExist)
                item.LazyGet(locked);

            if (item.PersistenceState != PersistenceState.New && item.PersistenceState != PersistenceState.DoesntExist)
                return item;
            else
                return null;
        }
        protected static Task<TWrapper?> LoadAsync(TKey key) => LoadAsync(key, false);
        protected static async Task<TWrapper?> LoadAsync(TKey key, bool locked)
        {
            EnsureStaticFlavor(true);
            if (key is null && locked)
                throw new ArgumentNullException(nameof(key), "The key cannot be null when trying to acquire a lock.");

            if (key is null)
                return null;

            object storedKey = Entity.Parent.PersistenceProvider.ConvertToStoredType(Entity.Key ?? throw new InvalidOperationException("No key has been defined for this entity."), key)!;
            TWrapper? instance = (TWrapper?)TransactionBase.RunningTransaction.GetEntityByKey(Entity.Name, storedKey, EntityFlavor.Async);
            if (instance is not null)
                return instance;

            TWrapper item = TransactionBase.Execute(() => new TWrapper(), EventOptions.GraphEvents);
            item.SetKey(key);

            if (item.PersistenceState != PersistenceState.DoesntExist)
                await item.LazyGetAsync(locked);

            TransactionBase.RunningTransaction.Register(Entity.Name, EntityFlavor.Async, item, true);

            if (item.PersistenceState != PersistenceState.New && item.PersistenceState != PersistenceState.DoesntExist)
                return item;
            else
                return null;
        }

        internal static OGM? Map(driver.NodeResult node, string cypher, Dictionary<string, object?>? parameters, persistence.NodeMapping mappingMode, EntityFlavor flavor)
        {
            if (Entity.Key is null)
                throw new InvalidOperationException("No key has been defined for this entity.");

            object? key = null;
            if (!node.Properties.TryGetValue(Entity.Key.Name, out key))
                throw new ArgumentException($"The node does not contain key '{Entity.Key.Name}' for entity '{Entity.Name}'.");

            if (key is null)
                throw new ArgumentException($"The node contains null key '{Entity.Key.Name}' for entity '{Entity.Name}'.");

            TransactionBase trans = TransactionBase.RunningTransaction;

            TWrapper? instance = (TWrapper?)trans.GetEntityByKey(Entity.Name, key, flavor);
            if (!(instance is null))
                return instance;

            instance = TransactionBase.Execute(() => new TWrapper(), EventOptions.GraphEvents);
            OGM ogm = instance as OGM;
            ogm.SetKey(key);

            Dictionary<string, object?> properties = (Dictionary<string, object?>)node.Properties;
            if (instance.PersistenceState == PersistenceState.HasUid || instance.PersistenceState == PersistenceState.Loaded)
            {
                ogm.SetData(properties);
                instance.PersistenceState = (mappingMode == persistence.NodeMapping.AsWritableEntity) ? PersistenceState.Loaded : PersistenceState.OutOfScope;
            }

            if (flavor == EntityFlavor.Async)
                trans.Register(Entity.Name, flavor, instance, true);

            return instance;
        }

        protected static List<TWrapper> GetAll()
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAll<TWrapper>(Entity);
        }
        protected static List<TWrapper> GetAll(int page, int pageSize, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return GetAll(page, pageSize, true, orderBy);
        }
        protected static List<TWrapper> GetAll(int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAll<TWrapper>(Entity, page, pageSize, ascending, orderBy);
        }

        protected static Task<List<TWrapper>> GetAllAsync()
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAllAsync<TWrapper>(Entity);
        }
        protected static Task<List<TWrapper>> GetAllAsync(int page, int pageSize, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return GetAllAsync(page, pageSize, true, orderBy);
        }
        protected static Task<List<TWrapper>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.GetAllAsync<TWrapper>(Entity, page, pageSize, ascending, orderBy);
        }


        internal static List<TWrapper> LoadWhere(string conditions, IParameter[] parameters)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TWrapper>(Entity, conditions, parameters, 0, 0);
        }
        internal static List<TWrapper> LoadWhere(string conditions, IParameter[] parameters, int page, int pageSize, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return LoadWhere(conditions, parameters, page, pageSize, true, orderBy);
        }
        internal static List<TWrapper> LoadWhere(string conditions, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TWrapper>(Entity, conditions, parameters, page, pageSize, ascending, orderBy);
        }
        protected static List<TWrapper> LoadWhere(ICompiledQuery query)
        {
            EnsureStaticFlavor(false);
            return LoadWhere(query, new IParameter[0]);
        }
        protected static List<TWrapper> LoadWhere(ICompiledQuery query, params IParameter[] parameters)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TWrapper>(Entity, query, parameters);
        }
        protected static List<TWrapper> LoadWhere(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return LoadWhere(query, parameters, page, pageSize, true, orderBy);
        }
        protected static List<TWrapper> LoadWhere(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhere<TWrapper>(Entity, query, parameters, page, pageSize, ascending, orderBy);
        }
        protected static List<TWrapper> Search(string text, params Property[] properties)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.Search<TWrapper>(Entity, text, properties);
        }
        protected static List<TWrapper> Search(string text, int page = 0, int pageSize = 0, params Property[] properties)
        {
            EnsureStaticFlavor(false);
            return Search(text, page, pageSize, true, properties);
        }
        protected static List<TWrapper> Search(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties)
        {
            EnsureStaticFlavor(false);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.Search<TWrapper>(Entity, text, properties, page, pageSize, ascending, properties);
        }

        internal static Task<List<TWrapper>> LoadWhereAsync(string conditions, IParameter[] parameters)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TWrapper>(Entity, conditions, parameters, 0, 0);
        }
        internal static Task<List<TWrapper>> LoadWhereAsync(string conditions, IParameter[] parameters, int page, int pageSize, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return LoadWhereAsync(conditions, parameters, page, pageSize, true, orderBy);
        }
        internal static Task<List<TWrapper>> LoadWhereAsync(string conditions, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TWrapper>(Entity, conditions, parameters, page, pageSize, ascending, orderBy);
        }
        protected static Task<List<TWrapper>> LoadWhereAsync(ICompiledQuery query)
        {
            EnsureStaticFlavor(true);
            return LoadWhereAsync(query, new IParameter[0]);
        }
        protected static Task<List<TWrapper>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TWrapper>(Entity, query, parameters);
        }
        protected static Task<List<TWrapper>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return LoadWhereAsync(query, parameters, page, pageSize, true, orderBy);
        }
        protected static Task<List<TWrapper>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.LoadWhereAsync<TWrapper>(Entity, query, parameters, page, pageSize, ascending, orderBy);
        }
        protected static Task<List<TWrapper>> SearchAsync(string text, params Property[] properties)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.SearchAsync<TWrapper>(Entity, text, properties);
        }
        protected static Task<List<TWrapper>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties)
        {
            EnsureStaticFlavor(true);
            return SearchAsync(text, page, pageSize, true, properties);
        }
        protected static Task<List<TWrapper>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties)
        {
            EnsureStaticFlavor(true);
            return TransactionBase.RunningTransaction.NodePersistenceProvider.SearchAsync<TWrapper>(Entity, text, properties, page, pageSize, ascending, properties);
        }


        internal abstract void SetKey(TKey key);

        protected static Entity? entity = null;
        public static Entity Entity
        {

            get
            {
                if (entity is null)
                    Instance.GetEntity();

                return entity!;
            }
        }

        internal static readonly TWrapper Instance = (TWrapper)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(TWrapper));
        protected static void EnsureStaticFlavor(bool async, [System.Runtime.CompilerServices.CallerMemberName] string? member = null) => Instance.EnsureFlavor(async, member);

        internal protected override void LazyGet(bool locked = false)
        {
            if (Flavor == EntityFlavor.Async && (locked || PersistenceState == PersistenceState.HasUid))
                throw new NotSupportedException($"{GetEntity().Name} is an {Flavor} entity, the sync method 'LazyGet' cannot load it from the datastore, use LoadAsync instead.");

            switch (PersistenceState)
            {
                case PersistenceState.New:
                case PersistenceState.NewAndChanged:
                    if (locked)
                        PersistenceProvider.NodePersistenceProvider.Load(this, locked);
                    break;
                case PersistenceState.HasUid:
                    PersistenceProvider.NodePersistenceProvider.Load(this, locked);
                    break;
                case PersistenceState.Loaded:
                case PersistenceState.LoadedAndChanged:
                case PersistenceState.OutOfScope:
                case PersistenceState.Persisted:
                case PersistenceState.Delete:
                case PersistenceState.ForceDelete:
                    if (locked)
                        PersistenceProvider.NodePersistenceProvider.Load(this, locked);
                    break;
                case PersistenceState.Deleted:
                    throw new InvalidOperationException("The object has been deleted, you cannot make changes to it anymore.");
                case PersistenceState.DoesntExist:
                    throw new InvalidOperationException($"{GetEntity().Name} with key {GetKey()?.ToString() ?? "<NULL>"} couldn't be loaded from the database.");
                case PersistenceState.Error:
                    throw new InvalidOperationException("The object suffered an unexpected failure.");
                default:
                    throw new NotImplementedException(string.Format("The PersistenceState '{0}' is not yet implemented.", PersistenceState.ToString()));
            }
        }
        internal protected override async Task LazyGetAsync(bool locked = false)
        {
            switch (PersistenceState)
            {
                case PersistenceState.New:
                case PersistenceState.NewAndChanged:
                    if (locked)
                        await PersistenceProvider.NodePersistenceProvider.LoadAsync(this, locked);
                    break;
                case PersistenceState.HasUid:
                    await PersistenceProvider.NodePersistenceProvider.LoadAsync(this, locked);
                    break;
                case PersistenceState.Loaded:
                case PersistenceState.LoadedAndChanged:
                case PersistenceState.OutOfScope:
                case PersistenceState.Persisted:
                case PersistenceState.Delete:
                case PersistenceState.ForceDelete:
                    if (locked)
                        await PersistenceProvider.NodePersistenceProvider.LoadAsync(this, locked);
                    break;
                case PersistenceState.Deleted:
                    throw new InvalidOperationException("The object has been deleted, you cannot make changes to it anymore.");
                case PersistenceState.DoesntExist:
                    throw new InvalidOperationException($"{GetEntity().Name} with key {GetKey()?.ToString() ?? "<NULL>"} couldn't be loaded from the database.");
                case PersistenceState.Error:
                    throw new InvalidOperationException("The object suffered an unexpected failure.");
                default:
                    throw new NotImplementedException(string.Format("The PersistenceState '{0}' is not yet implemented.", PersistenceState.ToString()));
            }
        }
        internal protected override void LazySet()
        {
            if (PersistenceState == PersistenceState.OutOfScope)
                throw new InvalidOperationException("The transaction for this object has already ended.");

            LazyGet();

            if (PersistenceState == PersistenceState.New)
                PersistenceState = PersistenceState.NewAndChanged;
            else if (PersistenceState == PersistenceState.Loaded || PersistenceState == PersistenceState.Persisted)
                PersistenceState = PersistenceState.LoadedAndChanged;
        }
        internal protected bool LazySet<T>(Property property, T previousValue, ref T assignValue) => LazySet<T>(property, previousValue, ref assignValue, TransactionBase.RunningTransaction.TransactionDate);
        internal protected bool LazySet<T>(Property property, T previousValue, ref T assignValue, DateTime? moment)
        {
            assignValue = property.NormalizeOnAssignment(assignValue);

            if (previousValue is null && assignValue is null)
                return false;

            if (previousValue is not null && previousValue.Equals(assignValue))
                return false;

            if (property.PropertyType == PropertyType.Attribute && previousValue is IList)
            {
                if (assignValue is null)
                    throw new InvalidOperationException("You cannot assign null to a list property.");

                IList pv = (IList)previousValue;
                IList av = (IList)assignValue;
                if (pv.Count == 0 && av.Count == 0)
                    return false;

                if(pv.Count == av.Count)
                {
                    bool equal = true;
                    foreach (var item in pv)
                    {
                        if (!av.Contains(item))
                            equal = false;
                    }

                    if (equal)
                        return false;
                }
            }

            LazySet();
            return true;
        }
        internal protected bool LazySet<T>(Property property, IEnumerable<CollectionItem<T>> previousValues, T assignValue, DateTime? moment)
            where T : OGM
        {
            if (!previousValues.Any() && assignValue is null)
                return false;

            if (previousValues.Take(2).Count() == 1 && previousValues.First().Item.Equals(assignValue) && (previousValues.First().StartDate.IsMin() || previousValues.First().StartDate <= moment) && previousValues.First().EndDate.IsMax())
                return false;

            if (property.PropertyType == PropertyType.Attribute)
                throw new NotSupportedException("Don't use this overload for attributes.");

            LazySet();
            return true;
        }
        internal protected override async Task LazySetAsync()
        {
            if (PersistenceState == PersistenceState.OutOfScope)
                throw new InvalidOperationException("The transaction for this object has already ended.");

            await LazyGetAsync();

            if (PersistenceState == PersistenceState.New)
                PersistenceState = PersistenceState.NewAndChanged;
            else if (PersistenceState == PersistenceState.Loaded || PersistenceState == PersistenceState.Persisted)
                PersistenceState = PersistenceState.LoadedAndChanged;
        }
        internal protected Task<bool> LazySetAsync<T>(Property property, T previousValue, T assignValue) => LazySetAsync<T>(property, previousValue, assignValue, TransactionBase.RunningTransaction.TransactionDate);
        internal protected async Task<bool> LazySetAsync<T>(Property property, T previousValue, T assignValue, DateTime? moment)
        {
            if (previousValue is null && assignValue is null)
                return false;

            if (previousValue is not null && previousValue.Equals(assignValue))
                return false;

            if (property.PropertyType == PropertyType.Attribute && previousValue is IList)
            {
                if (assignValue is null)
                    throw new InvalidOperationException("You cannot assign null to a list property.");

                IList pv = (IList)previousValue;
                IList av = (IList)assignValue;
                if (pv.Count == 0 && av.Count == 0)
                    return false;

                if (pv.Count == av.Count)
                {
                    bool equal = true;
                    foreach (var item in pv)
                    {
                        if (!av.Contains(item))
                            equal = false;
                    }

                    if (equal)
                        return false;
                }
            }

            await LazySetAsync();
            return true;
        }
        internal protected async Task<bool> LazySetAsync<T>(Property property, IEnumerable<CollectionItem<T>> previousValues, T assignValue, DateTime? moment)
            where T : OGM
        {
            if (!previousValues.Any() && assignValue is null)
                return false;

            if (previousValues.Take(2).Count() == 1 && previousValues.First().Item.Equals(assignValue) && (previousValues.First().StartDate.IsMin() || previousValues.First().StartDate <= moment) && previousValues.First().EndDate.IsMax())
                return false;

            if (property.PropertyType == PropertyType.Attribute)
                throw new NotSupportedException("Don't use this overload for attributes.");

            await LazySetAsync();
            return true;
        }


        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
        public override bool Equals(object? obj)
        {
            TWrapper? other = obj as TWrapper;
            if (other is null)
                return false;

            object? key = GetKey();
            if (key is null)
                return object.ReferenceEquals(this, other);

            object? otherKey = other.GetKey();
            if (otherKey is null)
                return object.ReferenceEquals(this, other);

            return key.Equals(otherKey);
        }

        public static bool operator ==(OGM<TWrapper, TKey> a, OGM<TWrapper, TKey> b)
        {
            if (a is null && b is null)
                return true;

            if (a is null || b is null)
                return false;

            object? ka = a.GetKey();
            object? kb = b.GetKey();

            if (ka is null && kb is null)
                return true;

            if (ka is null || kb is null)
                return false;

            return ka.Equals(kb);

        }
        public static bool operator !=(OGM<TWrapper, TKey> a, OGM<TWrapper, TKey> b)
        {
            return !(a == b);
        }
    }

    public abstract class OGM<TWrapper, TData, TKey> : OGM<TWrapper, TKey>, IInnerData<TData>
        where TWrapper : OGM<TWrapper, TData, TKey>, new()
        where TData : Data<TData, TKey>, new()
    {
        protected OGM() : base()
        {
            InnerData = new TData();
            InnerData.Initialize(this);
            PersistenceState = PersistenceState.New;
            GetEntity().RaiseOnNew(this, TransactionBase.RunningTransaction);
            OriginalData = InnerData;
        }

        sealed internal override void SetKey(TKey key)
        {
            InnerData.SetKey(key);
        }

        private TData? innerData = default(TData);
        internal protected TData InnerData
        {
            get
            {
                if (innerData is null)
                    throw new InvalidOperationException("The inner data is not yet initialized.");

                return innerData;
            }
            set { innerData = value; }
        }
        internal protected TData? OriginalData = default(TData);
        TData IInnerData<TData>.InnerData { get { return InnerData; } }
        TData IInnerData<TData>.OriginalData { get { return OriginalData ?? InnerData; } }
        Data IInnerData.InnerData => InnerData;
        Data IInnerData.OriginalData => OriginalData ?? InnerData;

        public override PersistenceState PersistenceState
        {
            get { return InnerData.PersistenceState; }
            set { InnerData.PersistenceState = value; }
        }
        public override PersistenceState OriginalPersistenceState
        {
            get { return InnerData.OriginalPersistenceState; }
            set { InnerData.OriginalPersistenceState = value; }
        }

        protected override object? GetKey()
        {
            TData? data = innerData;
            if (data is null)
                return null;

            return (Entity.Key ?? throw new InvalidOperationException("No key has been defined for this entity.")).ConvertToStoredType(data.GetKey());
        }
        protected internal override void SetKey(object key)
        {
            InnerData.SetKey((Entity.Key ?? throw new InvalidOperationException("No key has been defined for this entity.")).ConvertFromStoredType(key)!);
        }

        protected override IDictionary<string, object?> GetData()
        {
            return InnerData.MapTo();
        }
        protected override void SetData(IReadOnlyDictionary<string, object?> data)
        {
            InnerData.MapFrom(data);
        }

        sealed internal protected override void AfterSetData()
        {
            OriginalData = InnerData;
        }

        protected void KeySet<T>(Property property, T value, Action<T> set)
        {
            if (Entity.FunctionalId is not null)
                throw new InvalidOperationException("A functional ID key cannot be set on a generated entity.");

            if (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged)
                throw new InvalidOperationException("You cannot set the key unless if the object is a newly created one.");

            if (InnerData.HasKey)
                throw new InvalidOperationException("You cannot set the key multiple times.");

            if (set is not null)
                set.Invoke(property.NormalizeOnAssignment(value));

            if (InnerData.HasKey)
            {
                PersistenceState = PersistenceState.NewAndChanged;
                RunningTransaction.Register(Entity.Name, Flavor, this);
            }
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
        protected static List<TWrapper> FromQuery(string name, params IParameter[] parameters)
        {
            EnsureStaticFlavor(false);
            InitializeStoredQueries();

            ICompiledQuery query = StoredQueries![name];
            return LoadWhere(query, parameters);
        }
        protected static List<TWrapper> FromQuery(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(false);
            InitializeStoredQueries();

            ICompiledQuery query = StoredQueries![name];
            return LoadWhere(query, parameters, page, size, ascending, orderBy);
        }
        protected static Task<List<TWrapper>> FromQueryAsync(string name, params IParameter[] parameters)
        {
            EnsureStaticFlavor(true);
            InitializeStoredQueries();

            ICompiledQuery query = StoredQueries![name];
            return LoadWhereAsync(query, parameters);
        }
        protected static Task<List<TWrapper>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy)
        {
            EnsureStaticFlavor(true);
            InitializeStoredQueries();

            ICompiledQuery query = StoredQueries![name];
            return LoadWhereAsync(query, parameters, page, size, ascending, orderBy);
        }

        private static void InitializeStoredQueries()
        {
            if (StoredQueries is not null && IsInitialized)
                return;

            lock (typeof(TWrapper))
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

    public interface IInnerData
    {
        Data InnerData { get; }
        Data OriginalData { get; }
    }
    public interface IInnerData<TData> : IInnerData
    {
        new TData InnerData { get; }
        new TData OriginalData { get; }
    }
}
