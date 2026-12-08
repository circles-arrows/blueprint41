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
    public interface IStreamingServiceOriginalData : IBaseEntityOriginalData
    {
        string Name { get; }
        IEnumerable<Person> Subscribers { get; }
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(StreamingService.DebuggerView))]
    public partial class StreamingService : OGM<StreamingService, StreamingService.StreamingServiceData, System.String>, IBaseEntity, IStreamingServiceOriginalData
    {
        #region Initialize


        [Obsolete]
        static StreamingService()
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

            #region LoadByName

            RegisterQuery(nameof(LoadByName), (query, alias) => query.
                Where(alias.Name == Parameter.New<System.String>(Param0)));

            #endregion

            #region LoadByUid

            RegisterQuery(nameof(LoadByUid), (query, alias) => query.
                Where(alias.Uid == Parameter.New<System.String>(Param0)));

            #endregion

            AdditionalGeneratedStoredQueries();
        }
        public static StreamingService LoadByName(System.String name)
        {
            return FromQuery(nameof(LoadByName), new Parameter(Param0, name)).FirstOrDefault();
        }
        public static StreamingService LoadByUid(System.String uid)
        {
            return FromQuery(nameof(LoadByUid), new Parameter(Param0, uid)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static Dictionary<System.String, StreamingService> LoadByKeys(IEnumerable<System.String> uids)
        {
            return FromQuery(nameof(LoadByKeys), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.StreamingServiceAlias, IWhereQuery> query)
        {
            q.StreamingServiceAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.StreamingService.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static StreamingService Load(System.String key) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.Load(key);
        public new static StreamingService Load(System.String key, bool locked) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.Load(key, locked);

        public new static List<StreamingService> GetAll() => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.GetAll();
        public new static List<StreamingService> GetAll(int page, int pageSize, params Property[] orderBy) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.GetAll(page, pageSize, orderBy);
        public new static List<StreamingService> GetAll(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.GetAll(page, pageSize, ascending, orderBy);

        public new static List<StreamingService> LoadWhere(ICompiledQuery query) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.LoadWhere(query);
        public new static List<StreamingService> LoadWhere(ICompiledQuery query, params IParameter[] parameters) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.LoadWhere(query, parameters);
        public new static List<StreamingService> LoadWhere(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.LoadWhere(query, parameters, page, pageSize, orderBy);
        public new static List<StreamingService> LoadWhere(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.LoadWhere(query, parameters, page, pageSize, ascending, orderBy);

        public new static List<StreamingService> Search(string text, params Property[] properties) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.Search(text, properties);
        public new static List<StreamingService> Search(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.Search(text, page, pageSize, properties);
        public new static List<StreamingService> Search(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.Search(text, page, pageSize, ascending, properties);

        public new static List<StreamingService> FromQuery(string name, params IParameter[] parameters) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.FromQuery(name, parameters);
        public new static List<StreamingService> FromQuery(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<StreamingService, StreamingService.StreamingServiceData, System.String>.FromQuery(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"StreamingService {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Name: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Name ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly StreamingService entity;
            public DebuggerView(StreamingService entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Name => entity.InnerData.Name;
            public EntityTimeCollection<Person> Subscribers => entity.InnerData.Subscribers;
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
                    OriginalData = new StreamingServiceData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

            if (InnerData.Name is null)
                throw new PersistenceException(string.Format("Cannot save StreamingService with key '{0}' because the Name cannot be null.", this.Uid?.ToString() ?? "<null>"));
        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class StreamingServiceData : Data<StreamingServiceData, System.String>
        {
            public StreamingServiceData()
            {

            }

            public StreamingServiceData(StreamingServiceData data)
            {
                Name = data.Name;
                Subscribers = data.Subscribers;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "StreamingService";

                Subscribers = new EntityTimeCollection<Person>(Wrapper, Members.Subscribers, EntityFlavor.Blocking, null);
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

            #region Members for interface IStreamingService

            public string Name { get; set; }
            public EntityTimeCollection<Person> Subscribers { get; private set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IStreamingService

        public string Name { get { LazyGet(); return InnerData.Name; } set { if (LazySet(Members.Name, InnerData.Name, value)) InnerData.Name = value; } }
        public EntityTimeCollection<Person> Subscribers { get { return InnerData.Subscribers; } }
        private void ClearSubscribers(DateTime? moment)
        {
            ((ILookupHelper<Person>)InnerData.Subscribers).ClearLookup(moment);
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

        #region Subscribers (Time Dependent Collection)

        public List<SUBSCRIBED_TO_STREAMING_SERVICE> SubscriberRelations()
        {
            return SUBSCRIBED_TO_STREAMING_SERVICE.Load(_querySubscriberRelations.Value, ("key", Uid));
        }
        private readonly Lazy<ICompiled> _querySubscriberRelations = new Lazy<ICompiled>(delegate()
        {
            return Cypher
                .Match(node.Person.Alias(out var inAlias).In.SUBSCRIBED_TO_STREAMING_SERVICE.Alias(out var relAlias).Out.StreamingService.Alias(out var outAlias))
                .Where(outAlias.Uid == key)
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();
        });
        public List<SUBSCRIBED_TO_STREAMING_SERVICE> SubscribersWhere(Func<SUBSCRIBED_TO_STREAMING_SERVICE.Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.SUBSCRIBED_TO_STREAMING_SERVICE.Alias(out var relAlias).Out.StreamingService.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new SUBSCRIBED_TO_STREAMING_SERVICE.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return SUBSCRIBED_TO_STREAMING_SERVICE.Load(query);
        }
        public List<SUBSCRIBED_TO_STREAMING_SERVICE> SubscribersWhere(Func<SUBSCRIBED_TO_STREAMING_SERVICE.Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.SUBSCRIBED_TO_STREAMING_SERVICE.Alias(out var relAlias).Out.StreamingService.Alias(out var outAlias))
                .Where(outAlias.Uid == Uid)
                .And(expression.Invoke(new SUBSCRIBED_TO_STREAMING_SERVICE.Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return SUBSCRIBED_TO_STREAMING_SERVICE.Load(query);
        }
        public List<SUBSCRIBED_TO_STREAMING_SERVICE> SubscribersWhere(JsNotation<DateTime?> Moment = default, JsNotation<System.DateTime?> CreationDate = default, JsNotation<decimal> MonthlyFee = default)
        {
            return SubscribersWhere(delegate(SUBSCRIBED_TO_STREAMING_SERVICE.Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (MonthlyFee.HasValue) conditions.Add(alias.MonthlyFee == MonthlyFee.Value);
                if (Moment.HasValue) conditions.AddRange(alias.Moment(Moment.Value));

                return conditions.ToArray();
            });
        }
        public void AddSubscriber(Person person, DateTime? moment, JsNotation<decimal> MonthlyFee = default)
        {
            if (moment is null)
                moment = TransactionBase.Current?.TransactionDate ??  DateTime.UtcNow;

            Dictionary<string, object> properties = new Dictionary<string, object>();
            if (MonthlyFee.HasValue) properties.Add("MonthlyFee", MonthlyFee.Value);
            ((ILookupHelper<Person>)InnerData.Subscribers).AddItem(person, moment, properties);
        }
        public void RemoveSubscriber(Person person, DateTime? moment)
        {
            Subscribers.Remove(person, moment);
        }

        #endregion

        private static readonly Parameter key = Parameter.New<string>("key");
        private static readonly Parameter moment = Parameter.New<DateTime>("moment");

        #endregion

        #region Reflection

        private static StreamingServiceMembers members = null;
        public static StreamingServiceMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(StreamingService))
                    {
                        if (members is null)
                            members = new StreamingServiceMembers();
                    }
                }
                return members;
            }
        }
        public class StreamingServiceMembers
        {
            internal StreamingServiceMembers() { }

            #region Members for interface IStreamingService

            public EntityProperty Name { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StreamingService"].Properties["Name"];
            public EntityProperty Subscribers { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StreamingService"].Properties["Subscribers"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static StreamingServiceFullTextMembers fullTextMembers = null;
        public static StreamingServiceFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(StreamingService))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new StreamingServiceFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class StreamingServiceFullTextMembers
        {
            internal StreamingServiceFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(StreamingService))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StreamingService"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Blocking;

        private static StreamingServiceEvents events = null;
        public static StreamingServiceEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(StreamingService))
                    {
                        if (events is null)
                            events = new StreamingServiceEvents();
                    }
                }
                return events;
            }
        }
        public class StreamingServiceEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<StreamingService, EntityEventArgs> onNew;
            public event dst.EventHandler<StreamingService, EntityEventArgs> OnNew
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
                dst.EventHandler<StreamingService, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((StreamingService)sender, args);
            }

            #endregion

        }

        #endregion

        #region IStreamingServiceOriginalData

        public IStreamingServiceOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IStreamingService

        string IStreamingServiceOriginalData.Name { get { return OriginalData.Name; } }
        IEnumerable<Person> IStreamingServiceOriginalData.Subscribers { get { return OriginalData.Subscribers.OriginalData; } }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
