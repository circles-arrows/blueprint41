using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

using Blueprint41.Config;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Events;
using System.Collections.ObjectModel;

namespace Blueprint41
{
    /// <summary>
    /// Flavor neutral base class for <see cref="Blocking.Transaction"/> and <see cref="Async.AsyncTransaction"/>.
    /// <para>Members that touch the database are not public here, the derived classes expose either the blocking or the async flavor of them.</para>
    /// </summary>
    public abstract class TransactionBase : DisposableScope<TransactionBase>
    {
        private bool beginHandlerRunning;
        private bool beginCompleted;
        private ExceptionDispatchInfo? beginFailure;

        protected virtual DriverTransaction? GetDriverTransaction()
        {
            ThrowIfCommitOutcomeUncertain();
            if (!InTransaction)
                return null;
            if (beginCompleted || beginHandlerRunning || _driverSession is null)
                return _driverTransaction;

            ThrowIfBeginFailed();
            ValidateCompletionHandlers(EventTypeEnum.OnBegin, onBegin, onBeginAsync, RequireMatchingOnBeginHandlers);
            if (_driverTransaction is null)
                _driverTransaction = _driverSession.BeginTransaction();
            try
            {
                RaiseOnBegin();
                beginCompleted = true;
            }
            catch (Exception e)
            {
                beginFailure = ExceptionDispatchInfo.Capture(e);
                throw;
            }
            return _driverTransaction;
        }
        protected virtual async Task<DriverTransaction?> GetDriverTransactionAsync()
        {
            ThrowIfCommitOutcomeUncertain();
            if (!InTransaction)
                return null;
            if (beginCompleted || beginHandlerRunning || _driverSession is null)
                return _driverTransaction;

            ThrowIfBeginFailed();
            ValidateCompletionHandlers(EventTypeEnum.OnBegin, onBegin, onBeginAsync, RequireMatchingOnBeginHandlers);
            if (_driverTransaction is null)
                _driverTransaction = await _driverSession.BeginTransactionAsync();
            try
            {
                await RaiseOnBeginAsync();
                beginCompleted = true;
            }
            catch (Exception e)
            {
                beginFailure = ExceptionDispatchInfo.Capture(e);
                throw;
            }
            return _driverTransaction;
        }

        private void ThrowIfBeginFailed()
        {
            if (beginFailure is not null)
            {
                eventFailure = beginFailure.SourceException;
                beginFailure.Throw();
            }
        }

        protected DriverSession? _driverSession = null;
        protected DriverTransaction? _driverTransaction = null;
        private bool commitOutcomeUncertain;

        protected IQueryRunner? GetStatementRunner() => GetDriverTransaction() as IQueryRunner ?? _driverSession;
        protected async Task<IQueryRunner?> GetStatementRunnerAsync() => (await GetDriverTransactionAsync()) as IQueryRunner ?? _driverSession;

        protected TransactionBase(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            Logger = logger;
            OptimizeFor = optimize;
            ReadWriteMode = readwrite;
            InTransaction = true;
            DisableForeignKeyChecks = false;

            Model = model;
        }

        /// <summary>
        /// Makes this transaction the ambient (running) transaction. Must be called once by the factory method that creates the transaction.
        /// </summary>
        protected void Activate()
        {
            Attach();
            TransactionDate = DateTime.UtcNow;
            FireEvents = EventOptions.AllEvents;
        }

        protected override void Initialize()
        {
            AccessMode accessMode = (ReadWriteMode == ReadWriteMode.ReadWrite) ? AccessMode.Write : AccessMode.Read;

            _driverSession = PersistenceProvider.Driver.Session(c =>
            {
                if (PersistenceProvider.Database is not null)
                    c.WithDatabase(PersistenceProvider.Database);

                c.WithFetchSize(ConfigBuilder.Infinite);
                c.WithDefaultAccessMode(accessMode);

                if (Consistency is not null)
                    c.WithBookmarks(Consistency);
            });
            
            //DriverTransaction = DriverSession!.BeginTransaction();
        }

        private protected TransactionLogger? Logger { get; private set; }
        public static void Log(string message) => RunningTransaction.Logger?.Log(message);

        #region Transaction Logic

        protected void ApplyConsistency(Bookmarks[] consistency)
        {
            if (consistency.Length == 0)
                return;

            if (Consistency is null && consistency.Length == 1)
            {
                Consistency = consistency[0];
            }
            else
            {
                HashSet<string> hashset = new HashSet<string>();

                if (Consistency is not null)
                {
                    string[]? tokens = PersistenceProvider.ToToken(Consistency);
                    if (tokens is not null)
                    {
                        foreach (string token in tokens)
                        {
                            if (!hashset.Contains(token))
                                hashset.Add(token);
                        }
                    }
                }

                foreach (Bookmarks bookmark in consistency)
                {
                    string[]? tokens = PersistenceProvider.ToToken(bookmark);
                    if (tokens is not null)
                    {
                        foreach (string token in tokens)
                        {
                            if (!hashset.Contains(token))
                                hashset.Add(token);
                        }
                    }
                }

                Consistency = PersistenceProvider.FromToken(hashset.ToArray());
            }
        }
        protected void ApplyConsistency(string[] consistencyTokens)
        {
            if (consistencyTokens.Length == 0)
                return;

            HashSet<string> hashset = new HashSet<string>();

            if (Consistency is not null)
            {
                string[]? tokens = PersistenceProvider.ToToken(Consistency);
                if (tokens is not null)
                {
                    foreach (string token in tokens)
                    {
                        if (!hashset.Contains(token))
                            hashset.Add(token);
                    }
                }
            }

            if (consistencyTokens is not null && consistencyTokens.Length > 0)
            {
                foreach (string token in consistencyTokens)
                {
                    if (!hashset.Contains(token))
                        hashset.Add(token);
                }
            }

            Consistency = PersistenceProvider.FromToken(hashset.ToArray());
        }
        protected internal Bookmarks? Consistency;

