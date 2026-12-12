using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using NUnit.Framework;

using neo4j = Neo4j.Driver;

using Blueprint41.Persistence;
using Blueprint41.UnitTest.DataStore;
using System.Diagnostics;


namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    public abstract class TestBase
    {
        private static Lazy<Driver> _driver = new Lazy<Driver>(delegate ()
        {
            Driver.Configure<neo4j.IDriver>();
            return Driver.Get(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD));

        }, true);
        private DriverSession GetSession()
        {
            if (DatabaseConnectionSettings.DATA_BASE is null)
                return _driver.Value.Session();

            return _driver.Value.Session(o => { o.WithDatabase(DatabaseConnectionSettings.DATA_BASE!); });
        }

        [SetUp]
        public virtual void Setup()
        {
            // Run mock model every time because the FunctionalId is wiped out by cleanup and needs to be recreated!         
            var model = Connect<MockModel>();
            model.Execute(true);
        }

        [TearDown]
        public void TearDown()
        {
            using (DriverSession session = GetSession())
            {
                string reset = "Match (n) detach delete n";
                session.Run(reset).Consume();
            }

            using (DriverSession session = GetSession())
            {
#if NEO4J
                string clearSchema = "CALL apoc.schema.assert({},{},true) YIELD label, key RETURN *";
#elif MEMGRAPH
                foreach (Record constraint in session.Run("SHOW CONSTRAINT INFO").ToList())
                {
                    string label = constraint["label"].As<string>();
                    string type = constraint["constraint type"].As<string>();
                    object rawProperties = constraint["properties"];
                    string[] properties = rawProperties is string property
                        ? new[] { property }
                        : rawProperties.As<List<object>>().Cast<string>().ToArray();
                    string entity = $"node:`{label.Replace("`", "``")}`";
                    string fields = string.Join(", ", properties.Select(property => $"node.`{property.Replace("`", "``")}`"));
                    string drop = type switch
                    {
                        "unique" => $"DROP CONSTRAINT ON ({entity}) ASSERT {fields} IS UNIQUE",
                        "exists" when properties.Length == 1 => $"DROP CONSTRAINT ON ({entity}) ASSERT EXISTS ({fields})",
                        _ => throw new InvalidOperationException($"Cannot clear unsupported Memgraph constraint type '{type}' on '{label}'.")
                    };
                    session.Run(drop).Consume();
                }
                string clearSchema = "CALL schema.assert({},{}, {}, true) YIELD label, key RETURN *";
#endif
                session.Run(clearSchema).Consume();
            }
        }

        protected T Connect<T>(bool logToConsole = false, bool teardown = true)
            where T : DatastoreModelEx<T>, new()
        {
            if (teardown)
                TearDown();
            var model = DatastoreModelEx<T>.ConnectTest(new Uri(DatabaseConnectionSettings.URI), AuthToken.Basic(DatabaseConnectionSettings.USER_NAME, DatabaseConnectionSettings.PASSWORD), DatabaseConnectionSettings.DATA_BASE, new AdvancedConfig()
            {
                CustomCypherLogging = delegate (string cypher, Dictionary<string, object?>? parameters, long elapsedMilliseconds, string? memberName, string? sourceFilePath, int sourceLineNumber)
                {
                    Debug.WriteLine(cypher);
                }
            });

            model.LogToConsole = logToConsole;

            return model;
        }
    }

    public static class DataStoreModelEx
    {
        public static T ExecuteModel<T>(this T model, bool upgradeDatastore = false)
            where T : DatastoreModel, new()
        {
            model.Execute(upgradeDatastore);

            return model;
        }
    }
}
