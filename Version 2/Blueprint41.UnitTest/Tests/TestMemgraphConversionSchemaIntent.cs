using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    internal class TestMemgraphConversionSchemaIntent
    {
        private static readonly Type Schema = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo_MemgraphV1", true)!;
        private static object? Invoke(Type type, string method, params object?[] args)
        {
            try { return type.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, args); }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }
        private static IReadOnlyDictionary<string, object> Index(string? label, object? property, string type = "label+property") =>
            new Dictionary<string, object> { ["label"] = label!, ["index type"] = type, ["property"] = property!, ["count"] = 0L };
        private static string[] PreflightRelationship(IReadOnlyDictionary<string, object>[] indexes, params string[] expected) =>
            (string[])Invoke(Schema, "PreflightConversionSchema", indexes, Array.Empty<IReadOnlyDictionary<string, object>>(), new[] { "INJECTED_GUID" }, "Guid", expected, true)!;
        private static IReadOnlyDictionary<string, object> Constraint(string label, object property, string type) =>
            new Dictionary<string, object> { ["label"] = label, ["constraint type"] = type, ["properties"] = property };
        private static string[] Preflight(IReadOnlyDictionary<string, object>[] indexes, IReadOnlyDictionary<string, object>[] constraints, params string[] expected) =>
            (string[])Invoke(Schema, "PreflightConversionSchema", indexes, constraints, new[] { "Person" }, "Name", expected, false)!;

        [Test]
        public void PreflightSelectsOnlyExpectedSchemaAndPreservesUnrelatedRows()
        {
            var indexes = new[] { Index("Person", "Name"), Index("Person", null, "label"), Index("Person", "Other"), Index("Other", "Name") };
            var constraints = new[] { Constraint("Person", new List<object> { "Name" }, "unique"), Constraint("Person", "Name", "exists"), Constraint("Other", "Name", "data_type") };
            Assert.That(Preflight(indexes, constraints, "E:Person", "I:Person", "U:Person"), Is.EqualTo(new[] { "E:Person", "I:Person", "U:Person" }));
            Assert.That(Preflight(Array.Empty<IReadOnlyDictionary<string, object>>(), Array.Empty<IReadOnlyDictionary<string, object>>(), "I:Person"), Is.Empty);
        }

        [Test]
        public void EmptyDataTypeColumnIsAcceptedOnlyForExistenceAndUniqueConstraints()
        {
            var none = Array.Empty<IReadOnlyDictionary<string, object>>();
            var unique = new Dictionary<string, object> { ["label"] = "Person", ["constraint type"] = "unique", ["properties"] = new List<object> { "Name" }, ["data_type"] = "" };
            var exists = new Dictionary<string, object> { ["label"] = "Person", ["constraint type"] = "exists", ["properties"] = "Name", ["data_type"] = "" };
            Assert.That(Preflight(none, new[] { unique, exists }, "E:Person", "U:Person"), Is.EqualTo(new[] { "E:Person", "U:Person" }));
            foreach (object value in new object[] { "STRING", " ", 0L })
            {
                unique["data_type"] = value;
                Assert.Throws<NotSupportedException>(() => Preflight(none, new[] { unique }, "U:Person"));
                exists["data_type"] = value;
                Assert.Throws<NotSupportedException>(() => Preflight(none, new[] { exists }, "E:Person"));
            }
            var typed = new Dictionary<string, object> { ["label"] = "Person", ["constraint type"] = "data_type", ["properties"] = "Name", ["data_type"] = "" };
            Assert.Throws<NotSupportedException>(() => Preflight(none, new[] { typed }, "E:Person"));
            var index = new Dictionary<string, object> { ["label"] = "Person", ["index type"] = "label+property", ["property"] = "Name", ["data_type"] = "" };
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { index }, none, "I:Person"));
        }

        [Test]
        public void DeferredInitializationConstructorIsAvailable()
        {
            Assert.That(Schema.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(DatastoreModel), typeof(bool) }, null), Is.Not.Null);
        }

        [Test]
        public void PreflightRejectsCompositesUnknownTypesConflictsAndAmbiguousMetadata()
        {
            var none = Array.Empty<IReadOnlyDictionary<string, object>>();
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index("Person", new List<object> { "Other", "Name" }) }, none, "I:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(none, new[] { Constraint("Person", new List<object> { "Name", "Other" }, "unique") }, "U:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index("Person", "Name", "label+property (DESC)") }, none, "I:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(none, new[] { Constraint("Person", "Name", "data_type") }, "E:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index(null, "Name", "global") }, none, "I:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index("*", "Name", "global property") }, none, "I:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index("Person", "Name") }, none));
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index("Person", "Name"), Index("Person", "Name") }, none, "I:Person"));
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { Index("Person", "Name, Other") }, none, "I:Person"));
            var options = new Dictionary<string, object> { ["label"] = "Person", ["index type"] = "label+property", ["property"] = "Name", ["options"] = "DESC" };
            Assert.Throws<NotSupportedException>(() => Preflight(new[] { options }, none, "I:Person"));
        }

        [Test]
        public void RelationshipIndexPreflightRejectsUnmodeledAndGlobalEdgeIndexes()
        {
            var edgeIndex = Index("INJECTED_GUID", "Guid", "edge-type+property");
            var edgeTypeIndex = Index("INJECTED_GUID", null, "edge-type");
            Assert.That(PreflightRelationship(new[] { edgeIndex }, "I:INJECTED_GUID"), Is.EqualTo(new[] { "I:INJECTED_GUID" }));
            Assert.That(PreflightRelationship(new[] { edgeTypeIndex }), Is.Empty);
            Assert.Throws<NotSupportedException>(() => PreflightRelationship(new[] { edgeIndex }));
            Assert.Throws<NotSupportedException>(() => PreflightRelationship(new[] { Index(null, "Guid", "global edge property") }, "I:INJECTED_GUID"));
            Assert.Throws<NotSupportedException>(() => PreflightRelationship(new[] { Index("INJECTED_GUID", new List<object> { "Guid", "Other" }, "edge-type+property") }, "I:INJECTED_GUID"));
            Assert.Throws<NotSupportedException>(() => PreflightRelationship(new[] { Index("INJECTED_GUID", "Guid", "edge-type+property (DESC)") }, "I:INJECTED_GUID"));
            Assert.Throws<NotSupportedException>(() => PreflightRelationship(new[] { Index("INJECTED_GUID", null, "edge-type+unknown") }, "I:INJECTED_GUID"));
            Assert.DoesNotThrow(() => PreflightRelationship(new[] { Index("OTHER_TYPE", null, "edge-type+unknown") }, "I:INJECTED_GUID"));
            Assert.That(PreflightRelationship(new[] { Index("INJECTED_GUID", "Other", "edge-type+unknown") }, "I:INJECTED_GUID"), Is.Empty);
        }

            }
        }
