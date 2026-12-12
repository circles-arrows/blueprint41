using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

using Blueprint41.Config;
using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41
{
    /// <summary>
    /// Flavor neutral base class for <see cref="Blocking.Session"/> and <see cref="Async.AsyncSession"/>.
    /// <para>Members that touch the database are not public here, the derived classes expose either the blocking or the async flavor of them.</para>
    /// </summary>
    public abstract class SessionBase : DisposableScope<SessionBase>
    {
        protected DriverSession? _driverSession = null;
        protected IQueryRunner? StatementRunner => _driverSession;

        protected SessionBase(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            Logger = logger;
            OptimizeFor = optimize;
            ReadWriteMode = readwrite;

            Model = model;
        }

        /// <summary>
        /// Makes this session the ambient (running) session. Must be called once by the factory method that creates the session.
        /// </summary>
        protected void Activate()
        {
            Attach();
            TransactionDate = DateTime.UtcNow;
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
        }

        private protected TransactionLogger? Logger { get; private set; }
        public static void Log(string message) => RunningSession.Logger?.Log(message);

        public abstract EntityFlavor Flavor { get; }
        public DateTime TransactionDate { get; private set; }
        public OptimizeFor OptimizeFor { get; private set; }
        public ReadWriteMode ReadWriteMode { get; private set; }

        #region Session Logic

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

        static protected internal Task<AsyncResultCursor> RunAsync(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatementAsync(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        static protected internal Task<AsyncResultCursor> RunAsync(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatementAsync(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);
        static protected internal ResultCursor Run(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatement(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        static protected internal ResultCursor Run(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatement(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        protected internal Task<AsyncResultCursor> RunStatementAsync(string cypher, Dictionary<string, object?>? parameters = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0)
        {
            Model.EnsureStatementAllowed(async: true);
            if (PersistenceProvider.IsVoidProvider)
            {
#if DEBUG
                Logger?.Start();
                if (Logger is not null)
                    Logger.Stop(cypher, null, memberName, sourceFilePath, sourceLineNumber);
#endif
                return Task.FromResult(new AsyncResultCursor());
            }
            else
            {
                Refactoring.UpgradeLock.CurrentFor(Model)?.Renew();

                if (StatementRunner is null)
                    throw new InvalidOperationException("The current transaction was already committed or rolled back.");

                if (parameters is null)
                    return StatementRunner.RunAsync(cypher);
                else
                    return StatementRunner.RunAsync(cypher, parameters);
            }
        }
        protected internal ResultCursor RunStatement(string cypher, Dictionary<string, object?>? parameters = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0)
        {
            Model.EnsureStatementAllowed(async: false);
            return RunStatementCore(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);
        }

        internal ResultCursor RunIdempotentStatement(string cypher, Dictionary<string, object?>? parameters = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0)
        {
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

                if (StatementRunner is null)
                    throw new InvalidOperationException("The current transaction was already committed or rolled back.");

                if (parameters is null)
                    return StatementRunner.Run(cypher);
                else
                    return StatementRunner.Run(cypher, parameters);
            }
        }

        /// <summary>
        /// The ambient session, regardless of its flavor.
        /// <para>Use <see cref="Blocking.Session.RunningSession"/> or <see cref="Async.AsyncSession.RunningSession"/> to get it as the flavor you need.</para>
        /// </summary>
        public static SessionBase RunningSession
        {
            get
            {
                SessionBase? session = Current;

                if (session is null)
                    throw new InvalidOperationException("There is no session, you should create one first -> using (Session.Begin<TModel>()) { ... } or await using (AsyncSession.Begin<TModel>()) { ... }");

                return session;
            }
        }

        public Bookmarks? GetConsistency() => (_driverSession is not null) ? Driver.I_ASYNC_SESSION.LastBookmarks(_driverSession._instance) : null;

        #endregion

        #region PersistenceProviderFactory

        public DatastoreModel Model { get; private set; }
        public PersistenceProvider PersistenceProvider => Model.PersistenceProvider;
        internal NodePersistenceProvider NodePersistenceProvider => PersistenceProvider.NodePersistenceProvider;
        internal RelationshipPersistenceProvider RelationshipPersistenceProvider => PersistenceProvider.RelationshipPersistenceProvider;

        #endregion

        protected override void Cleanup()
        {
            DriverSession? s = _driverSession;
            if (s is not null)
                s.Dispose();
        }
        protected override async Task CleanupAsync()
        {
            DriverSession? s = _driverSession;
            if (s is not null)
                await s.DisposeAsync();
        }
    }
}
