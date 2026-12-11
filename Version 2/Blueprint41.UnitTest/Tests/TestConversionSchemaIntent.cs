using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    internal class TestConversionSchemaIntent
    {
        private static readonly Type LockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
        private static string Encode(string value) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value));
        private static string Intent => "v1:" + Encode("indexes-v1\n" + Encode("Person") + ":" + Encode("Name") + "\n" + Encode("Person_Name_RangeIndex"));
        private static object? Invoke(string method, params object?[] args)
        {
            try
            {
                return LockType.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, args);
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }

        [Test]
        public void SchemaIntentIsIncludedInManifestAndCommittedCleanup()
        {
            string version = "1.2.3";
            string identity = (string)Invoke("ConversionIdentity", version, 1)!;
            string key = (string)Invoke("Hash", identity)!;
            var manifest = new Dictionary<string, object>
            {
                ["conversionPrefix"] = "0123456789abcdef0123456789abcdef",
                ["conversionVersion"] = version,
                ["conversionFingerprint"] = "fingerprint",
                ["conversionCount"] = 1L,
                ["conversion_" + key + "_identity"] = identity,
                ["conversion_" + key + "_signature"] = "signature",
                ["conversion_" + key + "_phase"] = "Done",
                ["conversion_" + key + "_schema"] = Intent
            };
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 2L)!, Is.Empty);
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L)!, Has.Count.EqualTo(8));
            Assert.DoesNotThrow(() => Invoke("ValidateReplayManifest", manifest, version, "fingerprint", 1));
            manifest["conversion_" + key + "_schema"] = "v2:cGxhbg==";
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
            manifest["conversion_" + key + "_schema"] = "v1:not-base64";
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
            manifest["conversion_" + key + "_schema"] = "v1:" + Encode("unsupported-valid-base64");
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
            manifest["conversion_" + key + "_schema"] = "v1:" + Encode("indexes-v1\n" + Encode("Person") + ":" + Encode("Name") + "\n" + Encode("Other_Name_RangeIndex"));
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
        }

        [Test]
        public void SchemaIntentCannotBeAttachedToAnUnknownOperation()
        {
            string identity = (string)Invoke("ConversionIdentity", "1.2.3", 1)!;
            string key = (string)Invoke("Hash", identity)!;
            string other = (string)Invoke("Hash", (string)Invoke("ConversionIdentity", "1.2.3", 2)!)!;
            var manifest = new Dictionary<string, object>
            {
                ["conversionPrefix"] = "0123456789abcdef0123456789abcdef", ["conversionVersion"] = "1.2.3",
                ["conversionFingerprint"] = "fingerprint", ["conversionCount"] = 1L,
                ["conversion_" + key + "_identity"] = identity, ["conversion_" + key + "_signature"] = "signature",
                ["conversion_" + key + "_phase"] = "Done", ["conversion_" + other + "_schema"] = Intent
            };
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
        }

        [Test]
        public void ConstraintIntentValidatesOriginalSetAndCanonicalNames()
        {
            string person = Encode("Person") + ":" + Encode("Name");
            string unique = "C:Person_Name_UniqueConstraint";
            string exists = "C:Person_Name_ExistsConstraint";
            string index = "I:Person_Name_RangeIndex";
            string Plan(string expected, string present) => "v1:" + Encode("schema-v2\n" + person + "\n" + expected + "\n" + present);
            string expected = Encode(exists) + "," + Encode(unique);
            Assert.DoesNotThrow(() => Invoke("ValidateConversionSchemaIntent", Plan(expected, Encode(unique))));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", Plan(expected, Encode(index))));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", Plan(Encode(unique) + "," + Encode(exists), Encode(unique))));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", Plan(Encode("C:Other_Name_UniqueConstraint"), "")));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", Plan(expected, Encode(unique) + "," + Encode(unique))));
            string key = Encode("C:Person_Name_KeyConstraint");
            Assert.DoesNotThrow(() => Invoke("ValidateConversionSchemaIntent", Plan(key, key)));
        }
        [Test]
        public void Neo4jReplayValidatesPersistedSchemaIntentAgainstModelAndCurrentSchema()
        {
            Type schema = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_Neo4jV5", true)!;
            MethodInfo validate = schema.GetMethod("ValidateConversionSchemaReplay", BindingFlags.Static | BindingFlags.NonPublic)!;
            string model = Encode("Person") + ":" + Encode("Name");
            string entry = "I:Person_Name_RangeIndex";
            string expected = Encode(entry);
            string saved = "v1:" + Encode("schema-v2\n" + model + "\n" + expected + "\n" + expected);
            object?[] args = { saved, model, expected, new[] { entry }, Array.Empty<string>(), false };
            Assert.DoesNotThrow(() => validate.Invoke(null, args));
            args[4] = new[] { "I:Person_Name_UnexpectedIndex" };
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, args));
            args[4] = Array.Empty<string>();
            args[1] = Encode("Other") + ":" + Encode("Name");
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, args));
        }

        [Test]
        public void Neo4j4EmptySchemaIntentCannotAuthorizeExistingDefinitions()
        {
            string model = Encode("Person") + ":" + Encode("Name");
            string expected = Encode("I:Person_Name_RangeIndex");
            string intent = "v1:" + Encode("schema-v4-empty\n" + model + "\n" + expected + "\n");
            Assert.DoesNotThrow(() => Invoke("ValidateConversionSchemaIntent", intent));

            string present = "v1:" + Encode("schema-v4-empty\n" + model + "\n" + expected + "\n" + Encode("I:Person_Name_RangeIndex"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", present));
            string unsupported = "v1:" + Encode("schema-v4-empty\n" + model + "\n" + Encode("I:Other_Name_RangeIndex") + "\n");
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", unsupported));
            string unsupportedConstraint = "v1:" + Encode("schema-v4-empty\n" + model + "\n" + Encode("C:Person_Name_KeyConstraint") + "\n");
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionSchemaIntent", unsupportedConstraint));
        }

        [Test]
        public void Neo4j4EmptySchemaReplayRejectsModelOrSchemaDrift()
        {
            Type schema = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_Neo4jV4", true)!;
            MethodInfo validate = schema.GetMethod("ValidateEmptySchemaReplay", BindingFlags.Static | BindingFlags.NonPublic)!;
            string model = Encode("Person") + ":" + Encode("Name");
            string entries = Encode("I:Person_Name_RangeIndex");
            string saved = "v1:" + Encode("schema-v4-empty\n" + model + "\n" + entries + "\n");
            object?[] args = { saved, model, entries, Array.Empty<string>() };
            Assert.DoesNotThrow(() => validate.Invoke(null, args));
            args[1] = Encode("Other") + ":" + Encode("Name");
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, args));
            args[1] = model;
            args[3] = new[] { "I:Person_Name_RangeIndex" };
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, args));
        }

        [Test]
        public void Neo4j4PreflightSelectsPotentiallyRelevantConstraintsAndExcludesRelationships()
        {
            Type schema = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_Neo4jV4", true)!;
            MethodInfo mayAffect = schema.GetMethod("MayAffectNodePropertyConversion", BindingFlags.Static | BindingFlags.NonPublic)!;
            object?[] args = { "CONSTRAINT ON ( n:Other ) ASSERT (n.Unknown) IS SOMETHING", new[] { "Person" }, "Name" };
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.False);
            args[0] = "CONSTRAINT ON ( n:Person ) ASSERT (n.Name2) IS SOMETHING";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.False);
            args[0] = "CONSTRAINT ON ( n:Person ) ASSERT (m.Name) IS UNIQUE";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.True);
            args[0] = "CONSTRAINT ON ( n:Person ) ASSERT (á.Name) IS UNIQUE";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.True);
            args[0] = "CONSTRAINT ON ()-[n:Person]-() ASSERT exists(n.Name)";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.False);
            args[0] = "CONSTRAINT ON ( n:`Person` ) ASSERT exists(n.`Name`)";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.True);
            args[0] = "CONSTRAINT ON ( n:Person ) ASSERT exists(n.Name)";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.True);
            args[0] = "CONSTRAINT ON ( n:Person ) ASSERT (n.Name) IS UNIQUE";
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.True);
        }

        [Test]
        public void Neo4j4PreflightFiltersUnrelatedIndexRecordsBeforeParsing()
        {
            Type schema = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_Neo4jV4", true)!;
            MethodInfo mayAffect = schema.GetMethod("MayAffectNodePropertyIndex", BindingFlags.Static | BindingFlags.NonPublic)!;
            var record = new Dictionary<string, object>
            {
                ["labelsOrTypes"] = new List<string> { "Other" },
                ["properties"] = new object()
            };
            object?[] args = { record, new[] { "Person" }, "Name" };
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.False);
            record["labelsOrTypes"] = new List<string> { "Person" };
            record["properties"] = new List<string> { "Other", "Name" };
            Assert.That((bool)mayAffect.Invoke(null, args)!, Is.True);
        }

        [TestCase("Person_Name_RangeIndex", true)]
        [TestCase("1Person", false)]
        [TestCase("Person`Name", false)]
        [TestCase("Person Name", false)]
        public void ReconciliationIdentifiersMustBeBareAscii(string name, bool expected)
        {
            Type type = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_Neo4jV5", true)!;
            MethodInfo method = type.GetMethod("IsBareSchemaIdentifier", BindingFlags.Static | BindingFlags.NonPublic)!;
            Assert.That((bool)method.Invoke(null, new object[] { name })!, Is.EqualTo(expected));
        }
    }
}
