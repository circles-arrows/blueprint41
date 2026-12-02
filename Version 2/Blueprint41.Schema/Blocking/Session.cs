using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Blocking
{
    /// <summary>
    /// A blocking session. Use it with <c>using (Session.Begin&lt;TModel&gt;()) { ... }</c>.
    /// <para>For async code use <see cref="Async.AsyncSession"/> instead.</para>
    /// </summary>
    public class Session : SessionBase, IStatementRunner
    {
        public override EntityFlavor Flavor => EntityFlavor.Blocking;

        protected Session(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
            : base(model, readwrite, optimize, logger)
        {
        }

        internal static Session Get(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            Session session = new Session(model, readwrite, optimize, logger);
            session.Activate();

            return session;
        }

        #region Begin

        public static Session Begin<TModel>()
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess);

        public static Session Begin<TModel>(ReadWriteMode readWriteMode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(readWriteMode, OptimizeFor.PartialSubGraphAccess);

        public static Session Begin<TModel>(OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, mode);

        public static Session Begin<TModel>(ReadWriteMode readWriteMode, OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => DatastoreModel<TModel>.Model.PersistenceProvider.NewSession(readWriteMode, mode);

        #endregion

        /// <summary>
        /// The ambient blocking session.
        /// </summary>
        /// <exception cref="InvalidOperationException">When there is no running session, or when the running session is an <see cref="Async.AsyncSession"/>.</exception>
        public static new Session RunningSession
        {
            get
            {
                SessionBase session = SessionBase.RunningSession;

                if (session is not Session blocking)
                    throw new InvalidOperationException($"The running session is an {nameof(Async.AsyncSession)}, blocking calls are not allowed inside it. Use the async API instead, e.g. 'await AsyncSession.RunAsync(...)'.");

                return blocking;
            }
        }

        public static new ResultCursor Run(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatement(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        public static new ResultCursor Run(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatement(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        ResultCursor IStatementRunner.Run(string cypher, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatement(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        ResultCursor IStatementRunner.Run(string cypher, Dictionary<string, object?>? parameters, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatement(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        public Session WithConsistency(params Bookmarks[] consistency)
        {
            ApplyConsistency(consistency);
            return this;
        }
        public Session WithConsistency(params string[] consistencyTokens)
        {
            ApplyConsistency(consistencyTokens);
            return this;
        }

        public void Dispose() => DisposeScope();
    }
}
