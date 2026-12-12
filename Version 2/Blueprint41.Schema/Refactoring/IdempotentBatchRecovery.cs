using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

using Blueprint41.Persistence;

namespace Blueprint41.Refactoring
{
    internal sealed class IdempotentBatchRecovery
    {
        private readonly UpgradeLock upgradeLock;
        internal readonly Dictionary<string, int> ConversionSequences = new Dictionary<string, int>(StringComparer.Ordinal);
        internal bool HasConversionProgress { get; set; }

        internal IdempotentBatchRecovery(UpgradeLock upgradeLock)
        {
            this.upgradeLock = upgradeLock;
        }

        internal void BeginBatchedScript(string scriptIdentity, string scriptFingerprint)
        {
            ParseScriptVersion(scriptIdentity);
            if (string.IsNullOrWhiteSpace(scriptFingerprint))
                throw new ArgumentException("A batched script fingerprint is required.", nameof(scriptFingerprint));

            upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
            {
                if (properties.Keys.Any(IsConversionProgressProperty))
                    ValidateReplayScript(properties, scriptIdentity, scriptFingerprint);
                else
                    transaction.Run("MATCH (n:BP41DbUpgradeLock {key: $key}) SET n.conversionFormat = 'v3', n.conversionPrefix = $prefix, n.conversionVersion = $version, n.conversionFingerprint = $fingerprint",
                        new Dictionary<string, object?> { ["key"] = UpgradeLock.Key, ["prefix"] = Guid.NewGuid().ToString("N"), ["version"] = scriptIdentity, ["fingerprint"] = scriptFingerprint }).Consume();
                return true;
            }, "starting a batched script");
            HasConversionProgress = true;
        }

        internal (string OperationKey, string TemporaryProperty, string? Phase, bool IsNew) GetConversionProgress(string scriptIdentity, string scriptFingerprint, string signature)
        {
            ParseScriptVersion(scriptIdentity);
            if (string.IsNullOrWhiteSpace(scriptFingerprint))
                throw new ArgumentException("A conversion script fingerprint is required.", nameof(scriptFingerprint));
            if (string.IsNullOrWhiteSpace(signature))
                throw new ArgumentException("A conversion signature is required.", nameof(signature));

            ConversionSequences.TryGetValue(scriptIdentity, out int sequence);
            sequence++;
            ConversionSequences[scriptIdentity] = sequence;

            string identity = ConversionIdentity(scriptIdentity, sequence);
            string operationKey = Hash(identity);
            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string proposedPrefix = Guid.NewGuid().ToString("N");

            (string Prefix, string? Version, string? Fingerprint, long? Count, string? StoredIdentity, string? StoredSignature, string? Phase) state =
                upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
                {
                    if (properties.Keys.Any(IsConversionProgressProperty))
                        ValidateReplayScript(properties, scriptIdentity, scriptFingerprint);
                    Record record = transaction.Run($$"""
                        MATCH (n:BP41DbUpgradeLock {key: $key})
                        SET n.conversionFormat = 'v3', n.conversionPrefix = coalesce(n.conversionPrefix, $prefix),
                            n.conversionVersion = coalesce(n.conversionVersion, $version),
                            n.conversionFingerprint = coalesce(n.conversionFingerprint, $fingerprint)
                        RETURN n.conversionPrefix AS Prefix, n.conversionVersion AS Version,
                            n.conversionFingerprint AS Fingerprint, n.conversionCount AS Count, n.{{identityProperty}} AS Identity,
                            n.{{signatureProperty}} AS Signature, n.{{phaseProperty}} AS Phase
                        """, new Dictionary<string, object?> { ["key"] = UpgradeLock.Key, ["prefix"] = proposedPrefix, ["version"] = scriptIdentity, ["fingerprint"] = scriptFingerprint }).ToList().Single();
                    return (record["Prefix"].As<string>(), record["Version"].As<string?>(), record["Fingerprint"].As<string?>(), record["Count"].As<long?>(), record["Identity"].As<string?>(), record["Signature"].As<string?>(), record["Phase"].As<string?>());
                }, "reading conversion progress");

            if (state.Prefix.Length != 32 || !state.Prefix.All(Uri.IsHexDigit))
                throw new InvalidOperationException("The persisted conversion temporary-property prefix is invalid.");
            ValidateScriptIdentity(scriptIdentity, scriptFingerprint, state.Version, state.Fingerprint);
            HasConversionProgress = true;

