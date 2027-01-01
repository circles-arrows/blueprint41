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
    /// Relationship: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
    /// </summary>
    public partial class MOVIE_CERTIFICATION
    {
        private MOVIE_CERTIFICATION(string elementId, Movie @in, Rating @out, Dictionary<string, object> properties)
        {
            _elementId = elementId;
            
            Movie = @in;
            Rating = @out;
            
            CreationDate = (System.DateTime?)Relationship.Parent.PersistenceProvider.ConvertFromStoredType(Relationship.Properties["CreationDate"], properties.GetValue("CreationDate"));
            _FrighteningIntense = Relationship.Properties["FrighteningIntense"].ReadStoredEnumText(properties.GetValue("FrighteningIntense"));
            _ViolenceGore = Relationship.Properties["ViolenceGore"].ReadStoredEnumText(properties.GetValue("ViolenceGore"));
            _Profanity = Relationship.Properties["Profanity"].ReadStoredEnumText(properties.GetValue("Profanity"));
            _Substances = Relationship.Properties["Substances"].ReadStoredEnumText(properties.GetValue("Substances"));
            _SexAndNudity = Relationship.Properties["SexAndNudity"].ReadStoredEnumText(properties.GetValue("SexAndNudity"));
            _Advisories = InnerEnumList<Blueprint41.UnitTest.DataStore.RatingComponent>.Read(Relationship.Properties["Advisories"], properties.GetValue("Advisories"));
        }
        internal string _elementId { get; private set; }

        /// <summary>
        /// Movie (In Node)
        /// </summary>
        public Movie Movie { get; private set; }

        /// <summary>
        /// Rating (Out Node)
        /// </summary>
        public Rating Rating { get; private set; }

        public System.DateTime? CreationDate { get; private set; }
        private string _FrighteningIntense;
        public Blueprint41.UnitTest.DataStore.RatingComponent? FrighteningIntense => Relationship.Properties["FrighteningIntense"].ParseEnum<Blueprint41.UnitTest.DataStore.RatingComponent>(_FrighteningIntense);
        private string _ViolenceGore;
        public Blueprint41.UnitTest.DataStore.RatingComponent? ViolenceGore => Relationship.Properties["ViolenceGore"].ParseEnum<Blueprint41.UnitTest.DataStore.RatingComponent>(_ViolenceGore);
        private string _Profanity;
        public Blueprint41.UnitTest.DataStore.RatingComponent? Profanity => Relationship.Properties["Profanity"].ParseEnum<Blueprint41.UnitTest.DataStore.RatingComponent>(_Profanity);
        private string _Substances;
        public Blueprint41.UnitTest.DataStore.RatingComponent? Substances => Relationship.Properties["Substances"].ParseEnum<Blueprint41.UnitTest.DataStore.RatingComponent>(_Substances);
        private string _SexAndNudity;
        public Blueprint41.UnitTest.DataStore.RatingComponent? SexAndNudity => Relationship.Properties["SexAndNudity"].ParseEnum<Blueprint41.UnitTest.DataStore.RatingComponent>(_SexAndNudity);
        private InnerEnumList<Blueprint41.UnitTest.DataStore.RatingComponent> _Advisories;
        public System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent> Advisories => _Advisories?.Parse(Relationship.Properties["Advisories"]);

        public async Task AssignAsync(JsNotation<System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent>> Advisories = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(inAlias.Uid == Movie.Uid, outAlias.Uid == Rating.Uid, relAlias.ElementId == _elementId)
                .Set(GetAssignments(relAlias))
                .Compile();

            var context = query.GetExecutionContext();
            await context.ExecuteAsync();

            Assignment[] GetAssignments(q.MOVIE_CERTIFICATION_ALIAS alias)
            {
                List<Assignment> assignments = new List<Assignment>();
                if (FrighteningIntense.HasValue) assignments.Add(new Assignment(alias.FrighteningIntense, FrighteningIntense));
                if (ViolenceGore.HasValue) assignments.Add(new Assignment(alias.ViolenceGore, ViolenceGore));
                if (Profanity.HasValue) assignments.Add(new Assignment(alias.Profanity, Profanity));
                if (Substances.HasValue) assignments.Add(new Assignment(alias.Substances, Substances));
                if (SexAndNudity.HasValue) assignments.Add(new Assignment(alias.SexAndNudity, SexAndNudity));
                if (Advisories.HasValue) assignments.Add(new Assignment(alias.Advisories, Advisories));
               
                return assignments.ToArray();
            }
        }
        public static Task<List<MOVIE_CERTIFICATION>> WhereAsync(Func<Alias, QueryCondition> expression)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(expression.Invoke(new Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return LoadAsync(query);
        }
        public static Task<List<MOVIE_CERTIFICATION>> WhereAsync(Func<Alias, QueryCondition[]> expression)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))

                .Where(expression.Invoke(new Alias(relAlias, inAlias, outAlias)))
                .Return(relAlias.ElementId.As("elementId"), relAlias.Properties("properties"), inAlias.As("in"), outAlias.As("out"))
                .Compile();

            return LoadAsync(query);
        }
        public static Task<List<MOVIE_CERTIFICATION>> WhereAsync(JsNotation<System.DateTime?> CreationDate = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default, JsNotation<Movie> InNode = default, JsNotation<Rating> OutNode = default)
        {
            return WhereAsync(delegate(Alias alias)
            {
                List<QueryCondition> conditions = new List<QueryCondition>();

                if (CreationDate.HasValue) conditions.Add(alias.CreationDate == CreationDate.Value);
                if (FrighteningIntense.HasValue) conditions.Add(alias.FrighteningIntense == Parameter.Constant(FrighteningIntense.Value));
                if (ViolenceGore.HasValue) conditions.Add(alias.ViolenceGore == Parameter.Constant(ViolenceGore.Value));
                if (Profanity.HasValue) conditions.Add(alias.Profanity == Parameter.Constant(Profanity.Value));
                if (Substances.HasValue) conditions.Add(alias.Substances == Parameter.Constant(Substances.Value));
                if (SexAndNudity.HasValue) conditions.Add(alias.SexAndNudity == Parameter.Constant(SexAndNudity.Value));
                if (InNode.HasValue) conditions.Add(alias.Movie(InNode.Value));
                if (OutNode.HasValue) conditions.Add(alias.Rating(OutNode.Value));

                return conditions.ToArray();
            });
        }
        internal static async Task<List<MOVIE_CERTIFICATION>> LoadAsync(ICompiled query, params (string name, object value)[] arguments)
        {
            var context = query.GetExecutionContext();
            if (arguments is not null && arguments.Length > 0)
            {
                foreach ((string name, object value) in arguments)
                    context.SetParameter(name, value);
            }

            var results = await context.ExecuteAsync(NodeMapping.AsWritableEntity);

            return results.Select(result => new MOVIE_CERTIFICATION(
                result.elementId,
                result.@in,
                result.@out,
                result.properties
            )).ToList();
        }

        public static Relationship Relationship => ThreadSafe.LazyInit(ref _relationship, () => Blueprint41.UnitTest.DataStore.MockModel.Model.Relations["MOVIE_CERTIFICATION"]);
        private static Relationship _relationship = null;

        /// <summary>
        /// CRUD Specific alias for relationship: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
        /// </summary>
        public partial class Alias
        {
            internal Alias(q.MOVIE_CERTIFICATION_ALIAS relAlias, q.MovieAlias inAlias, q.RatingAlias outAlias)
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
            public StringResult FrighteningIntense
            {
                get
                {
                    if (_frighteningIntense is null)
                        _frighteningIntense = _relAlias.FrighteningIntense;

                    return _frighteningIntense;
                }
            }
            private StringResult _frighteningIntense = null;
            public StringResult ViolenceGore
            {
                get
                {
                    if (_violenceGore is null)
                        _violenceGore = _relAlias.ViolenceGore;

                    return _violenceGore;
                }
            }
            private StringResult _violenceGore = null;
            public StringResult Profanity
            {
                get
                {
                    if (_profanity is null)
                        _profanity = _relAlias.Profanity;

                    return _profanity;
                }
            }
            private StringResult _profanity = null;
            public StringResult Substances
            {
                get
                {
                    if (_substances is null)
                        _substances = _relAlias.Substances;

                    return _substances;
                }
            }
            private StringResult _substances = null;
            public StringResult SexAndNudity
            {
                get
                {
                    if (_sexAndNudity is null)
                        _sexAndNudity = _relAlias.SexAndNudity;

                    return _sexAndNudity;
                }
            }
            private StringResult _sexAndNudity = null;
            public StringListResult Advisories
            {
                get
                {
                    if (_advisories is null)
                        _advisories = _relAlias.Advisories;

                    return _advisories;
                }
            }
            private StringListResult _advisories = null;

            /// <summary>
            /// Movie in-node: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
            /// </summary>
            /// <returns>
            /// Condition where in-node is the given movie
            /// </returns>
            public QueryCondition Movie(Movie movie)
            {
                return _inAlias.Uid == movie.Uid;
            }
            /// <summary>
            /// Movie in-node: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
            /// </summary>
            /// <returns>
            /// Condition where in-node is in the given set of movies
            /// </returns>
            public QueryCondition Movies(IEnumerable<Movie> movies)
            {
                return _inAlias.Uid.In(movies.Select(item => item.Uid));
            }
            /// <summary>
            /// Movie in-node: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
            /// </summary>
            /// <returns>
            /// Condition where in-node is in the given set of movies
            /// </returns>
            public QueryCondition Movies(params Movie[] movies)
            {
                return _inAlias.Uid.In(movies.Select(item => item.Uid));
            }

            /// <summary>
            /// Rating out-node: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
            /// </summary>
            /// <returns>
            /// Condition where out-node is the given rating
            /// </returns>
            public QueryCondition Rating(Rating rating)
            {
                return _outAlias.Uid == rating.Uid;
            }
            /// <summary>
            /// Rating out-node: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
            /// </summary>
            /// <returns>
            /// Condition where out-node is in the given set of ratings
            /// </returns>
            public QueryCondition Ratings(IEnumerable<Rating> ratings)
            {
                return _outAlias.Uid.In(ratings.Select(item => item.Uid));
            }
            /// <summary>
            /// Rating out-node: (Movie)-[MOVIE_CERTIFICATION]->(Rating)
            /// </summary>
            /// <returns>
            /// Condition where out-node is in the given set of ratings
            /// </returns>
            public QueryCondition Ratings(params Rating[] ratings)
            {
                return _outAlias.Uid.In(ratings.Select(item => item.Uid));
            }

            private readonly q.MOVIE_CERTIFICATION_ALIAS _relAlias;
            private readonly q.MovieAlias _inAlias;
            private readonly q.RatingAlias _outAlias;
        }
    }

    public static partial class RelationshipAssignmentExtensions
    {
        public static async Task AssignAsync(this IEnumerable<MOVIE_CERTIFICATION> @this, JsNotation<System.Collections.Generic.List<Blueprint41.UnitTest.DataStore.RatingComponent>> Advisories = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> FrighteningIntense = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Profanity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> SexAndNudity = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> Substances = default, JsNotation<Blueprint41.UnitTest.DataStore.RatingComponent?> ViolenceGore = default)
        {
            var query = Cypher
                .Match(node.Movie.Alias(out var inAlias).In.MOVIE_CERTIFICATION.Alias(out var relAlias).Out.Rating.Alias(out var outAlias))
                .Where(relAlias.ElementId.In(@this.Select(item => item._elementId)))
                .Set(GetAssignments(relAlias))
                .Compile();

            var context = query.GetExecutionContext();
            await context.ExecuteAsync();

            Assignment[] GetAssignments(q.MOVIE_CERTIFICATION_ALIAS alias)
            {
                List<Assignment> assignments = new List<Assignment>();
                if (FrighteningIntense.HasValue) assignments.Add(new Assignment(alias.FrighteningIntense, FrighteningIntense));
                if (ViolenceGore.HasValue) assignments.Add(new Assignment(alias.ViolenceGore, ViolenceGore));
                if (Profanity.HasValue) assignments.Add(new Assignment(alias.Profanity, Profanity));
                if (Substances.HasValue) assignments.Add(new Assignment(alias.Substances, Substances));
                if (SexAndNudity.HasValue) assignments.Add(new Assignment(alias.SexAndNudity, SexAndNudity));
                if (Advisories.HasValue) assignments.Add(new Assignment(alias.Advisories, Advisories));
               
                return assignments.ToArray();
            }
        }
    }
}
