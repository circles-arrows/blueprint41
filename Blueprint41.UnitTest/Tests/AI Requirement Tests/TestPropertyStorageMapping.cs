using System;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    /// <summary>
    /// Requirements for adding properties:
    /// - A property whose type has no storage mapping on the database fails when its upgrade script finishes, with a message naming the property.
    /// - A property-specific storage conversion set on the property builder after AddProperty is accepted.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    internal class TestPropertyStorageMapping : TestBase
    {
        private class UnmappedModel : DatastoreModelEx<UnmappedModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("StorageMapping")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Address", typeof(Uri));
            }
        }

        private class MappedModel : DatastoreModelEx<MappedModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;
            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("StorageMapping")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique).SetKey()
                    .AddProperty("Address", typeof(Uri)).WithStorageConversion(new TestStorageConversion.UriToStringStorageConversion());
            }
        }

        [Test]
        public void PropertyWithoutStorageMappingFailsWhenTheScriptFinishes()
        {
            Exception error = Assert.Catch(() => Connect<UnmappedModel>().Execute(true))!;
            Assert.That(error.ToString(), Does.Contain("Error in script version 0.0.0"));
            Assert.That(error.ToString(), Does.Contain("Property 'StorageMapping.Address' of type 'System.Uri' has no storage mapping on this database"));
        }

        [Test]
        public void PropertySpecificStorageConversionSetAfterAddPropertyIsAccepted()
        {
            MappedModel model = Connect<MappedModel>().ExecuteModel(true);
            Assert.That(model.PersistenceProvider.GetStoredType(model.Entities["StorageMapping"].Properties["Address"]), Is.EqualTo(typeof(string)));
        }
    }
}
