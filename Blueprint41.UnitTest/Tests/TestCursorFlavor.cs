using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Blueprint41.Async;
using Blueprint41.Blocking;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

using AsyncModel = Datastore.Manipulation.Async;
using SyncModel = Datastore.Manipulation.Sync;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    internal class TestCursorFlavor
    {
        [Test]
        public void CursorPublicMethodsExposeOnlyTheirOwnFlavor()
        {
            string[] blocking = { "Keys", "Consume", "Peek", "Statistics", "Fetch", "First", "FirstOrDefault", "ToList" };
            foreach (string name in blocking)
            {
                Assert.That(typeof(ResultCursor).GetMethods().Any(method => method.Name == name), Is.True, name);
                Assert.That(typeof(AsyncResultCursor).GetMethods().Any(method => method.Name == name), Is.False, name);
                Assert.That(typeof(AsyncResultCursor).GetMethods().Any(method => method.Name == name + "Async"), Is.True, name);
                Assert.That(typeof(ResultCursor).GetMethods().Any(method => method.Name == name + "Async"), Is.False, name);
            }
        }

        [Test]
        public void StatementRunnerReturnTypesMatchTheirFlavor()
        {
            Assert.That(typeof(IQueryRunner).GetMethods().Where(method => method.Name == "Run").Select(method => method.ReturnType), Is.All.EqualTo(typeof(ResultCursor)));
            Assert.That(typeof(IQueryRunner).GetMethods().Where(method => method.Name == "RunAsync").Select(method => method.ReturnType), Is.All.EqualTo(typeof(Task<AsyncResultCursor>)));
            Assert.That(typeof(IStatementRunner).GetMethods().Where(method => method.Name == "Run").Select(method => method.ReturnType), Is.All.EqualTo(typeof(ResultCursor)));
            Assert.That(typeof(IStatementRunnerAsync).GetMethods().Where(method => method.Name == "RunAsync").Select(method => method.ReturnType), Is.All.EqualTo(typeof(Task<AsyncResultCursor>)));
        }

        [Test]
        public async Task VoidCursorsReturnEmptyResults()
        {
            ResultCursor blocking = (ResultCursor)Activator.CreateInstance(typeof(ResultCursor), true)!;
            AsyncResultCursor asyncCursor = (AsyncResultCursor)Activator.CreateInstance(typeof(AsyncResultCursor), true)!;
            Assert.That(blocking.FirstOrDefault(), Is.Null);
            Assert.That(blocking.ToList(), Is.Empty);
            Assert.That(await asyncCursor.FirstOrDefaultAsync(), Is.Null);
            Assert.That(await asyncCursor.ToListAsync(), Is.Empty);
        }

        [Test]
        public void BlockingGeneratedEntityRejectsExplicitFunctionalIdKey()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            MockModel model = MockModel.ConnectTest(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
            model.Execute(false);

            using (Transaction.Begin<MockModel>())
            {
                var person = new SyncModel.Person();
                Assert.That(typeof(SyncModel.Person).GetProperty(nameof(SyncModel.Person.Uid))!.SetMethod, Is.Null);
                Assert.That(typeof(SyncModel.IBaseEntity).GetProperty(nameof(SyncModel.IBaseEntity.Uid))!.SetMethod, Is.Null);
                MethodInfo keySet = typeof(OGM<SyncModel.Person, SyncModel.Person.PersonData, string>).GetMethod("KeySet", BindingFlags.Instance | BindingFlags.NonPublic)!.MakeGenericMethod(typeof(string));
                TargetInvocationException error = Assert.Throws<TargetInvocationException>(() => keySet.Invoke(person, new object[] { SyncModel.Person.Members.Uid, "explicit", (Action<string>)(_ => { }) }));
                Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
                Assert.That(error.InnerException!.Message, Does.Contain("functional ID"));
            }
        }

        [Test]
        public async Task AsyncGeneratedEntityRejectsExplicitFunctionalIdKey()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            MockModel model = MockModel.ConnectTest(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
            model.Execute(false);

            await using (AsyncTransaction.Begin<MockModel>())
            {
                var person = new AsyncModel.Person();
                Assert.That(typeof(AsyncModel.Person).GetProperty(nameof(AsyncModel.Person.Uid))!.SetMethod, Is.Null);
                Assert.That(typeof(AsyncModel.IBaseEntity).GetProperty(nameof(AsyncModel.IBaseEntity.Uid))!.SetMethod, Is.Null);
                MethodInfo keySet = typeof(OGM<AsyncModel.Person, AsyncModel.Person.PersonData, string>).GetMethod("KeySet", BindingFlags.Instance | BindingFlags.NonPublic)!.MakeGenericMethod(typeof(string));
                TargetInvocationException error = Assert.Throws<TargetInvocationException>(() => keySet.Invoke(person, new object[] { AsyncModel.Person.Members.Uid, "explicit", (Action<string>)(_ => { }) }));
                Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
                Assert.That(error.InnerException!.Message, Does.Contain("functional ID"));
            }
        }

#if NEO4J
        [Test]
        public void Neo4jQueryCompilationUsesUuidExpressionForFunctionalIdAssignment()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            MockModel model = MockModel.ConnectTest(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
            model.Execute(false);

            using (Transaction.Begin<MockModel>())
            {
                Blueprint41.Query.JsNotation<string> uuid = model.FunctionalIds.UUID;
                Blueprint41.Query.ICompiled compiled = Blueprint41.Query.Cypher.Match(Datastore.Query.Node.Person.Alias(out var person))
                    .Set(new[] { new Blueprint41.Query.Assignment(person.Uid, uuid) }, setFunctionalId: true)
                    .Return(person)
                    .Compile();

                Assert.That(compiled.CompiledQuery!.QueryText, Does.Contain("Uid = randomUUID()").Or.Contain("Uid = apoc.create.uuid()"));

                Blueprint41.Query.JsNotation<string> sequence = model.FunctionalIds.Default!;
                Blueprint41.Query.ICompiled numeric = Blueprint41.Query.Cypher.Match(Datastore.Query.Node.Person.Alias(out var numericPerson))
                    .Set(new[] { new Blueprint41.Query.Assignment(numericPerson.Uid, sequence) }, setFunctionalId: true)
                    .Return(numericPerson)
                    .Compile();
                Assert.That(numeric.CompiledQuery!.QueryText, Does.Contain("Uid = blueprint41.functionalid.fnNextNumeric('Shared')"));
            }
        }
#endif

        [Test]
        public async Task QueryExecutionChecksTransactionFlavor()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            MockModel model = MockModel.ConnectTest(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE);
            model.Execute(false);

            IQueryExecutionContext context;
            using (Transaction.Begin<MockModel>())
            {
                Assert.That(TransactionBase.RunningTransaction.Flavor, Is.EqualTo(EntityFlavor.Blocking));
                IStatementRunner runner = Transaction.RunningTransaction;
                Assert.That(runner.Run("RETURN 5 AS value").First()["value"].As<long>(), Is.EqualTo(5));
                context = Blueprint41.Query.Cypher.Match(Datastore.Query.Node.Person.Alias(out var person)).Return(person).Compile().GetExecutionContext();
                Assert.That(context.Execute(), Is.Not.Null);
                InvalidOperationException error = Assert.ThrowsAsync<InvalidOperationException>(() => context.ExecuteAsync());
                Assert.That(error.Message, Does.Contain("Use Execute instead"));
            }

            InvalidOperationException noTransaction = Assert.Throws<InvalidOperationException>(() => context.Execute());
            Assert.That(noTransaction.Message, Does.Contain("There is no transaction"));

            await using (AsyncTransaction.Begin<MockModel>())
            {
                Assert.That(TransactionBase.RunningTransaction.Flavor, Is.EqualTo(EntityFlavor.Async));
                IStatementRunnerAsync runner = AsyncTransaction.RunningTransaction;
                Assert.That((await (await runner.RunAsync("RETURN 6 AS value")).FirstAsync())["value"].As<long>(), Is.EqualTo(6));
                context = Blueprint41.Query.Cypher.Match(Datastore.Query.Node.Person.Alias(out var person)).Return(person).Compile().GetExecutionContext();
                InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => context.Execute());
                Assert.That(error.Message, Does.Contain("Use ExecuteAsync instead"));
                Assert.That(await context.ExecuteAsync(), Is.Not.Null);
            }

            noTransaction = Assert.ThrowsAsync<InvalidOperationException>(() => context.ExecuteAsync());
            Assert.That(noTransaction.Message, Does.Contain("There is no transaction"));

            using (Session.Begin<MockModel>())
            {
                Assert.That(SessionBase.RunningSession.Flavor, Is.EqualTo(EntityFlavor.Blocking));
                Assert.That(Session.Run("RETURN 7 AS value").First()["value"].As<long>(), Is.EqualTo(7));
            }

            await using (AsyncSession.Begin<MockModel>())
            {
                Assert.That(SessionBase.RunningSession.Flavor, Is.EqualTo(EntityFlavor.Async));
                Assert.That((await (await AsyncSession.RunAsync("RETURN 8 AS value")).FirstAsync())["value"].As<long>(), Is.EqualTo(8));
            }
        }

        [Test]
        public async Task DriverRunnersReturnFlavorSpecificCursors()
        {
            Driver.Configure<Neo4j.Driver.IDriver>();
            using (Driver driver = Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD)))
            {
                string? database = DatabaseConnectionSettings.DATA_BASE;
                using (DriverSession session = database is null ? driver.Session() : driver.Session(config => config.WithDatabase(database)))
                {
                    IQueryRunner runner = session;
                    ResultCursor result = runner.Run("RETURN $value AS value", new Dictionary<string, object?> { ["value"] = 1 });
                    Assert.That(result.First()["value"].As<long>(), Is.EqualTo(1));
                    using (DriverTransaction transaction = session.BeginTransaction())
                        Assert.That(transaction.Run("RETURN 2 AS value").First()["value"].As<long>(), Is.EqualTo(2));
                }

                await using (DriverSession session = database is null ? driver.Session() : driver.Session(config => config.WithDatabase(database)))
                {
                    IQueryRunner runner = session;
                    AsyncResultCursor result = await runner.RunAsync("RETURN $value AS value", new Dictionary<string, object?> { ["value"] = 3 });
                    Assert.That((await result.FirstAsync())["value"].As<long>(), Is.EqualTo(3));
                    await using (DriverTransaction transaction = await session.BeginTransactionAsync())
                        Assert.That((await (await transaction.RunAsync("RETURN 4 AS value")).FirstAsync())["value"].As<long>(), Is.EqualTo(4));
                }
            }
        }
    }
}
