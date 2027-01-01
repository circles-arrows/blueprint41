using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.DatastoreTemplates;
using Blueprint41.Persistence;
using Blueprint41.Refactoring;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for what a storage conversion may store:
    /// - A type the database stores as itself (from its supported type mappings), or a <c>List</c> of such a type, stored as a native list.
    ///   Nullable storage types, arrays, nested lists and lists of other types are rejected when the conversion is registered.
    /// - byte[] only on databases that store byte arrays: Neo4j yes, Memgraph no.
    /// - A conversion that stores a <c>List</c> makes the property List and one that stores byte[] makes it Blob, whatever IsImmutable and IsDeterministic say.
    /// - A List or Dictionary without a conversion of its own stores its items one by one, so the item type's conversion must store a single value.
    ///   Blueprint41 doesn't fix this for the developer: they register a conversion for the collection type itself, storing a native list or a string.
    /// - byte[] and the types stored as it (CompressedString) are no built-in List items, Dictionary keys or Dictionary values.
    /// - A Dictionary key whose type has a registered conversion needs a Scalar conversion (immutable and deterministic); List items and Dictionary values don't.
    /// - Only Scalar properties can have an index or a unique constraint or be a key.
    /// - Generated queries use a list result type for a property stored as a native list, and MiscResult for a List stored as a single value.
    /// - A property stored as a native list through a conversion is written as a list, can be queried as a list and reads back, also after a migration.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestNativeStorageConversions : TestBase
    {
        private sealed class StoresAsStorageConversion<TStorage> : StorageConversion<Uri, TStorage>
        {
            public override string ReplayIdentity => "test:stores-as-" + typeof(TStorage);
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override TStorage ToStorage(Uri value) => throw new NotSupportedException();
            public override Uri FromStorage(TStorage value) => throw new NotSupportedException();
        }

        private sealed class StackToListStorageConversion : StorageConversion<Stack<string>, List<string>>
        {
            public override string ReplayIdentity => "test:native-stack-list";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override List<string> ToStorage(Stack<string> value) => value.Reverse().ToList();
            public override Stack<string> FromStorage(List<string> value) => new Stack<string>(value);
        }

        private sealed class StackToLinesStorageConversion : StorageConversion<Stack<string>, string>
        {
            public override string ReplayIdentity => "test:native-stack-lines";
            public override string ToStorage(Stack<string> value) => string.Join("\n", value.Reverse());
            public override Stack<string> FromStorage(string value) => new Stack<string>(value.Split('\n'));
        }

        private sealed class StackListToListStorageConversion : StorageConversion<List<Stack<string>>, List<string>>
        {
            public override string ReplayIdentity => "test:native-stack-list-list";
            public override List<string> ToStorage(List<Stack<string>> value) => value.Select(item => string.Join("\n", item.Reverse())).ToList();
            public override List<Stack<string>> FromStorage(List<string> value) => value.Select(item => new Stack<string>(item.Split('\n'))).ToList();
        }

        private sealed class StackListToStringStorageConversion : StorageConversion<List<Stack<string>>, string>
        {
            public override string ReplayIdentity => "test:native-stack-list-string";
            public override string ToStorage(List<Stack<string>> value) => string.Join(";", value.Select(item => string.Join("\n", item.Reverse())));
            public override List<Stack<string>> FromStorage(string value) => value.Split(';').Select(item => new Stack<string>(item.Split('\n'))).ToList();
        }

        private sealed class UriToBytesStorageConversion : StorageConversion<Uri, byte[]>
        {
            public override string ReplayIdentity => "test:native-uri-bytes";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override byte[] ToStorage(Uri value) => Encoding.UTF8.GetBytes(value.ToString());
            public override Uri FromStorage(byte[] value) => new Uri(Encoding.UTF8.GetString(value));
        }

        private sealed class ScalarUriStorageConversion : StorageConversion<Uri, string>
        {
            public override string ReplayIdentity => "test:native-scalar-uri";
            public override bool IsImmutable => true;
            public override bool IsDeterministic => true;
            public override string ToStorage(Uri value) => value.ToString();
            public override Uri FromStorage(string value) => new Uri(value);
        }

        private class NativeListModel : DatastoreModelEx<NativeListModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("NativeList")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Stack", typeof(Stack<string>)).WithStorageConversion(new StackToLinesStorageConversion())
                    .AddProperty("Other", typeof(Stack<string>)).WithStorageConversion(new StackToListStorageConversion());
                Entities["NativeList"].Refactor.CreateNode(new { Uid = "static", Stack = new Stack<string>(new[] { "x", "y" }), Other = new Stack<string>(new[] { "p", "q" }) });
                if (TransactionBase.Current is not null)
                    Transaction.Run("CREATE (:NativeList {Uid: '1', Stack: 'a\nb'}), (:NativeList {Uid: '2'})").Consume();
            }

            [Version(0, 0, 1)]
            public void StoreAsList() => Entities["NativeList"].Properties["Stack"].Refactor.RegisterStorageConversion(new StackToListStorageConversion());
        }