        static protected internal Task<AsyncResultCursor> RunAsync(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatementAsync(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        static protected internal Task<AsyncResultCursor> RunAsync(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatementAsync(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);
        static protected internal ResultCursor Run(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatement(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        static protected internal ResultCursor Run(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatement(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        protected internal async Task<AsyncResultCursor> RunStatementAsync(string cypher, Dictionary<string, object?>? parameters = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0)
        {
            EnsureNotInOnNew("access the database");
            Model.EnsureStatementAllowed(async: true);
            if (!InTransaction)
                throw new InvalidOperationException("The current transaction was already committed or rolled back.");
            if (PersistenceProvider.IsVoidProvider)
            {
#if DEBUG
                Logger?.Start();

                if (Logger is not null)
                    Logger.Stop(cypher, null, memberName, sourceFilePath, sourceLineNumber);
#endif
                return new AsyncResultCursor();
            }
            else
            {
                Refactoring.UpgradeLock.CurrentFor(Model)?.Renew();
                IQueryRunner? runner = await GetStatementRunnerAsync();

                if (runner is null)
                    throw new InvalidOperationException("The current transaction was already committed or rolled back.");

                if (parameters is null)
                    return await runner.RunAsync(cypher);
                else
                    return await runner.RunAsync(cypher, parameters);
            }
        }
        protected internal ResultCursor RunStatement(string cypher, Dictionary<string, object?>? parameters = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0)
        {
            EnsureNotInOnNew("access the database");
            Model.EnsureStatementAllowed(async: false);
            return RunStatementCore(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);
        }

        internal ResultCursor RunIdempotentStatement(string cypher, Dictionary<string, object?>? parameters = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0)
        {
            // Return from the marked frame before invoking transaction events, drivers or loggers.
            EnsureIdempotentStatementAllowed();
            return RunStatementCore(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);
        }

        [Idempotent, MethodImpl(MethodImplOptions.NoInlining)]
        private void EnsureIdempotentStatementAllowed()
        {
            Model.EnsureStatementAllowed(async: false);
            GC.KeepAlive(this);
        }

        private ResultCursor RunStatementCore(string cypher, Dictionary<string, object?>? parameters, string memberName, string sourceFilePath, int sourceLineNumber)
        {
            ThrowIfCommitOutcomeUncertain();
            EnsureNotInOnNew("access the database");
            if (!InTransaction)
                throw new InvalidOperationException("The current transaction was already committed or rolled back.");
            if (PersistenceProvider.IsVoidProvider)
            {
#if DEBUG
                Logger?.Start();
                if (Logger is not null)
                    Logger.Stop(cypher, null, memberName, sourceFilePath, sourceLineNumber);
#endif
                return new ResultCursor();
            }
            else
            {
                Refactoring.UpgradeLock.CurrentFor(Model)?.Renew();
                IQueryRunner? runner = GetStatementRunner();

                if (runner is null)
                    throw new InvalidOperationException("The current transaction was already committed or rolled back.");

                if (parameters is null)
                    return runner.Run(cypher);
                else
                    return runner.Run(cypher, parameters);
            }
        }

        protected virtual void ApplyFunctionalId(FunctionalId functionalId)
        {
            if (functionalId is null)
                return;

            if (functionalId.wasApplied || functionalId.highestSeenId == -1)
                return;

            lock (functionalId)
            {
                string getFidQuery = $"CALL blueprint41.functionalid.current('{functionalId.Label}')";
                ResultCursor result = RunStatement(getFidQuery);
                Record? record = result.FirstOrDefault();
                long? currentFid = record?["Sequence"].As<long?>();
                if (currentFid.HasValue)
                    functionalId.SeenUid(currentFid.Value);

                string setFidQuery = $"CALL blueprint41.functionalid.setSequenceNumber('{functionalId.Label}', {functionalId.highestSeenId}, {(functionalId.Format == IdFormat.Numeric).ToString().ToLowerInvariant()})";
                RunStatement(setFidQuery);
                functionalId.wasApplied = true;
                functionalId.highestSeenId = -1;
            }
        }
        private bool HasPendingFlushWork() => actions.Count != 0 || registeredEntities.Values.SelectMany(item => item.Values)
            .Any(entity => entity.PersistenceState == PersistenceState.NewAndChanged ||
                entity.PersistenceState == PersistenceState.LoadedAndChanged ||
                entity.PersistenceState == PersistenceState.Delete ||
                entity.PersistenceState == PersistenceState.ForceDelete);

        private List<OGM> PendingSaveValidation() => registeredEntities.OrderBy(item => item.Key.name).ThenBy(item => item.Key.flavor)
            .SelectMany(item => item.Value.Values.OrderBy(entity => entity.GetKey()))
            .Where(entity => entity.PersistenceState != PersistenceState.Persisted && entity.PersistenceState != PersistenceState.Deleted &&
                entity.PersistenceState != PersistenceState.New && entity.PersistenceState != PersistenceState.Delete &&
                entity.PersistenceState != PersistenceState.HasUid && entity.PersistenceState != PersistenceState.DoesntExist &&
                entity.PersistenceState != PersistenceState.ForceDelete && entity.PersistenceState != PersistenceState.Loaded)
            .ToList();

        // Flush is private for now, until RelationshipActions will have their own persistence state.
        protected virtual void FlushInternal()
        {
            RaiseBeforeEvent(EventTypeEnum.OnBeforeFlush);
            if (!beginCompleted && onBegin is not null && !PersistenceProvider.IsVoidProvider && HasPendingFlushWork())
            {
                if (!DisableForeignKeyChecks)
                {
                    foreach (OGM entity in PendingSaveValidation())
                        entity.ValidateSave();
                }
                GetDriverTransaction();
            }
            List<OgmClass> entities = registeredEntities.Values.SelectMany(item => item.Values).Where(item => item is OgmClass).Cast<OgmClass>().ToList();
            foreach (OgmClass entity in entities)
            {
                if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                    continue;

                if (HasChanges(entity))
                {
                    RememberEntityState(entity);

                    foreach (EntityEventArgs item in entity.EventHistory)
                        item.Flush();
                }
            }

            List<KeyValuePair<(string name, EntityFlavor flavor), Dictionary<OGM, OGM>>> sortedItems = registeredEntities.OrderBy(item => item.Key.name).ThenBy(item => item.Key.flavor).ToList(); // key is entity name
            if (!DisableForeignKeyChecks)
            {
                foreach (var entitySet in sortedItems)
                {
                    foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                    {
                        if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                            continue;


                        if (HasChanges(entity))
                            entity.ValidateSave();
                    }
                }
            }

            foreach (var entitySet in sortedItems)
            {
                foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                {
                    if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                        continue;

                    if (HasChanges(entity))
                        entity.Save();
                }
            }

            if (actions is not null)
            {
                foreach (var action in actions)
                {
                    action.ExecuteInDatastore();
                    forRetry.AddLast(action);
                }
                actions.Clear();
            }

            foreach (var entitySet in sortedItems)
            {
                foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                {
                    if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                        continue;

                    if (entity.PersistenceState == PersistenceState.Delete || entity.PersistenceState == PersistenceState.ForceDelete)
                    {
                        RememberEntityState(entity);

                        entity.ValidateDelete();
                    }
                }
            }

            foreach (var entitySet in sortedItems)
            {
                foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                {
                    if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                        continue;

                    if (entity.PersistenceState == PersistenceState.Delete || entity.PersistenceState == PersistenceState.ForceDelete)
                    {
                        entity.Save();
                        object? key = entity.GetKey();
                        Dictionary<object, OGM>? cache;
                        if (!(key is null) && entitiesByKey.TryGetValue((entity.GetEntity().Name, entity.Flavor), out cache))
                            cache.Remove(key);
                        //entitySet.Remove(entity);
                    }
                }
            }

            static bool HasChanges(OGM entity)
            {
                return entity.PersistenceState != PersistenceState.New && entity.PersistenceState != PersistenceState.Delete && entity.PersistenceState != PersistenceState.HasUid && entity.PersistenceState != PersistenceState.DoesntExist && entity.PersistenceState != PersistenceState.ForceDelete && entity.PersistenceState != PersistenceState.Loaded;
            }

            foreach (Core.EntityCollectionBase collection in registeredCollections.Values.SelectMany(item => item.Values).SelectMany(item => item))
            {
                collection.AfterFlush();
            }

            foreach (OgmClass entity in entities)
            {
                if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                {
                    foreach (EntityEventArgs item in entity.EventHistory)
                        item.Flush();
                }
            }
        }
        protected virtual async Task FlushAsyncInternal()
        {
            await RaiseBeforeEventAsync(EventTypeEnum.OnBeforeFlush);
            if (!beginCompleted && onBeginAsync is not null && !PersistenceProvider.IsVoidProvider && HasPendingFlushWork())
            {
                if (!DisableForeignKeyChecks)
                {
                    foreach (OGM entity in PendingSaveValidation())
                        await entity.ValidateSaveAsync();
                }
                await GetDriverTransactionAsync();
            }
            List<OgmClass> entities = registeredEntities.Values.SelectMany(item => item.Values).Where(item => item is OgmClass).Cast<OgmClass>().ToList();
            foreach (OgmClass entity in entities)
            {
                if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                    continue;

                if (HasChanges(entity))
                {
                    RememberEntityState(entity);

                    foreach (EntityEventArgs item in entity.EventHistory)
                        item.Flush();
                }
            }

            List<KeyValuePair<(string name, EntityFlavor flavor), Dictionary<OGM, OGM>>> sortedItems = registeredEntities.OrderBy(item => item.Key.name).ThenBy(item => item.Key.flavor).ToList(); // key is entity name
            if (!DisableForeignKeyChecks)
            {
                foreach (var entitySet in sortedItems)
                {
                    foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                    {
                        if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                            continue;


                        if (HasChanges(entity))
                            await entity.ValidateSaveAsync();
                    }
                }
            }

            foreach (var entitySet in sortedItems)
            {
                foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                {
                    if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                        continue;

                    if (HasChanges(entity))
                        await entity.SaveAsync();
                }
            }

            if (actions is not null)
            {
                foreach (var action in actions)
                {
                    await action.ExecuteInDatastoreAsync();
                    forRetry.AddLast(action);
                }
                actions.Clear();
            }

            foreach (var entitySet in sortedItems)
            {
                foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                {
                    if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                        continue;

                    if (entity.PersistenceState == PersistenceState.Delete || entity.PersistenceState == PersistenceState.ForceDelete)
                    {
                        RememberEntityState(entity);

                        await entity.ValidateDeleteAsync();
                    }
                }
            }

            foreach (var entitySet in sortedItems)
            {
                foreach (OGM entity in entitySet.Value.Values.OrderBy(item => item.GetKey()))
                {
                    if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                        continue;

                    if (entity.PersistenceState == PersistenceState.Delete || entity.PersistenceState == PersistenceState.ForceDelete)
                    {
                        await entity.SaveAsync();
                        object? key = entity.GetKey();
                        Dictionary<object, OGM>? cache;
                        if (!(key is null) && entitiesByKey.TryGetValue((entity.GetEntity().Name, entity.Flavor), out cache))
                            cache.Remove(key);
                        //entitySet.Remove(entity);
                    }
                }
            }

            static bool HasChanges(OGM entity)
            {
                return entity.PersistenceState != PersistenceState.New && entity.PersistenceState != PersistenceState.Delete && entity.PersistenceState != PersistenceState.HasUid && entity.PersistenceState != PersistenceState.DoesntExist && entity.PersistenceState != PersistenceState.ForceDelete && entity.PersistenceState != PersistenceState.Loaded;
            }

            foreach (Core.EntityCollectionAsyncBase collection in registeredCollections.Values.SelectMany(item => item.Values).SelectMany(item => item))
            {
                collection.AfterFlush();
            }

            foreach (OgmClass entity in entities)
            {
                if (entity.PersistenceState == PersistenceState.Persisted || entity.PersistenceState == PersistenceState.Deleted)
                {
                    foreach (EntityEventArgs item in entity.EventHistory)
                        item.Flush();
                }
            }
        }
        protected internal void FlushCore()
        {
            ThrowIfCommitOutcomeUncertain();
            EnsureNotInOnNew("flush");
            EnsureNotInTransactionEvent("flush");
            ThrowIfBeginFailed();
            FlushInternal();
        }
        protected internal Task FlushCoreAsync()
        {
            ThrowIfCommitOutcomeUncertain();
            EnsureNotInOnNew("flush");
            EnsureNotInTransactionEvent("flush");
            ThrowIfBeginFailed();
            return FlushAsyncInternal();
        }
        protected internal void CommitCore()
        {
            ThrowIfCommitOutcomeUncertain();
            EnsureNotInOnNew("commit");
            EnsureNotInTransactionEvent("commit");
            ThrowIfBeginFailed();
            ValidateCompletionHandlers(EventTypeEnum.OnAfterCommit, OnAfterCommit, OnAfterCommitAsync, RequireMatchingAfterCommitHandlers);
            TransactionBase trans = this;
            KeyValuePair<string, object>[]? transactionDataSnapshot = SnapshotTransactionData();
            bool repeat = false;
            do
            {
                try
                {
                    repeat = false;
                    eventFailure = null;
                    trans.FlushInternal();
                    if (trans.RaiseBeforeEvent(EventTypeEnum.OnBeforeCommit))
                        trans.FlushInternal();
                    trans.ApplyFunctionalIds();
                    ValidateCompletionHandlers(EventTypeEnum.OnAfterCommit, OnAfterCommit, OnAfterCommitAsync, RequireMatchingAfterCommitHandlers);
                    trans.CommitInternal();
                }
                catch (Exception e)
                {
                    if (ReferenceEquals(eventFailure, e))
                        throw;
                    bool upgradeActive = Refactoring.UpgradeLock.CurrentFor(Model) is not null;
                    if (IsLockConflict(e) && upgradeActive)
                        throw new InvalidOperationException(UpgradeLockConflictMessage, e);
                    if (IsRetryableLockConflict(e, upgradeActive))
                    {
                        repeat = true;

                        trans.actions.Clear();
                        foreach (var item in trans.forRetry)
                        {
                            trans.actions.AddLast(item);
                        }
                        trans.forRetry.Clear();

                        trans.RestoreEntityStates();

                        trans.RetryInternal();
                        trans.RestoreTransactionData(transactionDataSnapshot);
                    }
                    else
                        throw;
                }
            }
            while (repeat);

            trans.Invalidate();
            trans.InTransaction = false;
            trans.customState = null;
            trans.RaiseAfterCompletion(EventTypeEnum.OnAfterCommit);
        }
        protected internal async Task CommitCoreAsync()
        {
            ThrowIfCommitOutcomeUncertain();
            EnsureNotInOnNew("commit");
            EnsureNotInTransactionEvent("commit");
            ThrowIfBeginFailed();
            ValidateCompletionHandlers(EventTypeEnum.OnAfterCommit, OnAfterCommit, OnAfterCommitAsync, RequireMatchingAfterCommitHandlers);
            TransactionBase trans = this;
            KeyValuePair<string, object>[]? transactionDataSnapshot = SnapshotTransactionData();
            bool repeat = false;
            do
            {
                try
                {
                    repeat = false;
                    eventFailure = null;
                    await trans.FlushAsyncInternal();
                    if (await trans.RaiseBeforeEventAsync(EventTypeEnum.OnBeforeCommit))
                        await trans.FlushAsyncInternal();
                    ValidateCompletionHandlers(EventTypeEnum.OnAfterCommit, OnAfterCommit, OnAfterCommitAsync, RequireMatchingAfterCommitHandlers);
                    await trans.CommitAsyncInternal();
                }
                catch (Exception e)
                {
                    if (ReferenceEquals(eventFailure, e))
                        throw;
                    bool upgradeActive = Refactoring.UpgradeLock.CurrentFor(Model) is not null;
                    if (IsLockConflict(e) && upgradeActive)
                        throw new InvalidOperationException(UpgradeLockConflictMessage, e);
                    if (IsRetryableLockConflict(e, upgradeActive))
                    {
                        repeat = true;

                        trans.actions.Clear();
                        foreach (var item in trans.forRetry)
                        {
                            trans.actions.AddLast(item);
                        }
                        trans.forRetry.Clear();

                        trans.RestoreEntityStates();

                        await trans.RetryAsyncInternal();
                        trans.RestoreTransactionData(transactionDataSnapshot);
                    }
                    else
                        throw;
                }
            }
            while (repeat);

            trans.Invalidate();
            trans.InTransaction = false;
            trans.customState = null;
            await trans.RaiseAfterCompletionAsync(EventTypeEnum.OnAfterCommit);
        }
        private const string UpgradeLockConflictMessage = "An upgrade transaction encountered a lock conflict. Automatic retry is disabled because upgrade-script statements and the version write are not replayed by the transaction retry loop. Treat the outcome as uncertain: stop all instances and outstanding database work, then inspect the database and restore the verified backup if necessary.";
        private const string UpgradeCommitOutcomeUncertainMessage = "The upgrade transaction commit failed after submission, so the outcome is uncertain. Further transaction operations, automatic retry and rollback are disabled; stop all instances and outstanding database work, then inspect the database and restore the verified backup if necessary.";

        private void ThrowIfCommitOutcomeUncertain()
        {
            if (commitOutcomeUncertain)
                throw new InvalidOperationException(UpgradeCommitOutcomeUncertainMessage);
        }

        internal static bool IsRetryableLockConflict(Exception error, bool upgradeActive) => !upgradeActive && IsLockConflict(error);

        private static bool IsLockConflict(Exception error)
        {
            string message = error.Message;
            return message.IndexOf("can't acquire ExclusiveLock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("can't acquire UpdateLock", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        protected internal void RollbackCore()
        {
            EnsureNotInOnNew("roll back");
            EnsureNotInTransactionEvent("roll back");
            ThrowIfCommitOutcomeUncertain();
            RollbackInternal();
            Invalidate();
            InTransaction = false;
            RaiseAfterCompletion(EventTypeEnum.OnAfterRollback);
        }
        protected internal async Task RollbackCoreAsync()
        {
            EnsureNotInOnNew("roll back");
            EnsureNotInTransactionEvent("roll back");
            ThrowIfCommitOutcomeUncertain();
            await RollbackAsyncInternal();
            Invalidate();
            InTransaction = false;
            await RaiseAfterCompletionAsync(EventTypeEnum.OnAfterRollback);
        }

        /// <summary>
        /// The ambient transaction, regardless of its flavor.
        /// <para>Use <see cref="Blocking.Transaction.RunningTransaction"/> or <see cref="Async.AsyncTransaction.RunningTransaction"/> to get it as the flavor you need.</para>
        /// </summary>
        public static TransactionBase RunningTransaction
        {
            get
            {
                TransactionBase? trans = Current;

                if (trans is null)
                    throw new InvalidOperationException(NoTransactionMessage);

                if (!trans.InTransaction)
                    throw new InvalidOperationException("The transaction was already committed or rolled back.");

                return trans;
            }
        }
        internal const string NoTransactionMessage = "There is no transaction, you should create one first -> using (Transaction.Begin<TModel>()) { ... Transaction.Commit(); } or await using (AsyncTransaction.Begin<TModel>()) { ... await AsyncTransaction.CommitAsync(); }";

        public abstract EntityFlavor Flavor { get; }
        public bool InTransaction { get; private set; }
        public DateTime TransactionDate { get; protected set; }
        public OptimizeFor OptimizeFor { get; private set; }
        public ReadWriteMode ReadWriteMode { get; private set; }

        public Bookmarks? GetConsistency() => (_driverSession is not null) ? Driver.I_ASYNC_SESSION.LastBookmarks(_driverSession._instance) : null;

        public bool DisableForeignKeyChecks { get; set; }

        protected void ApplyFunctionalIds()
        {
            if (Model.IsExecuting && PersistenceProvider.IsNeo4j && PersistenceProvider.HasProcedure("blueprint41.functionalid.current"))
            {
                foreach (FunctionalId functionalId in Model.FunctionalIds)
                {
                    ApplyFunctionalId(functionalId);
                }
            }
        }
        protected void CommitInternal()
        {
            ThrowIfCommitOutcomeUncertain();
            if (_driverSession is null)
                throw new InvalidOperationException("The current transaction was already committed or rolled back.");

            ThrowIfBeginFailed();
            if (_driverTransaction is not null)
            {
                Refactoring.UpgradeLock? upgradeLock = Refactoring.UpgradeLock.CurrentFor(Model);
                upgradeLock?.Renew();
                try
                {
                    _driverTransaction.Commit();
                }
                catch (Exception error) when (upgradeLock is not null)
                {
                    commitOutcomeUncertain = true;
                    upgradeLock.MarkCommitOutcomeUncertain();
                    throw new InvalidOperationException(UpgradeCommitOutcomeUncertainMessage, error);
                }
            }
        }
        protected async Task CommitAsyncInternal()
        {
            ThrowIfCommitOutcomeUncertain();
            if (_driverSession is null)
                throw new InvalidOperationException("The current transaction was already committed or rolled back.");

            ThrowIfBeginFailed();
            if (_driverTransaction is not null)
            {
                Refactoring.UpgradeLock? upgradeLock = Refactoring.UpgradeLock.CurrentFor(Model);
                upgradeLock?.Renew();
                try
                {
                    await _driverTransaction.CommitAsync();
                }
                catch (Exception error) when (upgradeLock is not null)
                {
                    commitOutcomeUncertain = true;
                    upgradeLock.MarkCommitOutcomeUncertain();
                    throw new InvalidOperationException(UpgradeCommitOutcomeUncertainMessage, error);
                }
            }
        }
        protected void RollbackInternal()
        {
            ThrowIfCommitOutcomeUncertain();
            if (_driverSession is null)
                throw new InvalidOperationException("The current transaction was already committed or rolled back.");

            if (_driverTransaction is not null)
                _driverTransaction.Rollback();
        }
        protected async Task RollbackAsyncInternal()
        {
            ThrowIfCommitOutcomeUncertain();
            if (_driverSession is null)
                throw new InvalidOperationException("The current transaction was already committed or rolled back.");

            if (_driverTransaction is not null)
                await _driverTransaction.RollbackAsync();
        }
        protected void RetryInternal()
        {
            ThrowIfCommitOutcomeUncertain();
            try
            {
                RollbackInternal();
            }
            finally
            {
                try
                {
                    _driverTransaction?.Dispose();
                }
                finally
                {
                    _driverTransaction = null;
                    beginCompleted = false;
                    beginFailure = null;
                    try
                    {
                        _driverSession?.Dispose();
                    }
                    finally
                    {
                        _driverSession = null;
                    }
                }
            }
            Initialize();
        }
        protected async Task RetryAsyncInternal()
        {
            ThrowIfCommitOutcomeUncertain();
            try
            {
                await RollbackAsyncInternal();
            }
            finally
            {
                try
                {
                    if (_driverTransaction is not null)
                        await _driverTransaction.DisposeAsync();
                }
                finally
                {
                    _driverTransaction = null;
                    beginCompleted = false;
                    beginFailure = null;
                    try
                    {
                        if (_driverSession is not null)
                            await _driverSession.DisposeAsync();
                    }
                    finally
                    {
                        _driverSession = null;
                    }
                }
            }
            Initialize();
        }

        protected override void Cleanup()
        {
            try
            {
                if (InTransaction && !commitOutcomeUncertain)
                    RollbackCore();
            }
            finally
            {
                try
                {
                    _driverTransaction?.Dispose();
                }
                finally
                {
                    _driverSession?.Dispose();
                }
            }
        }
        protected override async Task CleanupAsync()
        {
            try
            {
                if (InTransaction && !commitOutcomeUncertain)
                    await RollbackCoreAsync();
            }
            finally
            {
                try
                {
                    if (_driverTransaction is not null)
                        await _driverTransaction.DisposeAsync();
                }
                finally
                {
                    if (_driverSession is not null)
                        await _driverSession.DisposeAsync();
                }
            }
        }

        #endregion

        #region Registration

        private readonly List<KeyValuePair<OGM, PersistenceState>> beforeCommitEntityState = new List<KeyValuePair<OGM, PersistenceState>>();
        private readonly ConditionalWeakTable<OGM, object> snapshottedEntities = new ConditionalWeakTable<OGM, object>();
        private readonly ConditionalWeakTable<OGM, object> generatedFunctionalIds = new ConditionalWeakTable<OGM, object>();
        private Dictionary<(string name, EntityFlavor flavor), Dictionary<OGM, OGM>> registeredEntities = new Dictionary<(string, EntityFlavor), Dictionary<OGM, OGM>>(50);
        private Dictionary<(string name, EntityFlavor flavor), Dictionary<string, HashSet<IReplayableCollection>>> registeredCollections = new Dictionary<(string, EntityFlavor), Dictionary<string, HashSet<IReplayableCollection>>>(100);

        private void RememberEntityState(OGM entity)
        {
            if (!snapshottedEntities.TryGetValue(entity, out _))
            {
                snapshottedEntities.Add(entity, entity);
                beforeCommitEntityState.Add(new KeyValuePair<OGM, PersistenceState>(entity, entity.PersistenceState));
            }
        }

        private void RestoreEntityStates()
        {
            foreach (var entry in beforeCommitEntityState)
            {
                entry.Key.PersistenceState = entry.Value;
                snapshottedEntities.Remove(entry.Key);
            }
            beforeCommitEntityState.Clear();
        }

        internal void RememberGeneratedFunctionalId(OGM entity, object key) => generatedFunctionalIds.Add(entity, key);
        internal bool IsGeneratedFunctionalId(OGM entity, object key) => generatedFunctionalIds.TryGetValue(entity, out object? generatedKey) && generatedKey.Equals(key);

        internal void Register(OGM item)
        {
            if (item is null)
                return;

            item.Transaction = this;

            string entityName = item.GetEntity().Name;
            EntityFlavor flavor = item.Flavor;

            Dictionary<OGM, OGM>? values;
            if (!registeredEntities.TryGetValue((entityName, flavor), out values))
            {
                values = new Dictionary<OGM, OGM>(1000);
                registeredEntities.Add((entityName, flavor), values);
            }

            OGM? inSet;
            if (values.TryGetValue(item, out inSet))
            {
                if (inSet.PersistenceState != PersistenceState.DoesntExist && inSet == item)
                    throw new InvalidOperationException("You cannot register an already loaded object.");
            }
            else
            {
                values.Add(item, item);
            }
        }

        internal void Register(string type, EntityFlavor flavor, OGM item, bool noError = false)
        {
            object? key = item.GetKey();
            if (key is null)
                return;

            Dictionary<object, OGM>? values;
            if (!entitiesByKey.TryGetValue((type, flavor), out values))
            {
                values = new Dictionary<object, OGM>(1000);
                entitiesByKey.Add((type, flavor), values);
            }

            if (values.ContainsKey(key))
            {
                OGM similarItem = values[key];
                if (!noError && similarItem.PersistenceState != PersistenceState.HasUid && similarItem.PersistenceState != PersistenceState.DoesntExist)
                    throw new InvalidOperationException("You cannot register an already loaded object.");
                else
                    values[key] = item;
            }
            else
                values.Add(key, item);
        }

        internal IEnumerable<Dynamic.DynamicEntity> GetDynamicEntities(Entity entity)
        {
            if (registeredEntities.TryGetValue((entity.Name, EntityFlavor.Dynamic), out Dictionary<OGM, OGM>? values))
                return values.Values.OfType<Dynamic.DynamicEntity>();
            return Enumerable.Empty<Dynamic.DynamicEntity>();
        }

        internal void ReindexKey(Property property)
        {
            var replacements = new List<(Dictionary<object, OGM> Original, Dictionary<object, OGM> Updated)>();
            foreach (Dictionary<object, OGM> values in entitiesByKey.Values)
            {
                if (!values.Values.Any(item => ReferenceEquals(item.GetEntity().Key, property)))
                    continue;

                var updated = new Dictionary<object, OGM>();
                foreach (OGM item in values.Values.Distinct())
                {
                    object key = item.GetKey() ?? throw new InvalidOperationException($"A tracked entity has a null key after converting '{property.Parent.Name}.{property.Name}'.");
                    if (updated.ContainsKey(key))
                        throw new InvalidOperationException($"Converting key '{property.Parent.Name}.{property.Name}' produced duplicate tracked keys.");
                    updated.Add(key, item);
                }
                replacements.Add((values, updated));
            }

            foreach (var replacement in replacements)
            {
                replacement.Original.Clear();
                foreach (var item in replacement.Updated)
                    replacement.Original.Add(item.Key, item.Value);
            }
        }

        internal void Register(IReplayableCollection item)
        {
            if (item is null)
                return;

            item.Transaction = this;

            string relationshipName = item.Relationship.Name;
            EntityFlavor flavor = item.Parent.Flavor;

            Dictionary<string, HashSet<IReplayableCollection>>? properties;
            if (!registeredCollections.TryGetValue((relationshipName, flavor), out properties))
            {
                properties = new Dictionary<string, HashSet<IReplayableCollection>>();
                registeredCollections.Add((relationshipName, flavor), properties);
            }

            string propertyName = string.Concat(item.Parent.GetEntity().Name, ".", item.ParentProperty?.Name ?? "NonExisting");

            HashSet<IReplayableCollection>? values;
            if (!properties.TryGetValue(propertyName, out values))
            {
                values = new HashSet<IReplayableCollection>();
                properties.Add(propertyName, values);
            }

            if (values.Contains(item))
                throw new InvalidOperationException("You cannot register an already loaded collection.");

            values.Add(item);
        }

        private void Invalidate()
        {
            forRetry.Clear();
            beforeCommitEntityState.Clear();

            foreach (OGM item in registeredEntities.Values.SelectMany(item => item.Values))
            {
                item.PersistenceState = PersistenceState.OutOfScope;
                item.Transaction = null;
            }
            registeredEntities.Clear();

            foreach (IReplayableCollection item in registeredCollections.Values.SelectMany(item => item.Values).SelectMany(item => item))
                item.Transaction = null;

            registeredCollections.Clear();
        }


        private Dictionary<(string name, EntityFlavor flavor), Dictionary<object, OGM>> entitiesByKey = new Dictionary<(string, EntityFlavor), Dictionary<object, OGM>>(50);

        public OGM? GetEntityByKey(string type, object key, EntityFlavor flavor)
        {
            if (key is null)
                return null;

            Dictionary<object, OGM>? values;
            if (!entitiesByKey.TryGetValue((type, flavor), out values))
                return null;

            OGM? item;
            if (!values.TryGetValue(key, out item))
                return null;

            return item;
        }

        #endregion

        #region Action Distribution

        private LinkedList<RelationshipAction> actions = new LinkedList<RelationshipAction>();
        private LinkedList<RelationshipAction> forRetry = new LinkedList<RelationshipAction>();

        internal void Register(RelationshipAction action)
        {
            actions.AddLast(action);
            Distribute(action);
        }
        internal void Register(LinkedList<RelationshipAction> actions)
        {
            foreach (RelationshipAction action in actions)
                Register(action);
        }

        internal void Replay(IReplayableCollection collection)
        {
            foreach (RelationshipAction action in actions)
                action.ExecuteInMemory(collection);
        }
        private void Distribute(RelationshipAction action)
        {
            List<IReplayableCollection>? collections = registeredCollections.SelectMany(item => item.Value).SelectMany(item => item.Value).ToList();
            foreach (IReplayableCollection collection in collections)
                action.ExecuteInMemory(collection);
        }

        internal void LoadAll(Core.EntityCollectionBase collection)
        {
            if (collection is null)
                return;

            string relationshipName = collection.Relationship.Name;
            EntityFlavor flavor = collection.Parent.Flavor;

            Dictionary<string, HashSet<IReplayableCollection>>? properties;
            if (!registeredCollections.TryGetValue((relationshipName, flavor), out properties))
            {
                properties = new Dictionary<string, HashSet<IReplayableCollection>>();
                registeredCollections.Add((relationshipName, flavor), properties);
            }

            string propertyName = string.Concat(collection.Parent.GetEntity().Name, ".", collection.ParentProperty?.Name ?? "NonExisting");

            HashSet<IReplayableCollection>? values;
            if (properties.TryGetValue(propertyName, out values))
            {
                List<IReplayableCollection> collections = values.Where(item => !item.IsLoaded).ToList();

                const int chunkSize = 10000;
                int initialSize = Math.Min(chunkSize, collections.Count);
                foreach (ReadOnlyCollection<IReplayableCollection> chunk in collections.Chunks(chunkSize))
                {
                    List<OGM> parents = new List<OGM>(initialSize);
                    foreach (IReplayableCollection item in chunk)
                        if (item.Parent.PersistenceState != PersistenceState.New && item.Parent.PersistenceState != PersistenceState.NewAndChanged)
                            parents.Add(item.Parent);

                    Dictionary<OGM, RelationshipPersistenceProvider.CollectionItemList> allItems = RelationshipPersistenceProvider.Load(parents, collection);

                    foreach (IReplayableCollection item in chunk)
                    {
                        RelationshipPersistenceProvider.CollectionItemList? items = null;
                        if (allItems.TryGetValue(item.Parent, out items))
                            item.InitialLoad(items.Items);
                        else
                            item.InitialLoad(new List<CollectionItem>());
                    }
                }
            }

            if (!collection.IsLoaded)
                collection.InitialLoad(new List<CollectionItem>());
        }
        internal async Task LoadAllAsync(Core.EntityCollectionAsyncBase collection)
        {
            if (collection is null)
                return;

            string relationshipName = collection.Relationship.Name;
            EntityFlavor flavor = collection.Parent.Flavor;

            Dictionary<string, HashSet<IReplayableCollection>>? properties;
            if (!registeredCollections.TryGetValue((relationshipName, flavor), out properties))
            {
                properties = new Dictionary<string, HashSet<IReplayableCollection>>();
                registeredCollections.Add((relationshipName, flavor), properties);
            }

            string propertyName = string.Concat(collection.Parent.GetEntity().Name, ".", collection.ParentProperty?.Name ?? "NonExisting");

            HashSet<IReplayableCollection>? values;
            if (properties.TryGetValue(propertyName, out values))
            {
                List<IReplayableCollection> collections = values.Where(item => !item.IsLoaded).ToList();

                const int chunkSize = 10000;
                int initialSize = Math.Min(chunkSize, collections.Count);
                foreach (ReadOnlyCollection<IReplayableCollection> chunk in collections.Chunks(chunkSize))
                {
                    List<OGM> parents = new List<OGM>(initialSize);
                    foreach (IReplayableCollection item in chunk)
                        if (item.Parent.PersistenceState != PersistenceState.New && item.Parent.PersistenceState != PersistenceState.NewAndChanged)
                            parents.Add(item.Parent);

                    Dictionary<OGM, RelationshipPersistenceProvider.CollectionItemList> allItems = await RelationshipPersistenceProvider.LoadAsync(parents, collection);

                    foreach (IReplayableCollection item in chunk)
                    {
                        RelationshipPersistenceProvider.CollectionItemList? items = null;
                        if (allItems.TryGetValue(item.Parent, out items))
                            item.InitialLoad(items.Items);
                        else
                            item.InitialLoad(new List<CollectionItem>());
                    }
                }
            }

            if (!collection.IsLoaded)
                collection.InitialLoad(new List<CollectionItem>());
        }

        #endregion

        #region PersistenceProviderFactory

        public DatastoreModel Model { get; private set; }
        public PersistenceProvider PersistenceProvider => Model.PersistenceProvider;
        internal NodePersistenceProvider NodePersistenceProvider => PersistenceProvider.NodePersistenceProvider;
        internal RelationshipPersistenceProvider RelationshipPersistenceProvider => PersistenceProvider.RelationshipPersistenceProvider;

        #endregion

        #region Events

        public static void Execute(Action action, EventOptions withEvents = EventOptions.GraphEvents)
        {
            TransactionBase trans = RunningTransaction;
            EventOptions oldValue = trans.FireEvents;
            trans.FireEvents = withEvents;

            try
            {
                action.Invoke();
            }
            finally
            {
                trans.FireEvents = oldValue;
            }
        }
        public static T Execute<T>(Func<T> action, EventOptions withEvents = EventOptions.GraphEvents)
        {
            if (action is null)
                return default!;

            T result;
            TransactionBase trans = RunningTransaction;
            EventOptions oldValue = trans.FireEvents;
            trans.FireEvents = withEvents;

            try
            {
                result = action.Invoke();
            }
            finally
            {
                trans.FireEvents = oldValue;
            }

            return result;
        }
        public EventOptions FireEvents { get; protected set; }

        internal bool FireEntityEvents { get { return (FireEvents & EventOptions.EntityEvents) == EventOptions.EntityEvents; } }
        internal bool FireGraphEvents { get { return (FireEvents & EventOptions.GraphEvents) == EventOptions.GraphEvents; } }

        private readonly AsyncLocal<int> onNewDepth = new AsyncLocal<int>();

        internal void InvokeOnNew(EventHandler<EntityEventArgs> handler, OgmClass sender, EntityEventArgs args)
        {
            onNewDepth.Value++;
            try
            {
                handler(sender, args);
            }
            finally
            {
                onNewDepth.Value--;
            }
        }

        private void EnsureNotInOnNew(string operation)
        {
            if (onNewDepth.Value != 0)
                throw new InvalidOperationException($"Cannot {operation} from an OnNew handler.");
        }

        internal void RaiseOnBegin()
        {
            Action<Blocking.Transaction, TransactionEventArgs>? handlers = onBegin;
            if (handlers is null)
                return;

            beginHandlerRunning = true;
            transactionEventDepth.Value++;
            try
            {
                handlers((Blocking.Transaction)this, TransactionEventArgs.CreateInstance(EventTypeEnum.OnBegin, this));
            }
            catch (Exception e)
            {
                eventFailure = e;
                throw;
            }
            finally
            {
                transactionEventDepth.Value--;
                beginHandlerRunning = false;
            }
        }
        private async Task RaiseOnBeginAsync()
        {
            Func<Async.AsyncTransaction, TransactionEventArgs, Task>? handlers = onBeginAsync;
            if (handlers is null)
                return;

            beginHandlerRunning = true;
            transactionEventDepth.Value++;
            try
            {
                TransactionEventArgs args = TransactionEventArgs.CreateInstance(EventTypeEnum.OnBegin, this);
                foreach (Func<Async.AsyncTransaction, TransactionEventArgs, Task> handler in handlers.GetInvocationList())
                    await handler((Async.AsyncTransaction)this, args);
            }
            catch (Exception e)
            {
                eventFailure = e;
                throw;
            }
            finally
            {
                transactionEventDepth.Value--;
                beginHandlerRunning = false;
            }
        }
        public static bool HasRegisteredOnBeginHandlers => onBegin is not null || onBeginAsync is not null;
        public static bool RequireMatchingOnBeginHandlers { get; set; } = true;
        private static Action<Blocking.Transaction, TransactionEventArgs>? onBegin;
        private static Func<Async.AsyncTransaction, TransactionEventArgs, Task>? onBeginAsync;
        public static event Action<Blocking.Transaction, TransactionEventArgs> OnBegin
        {
            add { onBegin += value; }
            remove { onBegin -= value; }
        }
        public static event Func<Async.AsyncTransaction, TransactionEventArgs, Task> OnBeginAsync
        {
            add { onBeginAsync += value; }
            remove { onBeginAsync -= value; }
        }

        private readonly AsyncLocal<int> transactionEventDepth = new AsyncLocal<int>();
        private Exception? eventFailure;
        internal bool IsInTransactionEvent => transactionEventDepth.Value != 0;

        private void EnsureNotInTransactionEvent(string operation)
        {
            if (transactionEventDepth.Value != 0)
                throw new InvalidOperationException($"Cannot {operation} from a transaction event handler.");
        }

        public event Action<Blocking.Transaction, TransactionEventArgs>? OnBeforeFlush;
        public event Func<Async.AsyncTransaction, TransactionEventArgs, Task>? OnBeforeFlushAsync;
        public event Action<Blocking.Transaction, TransactionEventArgs>? OnBeforeCommit;
        public event Func<Async.AsyncTransaction, TransactionEventArgs, Task>? OnBeforeCommitAsync;
        public bool RequireMatchingBeforeFlushHandlers { get; set; } = true;
        public bool RequireMatchingBeforeCommitHandlers { get; set; } = true;

        private TransactionEventArgs CreateBeforeEventArgs(EventTypeEnum eventType)
        {
            IReadOnlyList<OGM>? pending = null;
            if (eventType == EventTypeEnum.OnBeforeFlush)
            {
                pending = Array.AsReadOnly(registeredEntities.Values.SelectMany(item => item.Values)
                    .Where(entity => entity.PersistenceState == PersistenceState.NewAndChanged ||
                        entity.PersistenceState == PersistenceState.LoadedAndChanged ||
                        entity.PersistenceState == PersistenceState.Delete ||
                        entity.PersistenceState == PersistenceState.ForceDelete).ToArray());
            }
            return TransactionEventArgs.CreateInstance(eventType, this, pending);
        }

        private bool RaiseBeforeEvent(EventTypeEnum eventType)
        {
            Action<Blocking.Transaction, TransactionEventArgs>? blocking = eventType == EventTypeEnum.OnBeforeFlush ? OnBeforeFlush : OnBeforeCommit;
            Func<Async.AsyncTransaction, TransactionEventArgs, Task>? asynchronous = eventType == EventTypeEnum.OnBeforeFlush ? OnBeforeFlushAsync : OnBeforeCommitAsync;
            bool requireMatching = eventType == EventTypeEnum.OnBeforeFlush ? RequireMatchingBeforeFlushHandlers : RequireMatchingBeforeCommitHandlers;
            ValidateCompletionHandlers(eventType, blocking, asynchronous, requireMatching);
            if (blocking is null)
                return false;

            transactionEventDepth.Value++;
            try
            {
                blocking((Blocking.Transaction)this, CreateBeforeEventArgs(eventType));
                return true;
            }
            catch (Exception e)
            {
                eventFailure = e;
                throw;
            }
            finally
            {
                transactionEventDepth.Value--;
            }
        }

        private async Task<bool> RaiseBeforeEventAsync(EventTypeEnum eventType)
        {
            Action<Blocking.Transaction, TransactionEventArgs>? blocking = eventType == EventTypeEnum.OnBeforeFlush ? OnBeforeFlush : OnBeforeCommit;
            Func<Async.AsyncTransaction, TransactionEventArgs, Task>? asynchronous = eventType == EventTypeEnum.OnBeforeFlush ? OnBeforeFlushAsync : OnBeforeCommitAsync;
            bool requireMatching = eventType == EventTypeEnum.OnBeforeFlush ? RequireMatchingBeforeFlushHandlers : RequireMatchingBeforeCommitHandlers;
            ValidateCompletionHandlers(eventType, blocking, asynchronous, requireMatching);
            if (asynchronous is null)
                return false;

            transactionEventDepth.Value++;
            try
            {
                TransactionEventArgs args = CreateBeforeEventArgs(eventType);
                foreach (Func<Async.AsyncTransaction, TransactionEventArgs, Task> handler in asynchronous.GetInvocationList())
                    await handler((Async.AsyncTransaction)this, args);
                return true;
            }
            catch (Exception e)
            {
                eventFailure = e;
                throw;
            }
            finally
            {
                transactionEventDepth.Value--;
            }
        }

        public event Action<TransactionCompletedEventArgs>? OnAfterCommit;
        public event Func<TransactionCompletedEventArgs, Task>? OnAfterCommitAsync;
        public event Action<TransactionCompletedEventArgs>? OnAfterRollback;
        public event Func<TransactionCompletedEventArgs, Task>? OnAfterRollbackAsync;

        public bool RequireMatchingAfterCommitHandlers { get; set; } = true;
        public bool RequireMatchingAfterRollbackHandlers { get; set; } = true;

        private void ValidateCompletionHandlers(EventTypeEnum eventType, Delegate? blocking, Delegate? asynchronous, bool requireMatching)
        {
            if (!requireMatching || (blocking is null && asynchronous is null))
                return;

            if ((blocking is null && Model.IsFlavorGenerated(EntityFlavor.Blocking)) ||
                (asynchronous is null && Model.IsFlavorGenerated(EntityFlavor.Async)))
                throw new InvalidOperationException($"{eventType} handlers must be registered for every generated flavor, or the matching requirement must be disabled.");
        }

        private void RaiseAfterCompletion(EventTypeEnum eventType)
        {
            Action<TransactionCompletedEventArgs>? blocking = eventType == EventTypeEnum.OnAfterCommit ? OnAfterCommit : OnAfterRollback;
            Func<TransactionCompletedEventArgs, Task>? asynchronous = eventType == EventTypeEnum.OnAfterCommit ? OnAfterCommitAsync : OnAfterRollbackAsync;
            bool requireMatching = eventType == EventTypeEnum.OnAfterCommit ? RequireMatchingAfterCommitHandlers : RequireMatchingAfterRollbackHandlers;
            ValidateCompletionHandlers(eventType, blocking, asynchronous, requireMatching);
            if (blocking is not null)
            {
                transactionEventDepth.Value++;
                try
                {
                    blocking(new TransactionCompletedEventArgs(eventType, transactionData));
                }
                finally
                {
                    transactionEventDepth.Value--;
                }
            }
        }

        private async Task RaiseAfterCompletionAsync(EventTypeEnum eventType)
        {
            Action<TransactionCompletedEventArgs>? blocking = eventType == EventTypeEnum.OnAfterCommit ? OnAfterCommit : OnAfterRollback;
            Func<TransactionCompletedEventArgs, Task>? asynchronous = eventType == EventTypeEnum.OnAfterCommit ? OnAfterCommitAsync : OnAfterRollbackAsync;
            bool requireMatching = eventType == EventTypeEnum.OnAfterCommit ? RequireMatchingAfterCommitHandlers : RequireMatchingAfterRollbackHandlers;
            ValidateCompletionHandlers(eventType, blocking, asynchronous, requireMatching);
            if (asynchronous is not null)
            {
                var args = new TransactionCompletedEventArgs(eventType, transactionData);
                transactionEventDepth.Value++;
                try
                {
                    foreach (Func<TransactionCompletedEventArgs, Task> handler in asynchronous.GetInvocationList())
                        await handler(args);
                }
                finally
                {
                    transactionEventDepth.Value--;
                }
            }
        }

        private readonly Lazy<ConcurrentDictionary<string, object>> transactionData = new Lazy<ConcurrentDictionary<string, object>>();
        internal ConcurrentDictionary<string, object> TransactionData => transactionData.Value;

        private KeyValuePair<string, object>[]? SnapshotTransactionData() =>
            transactionData.IsValueCreated ? transactionData.Value.ToArray() : null;

        private void RestoreTransactionData(KeyValuePair<string, object>[]? snapshot)
        {
            if (!transactionData.IsValueCreated)
                return;

            ConcurrentDictionary<string, object> data = transactionData.Value;
            data.Clear();
            if (snapshot is not null)
            {
                foreach (KeyValuePair<string, object> item in snapshot)
                    data[item.Key] = item.Value;
            }
        }

        private Dictionary<string, object?>? customState = null;
        public IDictionary<string, object?> CustomState
        {
            get
            {
                if (customState is null)
                {
                    lock (this)
                    {
                        if (customState is null)
                            customState = new Dictionary<string, object?>();
                    }
                }
                return customState;
            }
        }

        #endregion
    }
}
