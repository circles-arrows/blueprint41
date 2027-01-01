#nullable disable
#pragma warning disable S101 // Types should be named in PascalCase
#pragma warning disable CS8981 // Names should not be lower type only
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable VSSpell001 // Spell Check

using System;
using System.Linq;
using System.Collections.Generic;

using Blueprint41;
using Blueprint41.Core;
using Blueprint41.Events;
using Blueprint41.Query;
using Blueprint41.DatastoreTemplates;
using q = Datastore.Query;
using node = Datastore.Query.Node;
using dst = Blueprint41.DatastoreTemplates;

namespace Datastore.Manipulation.Sync
{
    public interface IMovieOriginalData : IBaseEntityOriginalData
    {
        string Title { get; }
        System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent> ContentWarnings { get; }
        Person Director { get; }
        IEnumerable<Person> Actors { get; }
        Rating Certification { get; }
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
            
            RegisterQuery(nameof(LoadByKeys), (query, alias) => query.
                Where(alias.Uid.In(Parameter.New<System.String>(Param0))));

            #endregion

            #region LoadByTitle

            RegisterQuery(nameof(LoadByTitle), (query, alias) => query.
                Where(alias.Title == Parameter.New<System.String>(Param0)));

            #endregion

            #region LoadByUid

            RegisterQuery(nameof(LoadByUid), (query, alias) => query.
                Where(alias.Uid == Parameter.New<System.String>(Param0)));

            #endregion

