using Blueprint41.Dynamic;
using Blueprint41.Refactoring;
using Blueprint41.UnitTest.DataStore;
using Blueprint41.UnitTest.Helper;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Blueprint41.Blocking;
using Blueprint41.Core;

namespace Blueprint41.UnitTest.Tests.Blocking
{
    [TestFixture]
    internal class TestDataModel : TestBase
    {
        #region DataModelWithRowVersion

        private class DataModelWithRowVersion : DatastoreModelEx<DataModelWithRowVersion>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntityWithRowVersion")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("PersonInheritedBase", Entities["BaseEntityWithRowVersion"])
                       .AddProperty("Name", typeof(string));

                Entities.New("AddressWithNoParent")
                        .AddProperty("Name", typeof(string))
                        .AddProperty("LastModifiedOn", typeof(DateTime));
            }
        }

        [Test]
        public void EnsureEntitiesHaveRowVersionPropertyOrInherited()
        {
            DatastoreModel model = Connect<DataModelWithRowVersion>().ExecuteModel(false);

            Assert.IsTrue(model.Entities["BaseEntityWithRowVersion"].Properties["LastModifiedOn"].IsRowVersion);
            Assert.IsTrue(model.Entities["PersonInheritedBase"].IsSubsclassOf(model.Entities["BaseEntityWithRowVersion"]));
            Assert.IsFalse(model.Entities["AddressWithNoParent"].Properties["LastModifiedOn"].IsRowVersion);
        }

        #endregion

        #region DataModelWithInvalidRowVersion
        private class DataModelWithInvalidRowVersion : DatastoreModelEx<DataModelWithInvalidRowVersion>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));

                Entities.New("Address")
                        .AddProperty("Name", typeof(string))
                        .AddProperty("LastModifiedOn", typeof(string))
                        .SetRowVersionField("LastModifiedOn");
            }
        }

        [Test]
        public void EnsureRowVersionPropertyIsDateTime()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithInvalidRowVersion>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("You cannot make a non-datetime field the row version."));
        }

        #endregion

        #region DataModelWithMultipleRowVersion
        private class DataModelWithMultipleRowVersion : DatastoreModelEx<DataModelWithMultipleRowVersion>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .AddProperty("ModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn")
                       .SetRowVersionField("ModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));
            }
        }

        [Test]
        public void EnsureRowVersionIsOnlyOnePerEntity()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithMultipleRowVersion>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("Multiple row version fields are not allowed."));
        }

        #endregion

        #region DataModelEntityKey
        private class DataModelKeyNotUnique : DatastoreModelEx<DataModelKeyNotUnique>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");
            }
        }

        private class DataModelKeyIsUnique : DatastoreModelEx<DataModelKeyIsUnique>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Assert.IsTrue(Entities["BaseEntity"].Properties["Uid"].IsKey);
                Assert.IsTrue(Entities["BaseEntity"].Properties["Uid"].IndexType == IndexType.Unique);
            }
        }

        private class DataModelMultipleKey : DatastoreModelEx<DataModelMultipleKey>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .AddProperty("Uid2", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .SetKey("Uid2")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");
            }
        }

        [Test]
        public void EnsureEntityKeyIsUnique()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelKeyNotUnique>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("You cannot make a non-unique field the key."));

            exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelMultipleKey>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("Multiple key not allowed."));

            Connect<DataModelKeyIsUnique>().Execute(false);
        }

        #endregion        

        #region DataModelProperties
        private class DataModelEntityWithSameProperties : DatastoreModelEx<DataModelEntityWithSameProperties>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("Person")
                       .AddProperty("Name", typeof(string))
                       .AddProperty("Name", typeof(string));
            }
        }

        private class DataModelEntityWithSamePropertiesFromBase : DatastoreModelEx<DataModelEntityWithSamePropertiesFromBase>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .AddProperty("Name", typeof(string))
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));
            }
        }

        private class DataModelEntityWithSamePropertiesFromChangedInheritance : DatastoreModelEx<DataModelEntityWithSamePropertiesFromChangedInheritance>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("BaseEntity")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .AddProperty("Name", typeof(string))
                    .Abstract(true)
                    .Virtual(true)
                    .SetKey("Uid")
                    .AddProperty("LastModifiedOn", typeof(DateTime))
                    .SetRowVersionField("LastModifiedOn");

                Entities.New("Person")
                    .AddProperty("Name", typeof(string));

                Entities.New("Continent", Entities["BaseEntity"])
                    .AddProperty("Location", typeof(string));

                Assert.AreEqual(Entities["Continent"].Inherits, Entities["BaseEntity"]);
            }

            [Version(0, 0, 1)]
            public void UpdateInheritance()
            {
                // TODO: Bug, Changing inheritance with same properties does not trigger an exception
                Entities["Person"].Refactor.ChangeInheritance(Entities["BaseEntity"]);
                Assert.AreEqual(Entities["Person"].Inherits, Entities["BaseEntity"]);
            }
        }

        [Test]
        public void EnsurePropertiesAreUnique()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelEntityWithSameProperties>().Execute(false));
            Assert.That(exception.Message, Contains.Substring("Property with the name Name already exists on Entity Person"));

            exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelEntityWithSamePropertiesFromBase>().Execute(false));
            Assert.That(exception.Message, Contains.Substring("Property with the name Name already exists on base class Entity BaseEntity"));

            exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelEntityWithSamePropertiesFromChangedInheritance>().Execute(false));
            Assert.That(exception.Message, Contains.Substring("Property with the name Name already exists on base class Entity BaseEntity"));
        }
        #endregion

        #region IRefactorEntity CreateNode

        private class DataModelWithStaticData : DatastoreModelEx<DataModelWithStaticData>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "81", Name = "MTMSAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "89", Name = "FinancialAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "90", Name = "BillingAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "91", Name = "AxaptaAccount" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "349", Name = "Aircraft" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "350", Name = "Installation" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "351", Name = "SiteTrackingObject" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "352", Name = "StaticSite" });
                Entities["AccountType"].Refactor.CreateNode(new { Uid = "353", Name = "Vessel" });

                Entities.New("ContactStatus")
                    .Summary("The ContactStatus is describing the status of a Contact")
                    .Example("Active, Inactive, Blacklisted")
                    //.HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });

                Entities.New("ReferenceType")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false)
                    .AddProperty("Fields", typeof(List<string>));

                Entities["ReferenceType"].Refactor.CreateNode(new { Uid = "1", Name = "Opportunity", Fields = new List<string>() { "Field1" } });
            }

