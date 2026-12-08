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
    public interface IRatingOriginalData : IBaseEntityOriginalData
    {
        string Code { get; }
        string Name { get; }
        string Description { get; }
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(Rating.DebuggerView))]
    public partial class Rating : OGM<Rating, Rating.RatingData, System.String>, IBaseEntity, IRatingOriginalData
    {
        #region Initialize


        [Obsolete]
        static Rating()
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

            #region LoadByCode

            RegisterQuery(nameof(LoadByCodeAsync), (query, alias) => query.
                Where(alias.Code == Parameter.New<System.String>(Param0)));

            #endregion

            #region LoadByName

            RegisterQuery(nameof(LoadByNameAsync), (query, alias) => query.
                Where(alias.Name == Parameter.New<System.String>(Param0)));

            #endregion

            #region LoadByUid

            RegisterQuery(nameof(LoadByUidAsync), (query, alias) => query.
                Where(alias.Uid == Parameter.New<System.String>(Param0)));

            #endregion

            AdditionalGeneratedStoredQueries();
        }
        public async static Task<Rating> LoadByCodeAsync(System.String code)
        {
            return (await FromQueryAsync(nameof(LoadByCodeAsync), new Parameter(Param0, code)).ConfigureAwait(false)).FirstOrDefault();
        }
        public async static Task<Rating> LoadByNameAsync(System.String name)
        {
            return (await FromQueryAsync(nameof(LoadByNameAsync), new Parameter(Param0, name)).ConfigureAwait(false)).FirstOrDefault();
        }
        public async static Task<Rating> LoadByUidAsync(System.String uid)
        {
            return (await FromQueryAsync(nameof(LoadByUidAsync), new Parameter(Param0, uid)).ConfigureAwait(false)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static async Task<Dictionary<System.String, Rating>> LoadByKeysAsync(IEnumerable<System.String> uids)
        {
            return (await FromQueryAsync(nameof(LoadByKeysAsync), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ConfigureAwait(false)).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.RatingAlias, IWhereQuery> query)
        {
            q.RatingAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Rating.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Task<Rating> LoadAsync(System.String key) => OGM<Rating, Rating.RatingData, System.String>.LoadAsync(key);
        public new static Task<Rating> LoadAsync(System.String key, bool locked) => OGM<Rating, Rating.RatingData, System.String>.LoadAsync(key, locked);

        public new static Task<List<Rating>> GetAllAsync() => OGM<Rating, Rating.RatingData, System.String>.GetAllAsync();
        public new static Task<List<Rating>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGM<Rating, Rating.RatingData, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<Rating>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Rating, Rating.RatingData, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);

        public new static Task<List<Rating>> LoadWhereAsync(ICompiledQuery query) => OGM<Rating, Rating.RatingData, System.String>.LoadWhereAsync(query);
        public new static Task<List<Rating>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGM<Rating, Rating.RatingData, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<Rating>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<Rating, Rating.RatingData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, orderBy);
        public new static Task<List<Rating>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Rating, Rating.RatingData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, ascending, orderBy);

        public new static Task<List<Rating>> SearchAsync(string text, params Property[] properties) => OGM<Rating, Rating.RatingData, System.String>.SearchAsync(text, properties);
        public new static Task<List<Rating>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<Rating, Rating.RatingData, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<Rating>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<Rating, Rating.RatingData, System.String>.SearchAsync(text, page, pageSize, ascending, properties);

        public new static Task<List<Rating>> FromQueryAsync(string name, params IParameter[] parameters) => OGM<Rating, Rating.RatingData, System.String>.FromQueryAsync(name, parameters);
        public new static Task<List<Rating>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<Rating, Rating.RatingData, System.String>.FromQueryAsync(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"Rating {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Code: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Code ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly Rating entity;
            public DebuggerView(Rating entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Code => entity.InnerData.Code;
            public string Name => entity.InnerData.Name;
            public string Description => entity.InnerData.Description;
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
                    OriginalData = new RatingData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

            if (InnerData.Code is null)
                throw new PersistenceException(string.Format("Cannot save Rating with key '{0}' because the Code cannot be null.", this.Uid?.ToString() ?? "<null>"));
            if (InnerData.Name is null)
                throw new PersistenceException(string.Format("Cannot save Rating with key '{0}' because the Name cannot be null.", this.Uid?.ToString() ?? "<null>"));
            if (InnerData.Description is null)
                throw new PersistenceException(string.Format("Cannot save Rating with key '{0}' because the Description cannot be null.", this.Uid?.ToString() ?? "<null>"));
        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class RatingData : Data<RatingData, System.String>
        {
            public RatingData()
            {

            }

            public RatingData(RatingData data)
            {
                Code = data.Code;
                Name = data.Name;
                Description = data.Description;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "Rating";

            }
            public string NodeType { get; private set; }
            sealed public override System.String GetKey() { return Entity.Parent.PersistenceProvider.ConvertFromStoredType<System.String>(Uid); }
            sealed protected override void SetKey(System.String key) { Uid = (string)Entity.Parent.PersistenceProvider.ConvertToStoredType<System.String>(key); base.SetKey(Uid); }

            #endregion
            #region Map Data

            sealed public override IDictionary<string, object> MapTo()
            {
                IDictionary<string, object> dictionary = new Dictionary<string, object>();
                dictionary.Add("Code",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Code));
                dictionary.Add("Name",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Name));
                dictionary.Add("Description",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Description));
                dictionary.Add("Uid",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Uid));
                dictionary.Add("LastModifiedOn",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(System.DateTime), LastModifiedOn));
                return dictionary;
            }

            sealed public override void MapFrom(IReadOnlyDictionary<string, object> properties)
            {
                object value;
                if (properties.TryGetValue("Code", out value))
                    Code = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("Name", out value))
                    Name = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("Description", out value))
                    Description = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("Uid", out value))
                    Uid = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("LastModifiedOn", out value))
                    LastModifiedOn = (System.DateTime)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(System.DateTime), value);
            }

            #endregion

            #region Members for interface IRating

            public string Code { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IRating

        public string Code { get { LazyGet(); return InnerData.Code; } set { if (LazySet(Members.Code, InnerData.Code, value)) InnerData.Code = value; } }
        public string Name { get { LazyGet(); return InnerData.Name; } set { if (LazySet(Members.Name, InnerData.Name, value)) InnerData.Name = value; } }
        public string Description { get { LazyGet(); return InnerData.Description; } set { if (LazySet(Members.Description, InnerData.Description, value)) InnerData.Description = value; } }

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

        private static readonly Parameter key = Parameter.New<string>("key");
        private static readonly Parameter moment = Parameter.New<DateTime>("moment");

        #endregion

        #region Reflection

        private static RatingMembers members = null;
        public static RatingMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(Rating))
                    {
                        if (members is null)
                            members = new RatingMembers();
                    }
                }
                return members;
            }
        }
        public class RatingMembers
        {
            internal RatingMembers() { }

            #region Members for interface IRating

            public EntityProperty Code { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Rating"].Properties["Code"];
            public EntityProperty Name { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Rating"].Properties["Name"];
            public EntityProperty Description { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Rating"].Properties["Description"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static RatingFullTextMembers fullTextMembers = null;
        public static RatingFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(Rating))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new RatingFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class RatingFullTextMembers
        {
            internal RatingFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(Rating))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Rating"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Async;

        private static RatingEvents events = null;
        public static RatingEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(Rating))
                    {
                        if (events is null)
                            events = new RatingEvents();
                    }
                }
                return events;
            }
        }
        public class RatingEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<Rating, EntityEventArgs> onNew;
            public event dst.EventHandler<Rating, EntityEventArgs> OnNew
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
                dst.EventHandler<Rating, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((Rating)sender, args);
            }

            #endregion

        }

        #endregion

        #region IRatingOriginalData

        public IRatingOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IRating

        string IRatingOriginalData.Code { get { return OriginalData.Code; } }
        string IRatingOriginalData.Name { get { return OriginalData.Name; } }
        string IRatingOriginalData.Description { get { return OriginalData.Description; } }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