            AdditionalGeneratedStoredQueries();
        }
        public static Movie LoadByTitle(System.String title)
        {
            return FromQuery(nameof(LoadByTitle), new Parameter(Param0, title)).FirstOrDefault();
        }
        public static Movie LoadByUid(System.String uid)
        {
            return FromQuery(nameof(LoadByUid), new Parameter(Param0, uid)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static Dictionary<System.String, Movie> LoadByKeys(IEnumerable<System.String> uids)
        {
            return FromQuery(nameof(LoadByKeys), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.MovieAlias, IWhereQuery> query)
        {
            q.MovieAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Movie.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Movie Load(System.String key) => OGM<Movie, Movie.MovieData, System.String>.Load(key);
        public new static Movie Load(System.String key, bool locked) => OGM<Movie, Movie.MovieData, System.String>.Load(key, locked);

        public new static List<Movie> GetAll() => OGM<Movie, Movie.MovieData, System.String>.GetAll();
        public new static List<Movie> GetAll(int page, int pageSize, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.GetAll(page, pageSize, orderBy);
        public new static List<Movie> GetAll(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.GetAll(page, pageSize, ascending, orderBy);

        public new static List<Movie> LoadWhere(ICompiledQuery query) => OGM<Movie, Movie.MovieData, System.String>.LoadWhere(query);
        public new static List<Movie> LoadWhere(ICompiledQuery query, params IParameter[] parameters) => OGM<Movie, Movie.MovieData, System.String>.LoadWhere(query, parameters);
        public new static List<Movie> LoadWhere(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.LoadWhere(query, parameters, page, pageSize, orderBy);
        public new static List<Movie> LoadWhere(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.LoadWhere(query, parameters, page, pageSize, ascending, orderBy);

        public new static List<Movie> Search(string text, params Property[] properties) => OGM<Movie, Movie.MovieData, System.String>.Search(text, properties);
        public new static List<Movie> Search(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<Movie, Movie.MovieData, System.String>.Search(text, page, pageSize, properties);
        public new static List<Movie> Search(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<Movie, Movie.MovieData, System.String>.Search(text, page, pageSize, ascending, properties);

        public new static List<Movie> FromQuery(string name, params IParameter[] parameters) => OGM<Movie, Movie.MovieData, System.String>.FromQuery(name, parameters);
        public new static List<Movie> FromQuery(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<Movie, Movie.MovieData, System.String>.FromQuery(name, parameters, page, size, ascending, orderBy);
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
            public EntityCollection<Person> Director => entity.InnerData.Director;
            public EntityCollection<Person> Actors => entity.InnerData.Actors;
            public EntityCollection<Rating> Certification => entity.InnerData.Certification;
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

                Director = new EntityCollection<Person>(Wrapper, Members.Director, EntityFlavor.Blocking, null);
                Actors = new EntityCollection<Person>(Wrapper, Members.Actors, EntityFlavor.Blocking, null);
                Certification = new EntityCollection<Rating>(Wrapper, Members.Certification, EntityFlavor.Blocking);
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
            public EntityCollection<Person> Director { get; private set; }
            public EntityCollection<Person> Actors { get; private set; }
            public EntityCollection<Rating> Certification { get; private set; }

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
        public Person Director
        {
            get { return ((ILookupHelper<Person>)InnerData.Director).GetItem(null); }
            set 
            { 
                if (LazySet(Members.Director, ((ILookupHelper<Person>)InnerData.Director).GetItem(null), ref value))
                    ((ILookupHelper<Person>)InnerData.Director).SetItem(value, null); 
            }
        }
        private void ClearDirector(DateTime? moment)
        {
            ((ILookupHelper<Person>)InnerData.Director).ClearLookup(moment);
        }
        public EntityCollection<Person> Actors { get { return InnerData.Actors; } }
        private void ClearActors(DateTime? moment)
        {
            ((ILookupHelper<Person>)InnerData.Actors).ClearLookup(moment);
        }
        public Rating Certification
        {
            get { return ((ILookupHelper<Rating>)InnerData.Certification).GetItem(null); }
            set 
            { 
                if (LazySet(Members.Certification, ((ILookupHelper<Rating>)InnerData.Certification).GetItem(null), ref value))
                    ((ILookupHelper<Rating>)InnerData.Certification).SetItem(value, null); 
            }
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

        public PERSON_DIRECTED DirectorRelation()
        {
            return PERSON_DIRECTED.Load(_queryDirectorRelation.Value, ("key", Uid)).FirstOrDefault();
        }
        private readonly Lazy<ICompiled> _queryDirectorRelation = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public PERSON_DIRECTED GetDirectorIf(Func<PERSON_DIRECTED.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_DIRECTED.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_DIRECTED.Load(query).FirstOrDefault();
        }
        public PERSON_DIRECTED GetDirectorIf(Func<PERSON_DIRECTED.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_DIRECTED.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new PERSON_DIRECTED.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return PERSON_DIRECTED.Load(query).FirstOrDefault();
        }
        public PERSON_DIRECTED GetDirectorIf(JsNotation<System.DateTime?> CreationDate = default)
        {
            return GetDirectorIf(delegate(PERSON_DIRECTED.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public void SetDirector(Person person)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();

            ((ILookupHelper<Person>)InnerData.Director).SetItem(person, null, properties);
        }

        #endregion

        #region Actors (Collection)

        public List<ACTED_IN> ActorRelations()
        {
            return ACTED_IN.Load(_queryActorRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _queryActorRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public List<ACTED_IN> ActorsWhere(Func<ACTED_IN.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new ACTED_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return ACTED_IN.Load(query);
        }
        public List<ACTED_IN> ActorsWhere(Func<ACTED_IN.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.ACTED_IN.Alias(out var relAlias).Out.Movie.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new ACTED_IN.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return ACTED_IN.Load(query);
        }
        public List<ACTED_IN> ActorsWhere(JsNotation<System.DateTime?> CreationDate = default)
        {
            return ActorsWhere(delegate(ACTED_IN.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);

                return conditions.ToArray();
            });
        }
        public void AddActor(Person person)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            ((ILookupHelper<Person>)InnerData.Actors).AddItem(person, null, properties);
        }
        public void RemoveActor(Person person)
        {
            Actors.Remove(person);
        }

        #endregion

        #region Certification (Lookup)

        public MOVIE_CERTIFICATION CertificationRelation()
        {
            return MOVIE_CERTIFICATION.Load(_queryCertificationRelation.Value, ("key", Uid)).FirstOrDefault();
        }
        private readonly Lazy<ICompiled> _queryCertificationRelation = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public MOVIE_CERTIFICATION GetCertificationIf(Func<MOVIE_CERTIFICATION.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new MOVIE_CERTIFICATION.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return MOVIE_CERTIFICATION.Load(query).FirstOrDefault();
        }
        public MOVIE_CERTIFICATION GetCertificationIf(Func<MOVIE_CERTIFICATION.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == Uid)
                .And(expression.Invoke(new MOVIE_CERTIFICATION.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return MOVIE_CERTIFICATION.Load(query).FirstOrDefault();
        }
        public MOVIE_CERTIFICATION GetCertificationIf(JsNotation<System.DateTime?> CreationDate = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default)
        {
            return GetCertificationIf(delegate(MOVIE_CERTIFICATION.Alias alias)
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
        public void SetCertification(Rating rating, JsNotation<System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent>> Advisories = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default)
        {
            Dictionary<string, object> properties = new Dictionary<string, object>();
            if (FrighteningIntense.HasValue) properties.Add("FrighteningIntense", MOVIE_CERTIFICATION.Relationship.Properties["FrighteningIntense"].ConvertToStoredType(FrighteningIntense.Value));
            if (ViolenceGore.HasValue) properties.Add("ViolenceGore", MOVIE_CERTIFICATION.Relationship.Properties["ViolenceGore"].ConvertToStoredType(ViolenceGore.Value));
            if (Profanity.HasValue) properties.Add("Profanity", MOVIE_CERTIFICATION.Relationship.Properties["Profanity"].ConvertToStoredType(Profanity.Value));
            if (Substances.HasValue) properties.Add("Substances", MOVIE_CERTIFICATION.Relationship.Properties["Substances"].ConvertToStoredType(Substances.Value));
            if (SexAndNudity.HasValue) properties.Add("SexAndNudity", MOVIE_CERTIFICATION.Relationship.Properties["SexAndNudity"].ConvertToStoredType(SexAndNudity.Value));
            if (Advisories.HasValue) properties.Add("Advisories", MOVIE_CERTIFICATION.Relationship.Properties["Advisories"].ConvertToStoredType(Advisories.Value));

            ((ILookupHelper<Rating>)InnerData.Certification).SetItem(rating, null, properties);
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
        public override EntityFlavor Flavor => EntityFlavor.Blocking;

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
                            Entity.Events.OnNewBlocking -= onNewProxy;
                            Entity.Events.OnNewBlocking += onNewProxy;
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
                            Entity.Events.OnNewBlocking -= onNewProxy;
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
        Person IMovieOriginalData.Director { get { return ((ILookupHelper<Person>)OriginalData.Director).GetOriginalItem(null); } }
        IEnumerable<Person> IMovieOriginalData.Actors { get { return OriginalData.Actors.OriginalData; } }
        Rating IMovieOriginalData.Certification { get { return ((ILookupHelper<Rating>)OriginalData.Certification).GetOriginalItem(null); } }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