            bool isNew = ValidateConversionOperation(identity, signature, sequence, state.Count ?? 0, state.StoredIdentity, state.StoredSignature, state.Phase);
            return (operationKey, "__bp41c_" + state.Prefix + "_" + operationKey, state.Phase, isNew);
        }

        internal void StartConversion(string operationKey, string scriptIdentity, string scriptFingerprint, string signature)
        {
            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string identity = ConversionIdentity(scriptIdentity, ConversionSequences[scriptIdentity]);

            upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
            {
                properties.TryGetValue("conversionVersion", out object? version);
                properties.TryGetValue("conversionFingerprint", out object? fingerprint);
                properties.TryGetValue("conversionCount", out object? count);
                ValidateScriptIdentity(scriptIdentity, scriptFingerprint, version.As<string?>(), fingerprint.As<string?>());
                if ((count.As<long?>() ?? 0) != ConversionSequences[scriptIdentity] - 1)
                    throw new InvalidOperationException("The persisted conversion sequence has changed.");
                if (properties.ContainsKey(identityProperty) || properties.ContainsKey(signatureProperty) || properties.ContainsKey(phaseProperty))
                    throw new InvalidOperationException("Conversion progress changed while the operation was being initialized.");

                transaction.Run($$"""
                    MATCH (n:BP41DbUpgradeLock {key: $key})
                    SET n.{{identityProperty}} = $identity, n.{{signatureProperty}} = $signature, n.{{phaseProperty}} = 'Phase1',
                        n.conversionCount = $count
                    """, new Dictionary<string, object?> { ["key"] = UpgradeLock.Key, ["identity"] = identity, ["signature"] = signature, ["count"] = ConversionSequences[scriptIdentity] }).Consume();
                return true;
            }, "starting a conversion");
        }

        internal void SetConversionPhase(string operationKey, string scriptIdentity, string signature, string phase)
        {
            if (phase is not "Phase2" and not "Done")
                throw new ArgumentOutOfRangeException(nameof(phase));

            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string identity = ConversionIdentity(scriptIdentity, ConversionSequences[scriptIdentity]);

            upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
            {
                properties.TryGetValue(identityProperty, out object? storedIdentity);
                properties.TryGetValue(signatureProperty, out object? storedSignature);
                properties.TryGetValue(phaseProperty, out object? storedPhase);
                if (!string.Equals(storedIdentity.As<string?>(), identity, StringComparison.Ordinal) ||
                    !string.Equals(storedSignature.As<string?>(), signature, StringComparison.Ordinal))
                    throw new InvalidOperationException("Persisted conversion progress no longer matches the active operation.");

                string currentPhase = storedPhase.As<string>()!;
                ValidatePhaseTransition(currentPhase, phase);
                if (currentPhase != phase)
                    transaction.Run($"MATCH (n:BP41DbUpgradeLock {{key: $key}}) SET n.{phaseProperty} = $phase", new Dictionary<string, object?> { ["key"] = UpgradeLock.Key, ["phase"] = phase }).Consume();
                return true;
            }, "advancing a conversion phase");
        }

        internal void ValidateConversionScriptIdentity(string scriptIdentity, string scriptFingerprint)
        {
            upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
            {
                ValidateReplayScript(properties, scriptIdentity, scriptFingerprint);
                return true;
            }, "validating conversion script identity");
        }

        internal void ValidateConversionReplay(string scriptIdentity, string scriptFingerprint)
        {
            upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
            {
                ConversionSequences.TryGetValue(scriptIdentity, out int replayedCount);
                ValidateReplayManifest(properties, scriptIdentity, scriptFingerprint, replayedCount);
                return true;
            }, "validating conversion replay");
        }

        internal void ReconcileConversionProgress(bool requireCommitted = false)
        {
            bool remaining = upgradeLock.WithOwnedProgressTransaction((transaction, properties) =>
            {
                if (!properties.Keys.Any(IsConversionProgressProperty))
                    return false;

                List<Record> versions = transaction.Run("MATCH (n:RefactorVersion) RETURN n.Major AS Major, n.Minor AS Minor, n.Patch AS Patch").ToList();
                if (versions.Count > 1)
                    throw new InvalidOperationException("The database contains multiple RefactorVersion nodes.");
                long? major = versions.Count == 0 ? null : versions[0]["Major"].As<long?>();
                long? minor = versions.Count == 0 ? null : versions[0]["Minor"].As<long?>();
                long? patch = versions.Count == 0 ? null : versions[0]["Patch"].As<long?>();
                List<string> removable = GetCommittedConversionProgress(properties, major, minor, patch);
                if (removable.Count == 0)
                {
                    if (requireCommitted)
                        throw new InvalidOperationException("Conversion progress is not proven committed; it cannot be cleared.");
                    return true;
                }

                transaction.Run("MATCH (n:BP41DbUpgradeLock {key: $key}) REMOVE " + string.Join(", ", removable.Select(name => "n." + name)), new Dictionary<string, object?> { ["key"] = UpgradeLock.Key }).Consume();
                return false;
            }, "reconciling conversion progress");
            HasConversionProgress = remaining;
            if (!remaining)
                ConversionSequences.Clear();
        }

        internal static bool IsConversionProgressProperty(string name)
        {
            return name == "conversionFormat" || name == "conversionPrefix" || name == "conversionVersion" || name == "conversionFingerprint" || name == "conversionCount" || name.StartsWith("conversion_", StringComparison.Ordinal);
        }

        internal static List<string> GetCommittedConversionProgress(IReadOnlyDictionary<string, object> properties, long? major, long? minor, long? patch)
        {
            List<string> keys = properties.Keys.Where(IsConversionProgressProperty).ToList();
            if (keys.Count == 0)
                return keys;
            if (!properties.TryGetValue("conversionFormat", out object? format) || !Equals(format, "v3"))
                throw new InvalidOperationException("The persisted conversion progress format is unsupported. Delete and recreate the affected development or test database before upgrading.");
            if (!properties.TryGetValue("conversionVersion", out object? versionValue) || versionValue is not string version ||
                !properties.TryGetValue("conversionFingerprint", out object? fingerprintValue) || fingerprintValue is not string fingerprint || string.IsNullOrWhiteSpace(fingerprint) ||
                !properties.TryGetValue("conversionPrefix", out object? prefixValue) || prefixValue is not string prefix || prefix.Length != 32 || !prefix.All(Uri.IsHexDigit))
                throw new InvalidOperationException("Conversion progress has missing or unrecognized script metadata; manual recovery is required.");

            (long Major, long Minor, long Patch) progressVersion = ParseScriptVersion(version);
            long count = 0;
            if (properties.TryGetValue("conversionCount", out object? countValue) && (countValue is not long value || (count = value) < 1))
                throw new InvalidOperationException("The persisted conversion count is invalid.");
            if (count > int.MaxValue)
                throw new InvalidOperationException("The persisted conversion manifest is incomplete or contains unrecognized entries.");

            long expectedKeys = 4 + (count > 0 ? 1 : 0) + count * 3;
            bool allDone = true;
            for (int sequence = 1; sequence <= count; sequence++)
            {
                string identity = ConversionIdentity(version, sequence);
                string operationKey = Hash(identity);
                if (!properties.TryGetValue(ProgressProperty(operationKey, "identity"), out object? id) || !Equals(id, identity) ||
                    !properties.TryGetValue(ProgressProperty(operationKey, "signature"), out object? signature) || signature is not string text || string.IsNullOrWhiteSpace(text) ||
                    !properties.TryGetValue(ProgressProperty(operationKey, "phase"), out object? phaseValue) || phaseValue is not string phase ||
                    (phase != "Phase1" && phase != "Phase2" && phase != "Done"))
                    throw new InvalidOperationException("The persisted conversion manifest is missing or has invalid operations.");
                allDone &= phase == "Done";
            }
            if (keys.Count != expectedKeys)
                throw new InvalidOperationException("The persisted conversion manifest is incomplete or contains unrecognized entries.");

            if (major is null && minor is null && patch is null)
                return new List<string>();
            if (major is null || minor is null || patch is null)
                throw new InvalidOperationException("The RefactorVersion node has an invalid or incomplete script version.");
            if ((major.Value, minor.Value, patch.Value).CompareTo(progressVersion) < 0)
                return new List<string>();
            if (!allDone)
                throw new InvalidOperationException("A committed script has incomplete conversion progress; manual recovery is required.");
            return keys;
        }

        internal static void ValidateReplayScript(IReadOnlyDictionary<string, object> properties, string version, string fingerprint)
        {
            ParseScriptVersion(version);
            if (!properties.Keys.Any(IsConversionProgressProperty))
                throw new InvalidOperationException("Conversion progress is missing for the replayed script.");
            GetCommittedConversionProgress(properties, null, null, null);
            ValidateScriptIdentity(version, fingerprint, properties["conversionVersion"] as string, properties["conversionFingerprint"] as string);
        }

        internal static void ValidateReplayManifest(IReadOnlyDictionary<string, object> properties, string version, string fingerprint, int replayedCount)
        {
            ParseScriptVersion(version);
            List<string> progress = properties.Keys.Where(IsConversionProgressProperty).ToList();
            if (progress.Count == 0)
            {
                if (replayedCount != 0)
                    throw new InvalidOperationException("Conversion progress is missing for the replayed script.");
                return;
            }
            ValidateReplayScript(properties, version, fingerprint);
            long count = properties.TryGetValue("conversionCount", out object? value) ? (long)value : 0;
            if (replayedCount != count)
                throw new InvalidOperationException("The replayed script has missing or additional conversion operations.");
            for (int sequence = 1; sequence <= count; sequence++)
            {
                string key = Hash(ConversionIdentity(version, sequence));
                if (!Equals(properties[ProgressProperty(key, "phase")], "Done"))
                    throw new InvalidOperationException("The replayed script has an incomplete conversion operation.");
            }
        }

        internal static void ValidatePhaseTransition(string currentPhase, string phase)
        {
            bool valid = (phase == "Phase2" && (currentPhase == "Phase1" || currentPhase == "Phase2")) ||
                (phase == "Done" && (currentPhase == "Phase2" || currentPhase == "Done"));
            if (!valid)
                throw new InvalidOperationException($"Invalid conversion phase transition from '{currentPhase}' to '{phase}'.");
        }

        internal static bool ValidateConversionOperation(string identity, string signature, int sequence, long count, string? storedIdentity, string? storedSignature, string? phase)
        {
            if (storedIdentity is null)
            {
                if (storedSignature is not null || phase is not null || sequence != count + 1)
                    throw new InvalidOperationException("The persisted conversion operation is missing or incomplete.");
                return true;
            }
            if (sequence > count || !string.Equals(storedIdentity, identity, StringComparison.Ordinal) || !string.Equals(storedSignature, signature, StringComparison.Ordinal))
                throw new InvalidOperationException("The persisted conversion identity or signature does not match the replayed operation.");
            if (phase is not "Phase1" and not "Phase2" and not "Done")
                throw new InvalidOperationException("The persisted conversion phase is invalid.");
            return false;
        }

        internal static string ConversionIdentity(string scriptVersion, int sequence)
        {
            ParseScriptVersion(scriptVersion);
            if (sequence < 1)
                throw new ArgumentOutOfRangeException(nameof(sequence));
            return scriptVersion + "#" + sequence.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        internal static void ValidateScriptIdentity(string version, string fingerprint, string? storedVersion, string? storedFingerprint)
        {
            if (!string.Equals(version, storedVersion, StringComparison.Ordinal) || !string.Equals(fingerprint, storedFingerprint, StringComparison.Ordinal))
                throw new InvalidOperationException("Persisted conversion script version or fingerprint does not match the replayed script.");
        }

        internal static (long Major, long Minor, long Patch) ParseScriptVersion(string value)
        {
            string[] parts = value?.Split('.') ?? Array.Empty<string>();
            if (parts.Length != 3 || !long.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long major) ||
                !long.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long minor) ||
                !long.TryParse(parts[2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long patch) ||
                value != $"{major}.{minor}.{patch}")
                throw new InvalidOperationException("The persisted conversion script version is invalid.");
            return (major, minor, patch);
        }

        internal static string ProgressProperty(string operationKey, string suffix)
        {
            if (operationKey.Length != 24 || !operationKey.All(Uri.IsHexDigit))
                throw new ArgumentException("Invalid conversion operation key.", nameof(operationKey));
            return "conversion_" + operationKey + "_" + suffix;
        }

        internal static string Hash(string value)
        {
            using SHA256 sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(Encoding.UTF8.GetBytes(value)), 0, 12).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
