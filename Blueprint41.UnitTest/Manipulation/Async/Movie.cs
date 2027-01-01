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
    public interface IMovieOriginalData : IBaseEntityOriginalData
    {
        string Title { get; }
        System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent> ContentWarnings { get; }
        Task<Person> GetDirectorAsync();
        Task<IEnumerable<Person>> ActorsAsync();
        Task<Rating> GetCertificationAsync();
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(Movie.DebuggerView))]
    public partial class Movie : OGM<Movie, Movie.MovieData, System.String>, IBaseEntity, IMovieOriginalData
    {
        #region Initialize


        [Obsolete]
        static Movie()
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

            #region LoadByTitle

            RegisterQuery(nameof(LoadByTitleAsync), (query, alias) => query.
                Where(alias.Title == Parameter.New<System.String>(Param0)));

            #endregion

            #region LoadByUid

            RegisterQuery(nameof(LoadByUidAsync), (query, alias) => query.
                Where(alias.Uid == Parameter.New<System.String>(Param0)));

            #endregion

            AdditionalGeneratedStoredQueries();
        }
        public async static Task<Movie> LoadByTitleAsync(System.String title)
        {
            return (await FromQueryAsync(nameof(LoadByTitleAsync), new Parameter(Param0, title)).ConfigureAwait(false)).FirstOrDefault();
        }
        public async static Task<Movie> LoadByUidAsync(System.String uid)
        {
            return (await FromQueryAsync(nameof(LoadByUidAsync), new Parameter(Param0, uid)).ConfigureAwait(false)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static async Task<Dictionary<System.String, Movie>> LoadByKeysAsync(IEnumerable<System.String> uids)
        {
            return (await FromQueryAsync(nameof(LoadByKeysAsync), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ConfigureAwait(false)).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.MovieAlias, IWhereQuery> query)
        {
            q.MovieAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Movie.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Task<Movie> LoadAsync(System.String key) => OGM<Movie, Movie.MovieData, System.String>.LoadAsync(key);
        public new static Task<Movie> LoadAsync(System.String key, bool locked) => OGM<Movie, Movie.MovieData, System.String>.LoadAsync(key, locked);

        public new static Task<List<Movie>> GetAllAsync() => OGM<Movie, Movie.MovieData, System.String>.GetAllAsync();
        public new static Task<List<Movie>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<Movie>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);

        public new static Task<List<Movie>> LoadWhereAsync(ICompiledQuery query) => OGM<Movie, Movie.MovieData, System.String>.LoadWhereAsync(query);
        public new static Task<List<Movie>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGM<Movie, Movie.MovieData, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<Movie>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, orderBy);
        public new static Task<List<Movie>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, ascending, orderBy);

        public new static Task<List<Movie>> SearchAsync(string text, params Property[] properties) => OGM<Movie, Movie.MovieData, System.String>.SearchAsync(text, properties);
        public new static Task<List<Movie>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<Movie, Movie.MovieData, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<Movie>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<Movie, Movie.MovieData, System.String>.SearchAsync(text, page, pageSize, ascending, properties);

        public new static Task<List<Movie>> FromQueryAsync(string name, params IParameter[] parameters) => OGM<Movie, Movie.MovieData, System.String>.FromQueryAsync(name, parameters);
        public new static Task<List<Movie>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.FromQueryAsync(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"Movie {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Title: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Title ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly Movie entity;
            public DebuggerView(Movie entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Title => entity.InnerData.Title;
            public InnerEnumList<Blueprint41.UnitTest.DataStore.RatingComponent> ContentWarnings => entity.InnerData.ContentWarnings;
            public EntityCollectionAsync<Person> Director => entity.InnerData.Director;
            public EntityCollectionAsync<Person> Actors => entity.InnerData.Actors;
            public EntityCollectionAsync<Rating> Certification => entity.InnerData.Certification;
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
                    OriginalData = new MovieData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

            if (InnerData.Title is null)
                throw new PersistenceException(string.Format("Cannot save Movie with key '{0}' because the Title cannot be null.", this.Uid?.ToString() ?? "<null>"));
        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class MovieData : Data<MovieData, System.String>
        {
            public MovieData()
            {

            }

            public MovieData(MovieData data)
            {
                Title = data.Title;
                ContentWarnings = data.ContentWarnings;
                Director = data.Director;
                Actors = data.Actors;
                Certification = data.Certification;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "Movie";

                Director = new EntityCollectionAsync<Person>(Wrapper, Members.Director, EntityFlavor.Async);
                Actors = new EntityCollectionAsync<Person>(Wrapper, Members.Actors, EntityFlavor.Async);
                Certification = new EntityCollectionAsync<Rating>(Wrapper, Members.Certification, EntityFlavor.Async);
            }
            public string NodeType { get; private set; }
            sealed public override System.String GetKey() { return Uid; }
            sealed protected override void SetKey(System.String key) { Uid = key; base.SetKey(key); }

            #endregion
            #region Map Data

            sealed public override IDictionary<string, object> MapTo()
            {
                IDictionary<string, object> dictionary = new Dictionary<string, object>();
                dictionary.Add("Title",  Title);
                dictionary.Add("ContentWarnings",  ContentWarnings?.SyncText(Movie.Members.ContentWarnings));
                dictionary.Add("Uid",  Uid);
                dictionary.Add("LastModifiedOn",  Entity.RowVersion.ConvertToStoredType(LastModifiedOn));
                return dictionary;
            }

            sealed public override void MapFrom(IReadOnlyDictionary<string, object> properties)
            {
                object value;
                if (properties.TryGetValue("Title", out value))
                    Title = (string)value;
                if (properties.TryGetValue("ContentWarnings", out value))
                    ContentWarnings = InnerEnumList<Blueprint41.UnitTest.DataStore.RatingComponent>.Read(Movie.Members.ContentWarnings, value);
                if (properties.TryGetValue("Uid", out value))
                    Uid = (string)value;
                if (properties.TryGetValue("LastModifiedOn", out value))
                    LastModifiedOn = (System.DateTime)Entity.RowVersion.ConvertFromStoredType(value);
            }

            #endregion

            #region Members for interface IMovie

            public string Title { get; set; }
            public InnerEnumList<Blueprint41.UnitTest.DataStore.RatingComponent> ContentWarnings { get; set; }
            public EntityCollectionAsync<Person> Director { get; private set; }
            public EntityCollectionAsync<Person> Actors { get; private set; }
            public EntityCollectionAsync<Rating> Certification { get; private set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IMovie

        public string Title { get { LazyGet(); return InnerData.Title; } set { var normalized = value; if (LazySet(Members.Title, InnerData.Title, ref normalized)) InnerData.Title = normalized; } }
        public System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent> ContentWarnings { get { LazyGet(); return InnerData.ContentWarnings?.Parse(Members.ContentWarnings); } set { var normalized = InnerEnumList<Blueprint41.UnitTest.DataStore.RatingComponent>.Format(Members.ContentWarnings, value); if (LazySet(Members.ContentWarnings, InnerData.ContentWarnings?.SyncText(Members.ContentWarnings), ref normalized)) InnerData.ContentWarnings = normalized; } }
        public Task<Person> GetDirectorAsync()
        {
            return ((ILookupHelperAsync<Person>)InnerData.Director).GetItemAsync(null);
        }
        private void ClearDirector(DateTime? moment)
        {
            ((ILookupHelperAsync<Person>)InnerData.Director).ClearLookup(moment);
        }
        private Task ClearDirectorAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<Person>)InnerData.Director).ClearLookupAsync(moment);
        }
        public Task<EntityCollectionAsync<Person>> ActorsAsync() { return InnerData.Actors.LoadAsync(); }
        private void ClearActors(DateTime? moment)
        {
            ((ILookupHelperAsync<Person>)InnerData.Actors).ClearLookup(moment);
        }
        private Task ClearActorsAsync(DateTime? moment)
        {
            return ((ILookupHelperAsync<Person>)InnerData.Actors).ClearLookupAsync(moment);
        }
        public Task<Rating> GetCertificationAsync()
        {
            return ((ILookupHelperAsync<Rating>)InnerData.Certification).GetItemAsync(null);
        }

        #endregion
        #region Members for interface IBaseEntity

        public string Uid { get { return InnerData.Uid; } }
        public System.DateTime LastModifiedOn { get { LazyGet(); return InnerData.LastModifiedOn; } set { var normalized = value; if (LazySet(Members.LastModifiedOn, InnerData.LastModifiedOn, ref normalized)) InnerData.LastModifiedOn = normalized; } }
        protected override DateTime GetRowVersion() { return LastModifiedOn; }
        protected override void SetRowVersion(DateTime? value) { LastModifiedOn = value ?? DateTime.MinValue; }

        #endregion

        #region Virtual Node Type
        
        public string NodeType  { get { return InnerData.NodeType; } }
        
        #endregion

        #endregion

        #region Relationship Properties

        #region Director (Lookup)

        public async Task<PERSON_DIRECTED> DirectorRelationAsync()
        {
            return (await PERSON_DIRECTED.LoadAsync(_queryDirectorRelation.Value, ("key", Uid))).FirstOrDefault();
        }
        private readonly Lazy<ICompiled> _queryDirectorRelation = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public async Task<PERSON_DIRECTED> GetDirectorIfAsync(Func<PERSON_DIRECTED.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_DIRECTED.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await PERSON_DIRECTED.LoadAsync(query)).FirstOrDefault();
        }
        public async Task<PERSON_DIRECTED> GetDirectorIfAsync(Func<PERSON_DIRECTED.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_DIRECTED.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await PERSON_DIRECTED.LoadAsync(query)).FirstOrDefault();
        }
        public Task<PERSON_DIRECTED> GetDirectorIfAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return GetDirectorIfAsync(delegate(PERSON_DIRECTED.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public Task SetDirectorAsync(Person person)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();

            return ((ILookupHelperAsync<Person>)InnerData.Director).SetItemAsync(person, null, properties);
        }

        #endregion

        #region Actors (Collection)

        public Task<List<ACTED_IN>> ActorRelationsAsync()
        {
            return ACTED_IN.LoadAsync(_queryActorRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryActorRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public Task<List<ACTED_IN>> ActorsWhereAsync(Func<ACTED_IN.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new ACTED_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return ACTED_IN.LoadAsync(query);
        }
        public Task<List<ACTED_IN>> ActorsWhereAsync(Func<ACTED_IN.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new ACTED_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return ACTED_IN.LoadAsync(query);
        }
        public Task<List<ACTED_IN>> ActorsWhereAsync(JsNotation<System.DateTime?> CreationDate = default)
        {
            return ActorsWhereAsync(delegate(ACTED_IN.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public async Task AddActorAsync(Person person)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            await InnerData.Actors.LoadAsync().ConfigureAwait(false);
            ((ILookupHelperAsync<Person>)InnerData.Actors).AddItem(person, null, properties);
        }
        public async Task RemoveActorAsync(Person person)
        {
            (await ActorsAsync()).Remove(person);
        }

        #endregion

        #region Certification (Lookup)

        public async Task<MOVIE_CERTIFICATION> CertificationRelationAsync()
        {
            return (await MOVIE_CERTIFICATION.LoadAsync(_queryCertificationRelation.Value, ("key", Uid))).FirstOrDefault();
        }
        private readonly Lazy<ICompiled> _queryCertificationRelation = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public async Task<MOVIE_CERTIFICATION> GetCertificationIfAsync(Func<MOVIE_CERTIFICATION.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new MOVIE_CERTIFICATION.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await MOVIE_CERTIFICATION.LoadAsync(query)).FirstOrDefault();
        }
        public async Task<MOVIE_CERTIFICATION> GetCertificationIfAsync(Func<MOVIE_CERTIFICATION.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new MOVIE_CERTIFICATION.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return (await MOVIE_CERTIFICATION.LoadAsync(query)).FirstOrDefault();
        }
        public Task<MOVIE_CERTIFICATION> GetCertificationIfAsync(JsNotation<System.DateTime?> CreationDate = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default)
        {
            return GetCertificationIfAsync(delegate(MOVIE_CERTIFICATION.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (FrighteningIntense.HasValue) conditions.Add(alias.FrighteningIntense == Parameter.Constant(FrighteningIntense.Value));
                if (ViolenceGore.HasValue) conditions.Add(alias.ViolenceGore == Parameter.Constant(ViolenceGore.Value));
                if (Profanity.HasValue) conditions.Add(alias.Profanity == Parameter.Constant(Profanity.Value));
                if (Substances.HasValue) conditions.Add(alias.Substances == Parameter.Constant(Substances.Value));
                if (SexAndNudity.HasValue) conditions.Add(alias.SexAndNudity == Parameter.Constant(SexAndNudity.Value));

                return conditions.ToArray();
            });
        }
        public Task SetCertificationAsync(Rating rating, JsNotation<System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent>> Advisories = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            if (FrighteningIntense.HasValue) properties.Add("FrighteningIntense", MOVIE_CERTIFICATION.Relationship.Properties["FrighteningIntense"].ConvertToStoredType(FrighteningIntense.Value));
            if (ViolenceGore.HasValue) properties.Add("ViolenceGore", MOVIE_CERTIFICATION.Relationship.Properties["ViolenceGore"].ConvertToStoredType(ViolenceGore.Value));
            if (Profanity.HasValue) properties.Add("Profanity", MOVIE_CERTIFICATION.Relationship.Properties["Profanity"].ConvertToStoredType(Profanity.Value));
            if (Substances.HasValue) properties.Add("Substances", MOVIE_CERTIFICATION.Relationship.Properties["Substances"].ConvertToStoredType(Substances.Value));
            if (SexAndNudity.HasValue) properties.Add("SexAndNudity", MOVIE_CERTIFICATION.Relationship.Properties["SexAndNudity"].ConvertToStoredType(SexAndNudity.Value));
            if (Advisories.HasValue) properties.Add("Advisories", MOVIE_CERTIFICATION.Relationship.Properties["Advisories"].ConvertToStoredType(Advisories.Value));

            return ((ILookupHelperAsync<Rating>)InnerData.Certification).SetItemAsync(rating, null, properties);
        }

        #endregion

        private static readonly Parameter key = Parameter.New<string>("key");
        private static readonly Parameter moment = Parameter.New<DateTime>("moment");

        #endregion

        #region Reflection

        private static MovieMembers members = null;
        public static MovieMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(Movie))
                    {
                        if (members is null)
                            members = new MovieMembers();
                    }
                }
                return members;
            }
        }
        public class MovieMembers
        {
            internal MovieMembers() { }

            #region Members for interface IMovie

            public EntityProperty Title { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"].Properties["Title"];
            public EntityProperty ContentWarnings { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"].Properties["ContentWarnings"];
            public EntityProperty Director { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"].Properties["Director"];
            public EntityProperty Actors { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"].Properties["Actors"];
            public EntityProperty Certification { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"].Properties["Certification"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static MovieFullTextMembers fullTextMembers = null;
        public static MovieFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(Movie))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new MovieFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class MovieFullTextMembers
        {
            internal MovieFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(Movie))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Async;

        private static MovieEvents events = null;
        public static MovieEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(Movie))
                    {
                        if (events is null)
                            events = new MovieEvents();
                    }
                }
                return events;
            }
        }
        public class MovieEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<Movie, EntityEventArgs> onNew;
            public event dst.EventHandler<Movie, EntityEventArgs> OnNew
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
                dst.EventHandler<Movie, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((Movie)sender, args);
            }

            #endregion

        }

        #endregion

        #region IMovieOriginalData

        public IMovieOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IMovie

        string IMovieOriginalData.Title { get { return OriginalData.Title; } }
        System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent> IMovieOriginalData.ContentWarnings { get { return OriginalData.ContentWarnings?.Parse(Members.ContentWarnings); } }
        Task<Person> IMovieOriginalData.GetDirectorAsync() { return ((ILookupHelperAsync<Person>)OriginalData.Director).GetOriginalItemAsync(null); }
        Task<IEnumerable<Person>> IMovieOriginalData.ActorsAsync() { return OriginalData.Actors.OriginalDataAsync(); }
        Task<Rating> IMovieOriginalData.GetCertificationAsync() { return ((ILookupHelperAsync<Rating>)OriginalData.Certification).GetOriginalItemAsync(null); }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
