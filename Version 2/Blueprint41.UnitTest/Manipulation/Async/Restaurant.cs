#nullable disable
#pragma warning disable S101 // Types should be named in PascalCase
#pragma warning disable CS8981 // Names should not be lower type only
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable VSSpell001 // Spell Check

// ASYNC

using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

using Blueprint41;
using Blueprint41.Core;
using Blueprint41.Events;
using Blueprint41.Query;
using Blueprint41.DatastoreTemplates;
using q = Datastore.Query;
using node = Datastore.Query.Node;
using dst = Blueprint41.DatastoreTemplates;

namespace Datastore.Manipulation.Async
{
    public interface IRestaurantOriginalData : IBaseEntityOriginalData
    {
        string Name { get; }
        Task<City> GetCityAsync();
        Task<IEnumerable<Person>> PersonsAsync();
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(Restaurant.DebuggerView))]
    public partial class Restaurant : OGM<Restaurant, Restaurant.RestaurantData, System.String>, IBaseEntity, IRestaurantOriginalData
    {
        #region Initialize


        [Obsolete]
        static Restaurant()
        {
            Datastore.Manipulation.Sync.Register.Types();
            Datastore.Manipulation.Async.Register.Types();
        }


        protected override void RegisterGeneratedStoredQueries()
        {
            #region LoadByKeys
            
            RegisterQuery(nameof(LoadByKeysAsync), (query, alias) => query.
                Where(alias.Uid.In(Parameter.New<System.String>(Param0))));

            #endregion

            #region LoadByUid

            RegisterQuery(nameof(LoadByUidAsync), (query, alias) => query.
                Where(alias.Uid == Parameter.New<System.String>(Param0)));

            #endregion

            AdditionalGeneratedStoredQueries();
        }
        public async static Task<Restaurant> LoadByUidAsync(System.String uid)
        {
            return (await FromQueryAsync(nameof(LoadByUidAsync), new Parameter(Param0, uid)).ConfigureAwait(false)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static async Task<Dictionary<System.String, Restaurant>> LoadByKeysAsync(IEnumerable<System.String> uids)
        {
            return (await FromQueryAsync(nameof(LoadByKeysAsync), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ConfigureAwait(false)).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.RestaurantAlias, IWhereQuery> query)
        {
            q.RestaurantAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Restaurant.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Task<Restaurant> LoadAsync(System.String key) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.LoadAsync(key);
        public new static Task<Restaurant> LoadAsync(System.String key, bool locked) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.LoadAsync(key, locked);

        public new static Task<List<Restaurant>> GetAllAsync() => OGM<Restaurant, Restaurant.RestaurantData, System.String>.GetAllAsync();
        public new static Task<List<Restaurant>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<Restaurant>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);

        public new static Task<List<Restaurant>> LoadWhereAsync(ICompiledQuery query) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.LoadWhereAsync(query);
        public new static Task<List<Restaurant>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<Restaurant>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, orderBy);
        public new static Task<List<Restaurant>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, ascending, orderBy);

        public new static Task<List<Restaurant>> SearchAsync(string text, params Property[] properties) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.SearchAsync(text, properties);
        public new static Task<List<Restaurant>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<Restaurant>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.SearchAsync(text, page, pageSize, ascending, properties);

        public new static Task<List<Restaurant>> FromQueryAsync(string name, params IParameter[] parameters) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.FromQueryAsync(name, parameters);
        public new static Task<List<Restaurant>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<Restaurant, Restaurant.RestaurantData, System.String>.FromQueryAsync(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"Restaurant {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Name: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Name ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly Restaurant entity;
            public DebuggerView(Restaurant entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Name => entity.InnerData.Name;
            public EntityCollectionAsync<City> City => entity.InnerData.City;
            public EntityCollectionAsync<Person> Persons => entity.InnerData.Persons;
            public string Uid => entity.InnerData.Uid;
            public System.DateTime LastModifiedOn => entity.InnerData.LastModifiedOn;
            public string NodeType => entity.InnerData.NodeType;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        protected override void LazySet()
        {
            base.LazySet();
            if (PersistenceState == PersistenceState.NewAndChanged || PersistenceState == PersistenceState.LoadedAndChanged)
            {
                if (ReferenceEquals(InnerData, OriginalData))
                    OriginalData = new RestaurantData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class RestaurantData : Data<RestaurantData, System.String>
        {
            public RestaurantData()
            {

            }

            public RestaurantData(RestaurantData data)
            {
                Name = data.Name;
                City = data.City;
                Persons = data.Persons;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "Restaurant";

                City = new EntityCollectionAsync<City>(Wrapper, Members.City, EntityFlavor.Async);
                Persons = new EntityCollectionAsync<Person>(Wrapper, Members.Persons, EntityFlavor.Async);
            }
            public string NodeType { get; private set; }
            sealed public override System.String GetKey() { return Entity.Parent.PersistenceProvider.ConvertFromStoredType<System.String>(Uid); }
            sealed protected override void SetKey(System.String key) { Uid = (string)Entity.Parent.PersistenceProvider.ConvertToStoredType<System.String>(key); base.SetKey(Uid); }

            #endregion
            #region Map Data

            sealed public override IDictionary<string, object> MapTo()
            {
                IDictionary<string, object> dictionary = new Dictionary<string, object>();
                dictionary.Add("Name",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Name));
                dictionary.Add("Uid",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Uid));
                dictionary.Add("LastModifiedOn",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(System.DateTime), LastModifiedOn));
                return dictionary;
            }

            sealed public override void MapFrom(IReadOnlyDictionary<string, object> properties)
            {
                object value;
                if (properties.TryGetValue("Name", out value))
                    Name = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("Uid", out value))
                    Uid = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("LastModifiedOn", out value))
                    LastModifiedOn = (System.DateTime)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(System.DateTime), value);
            }

            #endregion

            #region Members for interface IRestaurant

            public string Name { get; set; }
            public EntityCollectionAsync<City> City { get; private set; }
            public EntityCollectionAsync<Person> Persons { get; private set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IRestaurant

        public string Name { get { LazyGet(); return InnerData.Name; } set { if (LazySet(Members.Name, InnerData.Name, value)) InnerData.Name = value; } }
        public Task<City> GetCityAsync()
        {
            return ((ILookupHelperAsync<City>)InnerData.City).GetItemAsync(null);
        }
        private void ClearCity(DateTime? moment)
        {
            ((ILookupHelperAsync<City>)InnerData.City).ClearLookup(moment);
        }
        private Task ClearCityAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<City>)InnerData.City).ClearLookupAsync(moment);
        }
        public Task<EntityCollectionAsync<Person>> PersonsAsync() { return InnerData.Persons.LoadAsync(); }
        private void ClearPersons(DateTime? moment)
        {
            ((ILookupHelperAsync<Person>)InnerData.Persons).ClearLookup(moment);
        }
        private Task ClearPersonsAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<Person>)InnerData.Persons).ClearLookupAsync(moment);
        }

        #endregion
        #region Members for interface IBaseEntity

        public string Uid { get { return InnerData.Uid; } }
        public System.DateTime LastModifiedOn { get { LazyGet(); return InnerData.LastModifiedOn; } set { if (LazySet(Members.LastModifiedOn, InnerData.LastModifiedOn, value)) InnerData.LastModifiedOn = value; } }
        protected override DateTime GetRowVersion() { return LastModifiedOn; }
        protected override void SetRowVersion(DateTime? value) { LastModifiedOn = value ?? DateTime.MinValue; }

        #endregion

        #region Virtual Node Type
        
        public string NodeType  { get { return InnerData.NodeType; } }
        
        #endregion

        #endregion

        #region Relationship Properties

        #region City (Lookup)

        public async Task<RESTAURANT_LOCATED_AT> CityRelationAsync()
        {
            return (await RESTAURANT_LOCATED_AT.LoadAsync(_queryCityRelation.Value, ("key", Uid))).FirstOrDefault();
        }
        private readonly Lazy<ICompiled> _queryCityRelation = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Restaurant.Alias(out var inAlias).In.RESTAURANT_LOCATED_AT.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public async Task<RESTAURANT_LOCATED_AT> GetCityIfAsync(Func<RESTAURANT_LOCATED_AT.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Restaurant.Alias(out var inAlias).In.RESTAURANT_LOCATED_AT.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new RESTAURANT_LOCATED_AT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await RESTAURANT_LOCATED_AT.LoadAsync(query)).FirstOrDefault();
        }
        public async Task<RESTAURANT_LOCATED_AT> GetCityIfAsync(Func<RESTAURANT_LOCATED_AT.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Restaurant.Alias(out var inAlias).In.RESTAURANT_LOCATED_AT.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new RESTAURANT_LOCATED_AT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await RESTAURANT_LOCATED_AT.LoadAsync(query)).FirstOrDefault();
        }
        public Task<RESTAURANT_LOCATED_AT> GetCityIfAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return GetCityIfAsync(delegate(RESTAURANT_LOCATED_AT.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public Task SetCityAsync(City city)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();

            return ((ILookupHelperAsync<City>)InnerData.City).SetItemAsync(city, null, properties);
        }

        #endregion

        #region Persons (Collection)

        public Task<List<PERSON_EATS_AT>> PersonRelationsAsync()
        {
            return PERSON_EATS_AT.LoadAsync(_queryPersonRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryPersonRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_EATS_AT.Alias(out var relAlias).Out.Restaurant.Alias(out var outAlias))
                .Where(outAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<PERSON_EATS_AT>> PersonsWhereAsync(Func<PERSON_EATS_AT.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_EATS_AT.Alias(out var relAlias).Out.Restaurant.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_EATS_AT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_EATS_AT.LoadAsync(query);
        }
        public Task<List<PERSON_EATS_AT>> PersonsWhereAsync(Func<PERSON_EATS_AT.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_EATS_AT.Alias(out var relAlias).Out.Restaurant.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_EATS_AT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_EATS_AT.LoadAsync(query);
        }
        public Task<List<PERSON_EATS_AT>> PersonsWhereAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return PersonsWhereAsync(delegate(PERSON_EATS_AT.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddPersonAsync(Person person)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            await InnerData.Persons.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<Person>)InnerData.Persons).AddItem(person, null, properties);
        }
        public async Task RemovePersonAsync(Person person)
        {
            (await PersonsAsync()).Remove(person);
        }

        #endregion

        private static readonly Parameter key = Parameter.New<string>("key");
        private static readonly Parameter moment = Parameter.New<DateTime>("moment");

        #endregion

        #region Reflection

        private static RestaurantMembers members = null;
        public static RestaurantMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(Restaurant))
                    {
                        if (members is null)
                            members = new RestaurantMembers();
                    }
                }
                return members;
            }
        }
        public class RestaurantMembers
        {
            internal RestaurantMembers() { }

            #region Members for interface IRestaurant

            public EntityProperty Name { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Restaurant"].Properties["Name"];
            public EntityProperty City { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Restaurant"].Properties["City"];
            public EntityProperty Persons { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Restaurant"].Properties["Persons"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static RestaurantFullTextMembers fullTextMembers = null;
        public static RestaurantFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(Restaurant))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new RestaurantFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class RestaurantFullTextMembers
        {
            internal RestaurantFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(Restaurant))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Restaurant"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Async;

        private static RestaurantEvents events = null;
        public static RestaurantEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(Restaurant))
                    {
                        if (events is null)
                            events = new RestaurantEvents();
                    }
                }
                return events;
            }
        }
        public class RestaurantEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<Restaurant, EntityEventArgs> onNew;
            public event dst.EventHandler<Restaurant, EntityEventArgs> OnNew
            {
                add
                {
                    lock (this)
                    {
                        if (!onNewIsRegistered)
                        {
                            Entity.Events.OnNewAsync -= onNewProxy;
                            Entity.Events.OnNewAsync += onNewProxy;
                            onNewIsRegistered = true;
                        }
                        onNew += value;
                    }
                }
                remove
                {
                    lock (this)
                    {
                        onNew -= value;
                        if (onNew is null && onNewIsRegistered)
                        {
                            Entity.Events.OnNewAsync -= onNewProxy;
                            onNewIsRegistered = false;
                        }
                    }
                }
            }
            
            private void onNewProxy(object sender, EntityEventArgs args)
            {
                dst.EventHandler<Restaurant, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((Restaurant)sender, args);
            }

            #endregion

        }

        #endregion

        #region IRestaurantOriginalData

        public IRestaurantOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IRestaurant

        string IRestaurantOriginalData.Name { get { return OriginalData.Name; } }
        Task<City> IRestaurantOriginalData.GetCityAsync() { return ((ILookupHelperAsync<City>)OriginalData.City).GetOriginalItemAsync(null); }
        Task<IEnumerable<Person>> IRestaurantOriginalData.PersonsAsync() { return OriginalData.Persons.OriginalDataAsync(); }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
