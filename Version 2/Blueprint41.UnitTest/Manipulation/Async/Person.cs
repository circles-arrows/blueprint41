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
    public interface IPersonOriginalData : IBaseEntityOriginalData
    {
        string Name { get; }
        Task<IEnumerable<IDocument>> DocumentsAsync();
        Task<IEnumerable<Picture>> Documents_PictureAsync();
        Task<IEnumerable<Invoice>> Documents_InvoiceAsync();
        Task<IEnumerable<Restaurant>> RestaurantsAsync();
        Task<IEnumerable<Movie>> DirectedMoviesAsync();
        Task<IEnumerable<Movie>> ActedInMoviesAsync();
        Task<IEnumerable<StreamingService>> StreamingServiceSubscriptionsAsync();
        Task<IEnumerable<Movie>> WatchedMoviesAsync();
        Task<City> GetCityAsync();
        Task<City> GetCityAsync(DateTime moment);
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(Person.DebuggerView))]
    public partial class Person : OGM<Person, Person.PersonData, System.String>, IBaseEntity, IPersonOriginalData
    {
        #region Initialize


        [Obsolete]
        static Person()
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
        public async static Task<Person> LoadByUidAsync(System.String uid)
        {
            return (await FromQueryAsync(nameof(LoadByUidAsync), new Parameter(Param0, uid)).ConfigureAwait(false)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static async Task<Dictionary<System.String, Person>> LoadByKeysAsync(IEnumerable<System.String> uids)
        {
            return (await FromQueryAsync(nameof(LoadByKeysAsync), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ConfigureAwait(false)).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.PersonAlias, IWhereQuery> query)
        {
            q.PersonAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Person.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Task<Person> LoadAsync(System.String key) => OGM<Person, Person.PersonData, System.String>.LoadAsync(key);
        public new static Task<Person> LoadAsync(System.String key, bool locked) => OGM<Person, Person.PersonData, System.String>.LoadAsync(key, locked);

        public new static Task<List<Person>> GetAllAsync() => OGM<Person, Person.PersonData, System.String>.GetAllAsync();
        public new static Task<List<Person>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGM<Person, Person.PersonData, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<Person>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Person, Person.PersonData, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);

        public new static Task<List<Person>> LoadWhereAsync(ICompiledQuery query) => OGM<Person, Person.PersonData, System.String>.LoadWhereAsync(query);
        public new static Task<List<Person>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGM<Person, Person.PersonData, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<Person>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<Person, Person.PersonData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, orderBy);
        public new static Task<List<Person>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Person, Person.PersonData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, ascending, orderBy);

        public new static Task<List<Person>> SearchAsync(string text, params Property[] properties) => OGM<Person, Person.PersonData, System.String>.SearchAsync(text, properties);
        public new static Task<List<Person>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<Person, Person.PersonData, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<Person>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<Person, Person.PersonData, System.String>.SearchAsync(text, page, pageSize, ascending, properties);

        public new static Task<List<Person>> FromQueryAsync(string name, params IParameter[] parameters) => OGM<Person, Person.PersonData, System.String>.FromQueryAsync(name, parameters);
        public new static Task<List<Person>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<Person, Person.PersonData, System.String>.FromQueryAsync(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"Person {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Name: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Name ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly Person entity;
            public DebuggerView(Person entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Name => entity.InnerData.Name;
            public EntityCollectionAsync<IDocument> Documents => entity.InnerData.Documents;
            public EntityCollectionAsync<Restaurant> Restaurants => entity.InnerData.Restaurants;
            public EntityCollectionAsync<Movie> DirectedMovies => entity.InnerData.DirectedMovies;
            public EntityCollectionAsync<Movie> ActedInMovies => entity.InnerData.ActedInMovies;
            public EntityTimeCollectionAsync<StreamingService> StreamingServiceSubscriptions => entity.InnerData.StreamingServiceSubscriptions;
            public EntityCollectionAsync<Movie> WatchedMovies => entity.InnerData.WatchedMovies;
            public EntityTimeCollectionAsync<City> City => entity.InnerData.City;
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
                    OriginalData = new PersonData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

            if (InnerData.Name is null)
                throw new PersistenceException(string.Format("Cannot save Person with key '{0}' because the Name cannot be null.", this.Uid?.ToString() ?? "<null>"));
        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class PersonData : Data<PersonData, System.String>
        {
            public PersonData()
            {

            }

            public PersonData(PersonData data)
            {
                Name = data.Name;
                Documents = data.Documents;
                Restaurants = data.Restaurants;
                DirectedMovies = data.DirectedMovies;
                ActedInMovies = data.ActedInMovies;
                StreamingServiceSubscriptions = data.StreamingServiceSubscriptions;
                WatchedMovies = data.WatchedMovies;
                City = data.City;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "Person";

                Documents = new EntityCollectionAsync<IDocument>(Wrapper, Members.Documents, EntityFlavor.Async);
                Restaurants = new EntityCollectionAsync<Restaurant>(Wrapper, Members.Restaurants, EntityFlavor.Async);
                DirectedMovies = new EntityCollectionAsync<Movie>(Wrapper, Members.DirectedMovies, EntityFlavor.Async);
                ActedInMovies = new EntityCollectionAsync<Movie>(Wrapper, Members.ActedInMovies, EntityFlavor.Async);
                StreamingServiceSubscriptions = new EntityTimeCollectionAsync<StreamingService>(Wrapper, Members.StreamingServiceSubscriptions, EntityFlavor.Async);
                WatchedMovies = new EntityCollectionAsync<Movie>(Wrapper, Members.WatchedMovies, EntityFlavor.Async);
                City = new EntityTimeCollectionAsync<City>(Wrapper, Members.City, EntityFlavor.Async);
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

            #region Members for interface IPerson

            public string Name { get; set; }
            public EntityCollectionAsync<IDocument> Documents { get; private set; }
            public EntityCollectionAsync<Restaurant> Restaurants { get; private set; }
            public EntityCollectionAsync<Movie> DirectedMovies { get; private set; }
            public EntityCollectionAsync<Movie> ActedInMovies { get; private set; }
            public EntityTimeCollectionAsync<StreamingService> StreamingServiceSubscriptions { get; private set; }
            public EntityCollectionAsync<Movie> WatchedMovies { get; private set; }
            public EntityTimeCollectionAsync<City> City { get; private set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IPerson

        public string Name { get { LazyGet(); return InnerData.Name; } set { if (LazySet(Members.Name, InnerData.Name, value)) InnerData.Name = value; } }
        public Task<EntityCollectionAsync<IDocument>> DocumentsAsync() { return InnerData.Documents.LoadAsync(); }
        public async Task<IEnumerable<Picture>> Documents_PictureAsync() { return (await InnerData.Documents.LoadAsync()).Where(item => item is Picture).Cast<Picture>(); }
        public async Task<IEnumerable<Invoice>> Documents_InvoiceAsync() { return (await InnerData.Documents.LoadAsync()).Where(item => item is Invoice).Cast<Invoice>(); }
        public Task<EntityCollectionAsync<Restaurant>> RestaurantsAsync() { return InnerData.Restaurants.LoadAsync(); }
        private void ClearRestaurants(DateTime? moment)
        {
            ((ILookupHelperAsync<Restaurant>)InnerData.Restaurants).ClearLookup(moment);
        }
        private Task ClearRestaurantsAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<Restaurant>)InnerData.Restaurants).ClearLookupAsync(moment);
        }
        public Task<EntityCollectionAsync<Movie>> DirectedMoviesAsync() { return InnerData.DirectedMovies.LoadAsync(); }
        private void ClearDirectedMovies(DateTime? moment)
        {
            ((ILookupHelperAsync<Movie>)InnerData.DirectedMovies).ClearLookup(moment);
        }
        private Task ClearDirectedMoviesAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<Movie>)InnerData.DirectedMovies).ClearLookupAsync(moment);
        }
        public Task<EntityCollectionAsync<Movie>> ActedInMoviesAsync() { return InnerData.ActedInMovies.LoadAsync(); }
        private void ClearActedInMovies(DateTime? moment)
        {
            ((ILookupHelperAsync<Movie>)InnerData.ActedInMovies).ClearLookup(moment);
        }
        private Task ClearActedInMoviesAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<Movie>)InnerData.ActedInMovies).ClearLookupAsync(moment);
        }
        public Task<EntityTimeCollectionAsync<StreamingService>> StreamingServiceSubscriptionsAsync() { return InnerData.StreamingServiceSubscriptions.LoadAsync(); }
        private void ClearStreamingServiceSubscriptions(DateTime? moment)
        {
            ((ILookupHelperAsync<StreamingService>)InnerData.StreamingServiceSubscriptions).ClearLookup(moment);
        }
        private Task ClearStreamingServiceSubscriptionsAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<StreamingService>)InnerData.StreamingServiceSubscriptions).ClearLookupAsync(moment);
        }
        public Task<EntityCollectionAsync<Movie>> WatchedMoviesAsync() { return InnerData.WatchedMovies.LoadAsync(); }
        public Task<City> GetCityAsync()
        {
            return GetCityAsync(TransactionBase.Current?.TransactionDate ?? DateTime.UtcNow);
        }
        public Task<City> GetCityAsync(DateTime moment)
        {
            return ((ILookupHelperAsync<City>)InnerData.City).GetItemAsync(moment);
        }
        public Task<IEnumerable<CollectionItem<City>>> GetCitiesAsync(DateTime? from, DateTime? till)
        {
            return ((ILookupHelperAsync<City>)InnerData.City).GetItemsAsync(from, till);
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

        #region Documents (Collection)

        public Task<List<PERSON_HAS_DOCUMENT>> DocumentRelationsAsync()
        {
            return PERSON_HAS_DOCUMENT.LoadAsync(_queryDocumentRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryDocumentRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<PERSON_HAS_DOCUMENT>> DocumentsWhereAsync(Func<PERSON_HAS_DOCUMENT.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_HAS_DOCUMENT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_HAS_DOCUMENT.LoadAsync(query);
        }
        public Task<List<PERSON_HAS_DOCUMENT>> DocumentsWhereAsync(Func<PERSON_HAS_DOCUMENT.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_HAS_DOCUMENT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_HAS_DOCUMENT.LoadAsync(query);
        }
        public Task<List<PERSON_HAS_DOCUMENT>> DocumentsWhereAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return DocumentsWhereAsync(delegate(PERSON_HAS_DOCUMENT.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddDocumentAsync(IDocument document)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            await InnerData.Documents.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<IDocument>)InnerData.Documents).AddItem(document, null, properties);
        }
        public async Task RemoveDocumentAsync(IDocument document)
        {
            (await DocumentsAsync()).Remove(document);
        }

        #endregion

        #region Restaurants (Collection)

        public Task<List<PERSON_EATS_AT>> RestaurantRelationsAsync()
        {
            return PERSON_EATS_AT.LoadAsync(_queryRestaurantRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryRestaurantRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_EATS_AT.Alias(out var relAlias).Out.Restaurant.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<PERSON_EATS_AT>> RestaurantsWhereAsync(Func<PERSON_EATS_AT.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_EATS_AT.Alias(out var relAlias).Out.Restaurant.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_EATS_AT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_EATS_AT.LoadAsync(query);
        }
        public Task<List<PERSON_EATS_AT>> RestaurantsWhereAsync(Func<PERSON_EATS_AT.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_EATS_AT.Alias(out var relAlias).Out.Restaurant.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_EATS_AT.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_EATS_AT.LoadAsync(query);
        }
        public Task<List<PERSON_EATS_AT>> RestaurantsWhereAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return RestaurantsWhereAsync(delegate(PERSON_EATS_AT.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddRestaurantAsync(Restaurant restaurant)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            await InnerData.Restaurants.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<Restaurant>)InnerData.Restaurants).AddItem(restaurant, null, properties);
        }
        public async Task RemoveRestaurantAsync(Restaurant restaurant)
        {
            (await RestaurantsAsync()).Remove(restaurant);
        }

        #endregion

        #region DirectedMovies (Collection)

        public Task<List<PERSON_DIRECTED>> DirectedMovieRelationsAsync()
        {
            return PERSON_DIRECTED.LoadAsync(_queryDirectedMovieRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryDirectedMovieRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<PERSON_DIRECTED>> DirectedMoviesWhereAsync(Func<PERSON_DIRECTED.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_DIRECTED.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_DIRECTED.LoadAsync(query);
        }
        public Task<List<PERSON_DIRECTED>> DirectedMoviesWhereAsync(Func<PERSON_DIRECTED.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_DIRECTED.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_DIRECTED.LoadAsync(query);
        }
        public Task<List<PERSON_DIRECTED>> DirectedMoviesWhereAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return DirectedMoviesWhereAsync(delegate(PERSON_DIRECTED.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddDirectedMovieAsync(Movie movie)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            await InnerData.DirectedMovies.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<Movie>)InnerData.DirectedMovies).AddItem(movie, null, properties);
        }
        public async Task RemoveDirectedMovieAsync(Movie movie)
        {
            (await DirectedMoviesAsync()).Remove(movie);
        }

        #endregion

        #region ActedInMovies (Collection)

        public Task<List<ACTED_IN>> ActedInMovieRelationsAsync()
        {
            return ACTED_IN.LoadAsync(_queryActedInMovieRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryActedInMovieRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<ACTED_IN>> ActedInMoviesWhereAsync(Func<ACTED_IN.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new ACTED_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return ACTED_IN.LoadAsync(query);
        }
        public Task<List<ACTED_IN>> ActedInMoviesWhereAsync(Func<ACTED_IN.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new ACTED_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return ACTED_IN.LoadAsync(query);
        }
        public Task<List<ACTED_IN>> ActedInMoviesWhereAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return ActedInMoviesWhereAsync(delegate(ACTED_IN.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddActedInMovieAsync(Movie movie)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            await InnerData.ActedInMovies.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<Movie>)InnerData.ActedInMovies).AddItem(movie, null, properties);
        }
        public async Task RemoveActedInMovieAsync(Movie movie)
        {
            (await ActedInMoviesAsync()).Remove(movie);
        }

        #endregion

        #region StreamingServiceSubscriptions (Time Dependent Collection)

        public Task<List<SUBSCRIBED_TO_STREAMING_SERVICE>> StreamingServiceSubscriptionRelationsAsync()
        {
            return SUBSCRIBED_TO_STREAMING_SERVICE.LoadAsync(_queryStreamingServiceSubscriptionRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryStreamingServiceSubscriptionRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.SUBSCRIBED_TO_STREAMING_SERVICE.Alias(out var relAlias).Out.StreamingService.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<SUBSCRIBED_TO_STREAMING_SERVICE>> StreamingServiceSubscriptionsWhereAsync(Func<SUBSCRIBED_TO_STREAMING_SERVICE.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.SUBSCRIBED_TO_STREAMING_SERVICE.Alias(out var relAlias).Out.StreamingService.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new SUBSCRIBED_TO_STREAMING_SERVICE.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return SUBSCRIBED_TO_STREAMING_SERVICE.LoadAsync(query);
        }
        public Task<List<SUBSCRIBED_TO_STREAMING_SERVICE>> StreamingServiceSubscriptionsWhereAsync(Func<SUBSCRIBED_TO_STREAMING_SERVICE.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.SUBSCRIBED_TO_STREAMING_SERVICE.Alias(out var relAlias).Out.StreamingService.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new SUBSCRIBED_TO_STREAMING_SERVICE.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return SUBSCRIBED_TO_STREAMING_SERVICE.LoadAsync(query);
        }
        public Task<List<SUBSCRIBED_TO_STREAMING_SERVICE>> StreamingServiceSubscriptionsWhereAsync(JsNotation<DateTime?> Moment = default, JsNotation<System.DateTime?> CreationDate = default, JsNotation<decimal> MonthlyFee = default)
        {
            return StreamingServiceSubscriptionsWhereAsync(delegate(SUBSCRIBED_TO_STREAMING_SERVICE.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (MonthlyFee.HasValue) conditions.Add(alias.MonthlyFee == MonthlyFee.Value);
                if (Moment.HasValue) conditions.AddRange(alias.Moment(Moment.Value));

                return conditions.ToArray();
            });
        }
        public async Task AddStreamingServiceSubscriptionAsync(StreamingService streamingService, DateTime? moment, JsNotation<decimal> MonthlyFee = default)
        {
            if (moment is null)
                moment = TransactionBase.Current?.TransactionDate ??  DateTime.UtcNow;

            Dictionary<string, object> properties = new Dictionary<string, object>();
            if (MonthlyFee.HasValue) properties.Add("MonthlyFee", MonthlyFee.Value);
            await InnerData.StreamingServiceSubscriptions.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<StreamingService>)InnerData.StreamingServiceSubscriptions).AddItem(streamingService, moment, properties);
        }
        public async Task RemoveStreamingServiceSubscriptionAsync(StreamingService streamingService, DateTime? moment)
        {
            (await StreamingServiceSubscriptionsAsync()).Remove(streamingService, moment);
        }

        #endregion

        #region WatchedMovies (Collection)

        public Task<List<WATCHED_MOVIE>> WatchedMovieRelationsAsync()
        {
            return WATCHED_MOVIE.LoadAsync(_queryWatchedMovieRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryWatchedMovieRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.WATCHED_MOVIE.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<WATCHED_MOVIE>> WatchedMoviesWhereAsync(Func<WATCHED_MOVIE.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.WATCHED_MOVIE.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new WATCHED_MOVIE.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return WATCHED_MOVIE.LoadAsync(query);
        }
        public Task<List<WATCHED_MOVIE>> WatchedMoviesWhereAsync(Func<WATCHED_MOVIE.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.WATCHED_MOVIE.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new WATCHED_MOVIE.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return WATCHED_MOVIE.LoadAsync(query);
        }
        public Task<List<WATCHED_MOVIE>> WatchedMoviesWhereAsync(JsNotation<System.DateTime?> CreationDate = default, JsNotation<int> MinutesWatched = default)
        {
            return WatchedMoviesWhereAsync(delegate(WATCHED_MOVIE.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (MinutesWatched.HasValue) conditions.Add(alias.MinutesWatched == MinutesWatched.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddWatchedMovieAsync(Movie movie, JsNotation<int> MinutesWatched = default)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            if (MinutesWatched.HasValue) properties.Add("MinutesWatched", MinutesWatched.Value);
            await InnerData.WatchedMovies.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<Movie>)InnerData.WatchedMovies).AddItem(movie, null, properties);
        }
        public async Task RemoveWatchedMovieAsync(Movie movie)
        {
            (await WatchedMoviesAsync()).Remove(movie);
        }

        #endregion

        #region City (Time Dependent Lookup)

        public async Task<PERSON_LIVES_IN> CityRelationAsync(DateTime? moment = null)
        {
            if (moment is null)
                moment = TransactionBase.Current?.TransactionDate ??  DateTime.UtcNow;

            return (await PERSON_LIVES_IN.LoadAsync(_queryCityRelation.Value, ("key", Uid), ("moment", moment))).FirstOrDefault();
        }
        private readonly Lazy<ICompiled> _queryCityRelation = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_LIVES_IN.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .And(relAlias.Moment(moment))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<PERSON_LIVES_IN>> CityRelationsAsync()
        {
            return PERSON_LIVES_IN.LoadAsync(_queryCityRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryCityRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_LIVES_IN.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public async Task<PERSON_LIVES_IN> GetCityIfAsync(DateTime? moment, Func<PERSON_LIVES_IN.Alias, QueryCondition> expression)
        {
            if (moment is null)
                moment = TransactionBase.Current?.TransactionDate ??  DateTime.UtcNow;

            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_LIVES_IN.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_LIVES_IN.Alias(relAlias, inAlias, outAlias)))
                .And(relAlias.Moment(moment))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await PERSON_LIVES_IN.LoadAsync(query)).FirstOrDefault();
        }
        public async Task<PERSON_LIVES_IN> GetCityIfAsync(DateTime? moment, Func<PERSON_LIVES_IN.Alias, QueryCondition[]> expression)
        {
            if (moment is null)
                moment = TransactionBase.Current?.TransactionDate ??  DateTime.UtcNow;

            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_LIVES_IN.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_LIVES_IN.Alias(relAlias, inAlias, outAlias)))
                .And(relAlias.Moment(moment))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await PERSON_LIVES_IN.LoadAsync(query)).FirstOrDefault();
        }
        public Task<PERSON_LIVES_IN> GetCityIfAsync(DateTime? moment, JsNotation<string> AddressLine1 = default, JsNotation<string> AddressLine2 = default, JsNotation<string> AddressLine3 = default, JsNotation<System.DateTime?> CreationDate = default)
        {
            return GetCityIfAsync(moment, delegate(PERSON_LIVES_IN.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (AddressLine1.HasValue) conditions.Add(alias.AddressLine1 == AddressLine1.Value);
                if (AddressLine2.HasValue) conditions.Add(alias.AddressLine2 == AddressLine2.Value);
                if (AddressLine3.HasValue) conditions.Add(alias.AddressLine3 == AddressLine3.Value);

                return conditions.ToArray();
            });
        }
        public Task<List<PERSON_LIVES_IN>> CityWhereAsync(Func<PERSON_LIVES_IN.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_LIVES_IN.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_LIVES_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_LIVES_IN.LoadAsync(query);
        }
        public Task<List<PERSON_LIVES_IN>> CityWhereAsync(Func<PERSON_LIVES_IN.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_LIVES_IN.Alias(out var relAlias).Out.City.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_LIVES_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_LIVES_IN.LoadAsync(query);
        }
        public Task<List<PERSON_LIVES_IN>> CityWhereAsync(JsNotation<DateTime?> Moment = default, JsNotation<string> AddressLine1 = default, JsNotation<string> AddressLine2 = default, JsNotation<string> AddressLine3 = default, JsNotation<System.DateTime?> CreationDate = default)
        {
            return CityWhereAsync(delegate(PERSON_LIVES_IN.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (AddressLine1.HasValue) conditions.Add(alias.AddressLine1 == AddressLine1.Value);
                if (AddressLine2.HasValue) conditions.Add(alias.AddressLine2 == AddressLine2.Value);
                if (AddressLine3.HasValue) conditions.Add(alias.AddressLine3 == AddressLine3.Value);
                if (Moment.HasValue) conditions.AddRange(alias.Moment(Moment.Value));

                return conditions.ToArray();
            });
        }
        public Task SetCityAsync(City city, DateTime? moment, JsNotation<string> AddressLine1 = default, JsNotation<string> AddressLine2 = default, JsNotation<string> AddressLine3 = default)
        {
            if (moment is null)
                moment = TransactionBase.Current?.TransactionDate ??  DateTime.UtcNow;

            Dictionary<string, object> properties = new Dictionary<string, object>();
            if (AddressLine1.HasValue) properties.Add("AddressLine1", AddressLine1.Value);
            if (AddressLine2.HasValue) properties.Add("AddressLine2", AddressLine2.Value);
            if (AddressLine3.HasValue) properties.Add("AddressLine3", AddressLine3.Value);
        
            return ((ILookupHelperAsync<City>)InnerData.City).SetItemAsync(city, moment, properties);
        }

        #endregion

        private static readonly Parameter key = Parameter.New<string>("key");
        private static readonly Parameter moment = Parameter.New<DateTime>("moment");

        #endregion

        #region Reflection

        private static PersonMembers members = null;
        public static PersonMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(Person))
                    {
                        if (members is null)
                            members = new PersonMembers();
                    }
                }
                return members;
            }
        }
        public class PersonMembers
        {
            internal PersonMembers() { }

            #region Members for interface IPerson

            public EntityProperty Name { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["Name"];
            public EntityProperty Documents { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["Documents"];
            public EntityProperty Restaurants { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["Restaurants"];
            public EntityProperty DirectedMovies { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["DirectedMovies"];
            public EntityProperty ActedInMovies { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["ActedInMovies"];
            public EntityProperty StreamingServiceSubscriptions { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["StreamingServiceSubscriptions"];
            public EntityProperty WatchedMovies { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["WatchedMovies"];
            public EntityProperty City { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"].Properties["City"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static PersonFullTextMembers fullTextMembers = null;
        public static PersonFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(Person))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new PersonFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class PersonFullTextMembers
        {
            internal PersonFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(Person))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Async;

        private static PersonEvents events = null;
        public static PersonEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(Person))
                    {
                        if (events is null)
                            events = new PersonEvents();
                    }
                }
                return events;
            }
        }
        public class PersonEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<Person, EntityEventArgs> onNew;
            public event dst.EventHandler<Person, EntityEventArgs> OnNew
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
                dst.EventHandler<Person, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((Person)sender, args);
            }

            #endregion

        }

        #endregion

        #region IPersonOriginalData

        public IPersonOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IPerson

        string IPersonOriginalData.Name { get { return OriginalData.Name; } }
        Task<IEnumerable<IDocument>> IPersonOriginalData.DocumentsAsync() { return OriginalData.Documents.OriginalDataAsync(); }
        async Task<IEnumerable<Picture>> IPersonOriginalData.Documents_PictureAsync() { return (await OriginalData.Documents.OriginalDataAsync()).Where(item => item is Picture).Select(item => item as Picture); }
        async Task<IEnumerable<Invoice>> IPersonOriginalData.Documents_InvoiceAsync() { return (await OriginalData.Documents.OriginalDataAsync()).Where(item => item is Invoice).Select(item => item as Invoice); }
        Task<IEnumerable<Restaurant>> IPersonOriginalData.RestaurantsAsync() { return OriginalData.Restaurants.OriginalDataAsync(); }
        Task<IEnumerable<Movie>> IPersonOriginalData.DirectedMoviesAsync() { return OriginalData.DirectedMovies.OriginalDataAsync(); }
        Task<IEnumerable<Movie>> IPersonOriginalData.ActedInMoviesAsync() { return OriginalData.ActedInMovies.OriginalDataAsync(); }
        Task<IEnumerable<StreamingService>> IPersonOriginalData.StreamingServiceSubscriptionsAsync() { return OriginalData.StreamingServiceSubscriptions.OriginalDataAsync(); }
        Task<IEnumerable<Movie>> IPersonOriginalData.WatchedMoviesAsync() { return OriginalData.WatchedMovies.OriginalDataAsync(); }
        Task<City> IPersonOriginalData.GetCityAsync() { return ((ILookupHelperAsync<City>)OriginalData.City).GetOriginalItemAsync(DateTime.UtcNow); }
        Task<City> IPersonOriginalData.GetCityAsync(DateTime moment) { return ((ILookupHelperAsync<City>)OriginalData.City).GetOriginalItemAsync(moment); }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
