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
    public interface IPictureOriginalData : IDocumentOriginalData
    {
    }

    [System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
    [System.Diagnostics.DebuggerTypeProxy(typeof(Picture.DebuggerView))]
    public partial class Picture : OGM<Picture, Picture.PictureData, System.String>, IDocument, IBaseEntity, IPictureOriginalData
    {
        #region Initialize


        [Obsolete]
        static Picture()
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
        public async static Task<Picture> LoadByUidAsync(System.String uid)
        {
            return (await FromQueryAsync(nameof(LoadByUidAsync), new Parameter(Param0, uid)).ConfigureAwait(false)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();

        public static async Task<Dictionary<System.String, Picture>> LoadByKeysAsync(IEnumerable<System.String> uids)
        {
            return (await FromQueryAsync(nameof(LoadByKeysAsync), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ConfigureAwait(false)).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.PictureAlias, IWhereQuery> query)
        {
            q.PictureAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Picture.Alias(out alias, "node"));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }
        public new static Task<Picture> LoadAsync(System.String key) => OGM<Picture, Picture.PictureData, System.String>.LoadAsync(key);
        public new static Task<Picture> LoadAsync(System.String key, bool locked) => OGM<Picture, Picture.PictureData, System.String>.LoadAsync(key, locked);

        public new static Task<List<Picture>> GetAllAsync() => OGM<Picture, Picture.PictureData, System.String>.GetAllAsync();
        public new static Task<List<Picture>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGM<Picture, Picture.PictureData, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<Picture>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Picture, Picture.PictureData, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);

        public new static Task<List<Picture>> LoadWhereAsync(ICompiledQuery query) => OGM<Picture, Picture.PictureData, System.String>.LoadWhereAsync(query);
        public new static Task<List<Picture>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGM<Picture, Picture.PictureData, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<Picture>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, params Property[] orderBy) => OGM<Picture, Picture.PictureData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, orderBy);
        public new static Task<List<Picture>> LoadWhereAsync(ICompiledQuery query, IParameter[] parameters, int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGM<Picture, Picture.PictureData, System.String>.LoadWhereAsync(query, parameters, page, pageSize, ascending, orderBy);

        public new static Task<List<Picture>> SearchAsync(string text, params Property[] properties) => OGM<Picture, Picture.PictureData, System.String>.SearchAsync(text, properties);
        public new static Task<List<Picture>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGM<Picture, Picture.PictureData, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<Picture>> SearchAsync(string text, int page = 0, int pageSize = 0, bool ascending = true, params Property[] properties) => OGM<Picture, Picture.PictureData, System.String>.SearchAsync(text, page, pageSize, ascending, properties);

        public new static Task<List<Picture>> FromQueryAsync(string name, params IParameter[] parameters) => OGM<Picture, Picture.PictureData, System.String>.FromQueryAsync(name, parameters);
        public new static Task<List<Picture>> FromQueryAsync(string name, IParameter[] parameters, int page, int size, bool ascending = true, params Property[] orderBy) => OGM<Picture, Picture.PictureData, System.String>.FromQueryAsync(name, parameters, page, size, ascending, orderBy);
        public override string ToString()
        {
            return $"Picture {{ Uid: {((object)InnerData.Uid)?.ToString() ?? "null"}, Title: {(PersistenceState == PersistenceState.HasUid || PersistenceState == PersistenceState.DoesntExist ? "<not loaded>" : InnerData.Title ?? "null")} }}";
        }

        internal sealed class DebuggerView
        {
            private readonly Picture entity;
            public DebuggerView(Picture entity) => this.entity = entity;
            public PersistenceState PersistenceState => entity.PersistenceState;
            public string Title => entity.InnerData.Title;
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
                    OriginalData = new PictureData(InnerData);
            }
        }


        #endregion

        #region Validations

        protected override void ValidateSave()
        {
            bool isUpdate = (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged);

            if (InnerData.Title is null)
                throw new PersistenceException(string.Format("Cannot save Picture with key '{0}' because the Title cannot be null.", this.Uid?.ToString() ?? "<null>"));
        }

        protected override void ValidateDelete()
        {
        }

        #endregion

        #region Inner Data

        public class PictureData : Data<PictureData, System.String>
        {
            public PictureData()
            {

            }

            public PictureData(PictureData data)
            {
                Title = data.Title;
                Uid = data.Uid;
                LastModifiedOn = data.LastModifiedOn;
            }


            #region Initialize Collections

            protected override void InitializeCollections()
            {
                NodeType = "Picture";

            }
            public string NodeType { get; private set; }
            sealed public override System.String GetKey() { return Entity.Parent.PersistenceProvider.ConvertFromStoredType<System.String>(Uid); }
            sealed protected override void SetKey(System.String key) { Uid = (string)Entity.Parent.PersistenceProvider.ConvertToStoredType<System.String>(key); base.SetKey(Uid); }

            #endregion
            #region Map Data

            sealed public override IDictionary<string, object> MapTo()
            {
                IDictionary<string, object> dictionary = new Dictionary<string, object>();
                dictionary.Add("Title",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Title));
                dictionary.Add("Uid",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(string), Uid));
                dictionary.Add("LastModifiedOn",  Entity.Parent.PersistenceProvider.ConvertToStoredType(typeof(System.DateTime), LastModifiedOn));
                return dictionary;
            }

            sealed public override void MapFrom(IReadOnlyDictionary<string, object> properties)
            {
                object value;
                if (properties.TryGetValue("Title", out value))
                    Title = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("Uid", out value))
                    Uid = (string)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(string), value);
                if (properties.TryGetValue("LastModifiedOn", out value))
                    LastModifiedOn = (System.DateTime)Entity.Parent.PersistenceProvider.ConvertFromStoredType(typeof(System.DateTime), value);
            }

            #endregion

            #region Members for interface IPicture


            #endregion
            #region Members for interface IDocument

            public string Title { get; set; }

            #endregion
            #region Members for interface IBaseEntity

            public string Uid { get; set; }
            public System.DateTime LastModifiedOn { get; set; }

            #endregion
        }

        #endregion

        #region Outer Data

        #region Members for interface IPicture


        #endregion
        #region Members for interface IDocument

        public string Title { get { LazyGet(); return InnerData.Title; } set { if (LazySet(Members.Title, InnerData.Title, value)) InnerData.Title = value; } }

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

        private static PictureMembers members = null;
        public static PictureMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(Picture))
                    {
                        if (members is null)
                            members = new PictureMembers();
                    }
                }
                return members;
            }
        }
        public class PictureMembers
        {
            internal PictureMembers() { }

            #region Members for interface IPicture

            #endregion

            #region Members for interface IDocument

            public EntityProperty Title { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"].Properties["Title"];
            #endregion

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        private static PictureFullTextMembers fullTextMembers = null;
        public static PictureFullTextMembers FullTextMembers
        {
            get
            {
                if (fullTextMembers is null)
                {
                    lock (typeof(Picture))
                    {
                        if (fullTextMembers is null)
                            fullTextMembers = new PictureFullTextMembers();
                    }
                }
                return fullTextMembers;
            }
        }

        public class PictureFullTextMembers
        {
            internal PictureFullTextMembers() { }

        }

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(Picture))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Picture"];
                }
            }
            return entity;
        }
        public override EntityFlavor Flavor => EntityFlavor.Async;

        private static PictureEvents events = null;
        public static PictureEvents Events
        {
            get
            {
                if (events is null)
                {
                    lock (typeof(Picture))
                    {
                        if (events is null)
                            events = new PictureEvents();
                    }
                }
                return events;
            }
        }
        public class PictureEvents
        {

            #region OnNew

            private bool onNewIsRegistered = false;

            private dst.EventHandler<Picture, EntityEventArgs> onNew;
            public event dst.EventHandler<Picture, EntityEventArgs> OnNew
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
                dst.EventHandler<Picture, EntityEventArgs> handler = onNew;
                if (handler is not null)
                    handler.Invoke((Picture)sender, args);
            }

            #endregion

        }

        #endregion

        #region IPictureOriginalData

        public IPictureOriginalData OriginalVersion { get { return this; } }

        #region Members for interface IPicture


        #endregion
        #region Members for interface IDocument

        IDocumentOriginalData IDocument.OriginalVersion { get { return this; } }

        string IDocumentOriginalData.Title { get { return OriginalData.Title; } }

        #endregion
        #region Members for interface IBaseEntity

        IBaseEntityOriginalData IBaseEntity.OriginalVersion { get { return this; } }

        string IBaseEntityOriginalData.Uid { get { return OriginalData.Uid; } }
        System.DateTime IBaseEntityOriginalData.LastModifiedOn { get { return OriginalData.LastModifiedOn; } }

        #endregion
        #endregion
    }
}
