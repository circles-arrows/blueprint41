#pragma warning disable CS8981 // Names should not be lower type only

using System;
using System.Linq;

using NUnit.Framework;

using Blueprint41.Core;
using Blueprint41.UnitTest.DataStore;
using Blueprint41.Persistence;
using System.Threading.Tasks;
using Blueprint41.Async;

namespace Blueprint41.UnitTest.Tests.Async
{
    /// <summary>
    /// Before running test, be sure to back up the exisiting neo4j database. 
    /// </summary>
    [TestFixture]
    internal class TestNeo4jTransaction : TestBase
    {
        [Test]
        public void EnsureThereShouldBeATransactionWhenRunningNeo4jCypher()
        {
            InvalidOperationException exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            {
                return AsyncTransaction.RunAsync("CREATE (n:Person { name: 'Address', title: 'Developer' })");
            });

            Assert.That(exception.Message, Contains.Substring("There is no transaction, you should create one first -> using (Transaction.Begin<TModel>()) { ... Transaction.Commit(); } or await using (AsyncTransaction.Begin<TModel>()) { ... await AsyncTransaction.CommitAsync(); }"));
        }

        [Test]
        public async Task EnsureRunningTransactionIsNeo4jTransaction()
        {
            await using (AsyncTransaction.Begin<MockModel>())
                Assert.IsInstanceOf<AsyncTransaction>(AsyncTransaction.RunningTransaction);
        }

