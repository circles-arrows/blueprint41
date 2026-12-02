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
    public interface IDocumentOriginalData : IBaseEntityOriginalData
    {
        string Title { get; }
    }

    public partial interface IDocument : OGM, IBaseEntity
    {

        #region Properties
        string Title { get; set; }

        #endregion

        #region Relationship Properties
        #endregion


        new IDocumentOriginalData OriginalVersion { get; }
    }

    public partial class Document : OGMAbstractImpl<Document, IDocument, System.String>
    {
        #region Initialize

        [Obsolete]
        static Document()
        {
            Register.Types();
        }

        protected override void RegisterGeneratedStoredQueries()
        {
            #region LoadByKeys
            
            RegisterQuery(nameof(LoadByKeys), (query, alias) => query.
                Where(alias.Uid.In(Parameter.New<System.String>(Param0))));

            #endregion


            #region LoadByUid

            RegisterQuery(nameof(LoadByUid), (query, alias) => query.
                Where(alias.Uid == Parameter.New<System.String>(Param0)));

            #endregion
            AdditionalGeneratedStoredQueries();
        }
        public static IDocument LoadByUid(System.String uid)
        {
            return FromQuery(nameof(LoadByUid), new Parameter(Param0, uid)).FirstOrDefault();
        }
        partial void AdditionalGeneratedStoredQueries();
        
        public static Dictionary<System.String, IDocument> LoadByKeys(IEnumerable<System.String> uids)
        {
            return FromQuery(nameof(LoadByKeys), new Parameter(Param0, uids.ToArray(), typeof(System.String))).ToDictionary(item=> item.Uid, item => item);
        }

        protected static void RegisterQuery(string name, Func<IMatchQuery, q.DocumentAlias, IWhereQuery> query)
        {
            q.DocumentAlias alias;

            IMatchQuery matchQuery = Cypher.Match(q.Node.Document.Alias(out alias));
            IWhereQuery partial = query.Invoke(matchQuery, alias);
            ICompiled compiled = partial.Return(alias).Compile();

            RegisterQuery(name, compiled);
        }

        #endregion

        private static IDocumentMembers members = null;
        public static IDocumentMembers Members
        {
            get
            {
                if (members is null)
                {
                    lock (typeof(IDocument))
                    {
                        if (members is null)
                            members = new IDocumentMembers();
                    }
                }
                return members;
            }
        }
        public class IDocumentMembers
        {
            internal IDocumentMembers() { }

            #region Members for interface IDocument

            public EntityProperty Title { get; } = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"].Properties["Title"];
            #endregion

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
                lock (typeof(IDocument))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"];
                }
            }
            return entity;
        }
    }
}
