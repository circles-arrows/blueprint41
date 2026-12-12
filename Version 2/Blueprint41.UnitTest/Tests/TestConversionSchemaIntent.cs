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
        private static readonly Type RecoveryType = typeof(DatastoreModel).Assembly.GetType("Blueprint41.Refactoring.IdempotentBatchRecovery", true)!;
        private static string Encode(string value) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value));
        private static string Intent => "v1:" + Encode("indexes-v1\n" + Encode("Person") + ":" + Encode("Name") + "\n" + Encode("Person_Name_RangeIndex"));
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
        public void SchemaIntentIsRejectedByCurrentManifest()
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
            manifest["conversion_" + key + "_schema"] = Intent;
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
                ["conversionFormat"] = "v3", ["conversionPrefix"] = "0123456789abcdef0123456789abcdef", ["conversionVersion"] = "1.2.3",
                ["conversionFingerprint"] = "fingerprint", ["conversionCount"] = 1L,
                ["conversion_" + key + "_identity"] = identity, ["conversion_" + key + "_signature"] = "signature",
                ["conversion_" + key + "_phase"] = "Done", ["conversion_" + other + "_schema"] = Intent
            };
            Assert.Throws<InvalidOperationException>(() => Invoke("GetCommittedConversionProgress", manifest, 1L, 2L, 3L));
        }

            }
        }
