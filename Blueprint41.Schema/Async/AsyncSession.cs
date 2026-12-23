using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Async
{
    /// <summary>
    /// An async session. Use it with <c>await using (AsyncSession.Begin&lt;TModel&gt;()) { ... }</c>.
    /// <para>For blocking code use <see cref="Blocking.Session"/> instead.</para>
    /// </summary>
    public class AsyncSession : SessionBase, IStatementRunnerAsync
    {
        public override EntityFlavor Flavor => EntityFlavor.Async;

        protected AsyncSession(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
            : base(model, readwrite, optimize, logger)
        {
        }

        internal static AsyncSession Get(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            AsyncSession session = new AsyncSession(model, readwrite, optimize, logger);
            session.Activate();

            return session;
        }

        #region Begin

        public static AsyncSession Begin<TModel>()
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess);

        public static AsyncSession Begin<TModel>(ReadWriteMode readWriteMode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(readWriteMode, OptimizeFor.PartialSubGraphAccess);

        public static AsyncSession Begin<TModel>(OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, mode);

        public static AsyncSession Begin<TModel>(ReadWriteMode readWriteMode, OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => DatastoreModel<TModel>.Model.PersistenceProvider.NewAsyncSession(readWriteMode, mode);

        #endregion

        /// <summary>
        /// The ambient async session.
        /// </summary>
        /// <exception cref="InvalidOperationException">When there is no running session, or when the running session is a blocking <see cref="Blocking.Session"/>.</exception>
        public static new AsyncSession RunningSession
        {
            get
            {
                SessionBase session = SessionBase.RunningSession;

                if (session is not AsyncSession asyncSession)
                    throw new InvalidOperationException($"The running session is a blocking {nameof(Blocking.Session)}, use the blocking API inside it, e.g. 'Session.Run(...)'.");

                return asyncSession;
            }
        }

        public static new Task<AsyncResultCursor> RunAsync(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatementAsync(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        public static new Task<AsyncResultCursor> RunAsync(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningSession.RunStatementAsync(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        Task<AsyncResultCursor> IStatementRunnerAsync.RunAsync(string cypher, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatementAsync(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        Task<AsyncResultCursor> IStatementRunnerAsync.RunAsync(string cypher, Dictionary<string, object?>? parameters, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatementAsync(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        public AsyncSession WithConsistency(params Bookmarks[] consistency)
        {
            ApplyConsistency(consistency);
            return this;
        }
        public AsyncSession WithConsistency(params string[] consistencyTokens)
        {
            ApplyConsistency(consistencyTokens);
            return this;
        }

        public ValueTask DisposeAsync() => DisposeScopeAsync();

        protected override void DisposeFromFinalizer()
        {
            // Never block the finalizer thread: start the async cleanup and observe its outcome in the background.
            _ = DisposeScopeAsync().AsTask().ContinueWith(task => _ = task.Exception, TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}
