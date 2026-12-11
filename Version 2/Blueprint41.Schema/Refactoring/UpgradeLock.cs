using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

using Blueprint41.Config;
using Blueprint41.Persistence;
using Blueprint41.Refactoring.Schema;

namespace Blueprint41.Refactoring
{
    internal sealed class UpgradeLock
    {
        private const string Label = "BP41DbUpgradeLock";
        private const string Key = "upgrade";
        private static readonly AsyncLocal<UpgradeLock?> current = new AsyncLocal<UpgradeLock?>();
        private readonly DatastoreModel model;
        private readonly string owner = Guid.NewGuid().ToString("N");
        private readonly long leaseMilliseconds;
        private readonly TimeSpan waitTimeout;
        private readonly bool allowTakeover;
        private readonly Dictionary<string, int> conversionSequences = new Dictionary<string, int>(StringComparer.Ordinal);
        private bool hasConversionProgress;
        private bool commitOutcomeUncertain;

        internal bool HasConversionProgress => hasConversionProgress;

        internal UpgradeLock(DatastoreModel model)
        {
            this.model = model;
            AdvancedConfig? config = model.PersistenceProvider.AdvancedConfig;
            TimeSpan lease = config?.UpgradeLockLeaseDuration ?? TimeSpan.FromMinutes(30);
            waitTimeout = config?.UpgradeLockWaitTimeout ?? TimeSpan.FromHours(1);
            allowTakeover = config?.AllowExpiredUpgradeLockTakeover ?? false;
            
            if (lease.TotalMilliseconds < 1)
                throw new ArgumentOutOfRangeException(nameof(AdvancedConfig.UpgradeLockLeaseDuration), "The upgrade lock lease must be at least one millisecond.");

            if (waitTimeout <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(AdvancedConfig.UpgradeLockWaitTimeout), "The upgrade lock wait timeout must be positive.");

            leaseMilliseconds = (long)lease.TotalMilliseconds;
        }

        internal static UpgradeLock? CurrentFor(DatastoreModel model)
        {
            UpgradeLock? value = current.Value;
            return value is not null && ReferenceEquals(value.model, model) ? value : null;
        }

        internal void Acquire()
        {
            ThrowIfCommitOutcomeUncertain();
            if (current.Value is not null)
                throw new InvalidOperationException("Nested database upgrades are not supported.");

            if (model.PersistenceProvider.IsMemgraph)
                EnsureTransactionalStorage();

            EnsureConstraint();
            EnsureMarker();

            Stopwatch elapsed = Stopwatch.StartNew();
            bool logged = false;
            while (true)
            {
                string state = Change("acquire");
                if (state == "acquired")
                {
                    current.Value = this;
                    try
                    {
                        ReconcileConversionProgress();
                        return;
                    }
                    catch
                    {
                        current.Value = null;
                        throw;
                    }
                }

                if (state == "expired")
                    throw new InvalidOperationException("The database upgrade marker has expired. The previous upgrade may have partially committed. Stop all instances and outstanding work, then inspect the database and restore the backup if necessary.");

                if (elapsed.Elapsed >= waitTimeout)
                    throw new TimeoutException("Timed out waiting for another instance to finish the database upgrade.");

                if (!logged)
                {
                    model.Parser.Log("Waiting for another instance to finish the database upgrade.");
                    logged = true;
                }

                Thread.Sleep(250);
            }
        }

        internal void MarkCommitOutcomeUncertain() => commitOutcomeUncertain = true;

        private void ThrowIfCommitOutcomeUncertain()
        {
            if (commitOutcomeUncertain)
                throw new InvalidOperationException("The upgrade transaction commit failed after submission, so the outcome is uncertain. Further upgrade operations are disabled; stop all instances and outstanding database work, then inspect the database and restore the verified backup if necessary.");
        }

        internal void Renew()
        {
            ThrowIfCommitOutcomeUncertain();
            if (Change("renew") != "acquired")
                throw new InvalidOperationException("Database upgrade ownership was lost. The upgrade may have partially committed; stop all instances and outstanding work and inspect the database before recovery.");
        }

