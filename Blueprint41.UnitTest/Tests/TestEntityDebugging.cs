using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Blueprint41.Core;
using Blueprint41.DatastoreTemplates;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;
using AsyncPerson = Datastore.Manipulation.Async.Person;
using AsyncCity = Datastore.Manipulation.Async.City;
using AsyncRestaurant = Datastore.Manipulation.Async.Restaurant;
using BlockingPerson = Datastore.Manipulation.Sync.Person;
using BlockingRestaurant = Datastore.Manipulation.Sync.Restaurant;
using BlockingCity = Datastore.Manipulation.Sync.City;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestEntityDebugging
    {
        private class DisplayModel : DatastoreModel<DisplayModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            public string? BeforeChange;
            public string? AfterChange;

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Refactor.RegisterStorageConversion(new GuidToStringStorageConversion());
                Refactor.RegisterStorageConversion(new DecimalToLongStorageConversion());
                Entity parent = Entities.New("DisplayBase")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string));
                Entity child = Entities.New("DisplayChild", parent)
                    .AddProperty("Title", typeof(string), IndexType.Unique);
                BeforeChange = child.DisplayProperty?.Name;
                child.AddProperty("Code", typeof(string), IndexType.Unique);
                AfterChange = child.DisplayProperty?.Name;
                Entities.New("DisplayIndexed", parent)
                    .AddProperty("OtherName", typeof(string), IndexType.Indexed)
                    .AddProperty("OtherCode", typeof(string), IndexType.Indexed);
                Entities.New("DisplayTie", parent)
                    .AddProperty("ZCode", typeof(string), IndexType.Indexed)
                    .AddProperty("ACode", typeof(string), IndexType.Indexed);
                Entities.New("DisplayKeyOnly")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Number", typeof(int))
                    .AddUnidentifiedProperties("ExtraData");
                Entities.New("NumericLookup")
                    .AddProperty("Id", typeof(int), false, IndexType.Unique)
                    .SetKey("Id")
                    .AddProperty("Code", typeof(string), false, IndexType.Unique);
                Entities["NumericLookup"].Refactor.CreateNode(new { Id = 42, Code = "answer" });
                Entities.New("GuidLookup")
                    .AddProperty("Id", typeof(Guid), false, IndexType.Unique)
                    .SetKey("Id")
                    .AddProperty("Code", typeof(string), false, IndexType.Unique);
                Entities["GuidLookup"].Refactor.CreateNode(new { Id = new Guid("01234567-89ab-cdef-0123-456789abcdef"), Code = "known" });
                Entities.New("DecimalLookup")
                    .AddProperty("Id", typeof(decimal), false, IndexType.Unique)
                    .SetKey("Id")
                    .AddProperty("Code", typeof(string), false, IndexType.Unique);
                Entities["DecimalLookup"].Refactor.CreateNode(new { Id = 1.25m, Code = "fraction" });
                Entities.New("UrlLookup")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Address", typeof(Uri), storageConversion: new TestStorageConversion.UriToStringStorageConversion());

                Entity mixedBase = Entities.New("MixedKeyBase")
                    .Abstract(true)
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid");
                Entity mixedIntermediate = Entities.New("MixedKeyIntermediate", mixedBase).Abstract(true);
                FunctionalId sequence = FunctionalIds.New("KeyTest", "K", IdFormat.Hash);
                Entities.New("GeneratedKeyChild", sequence, mixedIntermediate);
                Entities.New("ManualKeyChild", mixedIntermediate);
                Entity manualBase = Entities.New("ManualKeyBase")
                    .Abstract(true)
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid");
                Entities.New("ManualOnlyChild", manualBase);
                Entities.New("UuidKeyChild", FunctionalIds.UUID)
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid");
            }
        }

        [Test]
        public void GeneratedKeyAccessorsRespectFunctionalIdsAndInheritance()
        {
            GeneratorResult result = Generator.Execute<DisplayModel>(new GeneratorSettings(string.Empty));
            foreach (EntityGenerationFlavor flavor in new[] { EntityGenerationFlavor.Blocking, EntityGenerationFlavor.Async })
            {
                var sources = result.EntityResult.Items(flavor);
                Assert.That(sources["MixedKeyBase"], Does.Contain("string Uid { get; }").And.Not.Contain("string Uid { get; set; }"));
                Assert.That(sources["GeneratedKeyChild"], Does.Contain("public string Uid { get { return InnerData.Uid; } }").And.Not.Contain("KeySet(() => InnerData.Uid"));
                Assert.That(sources["UuidKeyChild"], Does.Contain("public string Uid { get { return InnerData.Uid; } }").And.Not.Contain("KeySet(() => InnerData.Uid"));
                Assert.That(sources["ManualKeyChild"], Does.Contain("Members.Uid.NormalizeOnAssignment(value); KeySet(() => InnerData.Uid = normalized)"));
                Assert.That(sources["ManualKeyBase"], Does.Contain("string Uid { get; set; }"));
                Assert.That(sources["ManualOnlyChild"], Does.Contain("Members.Uid.NormalizeOnAssignment(value); KeySet(() => InnerData.Uid = normalized)"));
                Assert.That(sources["GuidLookup"], Does.Contain("GetKey() { return Id; }").And.Contain("Id = key; base.SetKey(key);"));
                Assert.That(sources["NumericLookup"], Does.Contain("GetKey() { return Id; }").And.Contain("Id = key; base.SetKey(key);"));
            }
        }

        [Test]
        public void GeneratedMappingsUseRegisteredStorageConversion()
        {
            DisplayModel model = DisplayModel.Model;
            var mappings = (List<TypeMapping>)model.PersistenceProvider.SupportedTypeMappings;
            _ = model.PersistenceProvider.GetStoredType(typeof(int));
            int index = mappings.FindIndex(item => item.ReturnType == typeof(Guid));
            TypeMapping mapping = mappings[index];
            mappings.RemoveAt(index);
            try
            {
                GeneratorResult result = Generator.Execute<DisplayModel>(new GeneratorSettings(string.Empty));
                foreach (EntityGenerationFlavor flavor in new[] { EntityGenerationFlavor.Blocking, EntityGenerationFlavor.Async })
                {
                    string source = result.EntityResult.Items(flavor)["GuidLookup"];
                    Assert.That(source, Does.Contain("GuidLookup.Members.Id.ConvertToStoredType(Id)"));
                    Assert.That(source, Does.Contain("GuidLookup.Members.Id.ConvertFromStoredType(value)"));
                    Assert.That(source, Does.Contain("dictionary.Add(\"Code\",  Code);").And.Contain("Code = (string)value;"));
                    Assert.That(source, Does.Not.Contain("NotSupportedMapping"));
                    string numericSource = result.EntityResult.Items(flavor)["NumericLookup"];
                    Assert.That(numericSource, Does.Contain("NumericLookup.Members.Id.ConvertToStoredType(Id)"));
                    Assert.That(numericSource, Does.Contain("NumericLookup.Members.Id.ConvertFromStoredType(value)"));
                    string urlSource = result.EntityResult.Items(flavor)["UrlLookup"];
                    Assert.That(urlSource, Does.Contain("UrlLookup.Members.Address.ConvertToStoredType(Address)"));
                    Assert.That(urlSource, Does.Contain("UrlLookup.Members.Address.ConvertFromStoredType(value)"));
                }
            }
            finally
            {
                mappings.Insert(index, mapping);
            }
        }

        [Test]
        public void GeneratedMappingsDoNotElideSameTypeConversions()
        {
            DisplayModel model = DisplayModel.Model;
            var conversions = (Dictionary<Type, StorageConversion>)typeof(Blueprint41.Persistence.PersistenceProvider)
                .GetField("storageConversions", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            conversions.Add(typeof(string), new TestStorageConversion.PrefixStringStorageConversion());
            try
            {
                GeneratorResult result = Generator.Execute<DisplayModel>(new GeneratorSettings(string.Empty));
                foreach (EntityGenerationFlavor flavor in new[] { EntityGenerationFlavor.Blocking, EntityGenerationFlavor.Async })
                {
                    string source = result.EntityResult.Items(flavor)["GuidLookup"];
                    Assert.That(source, Does.Contain("GuidLookup.Members.Code.ConvertToStoredType(Code)"));
                    Assert.That(source, Does.Contain("GuidLookup.Members.Code.ConvertFromStoredType(value)"));
                    Assert.That(source, Does.Not.Contain("dictionary.Add(\"Code\",  Code);"));
                }
            }
            finally
            {
                conversions.Remove(typeof(string));
            }
        }

        [Test]
        public void GeneratedRelationshipMappingsUsePropertyMetadata()
        {
            GeneratorResult result = Generator.Execute<MockModel>(new GeneratorSettings(string.Empty));
            foreach (EntityGenerationFlavor flavor in new[] { EntityGenerationFlavor.Blocking, EntityGenerationFlavor.Async })
            {
                string source = result.EntityResult.Items(flavor)["PERSON_LIVES_IN"];
                Assert.That(source, Does.Contain("ConvertFromStoredType(Relationship.Properties[\"StartDate\"], properties.GetValue(\"StartDate\"))"));
                Assert.That(source, Does.Contain("ConvertFromStoredType(Relationship.Properties[\"AddressLine1\"], properties.GetValue(\"AddressLine1\"))"));
            }
        }

        [Test]
        public void StaticLoadersExposeOnlyTheMatchingFlavor()
        {
            var types = new[]
            {
                (Blocking: typeof(Datastore.Manipulation.Sync.Person), Async: typeof(Datastore.Manipulation.Async.Person)),
                (Blocking: typeof(Datastore.Manipulation.Sync.Document), Async: typeof(Datastore.Manipulation.Async.Document)),
                (Blocking: typeof(Datastore.Manipulation.Sync.BaseEntity), Async: typeof(Datastore.Manipulation.Async.BaseEntity))
            };
            string[] operations = { "Load", "GetAll", "LoadWhere", "Search", "FromQuery", "LoadByUid" };
            foreach (var pair in types)
            {
                var blocking = pair.Blocking.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                var asyncMethods = pair.Async.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                foreach (string operation in operations)
                {
                    Assert.That(blocking.Any(method => method.Name == operation), Is.True, pair.Blocking.Name + "." + operation);
                    Assert.That(blocking.Any(method => method.Name == operation + "Async"), Is.False, pair.Blocking.Name + "." + operation);
                    Assert.That(asyncMethods.Any(method => method.Name == operation + "Async"), Is.True, pair.Async.Name + "." + operation);
                    Assert.That(asyncMethods.Any(method => method.Name == operation), Is.False, pair.Async.Name + "." + operation);
                }
                Assert.That(blocking.Where(method => method.Name == "LoadWhere").Any(method => method.GetParameters()[0].ParameterType == typeof(string)), Is.False);
                Assert.That(asyncMethods.Where(method => method.Name == "LoadWhereAsync").Any(method => method.GetParameters()[0].ParameterType == typeof(string)), Is.False);
                int concrete = pair.Blocking == typeof(Datastore.Manipulation.Sync.Person) ? 1 : 0;
                foreach (var expected in new[] { ("Load", 1 + concrete), ("GetAll", 3), ("LoadWhere", 2 + 2 * concrete), ("Search", 3), ("FromQuery", 1 + concrete) })
                {
                    Assert.That(blocking.Count(method => method.Name == expected.Item1), Is.EqualTo(expected.Item2), pair.Blocking.Name + "." + expected.Item1);
                    Assert.That(asyncMethods.Count(method => method.Name == expected.Item1 + "Async"), Is.EqualTo(expected.Item2), pair.Async.Name + "." + expected.Item1);
                }
                if (concrete == 0)
                {
                    Assert.That(blocking.Any(method => method.Name == "ForceDelete"), Is.True);
                    Assert.That(blocking.Any(method => method.Name == "ForceDeleteAsync"), Is.False);
                    Assert.That(asyncMethods.Any(method => method.Name == "ForceDeleteAsync"), Is.True);
                    Assert.That(asyncMethods.Any(method => method.Name == "ForceDelete"), Is.False);
                }
            }
        }

        [Test]
        public void StaticDataFromValueWorksWithoutATransactionInBothFlavors()
        {
            Assert.That(Datastore.Manipulation.Sync.StaticLookup.StaticData.Code.C001, Is.EqualTo("key\\\"1"));
            Assert.That(Datastore.Manipulation.Async.StaticLookup.StaticData.Code.C001, Is.EqualTo("key\\\"1"));
            foreach (Func<string, string> lookup in new Func<string, string>[]
            {
                Datastore.Manipulation.Sync.StaticLookup.StaticData.Code.FromValue,
                Datastore.Manipulation.Async.StaticLookup.StaticData.Code.FromValue
            })
            {
                Assert.That(lookup("C001"), Is.EqualTo("key\\\"1"));
                Assert.That(lookup("C002"), Is.EqualTo("2"));
                Assert.That(lookup("line\n\\\""), Is.EqualTo("3"));
                Assert.That(lookup("c001"), Is.Null);
                Assert.That(lookup("missing"), Is.Null);
                Assert.Throws<ArgumentNullException>(() => lookup(null!));
            }
            foreach (Func<string, string> lookup in new Func<string, string>[]
            {
                Datastore.Manipulation.Sync.StaticLookup.StaticData.Name.FromValue,
                Datastore.Manipulation.Async.StaticLookup.StaticData.Name.FromValue
            })
            {
                Assert.That(lookup("A B"), Is.EqualTo("key\\\"1"));
                Assert.That(lookup("A-B"), Is.EqualTo("2"));
            }
        }

        [Test]
        public void StaticDataLookupGeneratesNumericAndGuidKeysInBothFlavors()
        {
            GeneratorResult result = Generator.Execute<DisplayModel>(new GeneratorSettings(string.Empty));
            foreach (EntityGenerationFlavor flavor in new[] { EntityGenerationFlavor.Blocking, EntityGenerationFlavor.Async })
            {
                string numeric = result.EntityResult.Items(flavor)["NumericLookup"];
                Assert.That(numeric, Does.Contain("public static System.Int32 FromValue(string value)"));
                Assert.That(numeric, Does.Contain("return 42;"));
                Assert.That(numeric, Does.Contain("return default(System.Int32);"));
                string guid = result.EntityResult.Items(flavor)["GuidLookup"];
                Assert.That(guid, Does.Contain("public static System.Guid FromValue(string value)"));
                Assert.That(guid, Does.Contain("return new System.Guid(\"01234567-89ab-cdef-0123-456789abcdef\");"));
                Assert.That(guid, Does.Contain("return default(System.Guid);"));
                string decimalKey = result.EntityResult.Items(flavor)["DecimalLookup"];
                Assert.That(decimalKey, Does.Contain("public static System.Decimal FromValue(string value)"));
                Assert.That(decimalKey, Does.Contain("return 1.25M;"));
                Assert.That(decimalKey, Does.Contain("return default(System.Decimal);"));
            }
        }

        [Test]
        public void DisplayPropertyUsesPriorityInheritanceAndDeterministicTies()
        {
            DisplayModel model = DisplayModel.Model;
            Assert.That(model.BeforeChange, Is.EqualTo("Title"));
            Assert.That(model.AfterChange, Is.EqualTo("Code"));
            Assert.That(model.Entities["DisplayBase"].DisplayProperty?.Name, Is.EqualTo("Name"));
            Assert.That(model.Entities["DisplayChild"].DisplayProperty?.Name, Is.EqualTo("Code"));
            Assert.That(model.Entities["DisplayIndexed"].DisplayProperty?.Name, Is.EqualTo("OtherCode"));
            Assert.That(model.Entities["DisplayTie"].DisplayProperty?.Name, Is.EqualTo("ACode"));
            Assert.That(model.Entities["DisplayKeyOnly"].DisplayProperty, Is.Null);
        }

        [Test]
        public void DisplayPropertyIsCachedAfterUpgrade()
        {
            DisplayModel model = DisplayModel.Model;
            Entity entity = model.Entities["DisplayChild"];
            EntityProperty code = entity.Properties["Code"];
            FieldInfo upgraded = typeof(DatastoreModel).GetField("didUpgradeDataStore", BindingFlags.Instance | BindingFlags.NonPublic)!;
            PropertyInfo index = typeof(Property).GetProperty(nameof(Property.IndexType))!;
            try
            {
                upgraded.SetValue(model, true);
                Assert.That(entity.DisplayProperty, Is.SameAs(code));
                index.SetValue(code, IndexType.Indexed);
                Assert.That(entity.DisplayProperty, Is.SameAs(code));
                upgraded.SetValue(model, false);
                Assert.That(entity.DisplayProperty?.Name, Is.EqualTo("Title"));
            }
            finally
            {
                index.SetValue(code, IndexType.Unique);
                upgraded.SetValue(model, false);
            }
        }

        [Test]
        public void GeneratedStringsOmitDisplayPropertyWhenThereIsNoCandidate()
        {
            GeneratorResult result = Generator.Execute<DisplayModel>(new GeneratorSettings(string.Empty));
            foreach (EntityGenerationFlavor flavor in new[] { EntityGenerationFlavor.Blocking, EntityGenerationFlavor.Async })
            {
                string source = result.EntityResult.Items(flavor)["DisplayKeyOnly"];
                Assert.That(source, Does.Contain("return $\"DisplayKeyOnly {{ Uid: {((object)InnerData.Uid)?.ToString() ?? \"null\"} }}\";"));
                Assert.That(source, Does.Contain("DebuggerTypeProxy"));
                Assert.That(source, Does.Contain("ExtraData => entity.InnerData.UnidentifiedProperties"));
            }
        }

        [TestCase(PersistenceState.HasUid, "<not loaded>")]
        [TestCase(PersistenceState.DoesntExist, "<not loaded>")]
        [TestCase(PersistenceState.New, "Alice")]
        [TestCase(PersistenceState.NewAndChanged, "Alice")]
        [TestCase(PersistenceState.Loaded, "Alice")]
        [TestCase(PersistenceState.LoadedAndChanged, "Alice")]
        [TestCase(PersistenceState.Persisted, "Alice")]
        [TestCase(PersistenceState.Delete, "Alice")]
        [TestCase(PersistenceState.ForceDelete, "Alice")]
        [TestCase(PersistenceState.OutOfScope, "Alice")]
        [TestCase(PersistenceState.Deleted, "Alice")]
        [TestCase(PersistenceState.Error, "Alice")]
        public void AsyncEntityStringAndDebuggerViewUseInMemoryData(PersistenceState state, string expectedName)
        {
            AsyncPerson person = CreateAsyncPerson(state);
            Assert.That(person.ToString(), Is.EqualTo($"Person {{ Uid: 42, Name: {expectedName} }}"));
            AsyncPerson.DebuggerView view = new AsyncPerson.DebuggerView(person);
            Assert.That(view.PersistenceState, Is.EqualTo(state));
            Assert.That(view.Name, Is.EqualTo("Alice"));
            Assert.That(view.Uid, Is.EqualTo("42"));
            Assert.That(view.Restaurants.IsLoaded, Is.False);
            Assert.That(person.PersistenceState, Is.EqualTo(state));
        }

        [Test]
        public void AsyncStringDoesNotInvokeUnloadedPropertyGetter()
        {
            AsyncPerson person = CreateAsyncPerson(PersistenceState.HasUid);
            Assert.Throws<NotSupportedException>(() => _ = person.Name);
            Assert.That(person.ToString(), Is.EqualTo("Person { Uid: 42, Name: <not loaded> }"));
            Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.HasUid));
        }

        [Test]
        public void BlockingEntityStringDoesNotLoad()
        {
            BlockingPerson person = CreateUninitialized<BlockingPerson>();
            BlockingPerson.PersonData data = new BlockingPerson.PersonData { Uid = "42", Name = "Alice", PersistenceState = PersistenceState.HasUid };
            SetInnerData(person, data);
            data.Initialize(person);
            Assert.That(person.ToString(), Is.EqualTo("Person { Uid: 42, Name: <not loaded> }"));
            BlockingPerson.DebuggerView view = new BlockingPerson.DebuggerView(person);
            Assert.That(view.Name, Is.EqualTo("Alice"));
            object proxy = CreateDebuggerProxy(view.Restaurants);
            Assert.That(ReadProperty<bool>(proxy, "IsLoaded"), Is.False);
            Assert.That(ReadProperty<int>(proxy, "Count"), Is.Zero);
            Assert.That(ReadProperty<Array>(proxy, "Items"), Is.Empty);
            Assert.That(ReadSummary(view.Restaurants), Is.EqualTo("Not loaded (0 in memory)"));
            Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.HasUid));
        }

        [Test]
        public void BlockingDebuggerShowsLoadedCollectionAndLookup()
        {
            BlockingPerson person = CreateUninitialized<BlockingPerson>();
            BlockingPerson.PersonData personData = new BlockingPerson.PersonData { Uid = "p1", PersistenceState = PersistenceState.Loaded };
            SetInnerData(person, personData);
            personData.Initialize(person);
            EntityCollection<BlockingRestaurant> restaurants = new BlockingPerson.DebuggerView(person).Restaurants;
            BlockingRestaurant restaurant = CreateUninitialized<BlockingRestaurant>();
            BlockingRestaurant.RestaurantData restaurantData = new BlockingRestaurant.RestaurantData { Uid = "r1", PersistenceState = PersistenceState.Loaded };
            SetInnerData(restaurant, restaurantData);
            restaurantData.Initialize(restaurant);
            InitializeCollection(restaurants, new CollectionItem<BlockingRestaurant>(person, restaurant));
            object proxy = CreateDebuggerProxy(restaurants);
            Assert.That(ReadProperty<BlockingRestaurant[]>(proxy, "Items"), Is.EqualTo(new[] { restaurant }));
            Assert.That(ReadSummary(restaurants), Is.EqualTo("Loaded: 1 in memory"));

            EntityCollection<BlockingCity> city = new BlockingRestaurant.DebuggerView(restaurant).City;
            BlockingCity item = CreateUninitialized<BlockingCity>();
            SetInnerData(item, new BlockingCity.CityData { Uid = "c1" });
            InitializeCollection(city, new CollectionItem<BlockingCity>(restaurant, item));
            Assert.That(ReadSummary(city), Is.EqualTo("Loaded: c1"));
            Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.Loaded));
        }

        [Test]
        public void RelationshipDebuggerViewReadsUnloadedAndLoadedSnapshotsWithoutLoading()
        {
            AsyncPerson person = CreateAsyncPerson(PersistenceState.Loaded);
            AsyncPerson.DebuggerView view = new AsyncPerson.DebuggerView(person);
            EntityCollectionAsync<AsyncRestaurant> restaurants = view.Restaurants;
            object proxy = CreateDebuggerProxy(restaurants);
            Assert.That(ReadProperty<bool>(proxy, "IsLoaded"), Is.False);
            Assert.That(ReadProperty<int>(proxy, "Count"), Is.Zero);
            Assert.That(ReadProperty<Array>(proxy, "Items"), Is.Empty);
            Assert.That(ReadSummary(restaurants), Is.EqualTo("Not loaded (0 in memory)"));
            Assert.That(restaurants.IsLoaded, Is.False);

            AsyncRestaurant restaurant = CreateUninitialized<AsyncRestaurant>();
            AsyncRestaurant.RestaurantData restaurantData = new AsyncRestaurant.RestaurantData { Uid = "r1", Name = "Cafe" };
            SetInnerData(restaurant, restaurantData);
            InitializeCollection(restaurants, new CollectionItem<AsyncRestaurant>(person, restaurant));
            Assert.That(ReadProperty<bool>(proxy, "IsLoaded"), Is.True);
            Assert.That(ReadProperty<int>(proxy, "Count"), Is.EqualTo(1));
            Assert.That(ReadProperty<AsyncRestaurant[]>(proxy, "Items"), Is.EqualTo(new[] { restaurant }));
            Assert.That(ReadProperty<CollectionItem<AsyncRestaurant>[]>(proxy, "Relationships").Single().Item, Is.SameAs(restaurant));
            Assert.That(ReadSummary(restaurants), Is.EqualTo("Loaded: 1 in memory"));
            Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.Loaded));
        }

        [Test]
        public void LookupDebuggerSummaryDistinguishesUnloadedNullAndKey()
        {
            AsyncRestaurant restaurant = CreateUninitialized<AsyncRestaurant>();
            AsyncRestaurant.RestaurantData data = new AsyncRestaurant.RestaurantData { Uid = "r1", Name = "Cafe" };
            SetInnerData(restaurant, data);
            data.Initialize(restaurant);
            EntityCollectionAsync<AsyncCity> city = new AsyncRestaurant.DebuggerView(restaurant).City;
            Assert.That(ReadSummary(city), Is.EqualTo("Not loaded (0 in memory)"));
            InitializeCollection(city);
            Assert.That(ReadSummary(city), Is.EqualTo("Loaded: null"));

            AsyncRestaurant otherRestaurant = CreateUninitialized<AsyncRestaurant>();
            AsyncRestaurant.RestaurantData otherData = new AsyncRestaurant.RestaurantData { Uid = "r2" };
            SetInnerData(otherRestaurant, otherData);
            otherData.Initialize(otherRestaurant);
            EntityCollectionAsync<AsyncCity> loadedCity = new AsyncRestaurant.DebuggerView(otherRestaurant).City;
            AsyncCity item = CreateUninitialized<AsyncCity>();
            SetInnerData(item, new AsyncCity.CityData { Uid = "c1", Name = "London" });
            InitializeCollection(loadedCity, new CollectionItem<AsyncCity>(otherRestaurant, item));
            Assert.That(ReadSummary(loadedCity), Is.EqualTo("Loaded: c1"));
        }

        [Test]
        public void TimeDependentRelationshipDebuggerViewKeepsAllInMemoryIntervals()
        {
            AsyncPerson person = CreateAsyncPerson(PersistenceState.Loaded);
            EntityTimeCollectionAsync<AsyncCity> city = new AsyncPerson.DebuggerView(person).City;
            object proxy = CreateDebuggerProxy(city);
            Assert.That(ReadProperty<bool>(proxy, "IsLoaded"), Is.False);
            AsyncCity item = CreateUninitialized<AsyncCity>();
            SetInnerData(item, new AsyncCity.CityData { Uid = "c1" });
            AsyncCity other = CreateUninitialized<AsyncCity>();
            SetInnerData(other, new AsyncCity.CityData { Uid = "c2" });
            DateTime from = new DateTime(2020, 1, 1);
            DateTime to = new DateTime(2021, 1, 1);
            InitializeCollection(city, new CollectionItem<AsyncCity>(person, item, from, to), new CollectionItem<AsyncCity>(person, other, to, null));
            Assert.That(ReadProperty<AsyncCity[]>(proxy, "Items"), Is.EqualTo(new[] { item, other }));
            CollectionItem<AsyncCity> relationship = ReadProperty<CollectionItem<AsyncCity>[]>(proxy, "Relationships").First();
            Assert.That(relationship.StartDate, Is.EqualTo(from));
            Assert.That(relationship.EndDate, Is.EqualTo(to));
            Assert.That(ReadSummary(city), Is.EqualTo("Loaded: c1, c2 (all intervals)"));
        }

        [Test]
        public void UnidentifiedPropertiesDebuggerViewDoesNotInvokeLazyGet()
        {
            AsyncPerson person = CreateAsyncPerson(PersistenceState.HasUid);
            UnidentifiedPropertyCollection values = (UnidentifiedPropertyCollection)Activator.CreateInstance(
                typeof(UnidentifiedPropertyCollection), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { person }, null)!;
            typeof(UnidentifiedPropertyCollection).GetMethod("AddInternal", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(values, new object?[] { "extra", 17 });
            Assert.Throws<NotSupportedException>(() => _ = values.Count);
            object proxy = CreateDebuggerProxy(values);
            Assert.That(ReadProperty<int>(proxy, "Count"), Is.EqualTo(1));
            KeyValuePair<string, object?> entry = ReadProperty<KeyValuePair<string, object?>[]>(proxy, "Items").Single();
            Assert.That(entry.Key, Is.EqualTo("extra"));
            Assert.That(entry.Value, Is.EqualTo(17));
            Assert.That(person.PersistenceState, Is.EqualTo(PersistenceState.HasUid));
        }

        private static AsyncPerson CreateAsyncPerson(PersistenceState state)
        {
            AsyncPerson person = CreateUninitialized<AsyncPerson>();
            AsyncPerson.PersonData data = new AsyncPerson.PersonData { Uid = "42", Name = "Alice", PersistenceState = state };
            SetInnerData(person, data);
            data.Initialize(person);
            return person;
        }

        private static T CreateUninitialized<T>() where T : class => (T)FormatterServices.GetUninitializedObject(typeof(T));

        private static void SetInnerData<TWrapper, TData, TKey>(OGM<TWrapper, TData, TKey> entity, TData data)
            where TWrapper : OGM<TWrapper, TData, TKey>, new()
            where TData : Data<TData, TKey>, new()
        {
            typeof(OGM<TWrapper, TData, TKey>).GetField("innerData", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(entity, data);
        }

        private static object CreateDebuggerProxy(object collection)
        {
            DebuggerTypeProxyAttribute attribute = collection.GetType().GetCustomAttribute<DebuggerTypeProxyAttribute>()!;
            Type proxy = Type.GetType(attribute.ProxyTypeName!)!;
            if (proxy.ContainsGenericParameters)
                proxy = proxy.MakeGenericType(collection.GetType().GetGenericArguments());
            return Activator.CreateInstance(proxy, collection)!;
        }

        private static T ReadProperty<T>(object instance, string name) => (T)instance.GetType().GetProperty(name)!.GetValue(instance)!;

        private static string ReadSummary(object collection) => (string)collection.GetType().BaseType!.GetProperty("DebuggerSummary", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(collection)!;

        private static void InitializeCollection<TEntity>(EntityCollectionAsyncBase<TEntity> collection, params CollectionItem<TEntity>[] items) where TEntity : class, OGM
        {
            MethodInfo method = typeof(EntityCollectionAsyncBase<TEntity>).GetMethod("InitialLoad", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(IEnumerable<CollectionItem>) }, null)!;
            method.Invoke(collection, new object[] { items.Cast<CollectionItem>() });
        }

        private static void InitializeCollection<TEntity>(EntityCollectionBase<TEntity> collection, params CollectionItem<TEntity>[] items) where TEntity : class, OGM
        {
            MethodInfo method = typeof(EntityCollectionBase<TEntity>).GetMethod("InitialLoad", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(IEnumerable<CollectionItem>) }, null)!;
            method.Invoke(collection, new object[] { items.Cast<CollectionItem>() });
        }
    }
}