#if NEO4J
        private class BytesModel : DatastoreModelEx<BytesModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("NativeBytes")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Address", typeof(Uri)).WithStorageConversion(new UriToBytesStorageConversion());
                Entities["NativeBytes"].Refactor.CreateNode(new { Uid = "static", Address = new Uri("https://example.com/bytes") });
            }
        }
#endif

        private static void ExecuteModel(Action<DatastoreModel> script)
        {
            _ = MockModel.Model;
            ((IDatastoreUnitTesting)new MockModel()).Execute(false, script.Method);
        }

        private static Exception ExecuteFailingModel(Action<DatastoreModel> script) => Assert.Catch(() => ExecuteModel(script))!;

        [Test]
        public void ListsOfNativeTypesCanBeStored() => ExecuteModel(ListsOfNativeTypesCanBeStoredScript);

        private static void ListsOfNativeTypesCanBeStoredScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("NativeListStorage")
                .AddProperty("Strings", typeof(Uri)).WithStorageConversion(new StoresAsStorageConversion<List<string>>())
                .AddProperty("Longs", typeof(Uri)).WithStorageConversion(new StoresAsStorageConversion<List<long>>())
                .AddProperty("Doubles", typeof(Uri)).WithStorageConversion(new StoresAsStorageConversion<List<double>>())
                .AddProperty("Bools", typeof(Uri)).WithStorageConversion(new StoresAsStorageConversion<List<bool>>());

            foreach (string name in new[] { "Strings", "Longs", "Doubles", "Bools" })
                Assert.That(entity.Properties[name].ValueKind, Is.EqualTo(PropertyValueKind.List), $"{name}: a conversion that stores a List is List, even when it is immutable and deterministic.");
            Assert.That(entity.Properties["Strings"].GetStoredType(), Is.EqualTo(typeof(List<string>)));
        }

        [TestCase(typeof(List<int>))]
        [TestCase(typeof(List<long?>))]
        [TestCase(typeof(List<List<string>>))]
        [TestCase(typeof(List<byte[]>))]
        [TestCase(typeof(List<Uri>))]
        [TestCase(typeof(string[]))]
        [TestCase(typeof(long?))]
        [TestCase(typeof(int))]
        [TestCase(typeof(DateTime))]
        [TestCase(typeof(Uri))]
        public void StorageTypesTheDatabaseDoesNotStoreAsThemselvesAreRejected(Type storageType)
        {
            rejectedStorageType = storageType;
            ExecuteModel(StorageTypesTheDatabaseDoesNotStoreAsThemselvesAreRejectedScript);
        }

        private static Type rejectedStorageType = typeof(object);

        private static void StorageTypesTheDatabaseDoesNotStoreAsThemselvesAreRejectedScript(DatastoreModel model)
        {
            var conversion = (StorageConversion)Activator.CreateInstance(typeof(StoresAsStorageConversion<>).MakeGenericType(rejectedStorageType))!;
            NotSupportedException failure = Assert.Throws<NotSupportedException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(conversion))!;
            Assert.That(failure.Message, Does.Contain("is not stored natively"));

            Entity entity = model.Entities.New("RejectedStorage").AddProperty("Address", typeof(Uri), IndexType.None);
            Assert.Throws<NotSupportedException>(() => entity.Properties["Address"].Refactor.RegisterStorageConversion(conversion));
            entity.Properties["Address"].Refactor.RegisterStorageConversion(new ScalarUriStorageConversion());
        }

        [Test]
        public void ByteArraysCanOnlyBeStoredByDatabasesThatSupportThem() => ExecuteModel(ByteArraysCanOnlyBeStoredByDatabasesThatSupportThemScript);

        private static void ByteArraysCanOnlyBeStoredByDatabasesThatSupportThemScript(DatastoreModel model)
        {
            if (model.PersistenceProvider.IsMemgraph)
            {
                NotSupportedException failure = Assert.Throws<NotSupportedException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(new UriToBytesStorageConversion()))!;
                Assert.That(failure.Message, Does.Contain("System.Byte[]").And.Contain("Memgraph"));
                Assert.That(model.PersistenceProvider.SupportedTypeMappings.Any(item => item.ReturnType == typeof(byte[])), Is.False);
                return;
            }

            Entity entity = model.Entities.New("NativeByteStorage").AddProperty("Address", typeof(Uri)).WithStorageConversion(new UriToBytesStorageConversion());
            Property address = entity.Properties["Address"];
            Assert.That(address.ValueKind, Is.EqualTo(PropertyValueKind.Blob), "A conversion that stores byte[] is Blob, even when it is immutable and deterministic.");
            Assert.That(address.GetStoredType(), Is.EqualTo(typeof(byte[])));
        }

        [Test]
        public void ListOfATypeStoredAsAListNeedsAConversionOfItsOwn() =>
            Assert.That(ExecuteFailingModel(ListOfATypeStoredAsAListNeedsAConversionOfItsOwnScript).ToString(), Does.Contain("Register a storage conversion for 'System.Collections.Generic.List`1[System.Collections.Generic.Stack`1[System.String]]'"));

        private static void ListOfATypeStoredAsAListNeedsAConversionOfItsOwnScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new StackToListStorageConversion());
            model.Entities.New("NestedListStorage").AddProperty("History", typeof(List<Stack<string>>));
        }

        [Test]
        public void DictionaryOfATypeStoredAsAListNeedsAConversionOfItsOwn() =>
            Assert.That(ExecuteFailingModel(DictionaryOfATypeStoredAsAListNeedsAConversionOfItsOwnScript).ToString(), Does.Contain("Register a storage conversion for 'System.Collections.Generic.Dictionary`2[System.String,System.Collections.Generic.Stack`1[System.String]]'"));

        private static void DictionaryOfATypeStoredAsAListNeedsAConversionOfItsOwnScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new StackToListStorageConversion());
            model.Entities.New("NestedDictionaryStorage").AddProperty("History", typeof(Dictionary<string, Stack<string>>));
        }

        [Test]
        public void ItemConversionThatStoresAListIsRejectedWhenAListAlreadyUsesIt() => ExecuteModel(ItemConversionThatStoresAListIsRejectedWhenAListAlreadyUsesItScript);

        private static void ItemConversionThatStoresAListIsRejectedWhenAListAlreadyUsesItScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new StackToLinesStorageConversion());
            Property history = (EntityProperty)model.Entities.New("ItemStorage").AddProperty("History", typeof(List<Stack<string>>));
            Assert.That(history.ConvertToStoredType(new List<Stack<string>> { new Stack<string>(new[] { "a", "b" }) }), Is.EqualTo(new object[] { "a\nb" }));

            NotSupportedException failure = Assert.Throws<NotSupportedException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(new StackToListStorageConversion()))!;
            Assert.That(failure.Message, Does.Contain("Register a storage conversion for"));
            Assert.That(history.ConvertToStoredType(new List<Stack<string>> { new Stack<string>(new[] { "a", "b" }) }), Is.EqualTo(new object[] { "a\nb" }), "The rejected conversion is not installed.");
        }

        [Test]
        public void ListOfATypeStoredAsAListCanHaveAConversionOfItsOwn() => ExecuteModel(ListOfATypeStoredAsAListCanHaveAConversionOfItsOwnScript);

        private static void ListOfATypeStoredAsAListCanHaveAConversionOfItsOwnScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new StackListToStringStorageConversion());
            Entity entity = model.Entities.New("OwnCollectionStorage")
                .AddProperty("AsList", typeof(List<Stack<string>>)).WithStorageConversion(new StackListToListStorageConversion())
                .AddProperty("AsText", typeof(List<Stack<string>>));
            ((IRefactorGlobal)model).RegisterStorageConversion(new StackToListStorageConversion());

            var value = new List<Stack<string>> { new Stack<string>(new[] { "a", "b" }), new Stack<string>(new[] { "c" }) };
            Property asList = entity.Properties["AsList"];
            Property asText = entity.Properties["AsText"];
            Assert.That(asList.GetStoredType(), Is.EqualTo(typeof(List<string>)));
            Assert.That(asList.ValueKind, Is.EqualTo(PropertyValueKind.List));
            Assert.That(asList.ConvertToStoredType(value), Is.EqualTo(new[] { "a\nb", "c" }));
            Assert.That(asText.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(asText.ValueKind, Is.EqualTo(PropertyValueKind.Blob));
            Assert.That(asText.ConvertToStoredType(value), Is.EqualTo("a\nb;c"));
        }

        [Test]
        public void IndexedListIsRejected() =>
            Assert.That(ExecuteFailingModel(IndexedListIsRejectedScript).ToString(), Does.Contain("Property 'IndexedList.Tags' is stored as List, so it can't be indexed"));

        private static void IndexedListIsRejectedScript(DatastoreModel model) =>
            model.Entities.New("IndexedList").AddProperty("Tags", typeof(List<string>), IndexType.Indexed);

        [Test]
        public void UniqueDictionaryIsRejected() =>
            Assert.That(ExecuteFailingModel(UniqueDictionaryIsRejectedScript).ToString(), Does.Contain("Property 'UniqueDictionary.Settings' is stored as Blob, so it can't be unique"));

        private static void UniqueDictionaryIsRejectedScript(DatastoreModel model) =>
            model.Entities.New("UniqueDictionary").AddProperty("Settings", typeof(Dictionary<string, string>), IndexType.Unique);

        [Test]
        public void IndexOnAPropertyWhoseConversionIsNotScalarIsRejectedInAnyOrder() =>
            Assert.That(ExecuteFailingModel(IndexOnAPropertyWhoseConversionIsNotScalarIsRejectedInAnyOrderScript).ToString(), Does.Contain("Property 'IndexedBlob.Address' is stored as Blob, so it can't be unique"));

        private static void IndexOnAPropertyWhoseConversionIsNotScalarIsRejectedInAnyOrderScript(DatastoreModel model) =>
            model.Entities.New("IndexedBlob").AddProperty("Address", typeof(Uri), IndexType.Unique).WithStorageConversion(new TestStorageConversion.UriToStringStorageConversion());

        [Test]
        public void IndexOnAPropertyStoredAsAListThroughAConversionIsRejected() =>
            Assert.That(ExecuteFailingModel(IndexOnAPropertyStoredAsAListThroughAConversionIsRejectedScript).ToString(), Does.Contain("Property 'IndexedStack.Items' is stored as List, so it can't be indexed"));

        private static void IndexOnAPropertyStoredAsAListThroughAConversionIsRejectedScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("IndexedStack").AddProperty("Items", typeof(Stack<string>)).WithStorageConversion(new StackToListStorageConversion());
            entity.Properties["Items"].Refactor.SetIndexType(IndexType.Indexed);
        }

        [Test]
        public void ScalarConversionCanBeUniqueAndAKey() => ExecuteModel(ScalarConversionCanBeUniqueAndAKeyScript);

        private static void ScalarConversionCanBeUniqueAndAKeyScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("ScalarKey")
                .AddProperty("Address", typeof(Uri), IndexType.Unique).WithStorageConversion(new ScalarUriStorageConversion()).SetKey();
            Assert.That(entity.Key?.Name, Is.EqualTo("Address"));
        }

        [Test]
        public void ByteArraysAreNotCollectionItems() => ExecuteModel(ByteArraysAreNotCollectionItemsScript);

        private static void ByteArraysAreNotCollectionItemsScript(DatastoreModel model)
        {
            PersistenceProvider provider = model.PersistenceProvider;
            Type[] unsupported = { typeof(List<byte[]>), typeof(List<CompressedString>), typeof(Dictionary<string, byte[]>), typeof(Dictionary<string, CompressedString>), typeof(Dictionary<CompressedString, string>) };
            foreach (Type type in unsupported)
            {
                Assert.That(provider.SupportedTypeMappings.Any(item => item.ReturnType == type), Is.False, $"{type} has no built-in mapping.");
                Assert.That(provider.GetStoredType(type), Is.Null, $"{type} can't be stored without a conversion of its own.");
            }

            Assert.That(provider.GetStoredType(typeof(List<long?>)), Is.EqualTo(typeof(List<object>)));
            Assert.That(provider.GetStoredType(typeof(Dictionary<string, long?>)), Is.EqualTo(typeof(string)));
            if (provider.IsNeo4j)
            {
                Assert.That(provider.GetStoredType(typeof(byte[])), Is.EqualTo(typeof(byte[])));
                Assert.That(provider.GetStoredType(typeof(CompressedString)), Is.EqualTo(typeof(byte[])));
            }
        }

        [Test]
        public void DictionaryKeyNeedsAScalarConversion() =>
            Assert.That(ExecuteFailingModel(DictionaryKeyNeedsAScalarConversionScript).ToString(), Does.Contain("uses 'System.Uri' as its key").And.Contain("isn't Scalar"));

        private static void DictionaryKeyNeedsAScalarConversionScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new TestStorageConversion.UriToStringStorageConversion());
            model.Entities.New("BlobKey").AddProperty("Counts", typeof(Dictionary<Uri, long>));
        }

        [Test]
        public void ListItemsAndDictionaryValuesDoNotNeedAScalarConversion() => ExecuteModel(ListItemsAndDictionaryValuesDoNotNeedAScalarConversionScript);

        private static void ListItemsAndDictionaryValuesDoNotNeedAScalarConversionScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new TestStorageConversion.UriToStringStorageConversion());
            Entity entity = model.Entities.New("BlobItems")
                .AddProperty("Links", typeof(List<Uri>))
                .AddProperty("Named", typeof(Dictionary<string, Uri>));

            var uri = new Uri("https://example.test/path");
            Property links = entity.Properties["Links"];
            Property named = entity.Properties["Named"];
            Assert.That(links.GetStoredType(), Is.EqualTo(typeof(List<object>)));
            Assert.That(links.ConvertToStoredType(new List<Uri> { uri }), Is.EqualTo(new object[] { "https://example.test/path" }));
            Assert.That(named.GetStoredType(), Is.EqualTo(typeof(string)));
            var dictionary = new Dictionary<string, Uri> { ["home"] = uri };
            Assert.That(named.ConvertFromStoredType(named.ConvertToStoredType(dictionary)), Is.EquivalentTo(dictionary));
        }

        [Test]
        public void ScalarConversionCanBeADictionaryKey() => ExecuteModel(ScalarConversionCanBeADictionaryKeyScript);

        private static void ScalarConversionCanBeADictionaryKeyScript(DatastoreModel model)
        {
            ((IRefactorGlobal)model).RegisterStorageConversion(new ScalarUriStorageConversion());
            Property counts = (EntityProperty)model.Entities.New("ScalarDictionaryKey").AddProperty("Counts", typeof(Dictionary<Uri, long>));
            var dictionary = new Dictionary<Uri, long> { [new Uri("https://example.test/path")] = 3 };
            Assert.That(counts.GetStoredType(), Is.EqualTo(typeof(string)));
            Assert.That(counts.ConvertFromStoredType(counts.ConvertToStoredType(dictionary)), Is.EquivalentTo(dictionary));

            NotSupportedException failure = Assert.Throws<NotSupportedException>(() => ((IRefactorGlobal)model).RegisterStorageConversion(new TestStorageConversion.UriToStringStorageConversion()))!;
            Assert.That(failure.Message, Does.Contain("isn't Scalar"));
            Assert.That(counts.ConvertFromStoredType(counts.ConvertToStoredType(dictionary)), Is.EquivalentTo(dictionary), "The rejected conversion is not installed.");
        }

        [Test]
        public void GeneratedQueriesUseAListResultForPropertiesStoredAsANativeList() => ExecuteModel(GeneratedQueriesUseAListResultForPropertiesStoredAsANativeListScript);

        private static void GeneratedQueriesUseAListResultForPropertiesStoredAsANativeListScript(DatastoreModel model)
        {
            Entity entity = model.Entities.New("QueryResultTypes")
                .AddProperty("Stack", typeof(Stack<string>)).WithStorageConversion(new StackToListStorageConversion())
                .AddProperty("Numbers", typeof(Uri)).WithStorageConversion(new StoresAsStorageConversion<List<long>>())
                .AddProperty("Tags", typeof(List<string>))
                .AddProperty("Lines", typeof(List<string>)).WithStorageConversion(new TestCollectionStorageConversion.LinesStorageConversion())
                .AddProperty("Address", typeof(Uri)).WithStorageConversion(new ScalarUriStorageConversion());

            MethodInfo getResultType = typeof(GeneratorBase).GetMethod("GetResultType", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(Property) }, null)!;
            var generator = new Domain_Data_Node();
            string ResultType(string name) => (string)getResultType.Invoke(generator, new object[] { entity.Properties[name] })!;

            Assert.That(ResultType("Stack"), Is.EqualTo("StringListResult"));
            Assert.That(ResultType("Numbers"), Is.EqualTo("ListResult"));
            Assert.That(ResultType("Tags"), Is.EqualTo("StringListResult"));
            Assert.That(ResultType("Lines"), Is.EqualTo("MiscResult"), "A List stored as a single value is not a list in the database.");
            Assert.That(ResultType("Address"), Is.EqualTo("MiscResult"));
        }

        [Test]
        public void ConversionToANativeListWritesAListAndReadsItBackAfterAMigration()
        {
            NativeListModel model = Connect<NativeListModel>().ExecuteModel(true);
            Property stack = model.Entities["NativeList"].Properties["Stack"];
            Assert.That(stack.GetStoredType(), Is.EqualTo(typeof(List<string>)));

            Dictionary<string, object?> stored = Run(model, "MATCH (n:NativeList) RETURN n.Uid AS uid, n.Stack AS stack").ToDictionary(item => item["uid"].As<string>(), item => (object?)item["stack"]);
            Assert.That(stored["1"], Is.EqualTo(new[] { "a", "b" }), "The string stored by the old conversion is migrated to a native list.");
            Assert.That(stored["static"], Is.EqualTo(new[] { "x", "y" }));
            Assert.That(stored["2"], Is.Null);

            var read = (Stack<string>)stack.ConvertFromStoredType(stored["1"])!;
            Assert.That(read.Pop(), Is.EqualTo("b"));
            Assert.That(read.Pop(), Is.EqualTo("a"));
            Assert.That(stack.ConvertFromStoredType(stored["2"]), Is.Null);

            Assert.That(Run(model, "MATCH (n:NativeList) WHERE 'b' IN n.Stack RETURN n.Uid AS uid").Select(item => item["uid"].As<string>()), Is.EqualTo(new[] { "1" }));
            Assert.That(Run(model, "MATCH (n:NativeList {Uid: 'static'}) RETURN n.Other AS other").Single()["other"], Is.EqualTo(new[] { "p", "q" }));
        }

#if NEO4J
        [Test]
        public void ConversionToByteArrayWritesBytesOnNeo4j()
        {
            BytesModel model = Connect<BytesModel>().ExecuteModel(true);
            object stored = Run(model, "MATCH (n:NativeBytes {Uid: 'static'}) RETURN n.Address AS address").Single()["address"];
            Assert.That(stored, Is.EqualTo(Encoding.UTF8.GetBytes("https://example.com/bytes")));
            Assert.That(model.Entities["NativeBytes"].Properties["Address"].ConvertFromStoredType(stored), Is.EqualTo(new Uri("https://example.com/bytes")));
        }
#endif

        private static List<Record> Run(DatastoreModel model, string cypher)
        {
            using (DriverSession session = model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);
            }))
                return session.Run(cypher).ToList();
        }
    }
}