        internal void Complete()
        {
            ThrowIfCommitOutcomeUncertain();
            if (hasConversionProgress)
                ReconcileConversionProgress(requireCommitted: true);
            if (Change("complete") != "completed")
                throw new InvalidOperationException("Database upgrade ownership was lost before completion. The upgrade may have partially committed; stop all instances and outstanding work and inspect the database before recovery.");
        }

        internal void Detach()
        {
            if (ReferenceEquals(current.Value, this))
                current.Value = null;
        }

        private DriverSession NewSession()
        {
            return model.PersistenceProvider.Driver.Session(config =>
            {
                if (model.PersistenceProvider.Database is not null)
                    config.WithDatabase(model.PersistenceProvider.Database);

                config.WithDefaultAccessMode(AccessMode.Write);
            });
        }

        private void EnsureTransactionalStorage()
        {
            using (DriverSession session = NewSession())
            {
                List<Record> records = session.Run("SHOW STORAGE INFO").ToList();

                Record? mode = records.FirstOrDefault(record => record["storage info"].As<string>() == "storage_mode");
                if (mode is null && records.Any(record => record["storage info"].As<string>() == "global_storage_mode"))
                    mode = session.Run("SHOW STORAGE INFO ON CURRENT DATABASE").ToList().FirstOrDefault(record => record["storage info"].As<string>() == "storage_mode");

                string? value = mode?["value"].As<string>();
                if (value != "IN_MEMORY_TRANSACTIONAL" && value != "ON_DISK_TRANSACTIONAL")
                    throw new InvalidOperationException($"Database upgrade coordination requires Memgraph transactional storage; observed storage mode: {value ?? "unknown"}.");
            }
        }

        private void SetMarkerIsolation(DriverSession session)
        {
            if (model.PersistenceProvider.IsMemgraph)
                session.Run("SET NEXT TRANSACTION ISOLATION LEVEL SNAPSHOT ISOLATION").Consume();
        }

