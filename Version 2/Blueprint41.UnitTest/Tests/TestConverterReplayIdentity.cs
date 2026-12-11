using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Core;
using Blueprint41.TypeConversion;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [SetUpFixture]
    internal class ReplayIdentityRegistration
    {
        internal static readonly TestConverterReplayIdentity.ConfiguredConverter Registered = new TestConverterReplayIdentity.ConfiguredConverter { Version = "a" };

        [OneTimeSetUp]
        public void RegisterConverters()
        {
            Conversion.Register(Registered);
            Conversion.Register(new TestConverterReplayIdentity.UnidentifiedConverter());
        }
    }

    [TestFixture, NonParallelizable]
    internal class TestConverterReplayIdentity
    {
        internal struct Source { public int Value; }
        internal struct Target { public int Value; }
        internal struct UnknownSource { public int Value; }
        internal struct UnknownTarget { public int Value; }
        internal struct OperatorSource
        {
            public int Value;
            public static explicit operator OperatorTarget(OperatorSource value) => new OperatorTarget { Value = value.Value };
        }
        internal struct OperatorTarget { public int Value; }

        internal class ConfiguredConverter : Conversion<Source, Target>
        {
            public string? Version { get; set; }
            public override string? ReplayIdentity => Version;
            protected override Target Converter(Source value) => new Target { Value = value.Value + 1 };
        }

        internal class UnidentifiedConverter : Conversion<UnknownSource, UnknownTarget>
        {
            protected override UnknownTarget Converter(UnknownSource value) => new UnknownTarget { Value = value.Value };
        }

        private class ConfiguredStorage : StorageConversion<int, string>
        {
            public string? Version { get; set; }
            public override string? ReplayIdentity => Version;
            public override string ToStorage(int value) => value.ToString();
            public override int FromStorage(string value) => int.Parse(value);
        }

        private class DefaultStorage : StorageConversion<int, string>
        {
            public override string ToStorage(int value) => value.ToString();
            public override int FromStorage(string value) => int.Parse(value);
        }

        private static int ScriptWithoutExceptionHandler(int value) => value + 1;

        private static int ScriptWithExceptionHandler(int value)
        {
            try { return value + 1; }
            catch (Exception) { return value + 1; }
        }

        private static int ScriptWithExceptionFilter(int value)
        {
            try { return value + 1; }
            catch (Exception) when (value > 0) { return value + 1; }
        }

        private static int ScriptWithFinally(int value)
        {
            try { return value + 1; }
            finally { GC.KeepAlive(value); }
        }

        private static void UpgradeScriptIdentityMethod() { }

        private static void UpgradeScriptIdentityMethodWithParameter(int value) { }

        private class ConfiguredStringStorage : StorageConversion<string, string>
        {
            public string? Version { get; set; }
            public override string? ReplayIdentity => Version;
            public override string ToStorage(string value) => value;
            public override string FromStorage(string value) => value;
        }

        private static Conversion? Lookup(Type from, Type to) => (Conversion?)typeof(Conversion)
            .GetMethod("GetConverter", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, new object[] { from, to });

        private static string? Identity(object converter) => (string?)converter.GetType()
            .GetMethod("GetReplayIdentity", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(converter, null);

        [Test]
        public void OptInTracksConfigurationAndRejectsBlankOrUnregisteredInstances()
        {
            var registered = ReplayIdentityRegistration.Registered;
            try
            {
                registered.Version = "a";
                string? first = Identity(registered);
                Assert.That(first, Is.Not.Null.And.Contain("a"));
                Assert.That(Identity(new ConfiguredConverter { Version = "a" }), Is.Null);
                registered.Version = "b";
                Assert.That(Identity(registered), Is.Not.EqualTo(first));
                registered.Version = " ";
                Assert.That(Identity(registered), Is.Null);
                registered.Version = null;
                Assert.That(Identity(registered), Is.Null);
                Assert.That(Conversion<Source, Target>.Convert(new Source { Value = 4 }).Value, Is.EqualTo(5));
            }
            finally { registered.Version = "a"; }
        }

        [Test]
        public void NullableWrappersUseActualRegisteredDependencyAndTrackItsIdentity()
        {
            var registered = ReplayIdentityRegistration.Registered;
            var wrapper = Lookup(typeof(Source?), typeof(Target?))!;
            var sourceOnly = Lookup(typeof(Source?), typeof(Target))!;
            var targetOnly = Lookup(typeof(Source), typeof(Target?))!;
            try
            {
                registered.Version = "a";
                string? first = Identity(wrapper);
                Assert.That(first, Is.Not.Null.And.Contain(Identity(registered)));
                Assert.That(Identity(sourceOnly), Is.Not.Null.And.Not.EqualTo(first));
                Assert.That(Identity(targetOnly), Is.Not.Null.And.Not.EqualTo(first));
                registered.Version = "b";
                Assert.That(Identity(wrapper), Is.Not.EqualTo(first));
                registered.Version = null;
                Assert.That(Identity(wrapper), Is.Null);
                Assert.That(Conversion<Source?, Target?>.Convert(new Source { Value = 2 })!.Value.Value, Is.EqualTo(3));
                Assert.That(Conversion<Source?, Target?>.Convert(null), Is.Null);
            }
            finally { registered.Version = "a"; }
        }

        [Test]
        public void GeneratedConversionsAndUnknownDependenciesFailClosed()
        {
            Assert.That(Identity(Lookup(typeof(UnknownSource), typeof(UnknownTarget))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(UnknownSource?), typeof(UnknownTarget?))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(int), typeof(string))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(int?), typeof(string))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(List<object>), typeof(List<int>))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(OperatorSource), typeof(OperatorTarget))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(OperatorSource?), typeof(OperatorTarget?))!), Is.Null);
            Assert.That(Conversion<OperatorSource, OperatorTarget>.Convert(new OperatorSource { Value = 9 }).Value, Is.EqualTo(9));
            Assert.That(Conversion<int, string>.Convert(42), Is.EqualTo("42"));
        }

        [Test]
        public void StorageIdentityIsExplicitAndIncludesConverterType()
        {
            Assert.That(Identity(new DefaultStorage()), Is.Null);
            var configured = new ConfiguredStorage { Version = "one" };
            string? first = Identity(configured);
            Assert.That(first, Is.Not.Null);
            configured.Version = "two";
            Assert.That(Identity(configured), Is.Not.EqualTo(first));
            configured.Version = " ";
            Assert.That(Identity(configured), Is.Null);
            Assert.That(configured.FromStorage(configured.ToStorage(123)), Is.EqualTo(123));
            Assert.That(Identity(new DecimalToLongStorageConversion()), Is.Not.Null);
            Assert.That(Identity(new GuidToStringStorageConversion()), Is.Not.Null);
            Assert.That(Identity(new DateTimeToLongStorageConversion()), Is.Null);
        }

        [Test]
        public void BatchedScriptBodyFingerprintIncludesExceptionHandlingMetadata()
        {
            MethodInfo fingerprint = typeof(Blueprint41.Persistence.PersistenceProvider).GetMethod("GetConversionScriptBodyFingerprint", BindingFlags.Static | BindingFlags.NonPublic)!;
            MethodInfo plain = typeof(TestConverterReplayIdentity).GetMethod(nameof(ScriptWithoutExceptionHandler), BindingFlags.Static | BindingFlags.NonPublic)!;
            MethodInfo handled = typeof(TestConverterReplayIdentity).GetMethod(nameof(ScriptWithExceptionHandler), BindingFlags.Static | BindingFlags.NonPublic)!;
            MethodInfo filtered = typeof(TestConverterReplayIdentity).GetMethod(nameof(ScriptWithExceptionFilter), BindingFlags.Static | BindingFlags.NonPublic)!;
            MethodInfo finalized = typeof(TestConverterReplayIdentity).GetMethod(nameof(ScriptWithFinally), BindingFlags.Static | BindingFlags.NonPublic)!;
            Assert.That(plain.GetMethodBody()!.ExceptionHandlingClauses, Is.Empty);
            Assert.That(handled.GetMethodBody()!.ExceptionHandlingClauses, Is.Not.Empty);
            Assert.That(filtered.GetMethodBody()!.ExceptionHandlingClauses.Any(clause => clause.Flags == ExceptionHandlingClauseOptions.Filter), Is.True);
            Assert.That(finalized.GetMethodBody()!.ExceptionHandlingClauses.Any(clause => clause.Flags == ExceptionHandlingClauseOptions.Finally), Is.True);

            string plainFingerprint = (string)fingerprint.Invoke(null, new object[] { plain })!;
            string handledFingerprint = (string)fingerprint.Invoke(null, new object[] { handled })!;
            string filteredFingerprint = (string)fingerprint.Invoke(null, new object[] { filtered })!;
            string finallyFingerprint = (string)fingerprint.Invoke(null, new object[] { finalized })!;
            Assert.That(fingerprint.Invoke(null, new object[] { handled }), Is.EqualTo(handledFingerprint));
            Assert.That(handledFingerprint, Is.Not.EqualTo(plainFingerprint));
            Assert.That(filteredFingerprint, Is.Not.EqualTo(plainFingerprint));
            Assert.That(finallyFingerprint, Is.Not.EqualTo(plainFingerprint));
        }

        [Test]
        public void BatchedScriptFingerprintTracksExecutionModeAndSignature()
        {
            var model = new Blueprint41.UnitTest.DataStore.MockModel();
            Type scriptType = typeof(DatastoreModel).GetNestedType("UpgradeScript", BindingFlags.NonPublic)!;
            MethodInfo identity = typeof(TestConverterReplayIdentity).GetMethod(nameof(UpgradeScriptIdentityMethod), BindingFlags.Static | BindingFlags.NonPublic)!;
            object schema = Activator.CreateInstance(scriptType, new object[] { (Action)UpgradeScriptIdentityMethod, 1L, 2L, 3L, "Script" })!;
            object batched = Activator.CreateInstance(scriptType, new object[] { (Action)UpgradeScriptIdentityMethod, 1L, 2L, 3L, "Script" })!;
            object dataMigration = Activator.CreateInstance(scriptType, new object[] { (Action)UpgradeScriptIdentityMethod, 1L, 2L, 3L, "Script" })!;
            object differentSignature = Activator.CreateInstance(scriptType, new object[] { (Action)UpgradeScriptIdentityMethod, 1L, 2L, 3L, "Script" })!;
            scriptType.GetProperty("IsBatched", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(batched, true);
            scriptType.GetProperty("IsDataMigration", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dataMigration, true);
            scriptType.GetProperty("IdentityMethod", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(differentSignature,
                typeof(TestConverterReplayIdentity).GetMethod(nameof(UpgradeScriptIdentityMethodWithParameter), BindingFlags.Static | BindingFlags.NonPublic)!);
            MethodInfo getIdentity = typeof(Blueprint41.Persistence.PersistenceProvider).GetMethod("GetConversionScriptIdentity", BindingFlags.Instance | BindingFlags.NonPublic)!;

            var schemaIdentity = ((string Version, string Fingerprint))getIdentity.Invoke(model.PersistenceProvider, new[] { schema })!;
            var batchedIdentity = ((string Version, string Fingerprint))getIdentity.Invoke(model.PersistenceProvider, new[] { batched })!;
            var dataMigrationIdentity = ((string Version, string Fingerprint))getIdentity.Invoke(model.PersistenceProvider, new[] { dataMigration })!;
            var signatureIdentity = ((string Version, string Fingerprint))getIdentity.Invoke(model.PersistenceProvider, new[] { differentSignature })!;
            Assert.That(identity.GetParameters(), Is.Empty);
            Assert.That(schemaIdentity.Version, Is.EqualTo(batchedIdentity.Version));
            Assert.That(schemaIdentity.Fingerprint, Is.Not.EqualTo(batchedIdentity.Fingerprint));
            Assert.That(schemaIdentity.Fingerprint, Is.Not.EqualTo(dataMigrationIdentity.Fingerprint));
            Assert.That(schemaIdentity.Fingerprint, Is.Not.EqualTo(signatureIdentity.Fingerprint));
        }

        [Test]
        public void BatchedMigrationSignatureTracksCollectionPolicyAndRejectsMissingIdentity()
        {
            var model = new Blueprint41.UnitTest.DataStore.MockModel();
            Property property = model.Entities.New("ReplaySignatures").AddProperty("Values", typeof(List<string>)).Properties["Values"];
            var provider = model.PersistenceProvider;
            MethodInfo signature = typeof(Blueprint41.Persistence.PersistenceProvider).GetMethod("GetBatchedConversionSignature", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var target = new ConfiguredStringStorage { Version = "one" };
            object?[] arguments = { property, typeof(List<string>), typeof(List<string>), null, target, null };
            string first = (string)signature.Invoke(provider, arguments)!;
            Assert.That(signature.Invoke(provider, arguments), Is.EqualTo(first));
            target.Version = "two";
            Assert.That(signature.Invoke(provider, arguments), Is.Not.EqualTo(first));
            target.Version = null;
            var error = Assert.Throws<TargetInvocationException>(() => signature.Invoke(provider, arguments));
            Assert.That(error!.InnerException, Is.TypeOf<NotSupportedException>());
            Assert.That(error.InnerException!.Message, Does.Contain("stable replay identity"));
        }

        [Test]
        public void BatchedMigrationSignatureTracksSchemaAndAffectedLabels()
        {
            var model = new Blueprint41.UnitTest.DataStore.MockModel();
            Entity parent = model.Entities.New("ReplaySchema").AddProperty("Value", typeof(string), true, IndexType.Unique);
            Property property = parent.Properties["Value"];
            var provider = model.PersistenceProvider;
            MethodInfo signature = typeof(Blueprint41.Persistence.PersistenceProvider).GetMethod("GetBatchedConversionSignature", BindingFlags.Instance | BindingFlags.NonPublic)!;
            object?[] arguments = { property, typeof(string), typeof(string), null, new ConfiguredStringStorage { Version = "one" }, null };
            string original = (string)signature.Invoke(provider, arguments)!;
            Entity child = model.Entities.New("ReplaySchemaChild", parent);
            string withChild = (string)signature.Invoke(provider, arguments)!;
            Assert.That(withChild, Is.Not.EqualTo(original));
            child.Abstract();
            Assert.That(signature.Invoke(provider, arguments), Is.Not.EqualTo(withChild));
            child.Abstract(false);
            Assert.That(signature.Invoke(provider, arguments), Is.EqualTo(withChild));
            provider.NodePropertyFeatures.Unique = !provider.NodePropertyFeatures.Unique;
            Assert.That(signature.Invoke(provider, arguments), Is.Not.EqualTo(withChild));
        }

        [Test]
        public void SupportedBuiltInsAndNullableWrappersHaveStableIdentities()
        {
            var scalar = Lookup(typeof(decimal), typeof(long))!;
            var nullable = Lookup(typeof(decimal?), typeof(long?))!;
            Assert.That(Identity(scalar), Is.Not.Null);
            Assert.That(Identity(nullable), Does.Contain(Identity(scalar)));
            Assert.That(Identity(Lookup(typeof(Guid), typeof(string))!), Is.Not.Null);
            Assert.That(Identity(Lookup(typeof(DateTime), typeof(long))!), Is.Null);
            Assert.That(Identity(Lookup(typeof(DateTime?), typeof(long?))!), Is.Null);
        }
    }
}