        [Test]
        public async Task EnsureBlockingCallsAreRejectedInsideAsyncTransaction()
        {
            await using (AsyncTransaction.Begin<MockModel>())
            {
                InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => global::Blueprint41.Blocking.Transaction.Commit());
                Assert.That(exception.Message, Contains.Substring("The running transaction is an AsyncTransaction, blocking calls are not allowed inside it."));

                exception = Assert.Throws<InvalidOperationException>(() => global::Blueprint41.Blocking.Transaction.Run("RETURN 1"));
                Assert.That(exception.Message, Contains.Substring("The running transaction is an AsyncTransaction, blocking calls are not allowed inside it."));
            }
        }

        [Test]
        public async Task AsyncStatementReturnsAsyncCursor()
        {
            await using (AsyncTransaction.Begin<MockModel>())
            {
                AsyncResultCursor cursor = await AsyncTransaction.RunAsync("RETURN 1 AS value");
                Record record = await cursor.FirstAsync();
                Assert.That(record["value"].As<long>(), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task EnsureBlockingCallsAreRejectedInsideAsyncSession()
        {
            await using (AsyncSession.Begin<MockModel>())
            {
                InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => global::Blueprint41.Blocking.Session.Run("RETURN 1"));
                Assert.That(exception.Message, Contains.Substring("The running session is an AsyncSession, blocking calls are not allowed inside it."));
            }
        }

        [Test]
        public void EnsureNotAbleToTransactAfterCommit()
        {
            InvalidOperationException exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
                {
                    // Let us try to create an entity
                    await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");

                    await AsyncTransaction.CommitAsync();

                    // This statement should throw invalid operation exception
                    AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                    Record record = await result.FirstAsync();
                    NodeResult loaded = record["n"].As<NodeResult>();

                    Assert.AreEqual(loaded.Properties["name"], "Address");
                    Assert.AreEqual(loaded.Properties["title"], "Developer");
                }
            });

            Assert.That(exception.Message, Contains.Substring("The transaction was already committed or rolled back."));
        }

        [Test]
        public async Task EnsureCanCreateAnEntity()
        {
            await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                // Let us try to create an entity
                await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");

                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record record = await result.FirstAsync();
                NodeResult loaded = record["n"].As<NodeResult>();

                Assert.AreEqual(loaded.Properties["name"], "Address");
                Assert.AreEqual(loaded.Properties["title"], "Developer");

                await AsyncTransaction.CommitAsync();
            }
        }

        [Test]
        public async Task EnsureEntityShouldNotBeAddedAfterRollback()
        {
            await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                // Let us try to create an entity
                await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");

                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record record = await result.FirstAsync();
                NodeResult loaded = record["n"].As<NodeResult>();

                Assert.AreEqual(loaded.Properties["name"], "Address");
                Assert.AreEqual(loaded.Properties["title"], "Developer");

                await AsyncTransaction.RollbackAsync();
            }

            await using (AsyncTransaction.Begin<MockModel>())
            {
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record? record = await result.FirstOrDefaultAsync();
                Assert.IsNull(record);
            }
        }

        [Test]
        public void EnsureEntityShouldNotBeRollbackedAfterCommitedAndViceVersa()
        {
            InvalidOperationException exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
                {
                    // Let us try to create an entity
                    await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");

                    AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                    Record record = await result.FirstAsync();
                    NodeResult loaded = record["n"].As<NodeResult>();

                    Assert.AreEqual(loaded.Properties["name"], "Address");
                    Assert.AreEqual(loaded.Properties["title"], "Developer");

                    await AsyncTransaction.CommitAsync();
                    await AsyncTransaction.RollbackAsync();
                }
            });

            Assert.That(exception.Message, Contains.Substring("The transaction was already committed or rolled back."));

            InvalidOperationException exception2 = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
                {
                    // Let us try to create an entity
                    await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");

                    AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                    Record record = await result.FirstAsync();
                    NodeResult loaded = record["n"].As<NodeResult>();

                    Assert.AreEqual(loaded.Properties["name"], "Address");
                    Assert.AreEqual(loaded.Properties["title"], "Developer");

                    await AsyncTransaction.RollbackAsync();
                    await AsyncTransaction.CommitAsync();
                }
            });

            Assert.That(exception2.Message, Contains.Substring("The transaction was already committed or rolled back."));
        }

        [Test]
        public async Task EnsureEntityIsCreatedRegardlessAnExceptionIsThrown()
        {
            Assert.ThrowsAsync<Exception>(async () =>
            {
                await using (AsyncTransaction.Begin<MockModel>())
                {
                    // Let us try to create an entity
                    await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");
                    await AsyncTransaction.CommitAsync();
                    throw new Exception();
                }
            });

            await using (AsyncTransaction.Begin<MockModel>())
            {
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record record = await result.FirstAsync();
                NodeResult loaded = record["n"].As<NodeResult>();

                Assert.AreEqual(loaded.Properties["name"], "Address");
                Assert.AreEqual(loaded.Properties["title"], "Developer");
            }
        }

        [Test]
        public async Task EnsureEntityIsRolledbackWhenExceptionIsThrown()
        {
            Assert.ThrowsAsync<Exception>(async () =>
            {
                await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
                {
                    // Let us try to create an entity
                    await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");
                    throw new Exception();
                }
            });

            await using (AsyncTransaction.Begin<MockModel>())
            {
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record? record = await result.FirstOrDefaultAsync();
                Assert.IsNull(record);
            }
        }

        [Test]
        public async Task EnsureEntityIsFlushedAfterTransaction()
        {
            await using (AsyncTransaction.Begin<MockModel>(ReadWriteMode.ReadWrite))
            {
                await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record record = await result.FirstAsync();

                NodeResult loaded = record["n"].As<NodeResult>();
                Assert.AreEqual(loaded.Properties["name"], "Address");
                Assert.AreEqual(loaded.Properties["title"], "Developer");

                await AsyncTransaction.FlushAsync();
            }

            await using (AsyncTransaction.Begin<MockModel>())
            {
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record? record = await result.FirstOrDefaultAsync();
                Assert.IsNull(record);
            }
        }

        [Test]
        public async Task EnsureEntityIsCreatedEvenFlushedWithoutTransaction()
        {
            await using (AsyncTransaction.Begin<MockModel>())
            {
                await AsyncTransaction.RunAsync("CREATE (n:SampleEntity { name: 'Address', title: 'Developer' })");
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record record = await result.FirstAsync();

                NodeResult loaded = record["n"].As<NodeResult>();
                Assert.AreEqual(loaded.Properties["name"], "Address");
                Assert.AreEqual(loaded.Properties["title"], "Developer");

                await AsyncTransaction.CommitAsync();
            }

            await using (AsyncTransaction.Begin<MockModel>())
            {
                AsyncResultCursor result = await AsyncTransaction.RunAsync("Match (n:SampleEntity) Return n");
                Record record = await result.FirstAsync();

                NodeResult loaded = record["n"].As<NodeResult>();
                Assert.AreEqual(loaded.Properties["name"], "Address");
                Assert.AreEqual(loaded.Properties["title"], "Developer");
            }
        }
    }
}