        private bool HasConstraint()
        {
            PersistenceProvider provider = model.PersistenceProvider;
            using (DriverSession session = NewSession())
            {
                string query = provider.IsMemgraph ? "SHOW CONSTRAINT INFO" : provider.Major >= 5 ? "SHOW CONSTRAINTS" : "CALL db.constraints()";
                foreach (Record record in session.Run(query).ToList())
                {
                    var values = record.Keys.ToDictionary(key => key, key => record[key]);
                    if (!provider.IsMemgraph && provider.Major < 5 && values["description"].As<string>().IndexOf(Label, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    ConstraintInfo constraint = provider.IsMemgraph
                        ? new ConstraintInfo_MemgraphV1(values, provider)
                        : provider.Major >= 5 ? new ConstraintInfo_Neo4jV5(values, provider) : new ConstraintInfo(values, provider);

                    if (constraint.IsUnique && constraint.Entity is not null && constraint.Field is not null &&
                        constraint.Entity.Count == 1 && constraint.Entity[0] == Label && constraint.Field.Count == 1 && constraint.Field[0] == "key")
                        return true;
                }
                return false;
            }
        }

        private void EnsureConstraint()
        {
            if (HasConstraint())
                return;

            string query = model.PersistenceProvider.IsMemgraph
                ? "CREATE CONSTRAINT ON (n:BP41DbUpgradeLock) ASSERT n.key IS UNIQUE"
                : model.PersistenceProvider.Major >= 5
                    ? "CREATE CONSTRAINT FOR (n:BP41DbUpgradeLock) REQUIRE n.key IS UNIQUE"
                    : "CREATE CONSTRAINT ON (n:BP41DbUpgradeLock) ASSERT n.key IS UNIQUE";

            Stopwatch elapsed = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    using (DriverSession session = NewSession())
                        session.Run(query).Consume();
                    if (!HasConstraint())
                        throw new InvalidOperationException("The database upgrade marker uniqueness constraint was not created.");
                    return;
                }
                catch (Exception ex) when (ex.GetBaseException().Message.IndexOf("already exists", StringComparison.OrdinalIgnoreCase) >= 0 || ex.GetBaseException().Message.IndexOf("equivalent constraint", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!HasConstraint())
                        throw;
                    return;
                }
                catch (Exception ex) when (IsConflict(ex) || ex.GetBaseException().Message.IndexOf("Cannot get unique access to the storage", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (elapsed.Elapsed >= waitTimeout)
                        throw new TimeoutException("Timed out creating the database upgrade marker constraint.", ex);
                    Thread.Sleep(100);
                    if (HasConstraint())
                        return;
                }
            }
        }

        private void EnsureMarker()
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    using (DriverSession session = NewSession())
                    {
                        SetMarkerIsolation(session);
                        session.Run("MERGE (n:BP41DbUpgradeLock {key: $key}) ON CREATE SET n.guard = 0", new Dictionary<string, object?> { { "key", Key } }).Consume();
                    }
                    return;
                }
                catch (Exception ex) when (IsConflict(ex) || (ex.GetBaseException().Message.IndexOf(Label, StringComparison.OrdinalIgnoreCase) >= 0 && (ex.GetBaseException().Message.IndexOf("unique constraint", StringComparison.OrdinalIgnoreCase) >= 0 || ex.GetBaseException().Message.IndexOf("already exists with label", StringComparison.OrdinalIgnoreCase) >= 0)))
                {
                    if (elapsed.Elapsed >= waitTimeout)
                        throw new TimeoutException("Timed out creating the database upgrade marker.", ex);
                    Thread.Sleep(100);
                }
            }
        }

        private static bool IsConflict(Exception ex)
        {
            string message = ex.GetBaseException().Message;
            return message.IndexOf("serialization error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("conflicting transactions", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("would form this deadlock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("deadlock detected", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (message.IndexOf("can't acquire", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    message.IndexOf("holders of that lock are waiting", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal void BeginBatchedScript(string scriptIdentity, string scriptFingerprint)
        {
            ParseScriptVersion(scriptIdentity);
            if (string.IsNullOrWhiteSpace(scriptFingerprint))
                throw new ArgumentException("A batched script fingerprint is required.", nameof(scriptFingerprint));

            WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN properties(n) AS Properties
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while starting a batched script.");

                Dictionary<string, object> properties = records[0]["Properties"].As<Dictionary<string, object>>();
                if (properties.Keys.Any(IsConversionProgressProperty))
                    ValidateReplayScript(properties, scriptIdentity, scriptFingerprint);
                else
                    transaction.Run($"MATCH (n:{Label} {{key: $key}}) SET n.conversionPrefix = $prefix, n.conversionVersion = $version, n.conversionFingerprint = $fingerprint",
                        new Dictionary<string, object?> { ["key"] = Key, ["prefix"] = Guid.NewGuid().ToString("N"), ["version"] = scriptIdentity, ["fingerprint"] = scriptFingerprint }).Consume();
                return true;
            });
            hasConversionProgress = true;
        }

        internal (string OperationKey, string TemporaryProperty, string? Phase, bool IsNew) GetConversionProgress(string scriptIdentity, string scriptFingerprint, string signature)
        {
            ParseScriptVersion(scriptIdentity);
            if (string.IsNullOrWhiteSpace(scriptFingerprint))
                throw new ArgumentException("A conversion script fingerprint is required.", nameof(scriptFingerprint));
            if (string.IsNullOrWhiteSpace(signature))
                throw new ArgumentException("A conversion signature is required.", nameof(signature));

            conversionSequences.TryGetValue(scriptIdentity, out int sequence);
            sequence++;
            conversionSequences[scriptIdentity] = sequence;

            string identity = ConversionIdentity(scriptIdentity, sequence);
            string operationKey = Hash(identity);
            string identityProperty = "conversion_" + operationKey + "_identity";
            string signatureProperty = "conversion_" + operationKey + "_signature";
            string phaseProperty = "conversion_" + operationKey + "_phase";
            string proposedPrefix = Guid.NewGuid().ToString("N");

            (string Prefix, string? Version, string? Fingerprint, long? Count, string? StoredIdentity, string? StoredSignature, string? Phase) state = WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    SET n.conversionPrefix = coalesce(n.conversionPrefix, $prefix),
                        n.conversionVersion = coalesce(n.conversionVersion, $version),
                        n.conversionFingerprint = coalesce(n.conversionFingerprint, $fingerprint)
                    RETURN n.conversionPrefix AS Prefix, n.conversionVersion AS Version,
                        n.conversionFingerprint AS Fingerprint, n.conversionCount AS Count, n.{{identityProperty}} AS Identity,
                        n.{{signatureProperty}} AS Signature, n.{{phaseProperty}} AS Phase
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner, ["prefix"] = proposedPrefix, ["version"] = scriptIdentity, ["fingerprint"] = scriptFingerprint }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while reading conversion progress.");

                Record record = records[0];
                return (record["Prefix"].As<string>(), record["Version"].As<string?>(), record["Fingerprint"].As<string?>(), record["Count"].As<long?>(), record["Identity"].As<string?>(), record["Signature"].As<string?>(), record["Phase"].As<string?>());
            });

            if (state.Prefix.Length != 32 || !state.Prefix.All(Uri.IsHexDigit))
                throw new InvalidOperationException("The persisted conversion temporary-property prefix is invalid.");
            ValidateScriptIdentity(scriptIdentity, scriptFingerprint, state.Version, state.Fingerprint);
            hasConversionProgress = true;

            bool isNew = ValidateConversionOperation(identity, signature, sequence, state.Count ?? 0, state.StoredIdentity, state.StoredSignature, state.Phase);
            return (operationKey, "__bp41c_" + state.Prefix + "_" + operationKey, state.Phase, isNew);
        }

        internal void StartConversion(string operationKey, string scriptIdentity, string scriptFingerprint, string signature)
        {
            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string identity = scriptIdentity + "#" + conversionSequences[scriptIdentity].ToString(System.Globalization.CultureInfo.InvariantCulture);

            WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN n.conversionVersion AS Version, n.conversionFingerprint AS Fingerprint, n.conversionCount AS Count,
                        n.{{identityProperty}} AS Identity, n.{{signatureProperty}} AS Signature, n.{{phaseProperty}} AS Phase
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while starting a conversion.");

                Record record = records[0];
                ValidateScriptIdentity(scriptIdentity, scriptFingerprint, record["Version"].As<string?>(), record["Fingerprint"].As<string?>());
                if ((record["Count"].As<long?>() ?? 0) != conversionSequences[scriptIdentity] - 1)
                    throw new InvalidOperationException("The persisted conversion sequence has changed.");
                if (record["Identity"].As<string?>() is not null || record["Signature"].As<string?>() is not null || record["Phase"].As<string?>() is not null)
                    throw new InvalidOperationException("Conversion progress changed while the operation was being initialized.");

                transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.{{identityProperty}} = $identity, n.{{signatureProperty}} = $signature, n.{{phaseProperty}} = 'Phase1',
                        n.conversionCount = $count
                    """, new Dictionary<string, object?> { ["key"] = Key, ["identity"] = identity, ["signature"] = signature, ["count"] = conversionSequences[scriptIdentity] }).Consume();
                return true;
            });
        }

        internal void SetConversionPhase(string operationKey, string scriptIdentity, string signature, string phase)
        {
            if (phase is not "Phase2" and not "Done")
                throw new ArgumentOutOfRangeException(nameof(phase));

            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string identity = scriptIdentity + "#" + conversionSequences[scriptIdentity].ToString(System.Globalization.CultureInfo.InvariantCulture);

            WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN n.{{identityProperty}} AS Identity, n.{{signatureProperty}} AS Signature, n.{{phaseProperty}} AS Phase
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while advancing a conversion phase.");

                Record record = records[0];
                if (!string.Equals(record["Identity"].As<string?>(), identity, StringComparison.Ordinal) ||
                    !string.Equals(record["Signature"].As<string?>(), signature, StringComparison.Ordinal))
                    throw new InvalidOperationException("Persisted conversion progress no longer matches the active operation.");

                string currentPhase = record["Phase"].As<string>()!;
                ValidatePhaseTransition(currentPhase, phase);
                if (currentPhase != phase)
                    transaction.Run($"MATCH (n:{Label} {{key: $key}}) SET n.{phaseProperty} = $phase", new Dictionary<string, object?> { ["key"] = Key, ["phase"] = phase }).Consume();
                return true;
            });
        }

        internal string GetOrStartConversionSchemaIntent(string operationKey, string scriptIdentity, string signature, string proposedIntent)
        {
            ValidateConversionSchemaIntent(proposedIntent);
            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string schemaProperty = ProgressProperty(operationKey, "schema");
            if (!conversionSequences.TryGetValue(scriptIdentity, out int sequence) || Hash(ConversionIdentity(scriptIdentity, sequence)) != operationKey)
                throw new InvalidOperationException("The schema intent does not belong to the active conversion operation.");
            string identity = ConversionIdentity(scriptIdentity, sequence);
            return WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN n.{{identityProperty}} AS Identity, n.{{signatureProperty}} AS Signature,
                        n.{{phaseProperty}} AS Phase, n.{{schemaProperty}} AS Schema
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while recording conversion schema intent.");
                Record record = records[0];
                if (record["Identity"].As<string?>() != identity || record["Signature"].As<string?>() != signature || record["Phase"].As<string?>() != "Phase1")
                    throw new InvalidOperationException("Conversion schema intent requires the active Phase1 operation and matching signature.");
                string? existing = record["Schema"].As<string?>();
                if (existing is not null)
                {
                    ValidateConversionSchemaIntent(existing);
                    return existing;
                }
                transaction.Run($"MATCH (n:{Label} {{key: $key}}) SET n.{schemaProperty} = $intent",
                    new Dictionary<string, object?> { ["key"] = Key, ["intent"] = proposedIntent }).Consume();
                return proposedIntent;
            });
        }

        internal string GetConversionSchemaIntent(string operationKey, string scriptIdentity, string signature)
        {
            if (!conversionSequences.TryGetValue(scriptIdentity, out int sequence) || Hash(ConversionIdentity(scriptIdentity, sequence)) != operationKey)
                throw new InvalidOperationException("The schema intent does not belong to the active conversion operation.");
            string identityProperty = ProgressProperty(operationKey, "identity");
            string signatureProperty = ProgressProperty(operationKey, "signature");
            string phaseProperty = ProgressProperty(operationKey, "phase");
            string schemaProperty = ProgressProperty(operationKey, "schema");
            string identity = ConversionIdentity(scriptIdentity, sequence);
            return WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN n.{{identityProperty}} AS Identity, n.{{signatureProperty}} AS Signature,
                        n.{{phaseProperty}} AS Phase, n.{{schemaProperty}} AS Schema
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while reading conversion schema intent.");
                Record record = records[0];
                if (record["Identity"].As<string?>() != identity || record["Signature"].As<string?>() != signature || record["Phase"].As<string?>() != "Phase2")
                    throw new InvalidOperationException("Conversion schema intent requires the active Phase2 operation and matching signature.");
                string intent = record["Schema"].As<string?>()
                    ?? throw new InvalidOperationException("Persisted conversion schema intent is missing.");
                ValidateConversionSchemaIntent(intent);
                return intent;
            });
        }

        private static void ValidateConversionSchemaIntent(string intent)
        {
            if (string.IsNullOrEmpty(intent) || !intent.StartsWith("v1:", StringComparison.Ordinal) || intent.Length > 1000000)
                throw new InvalidOperationException("Persisted conversion schema intent is invalid or unsupported.");
            try
            {
                byte[] bytes = Convert.FromBase64String(intent.Substring(3));
                if (Convert.ToBase64String(bytes) != intent.Substring(3))
                    throw new FormatException();
                string[] parts = new UTF8Encoding(false, true).GetString(bytes).Split('\n');
                bool oldFormat = parts.Length == 3 && parts[0] == "indexes-v1";
                bool memgraph = parts.Length == 4 && parts[0] == "memgraph-v1";
                bool memgraphRelationship = parts.Length == 4 && parts[0] == "memgraph-v2";
                bool relationship = parts.Length == 4 && parts[0] == "schema-v3";
                bool neo4j4Empty = parts.Length == 4 && parts[0] == "schema-v4-empty";
                if (!oldFormat && !memgraph && !memgraphRelationship && !relationship && !neo4j4Empty && (parts.Length != 4 || parts[0] != "schema-v2"))
                    throw new FormatException();
                string[] model = parts[1].Split(':');
                bool relationshipModel = relationship || memgraphRelationship;
                if ((relationshipModel && (model.Length != 3 || model[0] != "RELATIONSHIP")) || (!relationshipModel && model.Length != 2))
                    throw new FormatException();
                string Decode(string text)
                {
                    byte[] data = Convert.FromBase64String(text);
                    if (text.Length == 0 || Convert.ToBase64String(data) != text)
                        throw new FormatException();
                    return new UTF8Encoding(false, true).GetString(data);
                }
                string property = Decode(model[relationshipModel ? 2 : 1]);
                string encodedLabels = model[relationshipModel ? 1 : 0];
                string[] labels = encodedLabels.Length == 0 ? Array.Empty<string>() : encodedLabels.Split(',').Select(Decode).ToArray();
                string[] ReadList(string text) => text.Length == 0 ? Array.Empty<string>() : text.Split(',').Select(Decode).ToArray();
                string[] valid = memgraphRelationship
                    ? labels.Select(label => "I:" + label).ToArray()
                    : memgraph
                        ? labels.SelectMany(label => new[] { "I:" + label, "U:" + label, "E:" + label }).ToArray()
                        : neo4j4Empty
                            ? labels.SelectMany(label => new[] { "I:" + label + "_" + property + "_RangeIndex", "C:" + label + "_" + property + "_UniqueConstraint", "C:" + label + "_" + property + "_ExistsConstraint" }).ToArray()
                            : labels.SelectMany(label => new[] { "I:" + label + "_" + property + "_RangeIndex", "C:" + label + "_" + property + "_UniqueConstraint", "C:" + label + "_" + property + "_ExistsConstraint", "C:" + label + "_" + property + "_KeyConstraint" }).ToArray();
                string[] expected = oldFormat ? valid.Where(name => name.StartsWith("I:", StringComparison.Ordinal)).ToArray() : ReadList(parts[2]);
                string[] names = ReadList(parts[oldFormat ? 2 : 3]);
                if (oldFormat) names = names.Select(name => "I:" + name).ToArray();
                bool OrderedUnique(string[] values) => values.Distinct(StringComparer.Ordinal).Count() == values.Length && values.SequenceEqual(values.OrderBy(value => value, StringComparer.Ordinal));
                if (property.Length == 0 || labels.Any(string.IsNullOrEmpty) || !OrderedUnique(labels) || !OrderedUnique(names) ||
                    (!oldFormat && !OrderedUnique(expected)) || expected.Any(name => !valid.Contains(name, StringComparer.Ordinal)) ||
                    names.Any(name => !expected.Contains(name, StringComparer.Ordinal)) || (neo4j4Empty && names.Length != 0))
                    throw new FormatException();
            }
            catch (Exception error) when (error is FormatException || error is DecoderFallbackException)
            {
                throw new InvalidOperationException("Persisted conversion schema intent is invalid or unsupported.", error);
            }
        }

        internal void ValidateConversionScriptIdentity(string scriptIdentity, string scriptFingerprint)
        {
            WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN properties(n) AS Properties
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while validating conversion script identity.");
                ValidateReplayScript(records[0]["Properties"].As<Dictionary<string, object>>(), scriptIdentity, scriptFingerprint);
                return true;
            });
        }

        internal void ValidateConversionReplay(string scriptIdentity, string scriptFingerprint)
        {
            WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN properties(n) AS Properties
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while validating conversion replay.");
                conversionSequences.TryGetValue(scriptIdentity, out int replayedCount);
                ValidateReplayManifest(records[0]["Properties"].As<Dictionary<string, object>>(), scriptIdentity, scriptFingerprint, replayedCount);
                return true;
            });
        }

        internal void ReconcileConversionProgress(bool requireCommitted = false)
        {
            bool remaining = WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN properties(n) AS Properties
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("Database upgrade ownership was lost while reconciling conversion progress.");

                Dictionary<string, object> properties = records[0]["Properties"].As<Dictionary<string, object>>();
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

                transaction.Run("MATCH (n:BP41DbUpgradeLock {key: $key}) REMOVE " + string.Join(", ", removable.Select(name => "n." + name)), new Dictionary<string, object?> { ["key"] = Key }).Consume();
                return false;
            });
            hasConversionProgress = remaining;
            if (!remaining)
                conversionSequences.Clear();
        }

        private static bool IsConversionProgressProperty(string name)
        {
            return name == "conversionPrefix" || name == "conversionVersion" || name == "conversionFingerprint" || name == "conversionCount" || name.StartsWith("conversion_", StringComparison.Ordinal);
        }

        private static List<string> GetCommittedConversionProgress(IReadOnlyDictionary<string, object> properties, long? major, long? minor, long? patch)
        {
            List<string> keys = properties.Keys.Where(IsConversionProgressProperty).ToList();
            if (keys.Count == 0)
                return keys;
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

            long expectedKeys = 3 + (count > 0 ? 1 : 0) + count * 3;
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
                if (properties.TryGetValue(ProgressProperty(operationKey, "schema"), out object? schema))
                {
                    if (schema is not string intent)
                        throw new InvalidOperationException("Persisted conversion schema intent is invalid or unsupported.");
                    ValidateConversionSchemaIntent(intent);
                    expectedKeys++;
                }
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

        private static void ValidateReplayScript(IReadOnlyDictionary<string, object> properties, string version, string fingerprint)
        {
            ParseScriptVersion(version);
            if (!properties.Keys.Any(IsConversionProgressProperty))
                throw new InvalidOperationException("Conversion progress is missing for the replayed script.");
            GetCommittedConversionProgress(properties, null, null, null);
            ValidateScriptIdentity(version, fingerprint, properties["conversionVersion"] as string, properties["conversionFingerprint"] as string);
        }

        private static void ValidateReplayManifest(IReadOnlyDictionary<string, object> properties, string version, string fingerprint, int replayedCount)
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

        private static void ValidatePhaseTransition(string currentPhase, string phase)
        {
            bool valid = (phase == "Phase2" && (currentPhase == "Phase1" || currentPhase == "Phase2")) ||
                (phase == "Done" && (currentPhase == "Phase2" || currentPhase == "Done"));
            if (!valid)
                throw new InvalidOperationException($"Invalid conversion phase transition from '{currentPhase}' to '{phase}'.");
        }

        private static bool ValidateConversionOperation(string identity, string signature, int sequence, long count, string? storedIdentity, string? storedSignature, string? phase)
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

        private static string ConversionIdentity(string scriptVersion, int sequence)
        {
            ParseScriptVersion(scriptVersion);
            if (sequence < 1)
                throw new ArgumentOutOfRangeException(nameof(sequence));
            return scriptVersion + "#" + sequence.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void ValidateScriptIdentity(string version, string fingerprint, string? storedVersion, string? storedFingerprint)
        {
            if (!string.Equals(version, storedVersion, StringComparison.Ordinal) || !string.Equals(fingerprint, storedFingerprint, StringComparison.Ordinal))
                throw new InvalidOperationException("Persisted conversion script version or fingerprint does not match the replayed script.");
        }

        private static (long Major, long Minor, long Patch) ParseScriptVersion(string value)
        {
            string[] parts = value?.Split('.') ?? Array.Empty<string>();
            if (parts.Length != 3 || !long.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long major) ||
                !long.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long minor) ||
                !long.TryParse(parts[2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long patch) ||
                value != $"{major}.{minor}.{patch}")
                throw new InvalidOperationException("The persisted conversion script version is invalid.");
            return (major, minor, patch);
        }

        private static string ProgressProperty(string operationKey, string suffix)
        {
            if (operationKey.Length != 24 || !operationKey.All(Uri.IsHexDigit))
                throw new ArgumentException("Invalid conversion operation key.", nameof(operationKey));
            return "conversion_" + operationKey + "_" + suffix;
        }

        private static string Hash(string value)
        {
            using SHA256 sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(Encoding.UTF8.GetBytes(value)), 0, 12).Replace("-", string.Empty).ToLowerInvariant();
        }

        private T WithProgressTransaction<T>(Func<DriverTransaction, T> action)
        {
            ThrowIfCommitOutcomeUncertain();
            Stopwatch elapsed = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    using (DriverSession session = NewSession())
                    {
                        SetMarkerIsolation(session);
                        using (DriverTransaction transaction = session.BeginTransaction())
                        {
                            T result = action(transaction);
                            transaction.Commit();
                            return result;
                        }
                    }
                }
                catch (Exception ex) when (IsConflict(ex))
                {
                    if (elapsed.Elapsed >= waitTimeout)
                        throw new TimeoutException("Timed out updating conversion progress; the upgrade outcome may be uncertain.", ex);
                    Thread.Sleep(100);
                }
            }
        }

        private string Change(string operation)
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    using (DriverSession session = NewSession())
                    {
                        SetMarkerIsolation(session);
                        using (DriverTransaction transaction = session.BeginTransaction())
                        {
                            Dictionary<string, object?> parameters = new Dictionary<string, object?>()
                            {
                                { "key", Key },
                                { "owner", owner },
                                { "ttl", leaseMilliseconds },
                                { "takeover", allowTakeover },
                                { "operation", operation }
                            };
                            transaction.Run("MATCH (n:BP41DbUpgradeLock {key: $key}) SET n.guard = coalesce(n.guard, 0) + 1 RETURN n.guard", parameters).Consume();

                            string clock = model.PersistenceProvider.IsNeo4j ? "datetime.realtime().epochMillis" : "timestamp()";
                            string query = $$"""
                                MATCH (n:BP41DbUpgradeLock {key: $key})
                                WITH n, {{clock}} AS now
                                WITH n, now, CASE
                                    WHEN $operation = 'renew' AND n.owner = $owner THEN 'acquired'
                                    WHEN $operation = 'complete' AND n.owner = $owner THEN 'completed'
                                    WHEN $operation = 'acquire' AND n.owner IS NULL THEN 'acquired'
                                    WHEN $operation = 'acquire' AND n.expiresAt < now AND $takeover THEN 'acquired'
                                    WHEN $operation = 'acquire' AND n.expiresAt < now THEN 'expired'
                                    ELSE 'waiting' END AS state
                                SET n.owner = CASE WHEN state = 'acquired' THEN $owner WHEN state = 'completed' THEN null ELSE n.owner END,
                                    n.expiresAt = CASE WHEN state = 'acquired' THEN now + $ttl WHEN state = 'completed' THEN null ELSE n.expiresAt END
                                RETURN state
                                """;

                            List<Record> records = transaction.Run(query, parameters).ToList();
                            if (records.Count != 1)
                                throw new InvalidOperationException("The database upgrade marker is missing or duplicated; the upgrade outcome is uncertain.");

                            string state = records[0]["state"].As<string>();
                            transaction.Commit();
                            return state;
                        }
                    }
                }
                catch (Exception ex) when (IsConflict(ex))
                {
                    if (elapsed.Elapsed >= waitTimeout)
                        throw new TimeoutException("Timed out updating the database upgrade marker; the upgrade outcome may be uncertain.", ex);
                    Thread.Sleep(100);
                }
            }
        }
    }
}
