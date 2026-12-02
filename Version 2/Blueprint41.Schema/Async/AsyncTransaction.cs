using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Async
{
    /// <summary>
    /// An async transaction. Use it with <c>await using (AsyncTransaction.Begin&lt;TModel&gt;()) { ... await AsyncTransaction.CommitAsync(); }</c>.
    /// <para>For blocking code use <see cref="Blocking.Transaction"/> instead.</para>
    /// </summary>
    public class AsyncTransaction : TransactionBase, IStatementRunnerAsync
    {
        public override EntityFlavor Flavor => EntityFlavor.Async;

        protected AsyncTransaction(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
            : base(model, readwrite, optimize, logger)
        {
        }

        internal static AsyncTransaction Get(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            AsyncTransaction transaction = new AsyncTransaction(model, readwrite, optimize, logger);
            transaction.Activate();

            return transaction;
        }

        #region Begin

        public static AsyncTransaction Begin<TModel>()
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess);

        public static AsyncTransaction Begin<TModel>(ReadWriteMode readWriteMode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(readWriteMode, OptimizeFor.PartialSubGraphAccess);

        public static AsyncTransaction Begin<TModel>(OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, mode);

        public static AsyncTransaction Begin<TModel>(ReadWriteMode readWriteMode, OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => DatastoreModel<TModel>.Model.PersistenceProvider.NewAsyncTransaction(readWriteMode, mode);

        #endregion

        /// <summary>
        /// The ambient async transaction.
        /// </summary>
        /// <exception cref="InvalidOperationException">When there is no running transaction, or when the running transaction is a blocking <see cref="Blocking.Transaction"/>.</exception>
        public static new AsyncTransaction RunningTransaction
        {
            get
            {
                TransactionBase trans = TransactionBase.RunningTransaction;

                if (trans is not AsyncTransaction asyncTransaction)
                    throw new InvalidOperationException($"The running transaction is a blocking {nameof(Blocking.Transaction)}, use the blocking API inside it, e.g. 'Transaction.Commit()'.");

                return asyncTransaction;
            }
        }

        public static Task FlushAsync() => RunningTransaction.FlushCoreAsync();
        public static Task CommitAsync() => RunningTransaction.CommitCoreAsync();
        public static Task RollbackAsync() => RunningTransaction.RollbackCoreAsync();

        public static new Task<AsyncResultCursor> RunAsync(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatementAsync(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        public static new Task<AsyncResultCursor> RunAsync(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatementAsync(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        Task<AsyncResultCursor> IStatementRunnerAsync.RunAsync(string cypher, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatementAsync(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        Task<AsyncResultCursor> IStatementRunnerAsync.RunAsync(string cypher, Dictionary<string, object?>? parameters, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatementAsync(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        public AsyncTransaction WithConsistency(params Bookmarks[] consistency)
        {
            ApplyConsistency(consistency);
            return this;
        }
        public AsyncTransaction WithConsistency(params string[] consistencyTokens)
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
