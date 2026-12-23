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
        public static StaticLookupNode StaticLookup { get { return new StaticLookupNode(); } }
    }

    public partial class StaticLookupNode : Blueprint41.Query.Node
    {
        [Obsolete]
        static StaticLookupNode()
        {
            Datastore.Manipulation.Sync.Register.Types();
            Datastore.Manipulation.Async.Register.Types();
        }

        public static implicit operator QueryCondition(StaticLookupNode a)
        {
            return new QueryCondition(a);
        }
        public static QueryCondition operator !(StaticLookupNode a)
        {
            return new QueryCondition(a, true);
        } 

        protected override string GetNeo4jLabel()
        {
            return "StaticLookup";
        }

        protected override Entity GetEntity()
        {
            if (entity is null)
            {
                lock (typeof(StaticLookupNode))
                {
                    if (entity is null)
                        entity = Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"];
                }
            }
            return entity;
        }
        private static Entity entity = null;
        public FunctionalId FunctionalId
        {
            get
            {
                return GetEntity().FunctionalId;
            }
        }

        internal StaticLookupNode() { }
        internal StaticLookupNode(StaticLookupAlias alias, bool isReference = false)
        {
            NodeAlias = alias;
            IsReference = isReference;
        }
        internal StaticLookupNode(RELATIONSHIP relationship, DirectionEnum direction, string neo4jLabel = null, Entity entity = null) : base(relationship, direction, neo4jLabel, entity) { }
        internal StaticLookupNode(RELATIONSHIP relationship, DirectionEnum direction, AliasResult nodeAlias, string neo4jLabel = null, Entity entity = null) : base(relationship, direction, neo4jLabel, entity)
        {
            NodeAlias = nodeAlias;
        }

        public StaticLookupNode Where(JsNotation<string> Code = default, JsNotation<System.DateTime> LastModifiedOn = default, JsNotation<string> Name = default, JsNotation<string> Uid = default)
        {
            if (InlineConditions is not null || InlineAssignments is not null)
                throw new NotSupportedException("You cannot, at the same time, have inline-assignments and inline-conditions defined on a node.");

            Lazy<StaticLookupAlias> alias = new Lazy<StaticLookupAlias>(delegate()
            {
                this.Alias(out var a);
                return a;
            });
            List<QueryCondition> conditions = new List<QueryCondition>();
            if (Code.HasValue) conditions.Add(new QueryCondition(alias.Value.Code, Operator.Equals, ((IValue)Code).GetValue()));
            if (LastModifiedOn.HasValue) conditions.Add(new QueryCondition(alias.Value.LastModifiedOn, Operator.Equals, ((IValue)LastModifiedOn).GetValue()));
            if (Name.HasValue) conditions.Add(new QueryCondition(alias.Value.Name, Operator.Equals, ((IValue)Name).GetValue()));
            if (Uid.HasValue) conditions.Add(new QueryCondition(alias.Value.Uid, Operator.Equals, ((IValue)Uid).GetValue()));

            InlineConditions = conditions.ToArray();

            return this;
        }
        public StaticLookupNode Assign(JsNotation<string> Code = default, JsNotation<System.DateTime> LastModifiedOn = default, JsNotation<string> Name = default, JsNotation<string> Uid = default)
        {
            if (InlineConditions is not null || InlineAssignments is not null)
                throw new NotSupportedException("You cannot, at the same time, have inline-assignments and inline-conditions defined on a node.");

            Lazy<StaticLookupAlias> alias = new Lazy<StaticLookupAlias>(delegate()
            {
                this.Alias(out var a);
                return a;
            });
            List<Assignment> assignments = new List<Assignment>();
            if (Code.HasValue) assignments.Add(new Assignment(alias.Value.Code, Code));
            if (LastModifiedOn.HasValue) assignments.Add(new Assignment(alias.Value.LastModifiedOn, LastModifiedOn));
            if (Name.HasValue) assignments.Add(new Assignment(alias.Value.Name, Name));
            if (Uid.HasValue) assignments.Add(new Assignment(alias.Value.Uid, Uid));

            InlineAssignments = assignments.ToArray();

            return this;
        }

        public StaticLookupNode Alias(out StaticLookupAlias alias)
        {
            if (NodeAlias is StaticLookupAlias a)
            {
                alias = a;
            }
            else
            {
                alias = new StaticLookupAlias(this);
                NodeAlias = alias;
            }
            return this;
        }
        public StaticLookupNode Alias(out StaticLookupAlias alias, string name)
        {
            if (NodeAlias is StaticLookupAlias a)
            {
                a.SetAlias(name);
                alias = a;
            }
            else
            {
                alias = new StaticLookupAlias(this, name);
                NodeAlias = alias;
            }
            return this;
        }

        public StaticLookupNode UseExistingAlias(AliasResult alias)
        {
            NodeAlias = alias;
            IsReference = true;
            return this;
        }

    }

    public class StaticLookupAlias : AliasResult<StaticLookupAlias, StaticLookupListAlias>
    {
        internal StaticLookupAlias(StaticLookupNode parent)
        {
            Node = parent;
        }
        internal StaticLookupAlias(StaticLookupNode parent, string name)
        {
            Node = parent;
            AliasName = name;
        }
        internal void SetAlias(string name) => AliasName = name;

        private  StaticLookupAlias(Func<QueryTranslator, string> function, object[] arguments, Type type) : base(function, arguments, type) { }
        private  StaticLookupAlias(FieldResult parent, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(parent, function, arguments, type) { }
        private  StaticLookupAlias(AliasResult alias, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(alias, function, arguments, type)
        {
            Node = alias.Node;
        }

        public Assignment[] Assign(JsNotation<string> Code = default, JsNotation<System.DateTime> LastModifiedOn = default, JsNotation<string> Name = default, JsNotation<string> Uid = default)
        {
            List<Assignment> assignments = new List<Assignment>();
            if (Code.HasValue) assignments.Add(new Assignment(this.Code, Code));
            if (LastModifiedOn.HasValue) assignments.Add(new Assignment(this.LastModifiedOn, LastModifiedOn));
            if (Name.HasValue) assignments.Add(new Assignment(this.Name, Name));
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
                        { "Code", new StringResult(this, "Code", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"].Properties["Code"]) },
                        { "Name", new StringResult(this, "Name", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"].Properties["Name"]) },
                        { "Uid", new StringResult(this, "Uid", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["Uid"]) },
                        { "LastModifiedOn", new DateTimeResult(this, "LastModifiedOn", Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"], Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"].Properties["LastModifiedOn"]) },
                    };
                }
                return m_AliasFields;
            }
        }
        private IReadOnlyDictionary<string, FieldResult> m_AliasFields = null;


        public StringResult Code
        {
            get
            {
                if (m_Code is null)
                    m_Code = (StringResult)AliasFields["Code"];

                return m_Code;
            }
        }
        private StringResult m_Code = null;
        public StringResult Name
        {
            get
            {
                if (m_Name is null)
                    m_Name = (StringResult)AliasFields["Name"];

                return m_Name;
            }
        }
        private StringResult m_Name = null;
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
        public AsResult As(string aliasName, out StaticLookupAlias alias)
        {
            alias = new StaticLookupAlias((StaticLookupNode)Node)
            {
                AliasName = aliasName
            };
            return this.As(aliasName);
        }
    }

    public class StaticLookupListAlias : ListResult<StaticLookupListAlias, StaticLookupAlias>, IAliasListResult
    {
        private StaticLookupListAlias(Func<QueryTranslator, string> function, object[] arguments, Type type) : base(function, arguments, type) { }
        private StaticLookupListAlias(FieldResult parent, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(parent, function, arguments, type) { }
        private StaticLookupListAlias(AliasResult alias, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(alias, function, arguments, type) { }
    }
    public class StaticLookupJaggedListAlias : ListResult<StaticLookupJaggedListAlias, StaticLookupListAlias>, IAliasJaggedListResult
    {
        private StaticLookupJaggedListAlias(Func<QueryTranslator, string> function, object[] arguments, Type type) : base(function, arguments, type) { }
        private StaticLookupJaggedListAlias(FieldResult parent, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(parent, function, arguments, type) { }
        private StaticLookupJaggedListAlias(AliasResult alias, Func<QueryTranslator, string> function, object[] arguments = null, Type type = null) : base(alias, function, arguments, type) { }
    }
}
