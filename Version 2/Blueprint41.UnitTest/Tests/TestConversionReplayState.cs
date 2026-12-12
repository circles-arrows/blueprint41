using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture, NonParallelizable]
    internal class TestConversionReplayState
    {
        private static readonly Type LockType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.UpgradeLock", true)!;
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;

        private static void ScriptBody() { }
        private static void DifferentScriptBody() { GC.KeepAlive(1); }

        private static object? CreateScript(Action method)
        {
            Type type = typeof(DatastoreModel).GetNestedType("UpgradeScript", BindingFlags.NonPublic)!;
            return Activator.CreateInstance(type, method, 1L, 2L, 3L, "Script_1_2_3");
        }

        private static object? Invoke(string method, params object?[] args)
        {
            try
            {
                return LockType.GetMethod(method, Flags)!.Invoke(null, args);
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }

        private static Dictionary<string, object> Manifest(params string[] phases)
        {
            var state = new Dictionary<string, object>
            {
                ["conversionPrefix"] = "0123456789abcdef0123456789abcdef",
                ["conversionVersion"] = "1.2.3",
                ["conversionFingerprint"] = "script-body-A"
            };
            if (phases.Length > 0)
                state["conversionCount"] = (long)phases.Length;
            for (int i = 0; i < phases.Length; i++)
            {
                string identity = (string)Invoke("ConversionIdentity", "1.2.3", i + 1)!;
                string key = (string)Invoke("Hash", identity)!;
                state["conversion_" + key + "_identity"] = identity;
                state["conversion_" + key + "_signature"] = "operation-" + (i + 1);
                state["conversion_" + key + "_phase"] = phases[i];
            }
            return state;
        }

        [Test]
        public void ReplayUsesStableVersionAndSequenceAndRejectsChangedScriptAndReordering()
        {
            string identity = (string)Invoke("ConversionIdentity", "1.2.3", 1)!;
            string key = (string)Invoke("Hash", identity)!;
            Assert.That((string)Invoke("Hash", Invoke("ConversionIdentity", "1.2.3", 1))!, Is.EqualTo(key));
            Assert.That((string)Invoke("Hash", Invoke("ConversionIdentity", "1.2.3", 2))!, Is.Not.EqualTo(key));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateScriptIdentity", "1.2.3", "script-body-B", "1.2.3", "script-body-A"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionOperation", identity, "operation-2", 1, 2L, identity, "operation-1", "Done"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateConversionOperation", identity, "operation-1", 1, 2L, null, null, null));
        }

        [TestCase("Phase1")]
        [TestCase("Phase2")]
        [TestCase("Done")]
        public void InterruptedReplayRetainsUncommittedProgress(string phase)
        {
            var state = Manifest(phase);
            var beforeVersionCommit = (List<string>)Invoke("GetCommittedConversionProgress", state, 1L, 2L, 2L)!;
            Assert.That(beforeVersionCommit, Is.Empty);
            string identity = (string)Invoke("ConversionIdentity", "1.2.3", 1)!;
            Assert.That((bool)Invoke("ValidateConversionOperation", identity, "operation-1", 1, 1L, identity, "operation-1", phase)!, Is.False);
            if (phase != "Done")
                Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", state, 1L, 2L, 3L));
            else
                Assert.That((List<string>)Invoke("GetCommittedConversionProgress", state, 1L, 2L, 3L)!, Has.Count.EqualTo(7));
        }

        [Test]
        public void CommitCleanupRequiresValidCompleteManifestAndReplayCount()
        {
            var state = Manifest("Done", "Done");
            Assert.DoesNotThrow(() => Invoke("ValidateReplayScript", state, "1.2.3", "script-body-A"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayScript", state, "1.2.3", "script-body-B"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayScript", state, "1.2.4", "script-body-A"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayScript", new Dictionary<string, object>(), "1.2.3", "script-body-A"));
            Assert.DoesNotThrow(() => Invoke("ValidateReplayManifest", state, "1.2.3", "script-body-A", 2));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayManifest", state, "1.2.3", "script-body-A", 1));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayManifest", state, "1.2.3", "script-body-A", 0));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayManifest", state, "1.2.3", "script-body-B", 2));
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", state, 2L, 0L, 0L)!, Has.Count.EqualTo(10));
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", state, null, null, null)!, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", state, 1L, null, null));
            state.Remove("conversionCount");
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", state, 2L, 0L, 0L));
        }

        [Test]
        public void BatchedScriptWithoutConversionsRetainsIdentityUntilCommit()
        {
            var state = Manifest();
            Assert.DoesNotThrow(() => Invoke("ValidateReplayManifest", state, "1.2.3", "script-body-A", 0));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidateReplayManifest", state, "1.2.3", "script-body-B", 0));
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", state, 1L, 2L, 2L)!, Is.Empty);
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", state, 1L, 2L, 3L)!, Has.Count.EqualTo(3));
        }

        [Test]
        public void PhaseTransitionsAreMonotonicAndReplayable()
        {
            Assert.DoesNotThrow(() => Invoke("ValidatePhaseTransition", "Phase1", "Phase2"));
            Assert.DoesNotThrow(() => Invoke("ValidatePhaseTransition", "Phase2", "Phase2"));
            Assert.DoesNotThrow(() => Invoke("ValidatePhaseTransition", "Phase2", "Done"));
            Assert.DoesNotThrow(() => Invoke("ValidatePhaseTransition", "Done", "Done"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidatePhaseTransition", "Phase1", "Done"));
            Assert.Throws<InvalidOperationException>(() => Invoke("ValidatePhaseTransition", "Done", "Phase2"));
        }

        [Test]
        public void ConversionConstraintRemovalFailsBeforeAnySchemaWork()
        {
            var model = new MockModel();
            Property property = model.Entities.New("ReplayPerson").AddProperty("Name", typeof(string)).Properties["Name"];
            Type schemaType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.SchemaInfo", true)!;
#pragma warning disable SYSLIB0050
            object schema = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(schemaType);
#pragma warning restore SYSLIB0050
            MethodInfo remove = schemaType.GetMethod("RemoveConversionConstraints", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var error = Assert.Throws<TargetInvocationException>(() => remove.Invoke(schema, new object[] { property }));
            Assert.That(error!.InnerException, Is.TypeOf<NotSupportedException>());
            Assert.That(error.InnerException!.Message, Does.Contain("composite"));
        }

        [TestCase(null)]
        [TestCase("constraint_name")]
        public void Neo4jIndexOwnershipUsesOwningConstraint(string? owner)
        {
            Blueprint41.Persistence.Driver.Configure<Neo4j.Driver.IDriver>();
            var record = new Dictionary<string, object?>
            {
                ["name"] = "index_name", ["entityType"] = "NODE", ["state"] = "ONLINE",
                ["type"] = "RANGE", ["owningConstraint"] = owner,
                ["labelsOrTypes"] = new List<object> { "Person" }, ["properties"] = new List<object> { "Name" }
            };
            Type type = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.Schema.IndexInfo_Neo4jV5", true)!;
            object index = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { record, new MockModel().PersistenceProvider }, null)!;
            Assert.That(type.GetProperty("OwningConstraint")!.GetValue(index), Is.EqualTo(owner));
        }

        [Test]
        public void ConversionAuthorizationDoesNotAuthorizeLaterStatements()
        {
            var model = new MockModel();
            var state = typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", BindingFlags.Instance | BindingFlags.NonPublic)!;
            state.SetValue(model, true);
            try
            {
                var transaction = (TransactionBase)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
                GC.SuppressFinalize(transaction);
                MethodInfo ordinary = typeof(TransactionBase).GetMethod("RunStatement", BindingFlags.Instance | BindingFlags.NonPublic)!;
                MethodInfo conversion = typeof(TransactionBase).GetMethod("RunIdempotentStatement", BindingFlags.Instance | BindingFlags.NonPublic)!;
                object?[] arguments = { "RETURN 1", null, "test", "test", 0 };
                Assert.That(Assert.Throws<TargetInvocationException>(() => ordinary.Invoke(transaction, arguments))!.InnerException!.Message, Does.Contain("idempotent"));
                if (model.PersistenceProvider.Uri is null)
                    Assert.DoesNotThrow(() => conversion.Invoke(transaction, arguments));
                else
                    Assert.That(Assert.Throws<TargetInvocationException>(() => conversion.Invoke(transaction, arguments))!.InnerException!.Message, Does.Contain("transaction was already committed or rolled back"));
                Assert.That(Assert.Throws<TargetInvocationException>(() => ordinary.Invoke(transaction, arguments))!.InnerException!.Message, Does.Contain("idempotent"));
            }
            finally
            {
                state.SetValue(model, false);
            }
        }

        [Test]
        public async Task CapturedBatchedExecutionContextRemainsRestrictedAfterScriptScopeEnds()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("CapturedContextEntity");
            FieldInfo active = typeof(DatastoreModel).GetField("activeBatchedUpgradeScript", BindingFlags.Static | BindingFlags.NonPublic)!;
            object asyncLocal = active.GetValue(null)!;
            PropertyInfo value = asyncLocal.GetType().GetProperty("Value")!;
            object? previous = value.GetValue(asyncLocal);
            var resume = new TaskCompletionSource<bool>();
            try
            {
                value.SetValue(asyncLocal, model);
                Task<string[]> child = Task.Run(() =>
                {
                    resume.Task.GetAwaiter().GetResult();
                    var transaction = (TransactionBase)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                        null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
                    GC.SuppressFinalize(transaction);
                    MethodInfo syncRunner = typeof(TransactionBase).GetMethod("RunStatement", BindingFlags.Instance | BindingFlags.NonPublic)!;
                    MethodInfo asyncRunner = typeof(TransactionBase).GetMethod("RunStatementAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
                    object?[] arguments = { "RETURN 1", null, "test", "test", 0 };
                    var sync = Assert.Throws<TargetInvocationException>(() => syncRunner.Invoke(transaction, arguments));
                    Task asyncStatement = (Task)asyncRunner.Invoke(transaction, arguments)!;
                    var asynchronous = Assert.Throws<InvalidOperationException>(() => asyncStatement.GetAwaiter().GetResult());
                    var mutation = Assert.Throws<InvalidOperationException>(() => entity.AddProperty("Blocked", typeof(string)));
                    return new[] { sync!.InnerException!.Message, asynchronous!.Message, mutation!.Message };
                });
                value.SetValue(asyncLocal, previous);
                resume.SetResult(true);

                string[] errors = await child;
                Assert.That(errors[0], Does.Contain("idempotent"));
                Assert.That(errors[1], Does.Contain("Asynchronous"));
                Assert.That(errors[2], Does.Contain("after its batched upgrade script has ended"));
                Assert.That(entity.Properties.Contains("Blocked"), Is.False);
            }
            finally
            {
                value.SetValue(asyncLocal, previous);
                resume.TrySetResult(true);
            }
        }

        [Test]
        public void BatchedConversionFailsClosedWithoutAnAmbientTransaction()
        {
            var model = new MockModel();
            Entity entity = model.Entities.New("ReplayPerson").AddProperty("Name", typeof(string));
            Property property = entity.Properties["Name"];
            typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(model, true);
            var current = typeof(DatastoreModel).GetProperty("CurrentUpgradeScript", BindingFlags.Instance | BindingFlags.NonPublic)!;
            current.SetValue(model, CreateScript(ScriptBody));
            try
            {
                object provider = typeof(DatastoreModel).GetProperty("PersistenceProvider", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(model)!;
                var providerType = typeof(Blueprint41.Persistence.PersistenceProvider);
                MethodInfo getIdentity = providerType.GetMethod("GetCurrentConversionScriptIdentity", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var first = ((string Version, string Fingerprint))getIdentity.Invoke(provider, null)!;
                current.SetValue(model, CreateScript(DifferentScriptBody));
                var changed = ((string Version, string Fingerprint))getIdentity.Invoke(provider, null)!;
                Assert.That(first.Version, Is.EqualTo("1.2.3"));
                Assert.That(changed.Version, Is.EqualTo(first.Version));
                Assert.That(changed.Fingerprint, Is.Not.EqualTo(first.Fingerprint));
                object script = current.GetValue(model)!;
                current.SetValue(model, null);
                MethodInfo identityForScript = providerType.GetMethod("GetConversionScriptIdentity", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var afterScript = ((string Version, string Fingerprint))identityForScript.Invoke(provider, new[] { script })!;
                Assert.That(afterScript, Is.EqualTo(changed));
                current.SetValue(model, script);
                MethodInfo migration = providerType.GetMethod("MigratePropertyValues", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Type marker = typeof(DatastoreModel).Assembly.GetType("Blueprint41.IdempotentAttribute", true)!;
                MethodInfo copy = providerType.GetMethod("RunConversionCopyPhase", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.That(migration.IsDefined(marker, false), Is.False);
                Assert.That(copy.IsDefined(marker, false), Is.False);
                bool callbackInvoked = false;
                Func<object, object?> converter = value => { callbackInvoked = true; return value; };
                var error = Assert.Throws<TargetInvocationException>(() => migration.Invoke(provider, new object[] { property, converter, "signature", 100 }));
                bool unsupportedProvider = model.PersistenceProvider.IsNeo4j && model.PersistenceProvider.Major < 5;
                Assert.That(error!.InnerException, Is.TypeOf(unsupportedProvider ? typeof(NotSupportedException) : typeof(InvalidOperationException)));
                Assert.That(error.InnerException!.Message, Does.Contain(unsupportedProvider ? "Neo4j 5+" : "active upgrade lock"));
                Assert.That(callbackInvoked, Is.False);

                MethodInfo lookup = typeof(Blueprint41.Core.Conversion).GetMethod("GetConverter", BindingFlags.Static | BindingFlags.NonPublic)!;
                var wrapper = (Blueprint41.Core.Conversion)lookup.Invoke(null, new object[] { typeof(DateTime?), typeof(long?) })!;
                Assert.That(wrapper.GetType().Name, Does.StartWith("ConversionInstance"));
                Func<object, object?> wrappedConverter = value => { callbackInvoked = true; return wrapper.Convert(value); };
                error = Assert.Throws<TargetInvocationException>(() => migration.Invoke(provider, new object[] { property, wrappedConverter, "signature", 100 }));
                Assert.That(error!.InnerException, Is.TypeOf(unsupportedProvider ? typeof(NotSupportedException) : typeof(InvalidOperationException)));
                Assert.That(callbackInvoked, Is.False);
            }
            finally
            {
                current.SetValue(model, null);
                typeof(DatastoreModel).GetProperty("IsRunningBatchedUpgradeScript", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(model, false);
            }
        }
    }
}