#if NEO4J
            [Version(0, 0, 1)]
            public void CreateAccountTypeWithExplicitUpgradeKey()
            {
                DataMigration.Run(() =>
                {
                    Entities["AccountType"].Refactor.CreateNode(new { Uid = "7000001", Name = "ExplicitUpgradeKey" });
                });
            }
#endif
        }

        [Test]
        public void EnsureStaticDataAreCreated()
        {
            var model = Connect<DataModelWithStaticData>().ExecuteModel(false);

            Entity accountType = model.Entities["AccountType"];

            Assert.IsTrue(accountType.ContainsStaticData);
            Assert.IsNotNull(accountType.StaticData);
            Assert.IsTrue(accountType.StaticData.Count == 10);

            // TODO: Should it create a static data when HasStaticData == false ??
            Entity contactStatus = model.Entities["ContactStatus"];

            Assert.IsTrue(contactStatus.ContainsStaticData);
            Assert.IsNotNull(contactStatus.StaticData);
            Assert.IsTrue(contactStatus.StaticData.Count == 3);

            Entity referenceType = model.Entities["ReferenceType"];

            dynamic? node = referenceType.Refactor.MatchNode("1");
            Assert.IsInstanceOf<DynamicEntity>(node);

            DynamicEntity? nodeType = node as DynamicEntity;
            IReadOnlyDictionary<string, object?>? values = nodeType?.GetDynamicEntityValues();

            Assert.IsNotNull(values);
            Assert.AreEqual(values!["Uid"], "1");
            Assert.AreEqual(values["Name"], "Opportunity");
            Assert.IsInstanceOf<List<string>>(values["Fields"]);
        }

        [Test]
        public void ExplicitKeysAreAllowedOnlyForDynamicEntitiesInsideUpgradeScripts()
        {
            var model = Connect<DataModelWithStaticData>().ExecuteModel(false);
            Entity referenceType = model.Entities["ReferenceType"];
            DynamicEntity dynamicNode = (DynamicEntity?)referenceType.Refactor.MatchNode("1")
                ?? throw new AssertionException("Expected the static node created by the upgrade script.");

            Assert.That(dynamicNode.GetDynamicEntityValues()["Uid"], Is.EqualTo("1"));
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => dynamicNode.TrySetMember("Uid", "2"));
            Assert.That(error.Message, Is.EqualTo("A functional ID key can only be set in an upgrade script."));
        }

#if NEO4J
        [Test]
        public void ExplicitNumericKeyInUpgradeMigrationAdvancesFunctionalIdSequence()
        {
            Connect<DataModelWithStaticData>().Execute(true);

            using (Transaction.Begin<DataModelWithStaticData>())
            {
                long? sequence = System.ValueExtensions.As<long?>(Transaction.Run("CALL blueprint41.functionalid.current('Shared')").First()["Sequence"]);
                Assert.That(sequence, Is.GreaterThanOrEqualTo(7000001));
            }
        }
