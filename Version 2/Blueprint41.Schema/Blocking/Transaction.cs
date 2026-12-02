using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Blocking
{
    /// <summary>
    /// A blocking transaction. Use it with <c>using (Transaction.Begin&lt;TModel&gt;()) { ... Transaction.Commit(); }</c>.
    /// <para>For async code use <see cref="Async.AsyncTransaction"/> instead.</para>
    /// </summary>
    public class Transaction : TransactionBase, IStatementRunner
    {
        public override EntityFlavor Flavor => EntityFlavor.Blocking;

        protected Transaction(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
            : base(model, readwrite, optimize, logger)
        {
        }

        internal static Transaction Get(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            Transaction transaction = new Transaction(model, readwrite, optimize, logger);
            transaction.Activate();

            return transaction;
        }

        #region Begin

        public static Transaction Begin<TModel>()
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess);

        public static Transaction Begin<TModel>(ReadWriteMode readWriteMode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(readWriteMode, OptimizeFor.PartialSubGraphAccess);

        public static Transaction Begin<TModel>(OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => Begin<TModel>(ReadWriteMode.ReadWrite, mode);

        public static Transaction Begin<TModel>(ReadWriteMode readWriteMode, OptimizeFor mode)
            where TModel : DatastoreModel<TModel>, new()
            => DatastoreModel<TModel>.Model.PersistenceProvider.NewTransaction(readWriteMode, mode);

        #endregion

        /// <summary>
        /// The ambient blocking transaction.
        /// </summary>
        /// <exception cref="InvalidOperationException">When there is no running transaction, or when the running transaction is an <see cref="Async.AsyncTransaction"/>.</exception>
        public static new Transaction RunningTransaction
        {
            get
            {
                TransactionBase trans = TransactionBase.RunningTransaction;

                if (trans is not Transaction blocking)
                    throw new InvalidOperationException($"The running transaction is an {nameof(Async.AsyncTransaction)}, blocking calls are not allowed inside it. Use the async API instead, e.g. 'await AsyncTransaction.CommitAsync()'.");

                return blocking;
            }
        }

        public static void Flush() => RunningTransaction.FlushCore();
        public static void Commit() => RunningTransaction.CommitCore();
        public static void Rollback() => RunningTransaction.RollbackCore();

        public static new ResultCursor Run(string cypher, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatement(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        public static new ResultCursor Run(string cypher, Dictionary<string, object?>? parameters, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "", [CallerLineNumber] int sourceLineNumber = 0) => RunningTransaction.RunStatement(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        ResultCursor IStatementRunner.Run(string cypher, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatement(cypher, null, memberName, sourceFilePath, sourceLineNumber);
        ResultCursor IStatementRunner.Run(string cypher, Dictionary<string, object?>? parameters, string memberName, string sourceFilePath, int sourceLineNumber) => RunStatement(cypher, parameters, memberName, sourceFilePath, sourceLineNumber);

        public Transaction WithConsistency(params Bookmarks[] consistency)
        {
            ApplyConsistency(consistency);
            return this;
        }
        public Transaction WithConsistency(params string[] consistencyTokens)
        {
            ApplyConsistency(consistencyTokens);
            return this;
        }

        public void Dispose() => DisposeScope();
    }
}
