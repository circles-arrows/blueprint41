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
using Blueprint41.Persistence;
using Blueprint41.DatastoreTemplates;
using q = Datastore.Query;
using node = Datastore.Query.Node;

namespace Datastore.Manipulation.Async
{
    /// <summary>
    /// Relationship: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
    /// </summary>
    public partial class PERSON_HAS_DOCUMENT
    {
        private PERSON_HAS_DOCUMENT(string elementId, Person @in, IDocument @out, Dictionary<string, object> properties)
        {
            _elementId = elementId;
            
            Person = @in;
            Document = @out;
            
            CreationDate = (System.DateTime?)Relationship.Parent.PersistenceProvider.ConvertFromStoredType(Relationship.Properties["CreationDate"], properties.GetValue("CreationDate"));
        }
        internal string _elementId { get; private set; }

        /// <summary>
        /// Person (In Node)
        /// </summary>
        public Person Person { get; private set; }

        /// <summary>
        /// Document (Out Node)
        /// </summary>
        public IDocument Document { get; private set; }

        public System.DateTime? CreationDate { get; private set; }

        public async Task AssignAsync()
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))
                .Where(inAlias.Uid == Person.Uid, outAlias.Uid == Document.Uid, relAlias.ElementId == _elementId)
                .Set(GetAssignments(relAlias))
                .Compile();

            var context = query.GetExecutionContext();
            await context.ExecuteAsync();

            Assignment[] GetAssignments(q.PERSON_HAS_DOCUMENT_ALIAS alias)
            {
                List<Assignment> assignments = new List<Assignment>();
               
                return assignments.ToArray();
            }
        }
        public static Task<List<PERSON_HAS_DOCUMENT>> WhereAsync(Func<Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))
                .Where(expression.Invoke(new Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return LoadAsync(query);
        }
        public static Task<List<PERSON_HAS_DOCUMENT>> WhereAsync(Func<Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))

                .Where(expression.Invoke(new Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return LoadAsync(query);
        }
        public static Task<List<PERSON_HAS_DOCUMENT>> WhereAsync(JsNotation<System.DateTime?> CreationDate = default, JsNotation<Person> InNode = default, JsNotation<IDocument> OutNode = default)
        {
            return WhereAsync(delegate(Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (InNode.HasValue) conditions.Add(alias.Person(InNode.Value));
                if (OutNode.HasValue) conditions.Add(alias.Document(OutNode.Value));

                return conditions.ToArray();
            });
        }
        internal static async Task<List<PERSON_HAS_DOCUMENT>> LoadAsync(ICompiled query, params (string name, object value)[] arguments)
        {
            var context = query.GetExecutionContext();
            if (arguments is not null && arguments.Length > 0)
            {
                foreach ((string name, object value) in arguments)
                    context.SetParameter(name, value);
            }

            var results = await context.ExecuteAsync(NodeMapping.AsWritableEntity);

            return results.Select(result => new PERSON_HAS_DOCUMENT(
                result.elementId,
                result.@in,
                result.@out,
                result.properties
            )).ToList();
        }

        public static Relationship Relationship => ThreadSafe.LazyInit(ref _relationship, () => Blueprint41.UnitTest.DataStore.MockModel.Model.Relations["PERSON_HAS_DOCUMENT"]);
        private static Relationship _relationship = null;

        /// <summary>
        /// CRUD Specific alias for relationship: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
        /// </summary>
        public partial class Alias
        {
            internal Alias(q.PERSON_HAS_DOCUMENT_ALIAS relAlias, q.PersonAlias inAlias, q.DocumentAlias outAlias)
            {
                _relAlias = relAlias;
                _inAlias = inAlias;
                _outAlias = outAlias;
            }

            public DateTimeResult CreationDate
            {
                get
                {
                    if (_creationDate is null)
                        _creationDate = _relAlias.CreationDate;

                    return _creationDate;
                }
            }
            private DateTimeResult _creationDate = null;

            /// <summary>
            /// Person in-node: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
            /// </summary>
            /// <returns>
            /// Condition where in-node is the given person
            /// </returns>
            public QueryCondition Person(Person person)
            {
                return _inAlias.Uid == person.Uid;
            }
            /// <summary>
            /// Person in-node: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
            /// </summary>
            /// <returns>
            /// Condition where in-node is in the given set of persons
            /// </returns>
            public QueryCondition Persons(IEnumerable<Person> persons)
            {
                return _inAlias.Uid.In(persons.Select(item => item.Uid));
            }
            /// <summary>
            /// Person in-node: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
            /// </summary>
            /// <returns>
            /// Condition where in-node is in the given set of persons
            /// </returns>
            public QueryCondition Persons(params Person[] persons)
            {
                return _inAlias.Uid.In(persons.Select(item => item.Uid));
            }

            /// <summary>
            /// Document out-node: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
            /// </summary>
            /// <returns>
            /// Condition where out-node is the given document
            /// </returns>
            public QueryCondition Document(IDocument document)
            {
                return _outAlias.Uid == document.Uid;
            }
            /// <summary>
            /// Document out-node: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
            /// </summary>
            /// <returns>
            /// Condition where out-node is in the given set of documents
            /// </returns>
            public QueryCondition Documents(IEnumerable<IDocument> documents)
            {
                return _outAlias.Uid.In(documents.Select(item => item.Uid));
            }
            /// <summary>
            /// Document out-node: (Person)-[PERSON_HAS_DOCUMENT]->(Document)
            /// </summary>
            /// <returns>
            /// Condition where out-node is in the given set of documents
            /// </returns>
            public QueryCondition Documents(params IDocument[] documents)
            {
                return _outAlias.Uid.In(documents.Select(item => item.Uid));
            }

            private readonly q.PERSON_HAS_DOCUMENT_ALIAS _relAlias;
            private readonly q.PersonAlias _inAlias;
            private readonly q.DocumentAlias _outAlias;
        }
    }

    public static partial class RelationshipAssignmentExtensions
    {
        public static async Task AssignAsync(this IEnumerable<PERSON_HAS_DOCUMENT> @this)
        {
            var query = Cypher
                .Match(node.Person.Alias(out var inAlias).In.PERSON_HAS_DOCUMENT.Alias(out var relAlias).Out.Document.Alias(out var outAlias))
                .Where(relAlias.ElementId.In(@this.Select(item => item._elementId)))
                .Set(GetAssignments(relAlias))
                .Compile();

            var context = query.GetExecutionContext();
            await context.ExecuteAsync();

            Assignment[] GetAssignments(q.PERSON_HAS_DOCUMENT_ALIAS alias)
            {
                List<Assignment> assignments = new List<Assignment>();
               
                return assignments.ToArray();
            }
        }
    }
}