#endif

        private class DataModelWithStaticDataKeyDuplicate : DatastoreModelEx<DataModelWithStaticDataKeyDuplicate>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Unknown", OrderBy = "11" });
            }
        }

        [Test]
        public void EnsureStaticDataAreUnique()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithStaticDataKeyDuplicate>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("A static entity with the same key already exists."));
        }

        private class DataModelWithStaticDataWithoutKey : DatastoreModelEx<DataModelWithStaticDataWithoutKey>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
            }
        }

        [Test]
        public void EnsureStaticDataHaveKeys()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                Connect<DataModelWithStaticDataWithoutKey>().Execute(false);
            });

            Assert.That(exception.Message, Contains.Substring("No key exists for entity 'ContactStatus'"));
        }

        private class DataModelWithStaticDataMissingProperty : DatastoreModelEx<DataModelWithStaticDataMissingProperty>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Label", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
            }
        }

        [Test]
        public void EnsureStaticDataHaveCorrectProperties()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DataModelWithStaticDataMissingProperty>().Execute(false));

            Assert.That(exception.Message, Contains.Substring("The property 'Name' is not contained within entity 'ContactStatus'."));
        }

        #endregion

        #region IRefactorEntity DeleteNode

        private class DataModelStaticDataWithDeleteNode : DatastoreModelEx<DataModelStaticDataWithDeleteNode>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("ContactStatus")
                    .HasStaticData(true)
                    .AddProperty("OrderBy", typeof(string))
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Name", typeof(string), false, IndexType.Unique);

                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "1", Name = "Active", OrderBy = "1" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "2", Name = "Inactive", OrderBy = "5" });
                Entities["ContactStatus"].Refactor.CreateNode(new { Uid = "3", Name = "Blacklisted", OrderBy = "10" });
            }

            [Version(0, 0, 1)]
            public void DeleteNode1()
            {
                Entities["ContactStatus"].Refactor.DeleteNode("1");
            }
        }

        [Test]
        public void EnsureStaticDataIsDeleted()
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                DatastoreModel model = Connect<DataModelStaticDataWithDeleteNode>().ExecuteModel(true);
                dynamic? contactStatus = model.Entities["ContactStatus"].Refactor.MatchNode("1");
            });
            
            Assert.That(exception.Message, Contains.Substring("Specified argument was out of the range of valid values."));
        }

        #endregion

        #region IRefactorEntity Deprecate
        private class DataModelWithDeprecatedEntities : DatastoreModelEx<DataModelWithDeprecatedEntities>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseEntity")
                       .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                       .Abstract(true)
                       .Virtual(true)
                       .SetKey("Uid")
                       .AddProperty("LastModifiedOn", typeof(DateTime))
                       .SetRowVersionField("LastModifiedOn");

                Entities.New("Person", Entities["BaseEntity"])
                       .AddProperty("Name", typeof(string));

                Entities.New("Address")
                        .AddProperty("Name", typeof(string))
                        .AddProperty("LastModifiedOn", typeof(DateTime));
            }

            [Version(0, 0, 1)]
            public void DeprecatePerson()
            {
                Entities["Person"].Refactor.Deprecate();
            }
        }

        [Test]
        public void IRefactorEntityDeprecate()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                var model = Connect<DataModelWithDeprecatedEntities>(true).ExecuteModel(true);

                Assert.Throws<ArgumentOutOfRangeException>(() => Assert.IsNotNull(model.Entities["Person"]));
                Assert.That(output.GetOutput(), Contains.Substring("Deprecate entity from Person"));
            }
        }

        #endregion

        #region IRefactorEntity MatchNode

        [Test]
        public void EnsureMatchNodeReturnsCorrectNode()
        {
            DatastoreModel model = Connect<DataModelWithStaticData>().ExecuteModel(true);

            Entity accountType = model.Entities["AccountType"];
            dynamic? account = accountType.Refactor.MatchNode("6");

            Assert.IsInstanceOf<DynamicEntity>(account);

            DynamicEntity? nodeType = account as DynamicEntity;
            IReadOnlyDictionary<string, object?>? values = nodeType?.GetDynamicEntityValues();
            Assert.IsNotNull(values);
            Assert.AreEqual(values!["Uid"], "6");
            Assert.AreEqual(values["Name"], "Account");

            Assert.Throws<ArgumentNullException>(() => accountType.Refactor.MatchNode(null!));
            Assert.Throws<InvalidCastException>(() => accountType.Refactor.MatchNode(6));
            Assert.Throws<ArgumentOutOfRangeException>(() => accountType.Refactor.MatchNode("7"));
        }
        #endregion

        #region IRefactorEntity Rename

        private class DatastoreEntityRefactor : DatastoreModelEx<DatastoreEntityRefactor>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].Refactor.Rename("NewAccountType");

                Entities["NewAccountType"].AddProperty("Unique", typeof(string), IndexType.Unique);
                Entities["NewAccountType"].AddProperty("Indexed", typeof(string), IndexType.Indexed);

                Assert.Throws<ArgumentOutOfRangeException>(() => { Entity oldType = Entities["AccountType"]; });

                Assert.Throws<ArgumentNullException>(() => Entities["NewAccountType"].Refactor.Rename(""));
                Assert.Throws<ArgumentNullException>(() => Entities["NewAccountType"].Refactor.Rename(null!));
            }
        }

        [Test]
        public void IRefactorEntityRename()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntityRefactor>(true).Execute(true);
            }
        }
        #endregion

        #region IRefactorEntity ApplyConstraints

        private class DatastoreEntityRefactorConstraints : DatastoreModelEx<DatastoreEntityRefactorConstraints>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].AddProperty("Unique", typeof(string), IndexType.Unique);
                Entities["AccountType"].AddProperty("Indexed", typeof(string), IndexType.Indexed);
            }

            public void RunMigrationForTest(bool fail)
            {
                Transaction.Run("CREATE (n:MigrationTransactionTest {name: 'script'}) RETURN n").ToList();
                Assert.Throws<InvalidOperationException>(() => DataMigration.Run(() => throw new InvalidOperationException("migration failure")));
                DataMigration.Run(() =>
                {
                    Assert.Throws<InvalidOperationException>(() => DataMigration.Run(() => { }));
                    long count = DataMigration.ExecuteCypher("MATCH (n:MigrationTransactionTest {name: 'script'}) RETURN count(n) AS count").First()["count"].As<long>();
                    Assert.That(count, Is.EqualTo(1));
                    DataMigration.ExecuteCypher("CREATE (n:MigrationTransactionTest {name: 'first'}) RETURN n").ToList();
                    Entities["AccountType"].Refactor.CreateNode(new { Uid = "7654321", Name = "MigrationTransactionTest" });
                });
                DataMigration.Run(() =>
                {
                    long count = DataMigration.ExecuteCypher("MATCH (n:MigrationTransactionTest {name: 'first'}) RETURN count(n) AS count").First()["count"].As<long>();
                    Assert.That(count, Is.EqualTo(1));
                    DataMigration.ExecuteCypher("CREATE (n:MigrationTransactionTest {name: 'second'}) RETURN n").ToList();
                });

                if (fail)
                    throw new InvalidOperationException("script failure after migration");
            }
        }

        public static void FailingMigrationScript(DatastoreModel model)
            => ((DatastoreEntityRefactorConstraints)model).RunMigrationForTest(true);

        public static void SuccessfulMigrationScript(DatastoreModel model)
            => ((DatastoreEntityRefactorConstraints)model).RunMigrationForTest(false);

        [Test]
        public void DataMigrationsCommitAndRollBackWithScriptVersion()
        {
            Connect<DatastoreEntityRefactorConstraints>().Execute(true);

            var failingModel = Connect<DatastoreEntityRefactorConstraints>(teardown: false);
            var failure = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failingModel).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailingMigrationScript))));
            Assert.That(failure!.ToString(), Contains.Substring("script failure after migration"));

            using (Transaction.Begin<MockModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:MigrationTransactionTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
                Assert.That(Transaction.Run("MATCH (n:AccountType {Uid: '7654321'}) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(0));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
            }

            using (Session.Begin<MockModel>())
            {
                Assert.That(Session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) RETURN n.owner AS owner").First()["owner"].As<string>(), Is.Not.Empty);
                Session.Run("MATCH (n:BP41DbUpgradeLock {key: 'upgrade'}) SET n.owner = null, n.expiresAt = null").Consume();
            }

            var retryModel = Connect<DatastoreEntityRefactorConstraints>(teardown: false);
            ((IDatastoreUnitTesting)retryModel).Execute(true, typeof(TestDataModel).GetMethod(nameof(SuccessfulMigrationScript)));

            using (Transaction.Begin<MockModel>())
            {
                Assert.That(Transaction.Run("MATCH (n:MigrationTransactionTest) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(3));
                Assert.That(Transaction.Run("MATCH (n:AccountType {Uid: '7654321'}) RETURN count(n) AS count").First()["count"].As<long>(), Is.EqualTo(1));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(2));
            }
        }

        private sealed class LivePrefixStringStorageConversion : StorageConversion<string, string>
        {
            public override string ToStorage(string value) => "stored:" + value;
            public override string FromStorage(string value)
            {
                if (!value.StartsWith("stored:", StringComparison.Ordinal))
                    throw new FormatException("The stored value does not have the expected prefix.");
                return value.Substring("stored:".Length);
            }
        }

        private sealed class LiveReplacementPrefixStorageConversion : StorageConversion<string, string>
        {
            public string? FailOnValue { get; set; }
            public override string ToStorage(string value)
            {
                if (value == FailOnValue)
                    throw new FormatException("Deliberate conversion failure");
                return "replacement:" + value;
            }
            public override string FromStorage(string value)
            {
                if (!value.StartsWith("replacement:", StringComparison.Ordinal))
                    throw new FormatException("The stored value does not have the replacement prefix.");
                return value.Substring("replacement:".Length);
            }
        }

        private class LiveStorageMigrationModel : DatastoreModelEx<LiveStorageMigrationModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("LiveStorageMigration")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Secret", typeof(string));
                Entities["LiveStorageMigration"].Refactor.CreateNode(new { Uid = "live", Secret = "value" });
            }

            [Version(0, 0, 1)]
            public void AddStoragePolicy()
            {
                DataMigration.Run(() => DataMigration.ExecuteCypher("CREATE (:LiveStorageMigration {Uid: 'current', Secret: 'value'})").Consume());
                Entities["LiveStorageMigration"].Properties["Secret"]
                    .Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
            }
        }

        private class LiveStorageReplacementModel : DatastoreModelEx<LiveStorageReplacementModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Entities.New("LiveStorageReplacement")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Secret", typeof(string), storageConversion: new LivePrefixStringStorageConversion())
                    .AddProperty("Removed", typeof(string), storageConversion: new LivePrefixStringStorageConversion());
                Entities["LiveStorageReplacement"].Refactor.CreateNode(new
                {
                    Uid = "replacement",
                    Secret = "value",
                    Removed = "value"
                });
            }

            [Version(0, 0, 1)]
            public void ReplaceAndRemoveStoragePolicies()
            {
                Entities["LiveStorageReplacement"].Properties["Secret"]
                    .Refactor.RegisterStorageConversion(new LiveReplacementPrefixStorageConversion());
                Entities["LiveStorageReplacement"].Properties["Removed"]
                    .Refactor.RemoveStorageConversion();
            }
        }

        private sealed class LiveGuidStorageConversion : StorageConversion<Guid, string>
        {
            public override string ToStorage(Guid value) => "guid:" + value.ToString("B");
            public override Guid FromStorage(string value) => Guid.Parse(value.Substring("guid:".Length));
        }

        private class LiveCollectionAndRelationshipMigrationModel : DatastoreModelEx<LiveCollectionAndRelationshipMigrationModel>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers() { }

            [Version(0, 0, 0)]
            public void CreateModel()
            {
                Refactor.RegisterStorageConversion(new Blueprint41.TypeConversion.GuidToStringStorageConversion());
                Entities.New("LiveMigrationSource")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid")
                    .AddProperty("Text", typeof(string))
                    .AddProperty("Guids", typeof(List<Guid>))
                    .AddProperty("GuidMap", typeof(Dictionary<string, Guid?>));
                Entities.New("LiveMigrationTarget")
                    .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                    .SetKey("Uid");
                Relations.New(Entities["LiveMigrationSource"], Entities["LiveMigrationTarget"], "LIVE_MIGRATION", "LIVE_MIGRATION")
                    .SetOutProperty("Sources", PropertyType.Collection)
                    .AddProperty("Guid", typeof(Guid))
                    .AddProperty("Guids", typeof(List<Guid>));

                Guid value = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");
                for (int index = 0; index < 205; index++)
                {
                    Entities["LiveMigrationSource"].Refactor.CreateNode(new
                    {
                        Uid = "source-" + index,
                        Text = index == 0 ? "plain" : index == 100 ? "stored:plain" : "text-" + index,
                        Guids = new List<Guid> { value },
                        GuidMap = new Dictionary<string, Guid?> { ["value"] = value, ["missing"] = null }
                    });
                }
                DataMigration.Run(() => DataMigration.ExecuteCypher(
                    "CREATE (source:LiveMigrationSource {Uid: 'relation-source'}), (target:LiveMigrationTarget {Uid: 'relation-target'}), (source)-[rel:LIVE_MIGRATION {Guid: '{c5d601e0-8312-4aa3-9c44-c804720a950b}', Guids: ['{c5d601e0-8312-4aa3-9c44-c804720a950b}']}]->(target) RETURN id(rel) AS Id").First());
            }

            [Version(0, 0, 1)]
            public void RegisterStorageConversions()
            {
                Entities["LiveMigrationSource"].Properties["Text"]
                    .Refactor.RegisterStorageConversion(new LivePrefixStringStorageConversion());
                Refactor.RegisterStorageConversion(new LiveGuidStorageConversion());
            }
        }

        [Test]
        public void LivePropertyStorageConversionMigratesExistingNodeData()
        {
            LiveStorageMigrationModel model = Connect<LiveStorageMigrationModel>(true).ExecuteModel(true);

            using (Transaction.Begin<LiveStorageMigrationModel>())
            {
                var record = Transaction.Run("MATCH (n:LiveStorageMigration {Uid: 'live'}) RETURN n.Secret AS secret").First();
                Assert.That(record["secret"].As<string>(), Is.EqualTo("stored:value"));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(model.Entities["LiveStorageMigration"].Properties["Secret"], "stored:value"), Is.EqualTo("value"));
                var current = Transaction.Run("MATCH (n:LiveStorageMigration {Uid: 'current'}) RETURN n.Secret AS secret").First();
                Assert.That(current["secret"].As<string>(), Is.EqualTo("stored:value"));
                Transaction.Commit();
            }
        }

        public static void FailAfterStorageMigration(DatastoreModel model)
        {
            model.Entities["LiveStorageMigration"].Properties["Secret"].Refactor.RegisterStorageConversion(new LiveReplacementPrefixStorageConversion());
            throw new InvalidOperationException("Failure after conversion");
        }

        [Test]
        public void FailedStorageMigrationRollsBackConvertedValuesAndVersion()
        {
            Connect<LiveStorageMigrationModel>().Execute(true);
            var failing = Connect<LiveStorageMigrationModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failing).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailAfterStorageMigration))));
            Assert.That(error!.ToString(), Does.Contain("Failure after conversion"));

            using (Transaction.Begin<LiveStorageMigrationModel>())
            {
                var values = Transaction.Run("MATCH (n:LiveStorageMigration) RETURN n.Secret AS secret").ToList();
                Assert.That(values.Select(item => item["secret"].As<string>()), Is.EqualTo(new[] { "stored:value", "stored:value" }));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }
        }

        public static void FailAfterRenamingProperty(DatastoreModel model)
        {
            Transaction.Run("CREATE (:LiveStorageMigration {Uid: 'uncommitted', Secret: 'stored:current'})").Consume();
            model.Entities["LiveStorageMigration"].Properties["Secret"].Refactor.Rename("RenamedSecret");
            var current = Transaction.Run("MATCH (n:LiveStorageMigration {Uid: 'uncommitted'}) RETURN n.Secret AS old, n.RenamedSecret AS renamed").First();
            Assert.That(current["old"], Is.Null);
            Assert.That(current["renamed"].As<string>(), Is.EqualTo("stored:current"));
            throw new InvalidOperationException("Failure after rename");
        }

        [Test]
        public void FailedRefactorRollsBackRenamedValuesAndVersion()
        {
            Connect<LiveStorageMigrationModel>().Execute(true);
            var failing = Connect<LiveStorageMigrationModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failing).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailAfterRenamingProperty))));
            Assert.That(error!.ToString(), Does.Contain("Failure after rename"));

            using (Transaction.Begin<LiveStorageMigrationModel>())
            {
                var values = Transaction.Run("MATCH (n:LiveStorageMigration) RETURN n.Secret AS secret, n.RenamedSecret AS renamed").ToList();
                Assert.That(values, Has.Count.EqualTo(2));
                Assert.That(values.Select(item => item["secret"].As<string>()), Is.EqualTo(new[] { "stored:value", "stored:value" }));
                Assert.That(values.All(item => item["renamed"] is null), Is.True);
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }
        }

        [Test]
        public void LivePropertyStorageReplacementAndRemovalMigrateExistingData()
        {
            LiveStorageReplacementModel model = Connect<LiveStorageReplacementModel>(true).ExecuteModel(true);

            using (Transaction.Begin<LiveStorageReplacementModel>())
            {
                var record = Transaction.Run("MATCH (n:LiveStorageReplacement {Uid: 'replacement'}) RETURN n.Secret AS secret, n.Removed AS removed").First();
                Assert.That(record["secret"].As<string>(), Is.EqualTo("replacement:value"));
                Assert.That(record["removed"].As<string>(), Is.EqualTo("value"));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(model.Entities["LiveStorageReplacement"].Properties["Secret"], "replacement:value"), Is.EqualTo("value"));
                Transaction.Commit();
            }
        }

        public static void FailDuringLaterStorageMigrationPage(DatastoreModel model)
        {
            model.Entities["LiveMigrationSource"].Properties["Text"].Refactor.RegisterStorageConversion(
                new LiveReplacementPrefixStorageConversion { FailOnValue = "text-150" });
        }

        [Test]
        public void FailedLaterStorageMigrationPageRollsBackEarlierPages()
        {
            Connect<LiveCollectionAndRelationshipMigrationModel>().Execute(true);
            var failing = Connect<LiveCollectionAndRelationshipMigrationModel>(teardown: false);
            var error = Assert.Throws<InvalidOperationException>(() =>
                ((IDatastoreUnitTesting)failing).Execute(true, typeof(TestDataModel).GetMethod(nameof(FailDuringLaterStorageMigrationPage))));
            Assert.That(error!.ToString(), Does.Contain("LiveMigrationSource.Text").And.Contain("stored:text-150").And.Contain("Deliberate conversion failure"));

            using (Transaction.Begin<LiveCollectionAndRelationshipMigrationModel>())
            {
                var record = Transaction.Run("MATCH (n:LiveMigrationSource) WHERE n.Uid = 'source-0' OR n.Uid = 'source-150' RETURN n.Uid AS uid, n.Text AS text").ToList();
                Assert.That(record.Single(item => item["uid"].As<string>() == "source-0")["text"].As<string>(), Is.EqualTo("stored:plain"));
                Assert.That(record.Single(item => item["uid"].As<string>() == "source-150")["text"].As<string>(), Is.EqualTo("stored:text-150"));
                Assert.That(Transaction.Run("MATCH (n:RefactorVersion) RETURN n.Patch AS patch").First()["patch"].As<long>(), Is.EqualTo(1));
                Transaction.Commit();
            }
        }

        [Test]
        public void LiveStorageMigrationPagesByRecordAndConvertsCollectionsAndRelationships()
        {
            LiveCollectionAndRelationshipMigrationModel model = Connect<LiveCollectionAndRelationshipMigrationModel>(true).ExecuteModel(true);
            Guid expected = Guid.Parse("c5d601e0-8312-4aa3-9c44-c804720a950b");

            using (Transaction.Begin<LiveCollectionAndRelationshipMigrationModel>())
            {
                var nodes = Transaction.Run("MATCH (n:LiveMigrationSource) WHERE n.Uid IN ['source-0', 'source-100'] RETURN n.Uid AS uid, n.Text AS text, n.Guids AS guids, n.GuidMap AS guidMap").ToList();
                Assert.That(nodes, Has.Count.EqualTo(2));
                var firstNode = nodes.Single(item => item["uid"].As<string>() == "source-0");
                var overlappingNode = nodes.Single(item => item["uid"].As<string>() == "source-100");
                Assert.That(firstNode["text"].As<string>(), Is.EqualTo("stored:plain"));
                Assert.That(overlappingNode["text"].As<string>(), Is.EqualTo("stored:stored:plain"));
                Assert.That(firstNode["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));

                Dictionary<string, Guid?> guidMap = (Dictionary<string, Guid?>)model.PersistenceProvider.ConvertFromStoredType(
                    typeof(Dictionary<string, Guid?>), firstNode["guidMap"].As<string>())!;
                Assert.That(guidMap, Is.EqualTo(new Dictionary<string, Guid?> { ["value"] = expected, ["missing"] = null }));

                var relationship = Transaction.Run("MATCH (source:LiveMigrationSource {Uid: 'relation-source'})-[rel]-(target:LiveMigrationTarget {Uid: 'relation-target'}) RETURN type(rel) AS type, rel.Guid AS guid, rel.Guids AS guids").First();
                Assert.That(relationship["type"].As<string>(), Is.EqualTo("LIVE_MIGRATION"));
                Assert.That(relationship["guid"].As<string>(), Is.EqualTo("guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}"));
                Assert.That(relationship["guids"].As<List<string>>(), Is.EqualTo(new[] { "guid:{c5d601e0-8312-4aa3-9c44-c804720a950b}" }));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(typeof(Guid), relationship["guid"].As<string>()), Is.EqualTo(expected));
                Assert.That(model.PersistenceProvider.ConvertFromStoredType(typeof(List<Guid>), relationship["guids"].As<List<string>>()), Is.EqualTo(new List<Guid> { expected }));
                Transaction.Commit();
            }
        }

        [Test]
        public void IRefactorEntityApplyConstraints()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntityRefactorConstraints>(true).Execute(true);

#if NEO4J
                Assert.That(output.GetOutput(), Contains.Substring("CREATE INDEX AccountType_Indexed_RangeIndex FOR (node:AccountType) ON (node.Indexed)"));
                Assert.That(output.GetOutput(), Contains.Substring("CREATE CONSTRAINT AccountType_Unique_UniqueConstraint FOR (node:AccountType) REQUIRE node.Unique IS UNIQUE"));
#elif MEMGRAPH
                Assert.That(output.GetOutput(), Contains.Substring("CREATE INDEX ON :AccountType(Indexed)"));
                Assert.That(output.GetOutput(), Contains.Substring("CREATE CONSTRAINT ON (node:AccountType) ASSERT node.Unique IS UNIQUE"));
#endif
            }
        }

