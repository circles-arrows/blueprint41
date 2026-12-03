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

namespace Datastore.Manipulation.Async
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

        public new static Task<IBaseEntity> LoadAsync(System.String key) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.LoadAsync(key);
        public new static Task<List<IBaseEntity>> GetAllAsync() => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.GetAllAsync();
        public new static Task<List<IBaseEntity>> GetAllAsync(int page, int pageSize, params Property[] orderBy) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.GetAllAsync(page, pageSize, orderBy);
        public new static Task<List<IBaseEntity>> GetAllAsync(int page, int pageSize, bool ascending = true, params Property[] orderBy) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.GetAllAsync(page, pageSize, ascending, orderBy);
        public new static Task<List<IBaseEntity>> LoadWhereAsync(ICompiledQuery query) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.LoadWhereAsync(query);
        public new static Task<List<IBaseEntity>> LoadWhereAsync(ICompiledQuery query, params IParameter[] parameters) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.LoadWhereAsync(query, parameters);
        public new static Task<List<IBaseEntity>> SearchAsync(string text, params Property[] properties) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.SearchAsync(text, properties);
        public new static Task<List<IBaseEntity>> SearchAsync(string text, int page = 0, int pageSize = 0, params Property[] properties) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.SearchAsync(text, page, pageSize, properties);
        public new static Task<List<IBaseEntity>> SearchAsync(string text, int page, int pageSize, bool ascending, params Property[] properties) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.SearchAsync(text, page, pageSize, ascending, properties);
        public new static Task<List<IBaseEntity>> FromQueryAsync(string name, params IParameter[] parameters) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.FromQueryAsync(name, parameters);
        public new static Task ForceDeleteAsync(System.String key) => OGMAbstractImpl<BaseEntity, IBaseEntity, System.String>.ForceDeleteAsync(key);

        protected override void RegisterGeneratedStoredQueries()
        {
            AdditionalGeneratedStoredQueries();
        }
        public static async Task<IBaseEntity> LoadByUidAsync(System.String uid)
        {
            return await LoadByPropertyAsync(Members.Uid, uid).ConfigureAwait(false);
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

        protected override EntityFlavor Flavor => EntityFlavor.Async;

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
