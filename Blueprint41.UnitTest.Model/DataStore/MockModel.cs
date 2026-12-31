using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

using Blueprint41.Persistence;
using Blueprint41.UnitTest.Mocks;

namespace Blueprint41.UnitTest.DataStore
{
    public abstract class DatastoreModelEx<TSelf> : DatastoreModel<TSelf>
        where TSelf : DatastoreModelEx<TSelf>, new()
    {
        public static TSelf ConnectTest(Uri uri, AuthToken authToken, string? database = null, AdvancedConfig? advancedConfig = null)
        {
            return ConnectForUnitTest(uri, authToken, database, advancedConfig);
        }

        protected override StorageOptions InitialStorageConversions() => new StorageOptions();
    }


    public class MockModel : DatastoreModelEx<MockModel>
    {
#if NEO4J
        public override GDMS DatastoreTechnology => GDMS.Neo4j;
#elif MEMGRAPH
        public override GDMS DatastoreTechnology => GDMS.Memgraph;
#endif

        protected override void SubscribeEventHandlers()
        {

        }

        protected override StorageOptions InitialStorageConversions() => StorageOptions.UseV1Conversions();

        [Version(0, 0, 0)]
        public void Script_0_0_0()
        {
#if NEO4J
            FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);
#elif MEMGRAPH
            FunctionalIds.Default = FunctionalIds.UUID;
#endif

            Refactor.RegisterStorageConversion(new RatingComponentStorageConversion());

            Entities.New("BaseEntity")
                .Abstract()
                .Virtual()
                .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                .AddProperty("LastModifiedOn", typeof(DateTime)).SetRowVersionField();

            Entities.New("Person", Entities["BaseEntity"])
                .AddProperty("Name", typeof(string), false);

            Entities.New("City", Entities["BaseEntity"])
                .AddProperty("Name", typeof(string), false, IndexType.Unique)
                .AddProperty("State", typeof(string))
                .AddProperty("Country", typeof(string));

            Entities.New("Restaurant", Entities["BaseEntity"])
                .AddProperty("Name", typeof(string));

            Entities.New("Movie", Entities["BaseEntity"])
                   .AddProperty("Title", typeof(string), false, IndexType.Unique);

            Entities.New("Document", Entities["BaseEntity"])
                .Abstract()
                .AddProperty("Title", typeof(string), false);

            Entities.New("Picture", Entities["Document"]);
            Entities.New("Invoice", Entities["Document"]);

            Relations.New(Entities["Person"], Entities["Document"], "PERSON_HAS_DOCUMENT", "HAS_DOCUMENT")
                .SetInProperty("Documents", PropertyType.Collection);

            Relations.New(Entities["Restaurant"], Entities["City"], "RESTAURANT_LOCATED_AT", "LOCATED_AT")
                .SetInProperty("City", PropertyType.Lookup)
                .SetOutProperty("Restaurants", PropertyType.Collection);

            Relations.New(Entities["Person"], Entities["Restaurant"], "PERSON_EATS_AT", "EATS_AT")
                .SetInProperty("Restaurants", PropertyType.Collection)
                .SetOutProperty("Persons", PropertyType.Collection);

            Relations.New(Entities["Person"], Entities["Movie"], "PERSON_DIRECTED", "DIRECTED_BY")
                .SetInProperty("DirectedMovies", PropertyType.Collection)
                .SetOutProperty("Director", PropertyType.Lookup);

            Relations.New(Entities["Person"], Entities["Movie"], "ACTED_IN", "ACTORS")
                .SetInProperty("ActedInMovies", PropertyType.Collection)
                .SetOutProperty("Actors", PropertyType.Collection);



            // Lookup with properties
            // Collection with properties
            // Time Dependent Lookup with properties
            // Time Dependent Collection with properties


            // Property types: string, int, datetime, Enum
            // Mandatory & Optional

            Entities.New("StreamingService", Entities["BaseEntity"])
                .AddProperty("Name", typeof(string), false, IndexType.Unique);

            Entities.New("Rating", Entities["BaseEntity"])
                .AddProperty("Code", typeof(string), false, IndexType.Unique)
                .AddProperty("Name", typeof(string), false, IndexType.Unique)
                .AddProperty("Description", typeof(string), false);

            Entities.New("StaticLookup", Entities["BaseEntity"])
                .AddProperty("Code", typeof(string), false, IndexType.Unique)
                .AddProperty("Name", typeof(string), false, IndexType.Unique);