#if !MEMGRAPH
        private class DatastoreEntityRefactorConstraintsHackedWithCompositeConstraint : DatastoreModelEx<DatastoreEntityRefactorConstraintsHackedWithCompositeConstraint>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].AddProperty("Unique", typeof(string), IndexType.Unique);
                Entities["AccountType"].AddProperty("Indexed", typeof(string), IndexType.Indexed);
            }
        }

        [Test]
        public void IRefactorEntityDontTouchCompositeConstraint()
        {
            var model = Connect<DatastoreEntityRefactorConstraintsHackedWithCompositeConstraint>(true);
            using (Transaction.Begin<MockModel>())
            {
                Transaction.Run("CREATE CONSTRAINT AccountType_Uid_And_Name_UniqueConstraint FOR (node:AccountType) REQUIRE (node.Uid, node.Name) IS UNIQUE");
                Transaction.Commit();
            }

            using (ConsoleOutput output = new ConsoleOutput())
            {
                model.Execute(true);
                Assert.That(output.GetOutput(), Contains.Substring("CREATE INDEX AccountType_Indexed_RangeIndex FOR (node:AccountType) ON (node.Indexed)"));
                Assert.That(output.GetOutput(), Contains.Substring("CREATE CONSTRAINT AccountType_Unique_UniqueConstraint FOR (node:AccountType) REQUIRE node.Unique IS UNIQUE"));

                using (Transaction.Begin<MockModel>())
                {
                    Assert.That(Transaction.Run("show constraints").ToList().Select(item => item["name"]?.ToString()).Any(item => item == "AccountType_Uid_And_Name_UniqueConstraint"));
                }
            }
        }
