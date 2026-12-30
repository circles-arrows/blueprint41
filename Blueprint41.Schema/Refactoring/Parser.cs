using System;
using System.Diagnostics;
using System.Collections.Generic;
using driver = Blueprint41.Persistence;
using Blueprint41.Blocking;

namespace Blueprint41.Refactoring
{
    internal class Parser
    {
        internal Parser(DatastoreModel model)
        {
            Model = model;
        }

        private readonly DatastoreModel Model;

        #region Parser Logic

        private driver.ResultCursor PrivateExecute(IStatementRunner runner, string cypher, Dictionary<string, object?>? parameters)
        {
            if (parameters is null || parameters.Count == 0)
                return runner.Run(cypher);
            else
                return runner.Run(cypher, parameters);
        }

        internal void Execute(string cypher, Dictionary<string, object?>? parameters, bool withTransaction = true, Action<driver.ResultCursor>? logic = null, bool separateSchemaOperation = false)
        {
            if (!ShouldExecute)
                return;

            if (!separateSchemaOperation && Model.IsRunningUpgradeScript && TransactionBase.Current is IStatementRunner current && ReferenceEquals(TransactionBase.RunningTransaction.Model, Model))
            {
                driver.ResultCursor result = PrivateExecute(current, cypher, parameters);
                logic?.Invoke(result);
                result.Consume();
            }
            else if (withTransaction)
            {
                using (IStatementRunner runner = Model.PersistenceProvider.NewTransaction(ReadWriteMode.ReadWrite))
                {
                    driver.ResultCursor result = separateSchemaOperation && Model.IsRunningBatchedUpgradeScript
                        ? ((TransactionBase)runner).RunIdempotentStatement(cypher, parameters)
                        : PrivateExecute(runner, cypher, parameters);
                    logic?.Invoke(result);
                    Transaction.Commit();
                }
            }
            else
            {
                using (IStatementRunner runner = Model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                {
                    driver.ResultCursor result = separateSchemaOperation && Model.IsRunningBatchedUpgradeScript
                        ? ((SessionBase)runner).RunIdempotentStatement(cypher, parameters)
                        : PrivateExecute(runner, cypher, parameters);
                    logic?.Invoke(result);
                    result.Consume();
                }
            }
        }
        internal void ExecuteBatched(string cypher, Dictionary<string, object?>? parameters)
        {
            if (!ShouldExecute)
                return;

            driver.Counters counters;
            do
            {
                if (Model.IsRunningUpgradeScript && !Model.IsRunningBatchedUpgradeScript && TransactionBase.Current is IStatementRunner current && ReferenceEquals(TransactionBase.RunningTransaction.Model, Model))
                {
                    counters = PrivateExecute(current, cypher, parameters).Statistics();
                }
                else
                {
                    using (IStatementRunner runner = Model.PersistenceProvider.NewTransaction(ReadWriteMode.ReadWrite))
                    {
                        driver.ResultCursor result = PrivateExecute(runner, cypher, parameters);
                        counters = result.Statistics();
                        Transaction.Commit();
                    }
                }
            }
            while (counters.ContainsUpdates);
        }

        internal bool LogToDebugger { get; set; } = true;
        internal bool LogToConsole { get; set; } = false;

        internal void Log(string message, params object[] args)
        {
            if (LogToDebugger)
                Debug.WriteLine(message, args);

            if (LogToConsole)
                Console.WriteLine(message, args);
        }

        #endregion

        #region Neo4j Access Logic

        internal void InitializeVersion()
        {
            using (IStatementRunner runner = Model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
            {
                var records = runner.Run("MERGE (version:RefactorVersion) RETURN count(version) AS Count").ToList();
                if (records.Count != 1 || records[0]["Count"].As<long>() != 1)
                    throw new InvalidOperationException("The database must contain exactly one RefactorVersion node.");
            }
        }

        /// <summary>
        /// Records the model's initial storage conversions on the RefactorVersion node, or checks them against the recorded ones once a script has completed.
        /// Databases without a recorded value (new or created with Blueprint41 version 1) adopt the model's options.
        /// </summary>
        internal void VerifyInitialStorageConversions(string signature)
        {
            using (IStatementRunner runner = Model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
            {
                var records = runner.Run("MATCH (version:RefactorVersion) RETURN version.InitialStorageConversions AS Stored, version.Major IS NOT NULL AS HasRun").ToList();
                if (records.Count != 1)
                    throw new InvalidOperationException("The database must contain exactly one RefactorVersion node.");

                string? stored = records[0]["Stored"] as string;
                bool hasRun = records[0]["HasRun"].As<bool>();
                if (stored is not null && hasRun)
                {
                    string? difference = StorageOptions.GetSignatureDifference(stored, signature);
                    if (difference is not null)
                        throw new InvalidOperationException($"The initial storage conversions of model '{Model.GetType().Name}' differ from the ones recorded in the database ({difference}). " +
                            "Restore the original InitialStorageConversions() result and change storage representations with Refactor.RegisterStorageConversion in an upgrade script.");
                    return;
                }

                if (stored != signature)
                    runner.Run("MATCH (version:RefactorVersion) SET version.InitialStorageConversions = $value", new Dictionary<string, object?> { { "value", signature } }).Consume();
            }
        }

        public bool HasScript(DatastoreModel.UpgradeScript script)
        {
            return WithStatementRunner(delegate (IStatementRunner runner)
            {
                // the HasScriptPrivate method doesn't set hasScript = true
                hasScript = runner.PersistenceProvider.Translator.HasScript(script);
                return hasScript;
            });
        }
        internal void ForceScript(Action action)
        {
            bool tmp = hasScript;
            hasScript = false;
            try
            {
                action.Invoke();
            }
            finally
            {
                hasScript = tmp;
            }
        }
        public void CommitScript(DatastoreModel.UpgradeScript script)
        {
            WithStatementRunner(delegate (IStatementRunner runner)
            {
                runner.PersistenceProvider.Translator.CommitScript(script);
                hasScript = true;
            });
        }

        private bool hasScript = true;
        internal bool ShouldExecute { get { return !hasScript; } }

        internal bool ShouldRefreshFunctionalIds()
        {
            return WithStatementRunner(delegate (IStatementRunner runner)
            {
                bool shouldRefresh = runner.PersistenceProvider.Translator.ShouldRefreshFunctionalIds();
                hasScript = !shouldRefresh;
                return shouldRefresh;
            });
        }


        public void SetLastRun()
        {
            WithStatementRunner(delegate (IStatementRunner runner)
            {
                runner.PersistenceProvider.Translator.SetLastRun();
                hasScript = true;
            });
        }

        private void WithStatementRunner(Action<IStatementRunner> action)
        {
            IStatementRunner? runner = TransactionBase.Current as IStatementRunner ?? SessionBase.Current as IStatementRunner;
            if (runner is not null)
            {
                action(runner);
            }
            else
            {
                using (runner = Model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                {
                    action(runner);
                }
            }
        }
        private T WithStatementRunner<T>(Func<IStatementRunner, T> action)
        {
            IStatementRunner? runner = TransactionBase.Current as IStatementRunner ?? SessionBase.Current as IStatementRunner;
            if (runner is not null)
            {
                return action(runner);
            }
            else
            {
                using (runner = Model.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                {
                    return action(runner);
                }
            }
        }

        #endregion
    }
}
