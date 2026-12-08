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
    public interface IStaticLookupOriginalData : IBaseEntityOriginalData
    {
        string Code { get; }
        string Name { get; }
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(StaticLookup.DebuggerView))]
    public partial class StaticLookup : OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>, IBaseEntity, IStaticLookupOriginalData
    {
        #region Initialize


        [Obsolete]
        static StaticLookup()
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
        public async static Task<StaticLookup> LoadByCodeAsync(System.String code)
        {
            return (await FromQueryAsync(nameof(LoadByCodeAsync), new Parameter(Param0, code)).ConfigureAwait(false)).FirstOrDefault();
        }
        public async static Task<StaticLookup> LoadByNameAsync(System.String name)
        {
            return (await FromQueryAsync(nameof(LoadByNameAsync), new Parameter(Param0, name)).ConfigureAwait(false)).FirstOrDefault();
        }
        public async static Task<StaticLookup> LoadByUidAsync(System.String uid)
        {
            return (await FromQueryAsync(nameof(LoadByUidAsync), new Parameter(Param0, uid)).ConfigureAwait(false)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static async Task<Dictionary<System.String, StaticLookup>> LoadByKeysAsync(IEnumerable<System.String> uids)
        {
            return (await FromQueryAsync(nameof(LoadByKeysAsync), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ConfigureAwait(false)).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.StaticLookupAlias, IWhereQuery> query)
        {
            q.StaticLookupAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.StaticLookup.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Task<StaticLookup> LoadAsync(System.String key) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.LoadAsync(key);
        public new static Task<StaticLookup> LoadAsync(System.String key, bool locked) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.LoadAsync(key, locked);

        public new static Task<List<StaticLookup>> GetAllAsync() => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.GetAllAsync();
        public new static Task<List<StaticLookup>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<StaticLookup>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);

        public new static Task<List<StaticLookup>> LoadWhereAsync(ICompiledQuery query) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.LoadWhereAsync(query);
        public new static Task<List<StaticLookup>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<StaticLookup>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, orderBy);
        public new static Task<List<StaticLookup>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, ascending, orderBy);

        public new static Task<List<StaticLookup>> SearchAsync(string text, params Property[] properties) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.SearchAsync(text, properties);
        public new static Task<List<StaticLookup>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<StaticLookup>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.SearchAsync(text, page, pageSize, ascending, properties);

        public new static Task<List<StaticLookup>> FromQueryAsync(string name, params IParameter[] parameters) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.FromQueryAsync(name, parameters);
        public new static Task<List<StaticLookup>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<StaticLookup, StaticLookup.StaticLookupData, System.String>.FromQueryAsync(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"StaticLookup {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Code: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Code ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly StaticLookup entity;
            public DebuggerView(StaticLookup entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Code => entity.InnerData.Code;
            public string Name => entity.InnerData.Name;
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
                    OriginalData = new StaticLookupData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

            if (InnerData.Code is null)
                throw new PersistenceException(string.Format("Cannot save StaticLookup with key '{0}' because the Code cannot be null.", this.Uid?.ToString() ?? "<null>"));
            if (InnerData.Name is null)
                throw new PersistenceException(string.Format("Cannot save StaticLookup with key '{0}' because the Name cannot be null.", this.Uid?.ToString() ?? "<null>"));
        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class StaticLookupData : Data<StaticLookupData, System.String>
        {
            public StaticLookupData()
            {

            }

            public StaticLookupData(StaticLookupData data)
            {
                Code = data.Code;
                Name = data.Name;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "StaticLookup";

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
                if (properties.TryGetValue("Uid", out value))
                    Uid = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("LastModifiedOn", out value))
                    LastModifiedOn = (System.DateTime)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(System.DateTime), value);
            }

            #endregion

            #region Members for interface IStaticLookup

            public string Code { get; set; }
            public string Name { get; set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IStaticLookup

        public string Code { get { LazyGet(); return InnerData.Code; } set { if (LazySet(Members.Code, InnerData.Code, value)) InnerData.Code = value; } }
        public string Name { get { LazyGet(); return InnerData.Name; } set { if (LazySet(Members.Name, InnerData.Name, value)) InnerData.Name = value; } }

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

        private static StaticLookupMembers members = null;
        public static StaticLookupMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(StaticLookup))
                    {
                        if (members is null)
                            members = new StaticLookupMembers();
                    }
                }
                return members;
            }
        }
        public class StaticLookupMembers
        {
            internal StaticLookupMembers() { }

            #region Members for interface IStaticLookup

            public EntityProperty Code { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"].Properties["Code"];
            public EntityProperty Name { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"].Properties["Name"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static StaticLookupFullTextMembers fullTextMembers = null;
        public static StaticLookupFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(StaticLookup))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new StaticLookupFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class StaticLookupFullTextMembers
        {
            internal StaticLookupFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(StaticLookup))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Async;

        private static StaticLookupEvents events = null;
        public static StaticLookupEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(StaticLookup))
                    {
                        if (events is null)
                            events = new StaticLookupEvents();
                    }
                }
                return events;
            }
        }
        public class StaticLookupEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<StaticLookup, EntityEventArgs> onNew;
            public event dst.EventHandler<StaticLookup, EntityEventArgs> OnNew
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
                dst.EventHandler<StaticLookup, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((StaticLookup)sender, args);
            }

            #endregion

        }

        #endregion

        #region Static Data

        public static class StaticData
        {
            /// <summary>
            /// Get the 'Key' value for the corresponding Code
            /// </summary>
            public static class Code
            {
                public const string C001 = "key\\\"1";
                public const string C002 = "2";
                public const string line = "3";
                public static System.String FromValue(string value)
                {
                    if (value is null)
                        throw new ArgumentNullException(nameof(value));
                    if (value == "C001")
                        return "key\\\"1";
                    if (value == "C002")
                        return "2";
                    if (value == "line\u000A\\\"")
                        return "3";
                    return default(System.String);
                }
                public static bool Exist(string code)
                {
                    if (code == "C001")
                        return true;
                    if (code == "C002")
                        return true;
                    if (code == "line\u000A\\\"")
                        return true;
                    return false;
                }
            }
            /// <summary>
            /// Get the 'Key' value for the corresponding Name
            /// </summary>
            public static class Name
            {
                public static System.String FromValue(string value)
                {
                    if (value is null)
                        throw new ArgumentNullException(nameof(value));
                    if (value == "A B")
                        return "key\\\"1";
                    if (value == "A-B")
                        return "2";
                    if (value == "Other")
                        return "3";
                    return default(System.String);
                }
                public static bool Exist(string name)
                {
                    if (name == "A B")
                        return true;
                    if (name == "A-B")
                        return true;
                    if (name == "Other")
                        return true;
                    return false;
                }
            }
            /// <summary>
            /// Get the 'Key' value for the corresponding Uid
            /// </summary>
            public static class Uid
            {
                public const string key1 = "key\\\"1";
                public const string _2 = "2";
                public const string _3 = "3";
                public static bool Exist(string uid)
                {
                    if (uid == "key\\\"1")
                        return true;
                    if (uid == "2")
                        return true;
                    if (uid == "3")
                        return true;
                    return false;
                }
            }
        }

        #endregion

        #region IStaticLookupOriginalData

        public IStaticLookupOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IStaticLookup

        string IStaticLookupOriginalData.Code { get { return OriginalData.Code; } }
        string IStaticLookupOriginalData.Name { get { return OriginalData.Name; } }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