#endif

        #endregion

        #region IRefactorEntity ChangeInheritance()

        private class DatastoreEntityBaseWithoutParent : DatastoreModelEx<DatastoreEntityBaseWithoutParent>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseOne")
                  .Abstract(true)
                  .Virtual(true)
                  .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                  .SetKey("Uid")
                  .AddProperty("LastModifiedOn", typeof(DateTime))
                  .SetRowVersionField("LastModifiedOn");

                Entities.New("BaseTwo")
                  .Abstract(true)
                  .Virtual(true)
                  .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                  .SetKey("Uid")
                  .AddProperty("LastModifiedOn", typeof(DateTime))
                  .SetRowVersionField("LastModifiedOn"); ;

                Entities.New("Child", Entities["BaseOne"])
                   .AddProperty("Name", typeof(string), false);
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Child"].Refactor.ChangeInheritance(Entities["BaseTwo"]);
            }
        }

        private class DatastoreEntityBaseWithParent : DatastoreModelEx<DatastoreEntityBaseWithParent>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("BaseOne")
                  .Abstract(true)
                  .Virtual(true)
                  .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                  .SetKey("Uid")
                  .AddProperty("LastModifiedOn", typeof(DateTime))
                  .SetRowVersionField("LastModifiedOn");

                Entities.New("BaseTwo", Entities["BaseOne"]);

                Entities.New("Child", Entities["BaseOne"])
                   .AddProperty("Name", typeof(string), false);
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Child"].Refactor.ChangeInheritance(Entities["BaseTwo"]);
            }
        }

        [Test]
        public void IRefactorChangeInheritance()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Connect<DatastoreEntityBaseWithoutParent>().Execute(true));
            Assert.That(exception.Message, Contains.Substring("Specified method is not supported."));

            var model = Connect<DatastoreEntityBaseWithParent>().ExecuteModel(true);

            Assert.AreEqual(model.Entities["Child"].Inherits?.Name, "BaseTwo");
        }

        #endregion

        #region IRefactorEntity ResetFunctionalId
        private class DatastoreEntityResetFunctionalId : DatastoreModelEx<DatastoreEntityResetFunctionalId>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);
                FunctionalId accountId = FunctionalIds.New("Acct", "A_", IdFormat.Hash, 0);

                Entities.New("AccountType", accountId)
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });

                Assert.IsNotNull(Entities["AccountType"].FunctionalId);
                Assert.AreEqual(Entities["AccountType"].FunctionalId, accountId);

            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["AccountType"].Refactor.ResetFunctionalId();
            }
        }

        [Test]
        public void IRefactorEntityResetFunctionalId()
        {
            var model = Connect<DatastoreEntityResetFunctionalId>().ExecuteModel(true);

            Assert.AreEqual(model.Entities["AccountType"].FunctionalId, model.FunctionalIds.Default);
        }
        #endregion

        #region IRefactorEntity CopyValue

        private class DatastoreEntityCopyValue : DatastoreModelEx<DatastoreEntityCopyValue>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("Account")
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .AddProperty("CopyName", typeof(string))
                   .SetFullTextProperty("Name");

                Entities.New("AccountType")
                   .Summary("The type of an Account")
                   .HasStaticData(true)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false, IndexType.Unique)
                   .AddProperty("CopyName", typeof(string))
                   .SetFullTextProperty("Name");

                Entities["AccountType"].Refactor.CreateNode(new { Uid = "6", Name = "Account" });
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Account"].Refactor.CopyValue("Name", "CopyName");
                Assert.Throws<NotSupportedException>(() => Entities["Account"].Refactor.CopyValue("Name", "NonExistentProperty"));
                Assert.Throws<NotSupportedException>(() => Entities["Account"].Refactor.CopyValue("NonExistentProperty", "Name"));
                Assert.Throws<NotSupportedException>(() => Entities["AccountType"].Refactor.CopyValue("Name", "CopyName"));
            }
        }

        [Test]
        public void IRefactorCopyValue()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntityCopyValue>(true).Execute(true);

                Assert.IsTrue(Regex.IsMatch(output.GetOutput(), "Copy properties from Name to CopyName for entity Account"));
            }
        }

        #endregion

        #region IRefactorEntity SetDefaultValue

        private class DatastoreEntitySetDefaultValue : DatastoreModelEx<DatastoreEntitySetDefaultValue>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("Account")
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false)
                   .SetFullTextProperty("Name");
            }

            [Version(0, 0, 1)]
            public void Update()
            {
                Entities["Account"].Refactor.SetDefaultValue((a) => a.Name = "First Account");

                ArgumentException exception = Assert.Throws<ArgumentException>(() =>
                {
                    Entities["Account"].Refactor.SetDefaultValue((a) => a.Label = "First Account");
                });

                Assert.That(exception.Message, Contains.Substring("The field 'Label' was not present on entity 'Account'."));

            }
        }

        [Test]
        public void IRefactorEntitySetDefaultValue()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntitySetDefaultValue>(true).Execute(true);

                string query = "SetDefaultConstantValue -> Account.Name = 'First Account'";
                Assert.That(output.GetOutput(), Contains.Substring(query));
            }
        }

        #endregion

        #region IRefactorEntity SetFunctionalId
        private class DatastoreEntitySetFunctionalId : DatastoreModelEx<DatastoreEntitySetFunctionalId>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);

                Entities.New("Account")
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid")
                   .AddProperty("Name", typeof(string), false)
                   .SetFullTextProperty("Name");

                Assert.AreEqual(Entities["Account"].FunctionalId, FunctionalIds.Default);
            }

            [Version(0, 0, 1)]
            public void UpdateFunctionalId()
            {
                FunctionalId account = FunctionalIds.New("Account", "A_", IdFormat.Hash);
                Entities["Account"].Refactor.SetFunctionalId(account);
                Assert.AreEqual(Entities["Account"].FunctionalId, account);
            }

            [Version(0, 0, 2)]
            public void ChnageFunctionalId()
            {
                FunctionalId toChangeFunctionalId = FunctionalIds.New("ChangeAccount", "CA_", IdFormat.Hash);

                Entities["Account"].Refactor.SetFunctionalId(toChangeFunctionalId, ApplyAlgorithm.ReapplyAll);
                Assert.AreEqual(Entities["Account"].FunctionalId, toChangeFunctionalId);
            }
        }
        private class DatastoreEntityInheritedFunctionalId : DatastoreModelEx<DatastoreEntityInheritedFunctionalId>
        {
            public override GDMS DatastoreTechnology => DatabaseConnectionSettings.DatastoreTechnology;

            protected override void SubscribeEventHandlers()
            {

            }

            [Version(0, 0, 0)]
            public void Initialize()
            {
                FunctionalIds.Default = FunctionalIds.New("Shared", "0", IdFormat.Numeric, 0);
                FunctionalId account = FunctionalIds.New("Account", "A_", IdFormat.Hash);

                Entities.New("BaseAccount", account)
                   .AddProperty("Uid", typeof(string), false, IndexType.Unique)
                   .SetKey("Uid");

                Entities.New("Account", Entities["BaseAccount"])
                   .AddProperty("Name", typeof(string), false)
                   .SetFullTextProperty("Name");

                Assert.AreEqual(Entities["Account"].FunctionalId, account);
            }

            [Version(0, 0, 1)]
            public void UpdateFunctionalId()
            {
                FunctionalId toChangeFunctionalId = FunctionalIds.New("ChangeAccount", "CA_", IdFormat.Hash);
                Entities["Account"].Refactor.SetFunctionalId(toChangeFunctionalId);
            }
        }

#if NEO4J
        [Test]
        public void IRefactorEntitySetFunctionalId()
        {
            using (ConsoleOutput output = new ConsoleOutput())
            {
                Connect<DatastoreEntitySetFunctionalId>(true).Execute(true);

                Assert.That(output.GetOutput(), Contains.Substring("Differences for Account (\"A_\" : 1) -> CreateFunctionalId"));
                Assert.That(output.GetOutput(), Contains.Substring("Differences for ChangeAccount (\"CA_\" : 1) -> CreateFunctionalId"));
            }

            TearDown();

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            {
                Connect<DatastoreEntityInheritedFunctionalId>().Execute(true);
            });

            Assert.That(exception.Message, Contains.Substring("The entity 'Account' already inherited a functional id 'A_ (Account)', you cannot assign another one."));
        }
#endif

        #endregion
    }
}
