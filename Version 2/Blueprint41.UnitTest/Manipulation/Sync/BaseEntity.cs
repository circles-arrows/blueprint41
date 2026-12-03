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

namespace Datastore.Manipulation.Sync
{
    public interface IBaseEntityOriginalData
    {
        string Uid { get; }
        System.DateTime LastModifiedOn { get; }
    }

    public partial interface IBaseEntity : OGM
    {
        string NodeType { get; }

        #region Properties
        string Uid { get; set; }
        System.DateTime LastModifiedOn { get; }

        #endregion

        #region Relationship Properties
        #endregion


        IBaseEntityOriginalData OriginalVersion { get; }
    }

    public partial class BaseEntity : OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>
    {
        #region Initialize

        [Obsolete]
        static BaseEntity()
        {
            Register.Types();
        }

        public new static IBaseEntity Load(System.String key) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.Load(key);
        public new static List<IBaseEntity> GetAll() => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.GetAll();
        public new static List<IBaseEntity> GetAll(int page, int pageSize, params Property[] orderBy) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.GetAll(page, pageSize, orderBy);
        public new static List<IBaseEntity> GetAll(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.GetAll(page, pageSize, ascending, orderBy);
        public new static List<IBaseEntity> LoadWhere(ICompiledQuery query) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.LoadWhere(query);
        public new static List<IBaseEntity> LoadWhere(ICompiledQuery query, params IParameter[] parameters) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.LoadWhere(query, parameters);
        public new static List<IBaseEntity> Search(string text, params Property[] properties) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.Search(text, properties);
        public new static List<IBaseEntity> Search(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.Search(text, page, pageSize, properties);
        public new static List<IBaseEntity> Search(string text, int page, int pageSize, bool ascending, params Property[] properties) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.Search(text, page, pageSize, ascending, properties);
        public new static List<IBaseEntity> FromQuery(string name, params IParameter[] parameters) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.FromQuery(name, parameters);
        public new static void ForceDelete(System.String key) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.ForceDelete(key);

        protected override void RegisterGeneratedStoredQueries()
        {
            AdditionalGeneratedStoredQueries();
        }
        public static IBaseEntity LoadByUid(System.String uid)
        {
            return LoadByProperty(Members.Uid, uid);
        }
        partial void AdditionalGeneratedStoredQueries();

        #endregion

        private static IBaseEntityMembers members = null;
        public static IBaseEntityMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(IBaseEntity))
                    {
                        if (members is null)
                            members = new IBaseEntityMembers();
                    }
                }
                return members;
            }
        }
        public class IBaseEntityMembers
        {
            internal IBaseEntityMembers() { }

            #region Members for interface IBaseEntity

            public EntityProperty Uid { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"];
            public EntityProperty LastModifiedOn { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"];
            #endregion

        }

        protected override EntityFlavor Flavor => EntityFlavor.Blocking;

        sealed protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(IBaseEntity))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"];
                }
            }
            return entity;
        }
    }
}