            Entities["StaticLookup"].Refactor.CreateNode(new { Uid = "key\\\"1", Code = "C001", Name = "A B" });
            Entities["StaticLookup"].Refactor.CreateNode(new { Uid = "2", Code = "C002", Name = "A-B" });
            Entities["StaticLookup"].Refactor.CreateNode(new { Uid = "3", Code = "line\n\\\"", Name = "Other" });

            // Collection, time dependent:   (Person)-[SUBSCRIBED_TO { StartDate, EndDate, MonthlyFee }]->(StreamingService)
            Relations.New(Entities["Person"], Entities["StreamingService"], "SUBSCRIBED_TO_STREAMING_SERVICE", "SUBSCRIBED_TO")
                .AddTimeDependence()
                .SetInProperty("StreamingServiceSubscriptions", PropertyType.Collection)
                .SetOutProperty("Subscribers", PropertyType.Collection)
                .AddProperty("MonthlyFee", typeof(decimal), false);

            // Collection, time independent: (Person)-[WATCHED { Minutes }]->(Movie)
            Relations.New(Entities["Person"], Entities["Movie"], "WATCHED_MOVIE", "WATCHED")
                .SetInProperty("WatchedMovies", PropertyType.Collection)
                .AddProperty("MinutesWatched", typeof(int), false);  // Not a key-property, because if minutes watched changes, it should overwrite

            // Lookup, time dependent:       (Person)-[PERSON_LIVES_IN { AddressLine1..3, ZipCode }]->(City)
            Relations.New(Entities["Person"], Entities["City"], "PERSON_LIVES_IN", "LIVES_IN")
                .AddTimeDependence()
                .SetInProperty("City", PropertyType.Lookup)
                .AddProperty("AddressLine1", typeof(string))
                .AddProperty("AddressLine2", typeof(string))
                .AddProperty("AddressLine3", typeof(string));

            // Lookup, time independent:     (Movie)-[CERTIFICATION { SexNudity: Mild, ViolenceGore: Moderate, Profanity, AlcoholDrugsSmoking, FrighteningIntenseScenes }]->(Rating)
            Relations.New(Entities["Movie"], Entities["Rating"], "MOVIE_CERTIFICATION", "CERTIFICATION")
                .SetInProperty("Certification", PropertyType.Lookup)
                .AddProperty("FrighteningIntense", typeof(RatingComponent))
                .AddProperty("ViolenceGore", typeof(RatingComponent))
                .AddProperty("Profanity", typeof(RatingComponent))
                .AddProperty("Substances", typeof(RatingComponent)) // IMDB: AlcoholDrugsSmoking
                .AddProperty("SexAndNudity", typeof(RatingComponent));

            /*
              
                CURRENTLY NOT SUPPORTED:
            
                Relationship with key-properties and optionally other properties.
                Time dependent relationships essentially NOT relationships with key-properties == StartDate + EndDate!!!!

             */
        }

        public override PersistenceProvider PersistenceProvider
        {
            get
            {
                if (_mockPersistenceProvider is null)
                {
                    _mockPersistenceProvider = new MockNeo4jPersistenceProvider(
                            base.PersistenceProvider.DatastoreModel,
                            base.PersistenceProvider.Uri,
                            base.PersistenceProvider.AuthToken,
                            base.PersistenceProvider.Database,
                            base.PersistenceProvider.AdvancedConfig
                        );
                }
                return _mockPersistenceProvider;
            }
        }
        private MockNeo4jPersistenceProvider? _mockPersistenceProvider = null;
    }

    public enum RatingComponent
    {
        None,
        Mild,
        Moderate,
        Severe,
    }

    public sealed class RatingComponentStorageConversion : Blueprint41.Core.StorageConversion<RatingComponent, string>
    {
        public override string ReplayIdentity => "test:rating-component-name";
        public override string ToStorage(RatingComponent value) => value.ToString();
        public override RatingComponent FromStorage(string value) => (RatingComponent)Enum.Parse(typeof(RatingComponent), value);
    }


    // (person-[]-(city)

    // (P1)-[]-(C1)  prop: X = 1
    // <------------->

    // Code: P1.SetCity(C1, X: 2);
    // (P1)-[]-(C1)  prop: X = 1
    // <------|

    // (P1)-[]-(C1)  prop: X = 2
    //        |------>


    // Code: P1.CityRelation().Assign(X: 2);
    // (P1)-[]-(C1)  prop: X = 2
    // <------------->
}
