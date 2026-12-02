#nullable disable
#pragma warning disable S101 // Types should be named in PascalCase
#pragma warning disable CS8981 // Names should not be lower type only
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable VSSpell001 // Spell Check

using System;
using System.Collections.Generic;

using Blueprint41;
using Blueprint41.Core;
using Blueprint41.Events;
using Blueprint41.Persistence;
using Blueprint41.Query;

using m = Datastore.Manipulation;

namespace Datastore.Query
{
    public partial class Node
    {
        public static DocumentNode Document { get { return new DocumentNode(); } }
    }

    public partial class DocumentNode : Blueprint41.Query.Node
    {
        [Obsolete]
        static DocumentNode()
        {
            Datastore.Manipulation.Sync.Register.Types();
            Datastore.Manipulation.Async.Register.Types();
        }

        public static implicit operator QueryCondition(DocumentNode a)
        {
            return new QueryCondition(a);
        }
        public static QueryCondition operator !(DocumentNode a)
        {
            return new QueryCondition(a, true);
        } 

        protected override string GetNeo4jLabel()
        {
            return "Document";
        }

        protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(DocumentNode))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"];
                }
            }
            return entity;
        }
        private static Entity entity = null;

        internal DocumentNode() { }
        internal DocumentNode(DocumentAlias alias, bool isReference = false)
        {
            NodeAlias = alias;
            IsReference = isReference;
        }
        internal DocumentNode(RELATIONSHIP relationship, DirectionEnum direction, string neo4jLabel = null, Entity entity = null) : base(relationship, direction, neo4jLabel, entity) { }
        internal DocumentNode(RELATIONSHIP relationship, DirectionEnum direction, AliasResult nodeAlias, string neo4jLabel = null, Entity entity = null) : base(relationship, direction, neo4jLabel, entity)
        {
            NodeAlias = nodeAlias;
        }

        public DocumentNode Where(JsNotation<System.DateTime> LastModifiedOn = default, JsNotation<string> Title = default, JsNotation<string> Uid = default)
        {
            if (InlineConditions is not null || InlineAssignments is not null)
                throw new NotSupportedException("You cannot, at the same time, have inline-assignments and inline-conditions defined on a node.");

            Lazy<DocumentAlias> alias = new Lazy<DocumentAlias>(delegate()
            {
                this.Alias(out var a);
                return a;
            });
            List<QueryCondition> conditions = new List<QueryCondition>();
            if (LastModifiedOn.HasValue) conditions.Add(new QueryCondition(alias.Value.LastModifiedOn, Operator.Equals, ((IValue)LastModifiedOn).GetValue()));
            if (Title.HasValue) conditions.Add(new QueryCondition(alias.Value.Title, Operator.Equals, ((IValue)Title).GetValue()));
            if (Uid.HasValue) conditions.Add(new QueryCondition(alias.Value.Uid, Operator.Equals, ((IValue)Uid).GetValue()));

            InlineConditions = conditions.ToArray();

            return this;
        }
        public DocumentNode Assign(JsNotation<System.DateTime> LastModifiedOn = default, JsNotation<string> Title = default, JsNotation<string> Uid = default)
        {
            if (InlineConditions is not null || InlineAssignments is not null)
                throw new NotSupportedException("You cannot, at the same time, have inline-assignments and inline-conditions defined on a node.");

            Lazy<DocumentAlias> alias = new Lazy<DocumentAlias>(delegate()
            {
                this.Alias(out var a);
                return a;
            });
            List<Assignment> assignments = new List<Assignment>();
            if (LastModifiedOn.HasValue) assignments.Add(new Assignment(alias.Value.LastModifiedOn, LastModifiedOn));
            if (Title.HasValue) assignments.Add(new Assignment(alias.Value.Title, Title));
            if (Uid.HasValue) assignments.Add(new Assignment(alias.Value.Uid, Uid));

            InlineAssignments = assignments.ToArray();

            return this;
        }

        public DocumentNode Alias(out DocumentAlias alias)
        {
            if (NodeAlias is DocumentAlias a)
            {
                alias = a;
            }
            else
            {
                alias = new DocumentAlias(this);
                NodeAlias = alias;
            }
            return this;
        }
        public DocumentNode Alias(out DocumentAlias alias, string name)
        {
            if (NodeAlias is DocumentAlias a)
            {
                a.SetAlias(name);
                alias = a;
            }
            else
            {
                alias = new DocumentAlias(this, name);
                NodeAlias = alias;
            }
            return this;
        }

        public DocumentNode UseExistingAlias(AliasResult alias)
        {
            NodeAlias = alias;
            IsReference = true;
            return this;
        }

        public PictureNode CastToPicture()
        {
            if (this.Neo4jLabel is null)
                throw new InvalidOperationException("Casting is not supported for virtual entities.");

            if (FromRelationship is null)
                throw new InvalidOperationException("Please use the right type immediately, casting is only support after you have match through a relationship.");

            return new PictureNode(FromRelationship, Direction, NodeAlias, this.Neo4jLabel, this.Entity);
        }

        public InvoiceNode CastToInvoice()
        {
            if (this.Neo4jLabel is null)
                throw new InvalidOperationException("Casting is not supported for virtual entities.");

            if (FromRelationship is null)
                throw new InvalidOperationException("Please use the right type immediately, casting is only support after you have match through a relationship.");

            return new InvoiceNode(FromRelationship, Direction, NodeAlias, this.Neo4jLabel, this.Entity);
        }


        public DocumentOut Out { get { return new DocumentOut(this); } }
        public class DocumentOut
        {
            private DocumentNode Parent;
            internal DocumentOut(DocumentNode parent)
            {
                Parent = parent;
            }
            public IFromOut_PERSON_HAS_DOCUMENT_REL PERSON_HAS_DOCUMENT { get { return new PERSON_HAS_DOCUMENT_REL(Parent, DirectionEnum.Out); } }
        }
    }

    public class DocumentAlias : AliasResult<DocumentAlias, DocumentListAlias>
    {
        internal DocumentAlias(DocumentNode parent)
        {
            Node = parent;
        }
        internal DocumentAlias(DocumentNode parent, string name)
        {
            Node = parent;
            AliasName = name;
        }
        internal void SetAlias(string name) => AliasName = name;

        private  DocumentAlias(Func<QueryTranslator, string> function, object[] arguments, Type type) : base(function, arguments, type) { }
        private  DocumentAlias(FieldResult parent, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(parent, function, arguments, type) { }
        private  DocumentAlias(AliasResult alias, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(alias, function, arguments, type)
        {
            Node = alias.Node;
        }

        public Assignment[] Assign(JsNotation<System.DateTime> LastModifiedOn = default, JsNotation<string> Title = default, JsNotation<string> Uid = default)
        {
            List<Assignment> assignments = new List<Assignment>();
            if (LastModifiedOn.HasValue) assignments.Add(new Assignment(this.LastModifiedOn, LastModifiedOn));
            if (Title.HasValue) assignments.Add(new Assignment(this.Title, Title));
            if (Uid.HasValue) assignments.Add(new Assignment(this.Uid, Uid));
            
            return assignments.ToArray();
        }


        public override IReadOnlyDictionary<string, FieldResult> AliasFields
        {
            get
            {
                if (m_AliasFields is null)
                {
                    m_AliasFields = new Dictionary<string, FieldResult>()
                    {
                        { "Title", new StringResult(this, "Title", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"].Properties["Title"]) },
                        { "Uid", new StringResult(this, "Uid", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"]) },
                        { "LastModifiedOn", new DateTimeResult(this, "LastModifiedOn", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"]) },
                    };
                }
                return m_AliasFields;
            }
        }
        private IReadOnlyDictionary<string, FieldResult> m_AliasFields = null;

        public DocumentNode.DocumentOut Out { get { return new DocumentNode.DocumentOut(new DocumentNode(this, true)); } }

        public StringResult Title
        {
            get
            {
                if (m_Title is null)
                    m_Title = (StringResult)AliasFields["Title"];

                return m_Title;
            }
        }
        private StringResult m_Title = null;
        public StringResult Uid
        {
            get
            {
                if (m_Uid is null)
                    m_Uid = (StringResult)AliasFields["Uid"];

                return m_Uid;
            }
        }
        private StringResult m_Uid = null;
        public DateTimeResult LastModifiedOn
        {
            get
            {
                if (m_LastModifiedOn is null)
                    m_LastModifiedOn = (DateTimeResult)AliasFields["LastModifiedOn"];

                return m_LastModifiedOn;
            }
        }
        private DateTimeResult m_LastModifiedOn = null;
        public AsResult As(string aliasName, out DocumentAlias alias)
        {
            alias = new DocumentAlias((DocumentNode)Node)
            {
                AliasName = aliasName
            };
            return this.As(aliasName);
        }
    }

    public class DocumentListAlias : ListResult<DocumentListAlias, DocumentAlias>, IAliasListResult
    {
        private DocumentListAlias(Func<QueryTranslator, string> function, object[] arguments, Type type) : base(function, arguments, type) { }
        private DocumentListAlias(FieldResult parent, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(parent, function, arguments, type) { }
        private DocumentListAlias(AliasResult alias, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(alias, function, arguments, type) { }
    }
    public class DocumentJaggedListAlias : ListResult<DocumentJaggedListAlias, DocumentListAlias>, IAliasJaggedListResult
    {
        private DocumentJaggedListAlias(Func<QueryTranslator, string> function, object[] arguments, Type type) : base(function, arguments, type) { }
        private DocumentJaggedListAlias(FieldResult parent, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(parent, function, arguments, type) { }
        private DocumentJaggedListAlias(AliasResult alias, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(alias, function, arguments, type) { }
    }
}
