#pragma warning disable CS8981

using System;
using System.Linq;
using System.Threading.Tasks;

using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Config;

using driver = Neo4j.Driver;
using Blueprint41.Events;

namespace Blueprint41.UnitTest.Mocks
{
    public class MockNeo4jPersistenceProvider : PersistenceProvider
    {
        internal MockNeo4jPersistenceProvider(DatastoreModel model, Uri? uri, AuthToken? authToken, string? database, AdvancedConfig? advancedConfig = null) 
            : base(model, uri, authToken, database, advancedConfig)
        {
        }

        public override Transaction NewTransaction(ReadWriteMode mode, OptimizeFor optimize = OptimizeFor.PartialSubGraphAccess)
        {
            return MockNeo4jTransaction.Get(DatastoreModel, mode, optimize, AdvancedConfig?.GetLogger());
        }
        public override AsyncTransaction NewAsyncTransaction(ReadWriteMode mode, OptimizeFor optimize = OptimizeFor.PartialSubGraphAccess)
        {
            return MockNeo4jAsyncTransaction.Get(DatastoreModel, mode, optimize, AdvancedConfig?.GetLogger());
        }

        internal static DriverSession CreateMockSession(TransactionBase transaction, ReadWriteMode readWriteMode, Bookmarks? consistency)
        {
            AccessMode accessMode = (readWriteMode == ReadWriteMode.ReadWrite) ? AccessMode.Write : AccessMode.Read;

            DriverSession session = transaction.PersistenceProvider.Driver.Session(c =>
            {
                if (transaction.PersistenceProvider.Database is not null)
                    c.WithDatabase(transaction.PersistenceProvider.Database);

                c.WithFetchSize(ConfigBuilder.Infinite);
                c.WithDefaultAccessMode(accessMode);

                if (consistency is not null)
                    c.WithBookmarks(consistency);
            });

            driver.IAsyncSession neo4jSession = (driver.IAsyncSession)session._instance;
            return new DriverSession(new MockSession(neo4jSession));
        }
    }

    public class MockNeo4jTransaction : Transaction
    {
        private MockNeo4jTransaction(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
            : base(model, readwrite, optimize, logger)
        {
        }

        static internal Transaction Get(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            MockNeo4jTransaction transaction = new MockNeo4jTransaction(model, readwrite, optimize, logger);
            transaction.Activate();

            return transaction;
        }

        protected override void Initialize()
        {
            _driverSession = MockNeo4jPersistenceProvider.CreateMockSession(this, ReadWriteMode, Consistency);
        }

        new public virtual DriverTransaction? GetDriverTransaction()
        {
            if (!InTransaction)
                return null;

            if (_driverTransaction is null && _driverSession is not null)
                _driverTransaction = Swap(_driverSession.BeginTransaction());

            return _driverTransaction;
        }
        new public virtual async Task<DriverTransaction?> GetDriverTransactionAsync()
        {
            if (!InTransaction)
                return null;

            if (_driverTransaction is null && _driverSession is not null)
                _driverTransaction = Swap(await _driverSession.BeginTransactionAsync());

            return _driverTransaction;
        }

        private DriverTransaction Swap(DriverTransaction transaction)
        {
            driver.IAsyncTransaction neo4jTransaction = (driver.IAsyncTransaction)transaction._instance;

            return new DriverTransaction(new MockTransaction(neo4jTransaction));
        }
    }

    public class MockNeo4jAsyncTransaction : AsyncTransaction
    {
        private MockNeo4jAsyncTransaction(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
            : base(model, readwrite, optimize, logger)
        {
        }

        static internal AsyncTransaction Get(DatastoreModel model, ReadWriteMode readwrite, OptimizeFor optimize, TransactionLogger? logger)
        {
            MockNeo4jAsyncTransaction transaction = new MockNeo4jAsyncTransaction(model, readwrite, optimize, logger);
            transaction.Activate();

            return transaction;
        }

        protected override void Initialize()
        {
            _driverSession = MockNeo4jPersistenceProvider.CreateMockSession(this, ReadWriteMode, Consistency);
        }
    }
}
