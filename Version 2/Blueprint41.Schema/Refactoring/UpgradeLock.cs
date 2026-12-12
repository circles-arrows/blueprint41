using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

using Blueprint41.Config;
using Blueprint41.Persistence;
using Blueprint41.Refactoring.Schema;

namespace Blueprint41.Refactoring
{
    internal sealed class UpgradeLock
    {
        private const string Label = "BP41DbUpgradeLock";
        internal const string Key = "upgrade";
        private static readonly AsyncLocal<UpgradeLock?> current = new AsyncLocal<UpgradeLock?>();
        private readonly DatastoreModel model;
        private readonly string owner = Guid.NewGuid().ToString("N");
        private readonly long leaseMilliseconds;
        private readonly TimeSpan waitTimeout;
        private readonly bool allowTakeover;
        private bool commitOutcomeUncertain;

        internal IdempotentBatchRecovery Recovery { get; }

        internal UpgradeLock(DatastoreModel model)
        {
            this.model = model;
            Recovery = new IdempotentBatchRecovery(this);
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
                        Recovery.ReconcileConversionProgress();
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
            if (Recovery.HasConversionProgress)
                Recovery.ReconcileConversionProgress(requireCommitted: true);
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

        internal T WithOwnedProgressTransaction<T>(Func<DriverTransaction, Dictionary<string, object>, T> action, string operation)
        {
            return WithProgressTransaction(transaction =>
            {
                List<Record> records = transaction.Run($$"""
                    MATCH (n:{{Label}} {key: $key})
                    SET n.guard = coalesce(n.guard, 0) + 1
                    WITH n WHERE n.owner = $owner
                    RETURN properties(n) AS Properties
                    """, new Dictionary<string, object?> { ["key"] = Key, ["owner"] = owner }).ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException($"Database upgrade ownership was lost while {operation}.");
                return action(transaction, records[0]["Properties"].As<Dictionary<string, object>>());
            });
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
