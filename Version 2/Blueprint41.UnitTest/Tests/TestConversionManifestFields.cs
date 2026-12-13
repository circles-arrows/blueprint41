using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    internal class TestConversionManifestFields
    {
        private static readonly Type RecoveryType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.IdempotentBatchRecovery", true)!;
        private static object? Invoke(string method, params object?[] args)
        {
            try
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
                MethodInfo target = RecoveryType.GetMethod(method, flags)!;
                return target.Invoke(null, args);
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }

        [Test]
        public void UnknownOperationFieldIsRejectedByCurrentManifest()
        {
            string version = "1.2.3";
            string identity = (string)Invoke("ConversionIdentity", version, 1)!;
            string key = (string)Invoke("Hash", identity)!;
            var manifest = new Dictionary<string, object>
            {
                ["conversionFormat"] = "v3",
                ["conversionPrefix"] = "0123456789abcdef0123456789abcdef",
                ["conversionVersion"] = version,
                ["conversionFingerprint"] = "fingerprint",
                ["conversionCount"] = 1L,
                ["conversion_" + key + "_identity"] = identity,
                ["conversion_" + key + "_signature"] = "signature",
                ["conversion_" + key + "_phase"] = "Done"
            };
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 2L)!, Is.Empty);
            Assert.That((List<string>)Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L)!, Has.Count.EqualTo(8));
            Assert.DoesNotThrow(() => Invoke("ValidateReplayManifest", manifest, version, "fingerprint", 1));
            manifest["conversion_" + key + "_unknown"] = "unexpected";
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
        }

        [Test]
        public void FieldForUnknownOperationIsRejected()
        {
            string identity = (string)Invoke("ConversionIdentity", "1.2.3", 1)!;
            string key = (string)Invoke("Hash", identity)!;
            string other = (string)Invoke("Hash", (string)Invoke("ConversionIdentity", "1.2.3", 2)!)!;
            var manifest = new Dictionary<string, object>
            {
                ["conversionFormat"] = "v3", ["conversionPrefix"] = "0123456789abcdef0123456789abcdef", ["conversionVersion"] = "1.2.3",
                ["conversionFingerprint"] = "fingerprint", ["conversionCount"] = 1L,
                ["conversion_" + key + "_identity"] = identity, ["conversion_" + key + "_signature"] = "signature",
                ["conversion_" + key + "_phase"] = "Done", ["conversion_" + other + "_phase"] = "Done"
            };
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
        }
    }
}
