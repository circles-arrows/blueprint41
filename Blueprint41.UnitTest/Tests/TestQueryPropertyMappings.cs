using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Query;
using Blueprint41.TypeConversion;
using Blueprint41.UnitTest.DataStore;
using NUnit.Framework;

namespace Blueprint41.UnitTest.Tests
{
    [TestFixture]
    [NonParallelizable]
    internal class TestQueryPropertyMappings
    {
        [TestCase(false)]
        [TestCase(true)]
        public void PropertyPoliciesDoNotChangeTypeMappingsOrEachOthersGroups(bool stringFirst)
        {
            var model = new MockModel();
            ExecuteModel(model, stringFirst ? nameof(CreateTextFirstModel) : nameof(CreateNumericFirstModel));
            Entity entity = model.Entities["QueryValues"];

            var state = CreateState(model);
            var original = model.PersistenceProvider.QueryTypeMappings.Single(m => m.ReturnType == typeof(DateTime));
            Assert.That(state.TypeMappings[typeof(DateTime)].PersistedType, Is.EqualTo(original.PersistedType));

            var text = new DateTimeResult(null!, "TextDate", entity, entity.Properties["TextDate"]);
            var numeric = new DateTimeResult(null!, "NumericDate", entity, entity.Properties["NumericDate"]);
            Compile(state, new QueryCondition(text, Operator.Equals, Parameter.New<string>("text")));
            Compile(state, new QueryCondition(numeric, Operator.Equals, Parameter.New<DateTime?>("date")));
            Assert.That(state.Errors, Is.Empty);

            var incompatible = CreateState(model);
            Compile(incompatible, new QueryCondition(text, Operator.Equals, Parameter.New<long>("number")));
            Compile(incompatible, new QueryCondition(numeric, Operator.Equals, Parameter.New<string>("text")));
            Assert.That(incompatible.Errors.Count, Is.EqualTo(2));
            Assert.That(incompatible.Errors, Has.All.Contains("not compatible"));
        }

        [Test]
        public void PropertyOnlyCustomValuesAndCollectionParametersUsePropertyConversion()
        {
            var model = new MockModel();
            ExecuteModel(model, nameof(CreateAddressModel));
            Entity entity = model.Entities["QueryAddress"];
            Property property = entity.Properties["Address"];
            var field = new MiscResult(null!, "Address", entity, property);
            var address = new Uri("https://example.test/one");
            var state = CreateState(model);
            Assert.That(state.TypeMappings.ContainsKey(typeof(Uri)), Is.False);

            Compile(state, new QueryCondition(field, Operator.Equals, address));
            var scalar = Parameter.New("address", address);
            Compile(state, new QueryCondition(scalar, Operator.Equals, field));
            var list = Parameter.New("addresses", new[] { address }, typeof(Uri[]));
            Compile(state, new QueryCondition(field, Operator.In, list));
            var excluded = Parameter.New("excluded", new[] { address }, typeof(Uri[]));
            Compile(state, field.NotIn(excluded));
            Assert.That(state.Errors, Is.Empty);
            Assert.That(state.Parameters.Count, Is.EqualTo(4));
            Assert.That(state.Text.ToString(), Does.Contain("NOT("));

            var compiled = (CompiledQueryInfo)Activator.CreateInstance(typeof(CompiledQueryInfo), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { state, Array.Empty<AsResult>() }, null)!;
            MethodInfo convert = typeof(CompiledQueryInfo).GetMethod("ConvertParameter", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Parameter constant = compiled.ConstantValues.Single();
            Assert.That(convert.Invoke(compiled, new object?[] { model.PersistenceProvider, constant.Name, constant.Type, constant.Value }), Is.EqualTo(address.AbsoluteUri));
            Assert.That(convert.Invoke(compiled, new object?[] { model.PersistenceProvider, scalar.Name, scalar.Type, scalar.Value }), Is.EqualTo(address.AbsoluteUri));
            Assert.That(convert.Invoke(compiled, new object?[] { model.PersistenceProvider, list.Name, list.Type, list.Value }), Is.EqualTo(new[] { address.AbsoluteUri }));
            Assert.That(convert.Invoke(compiled, new object?[] { model.PersistenceProvider, excluded.Name, excluded.Type, excluded.Value }), Is.EqualTo(new[] { address.AbsoluteUri }));
        }

        [Test]
        public void NegatedStringMembershipUsesPropertyConversion()
        {
            var model = new MockModel();
            ExecuteModel(model, nameof(CreateSecretModel));
            Entity entity = model.Entities["QueryValues"];
            var field = new StringResult(null!, "Secret", entity, entity.Properties["Secret"]);
            var state = CreateState(model);
            Compile(state, field.NotIn(new[] { "one", "two" }));
            Assert.That(state.Errors, Is.Empty);
            Assert.That(state.Text.ToString(), Does.Contain("NOT("));

            var compiled = (CompiledQueryInfo)Activator.CreateInstance(typeof(CompiledQueryInfo), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { state, Array.Empty<AsResult>() }, null)!;
            Parameter constant = compiled.ConstantValues.Single();
            MethodInfo convert = typeof(CompiledQueryInfo).GetMethod("ConvertParameter", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.That(convert.Invoke(compiled, new object?[] { model.PersistenceProvider, constant.Name, constant.Type, constant.Value }),
                Is.EqualTo(new[] { "stored:one", "stored:two" }));
        }

        [Test]
        public void PropertyOnlyValuesWorkThroughQueryCompilationAndDisplay()
        {
            var model = new MockModel();
            ExecuteModel(model, nameof(CreateAddressModel));
            Entity entity = model.Entities["QueryAddress"];
            var current = (System.Threading.AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var transaction = (Blueprint41.Blocking.Transaction)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            current.Value = new Stack<TransactionBase>(new[] { transaction });
            try
            {
                var pattern = Datastore.Query.Node.Person.Alias(out var person);
                var field = new MiscResult(person, "Address", entity, entity.Properties["Address"]);
                var address = new Uri("https://example.test/one");
                var query = Cypher.Match(pattern).Where(new QueryCondition(field, Operator.Equals, address)).Return(field).Compile();
                var context = query.GetExecutionContext();
                string name = query.CompiledQuery!.ConstantValues.Single().Name;
                Assert.That(((IQueryExecutionContext)context).GetParameters()[name], Is.EqualTo(address.AbsoluteUri));
                Assert.That(query.Query.ToString(), Does.Contain("'https://example.test/one'"));
                Assert.That(query.CompiledQuery.ToString(), Does.Contain("'https://example.test/one'"));
            }
            finally
            {
                current.Value = previous;
            }
        }

        [Test]
        public void ComputedExpressionsDoNotInheritPropertyComparisonGroup()
        {
            var model = new MockModel();
            ExecuteModel(model, nameof(CreateComputedModel));
            Entity entity = model.Entities["QueryComputed"];
            var field = new DateTimeResult(null!, "TextDate", entity, entity.Properties["TextDate"]);
            var computed = new DateTimeResult(field, t => "{base}", null, typeof(DateTime));
            var current = (System.Threading.AsyncLocal<Stack<TransactionBase>?>)typeof(DisposableScope<TransactionBase>)
                .GetField("current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Stack<TransactionBase>? previous = current.Value;
            var transaction = (Blueprint41.Blocking.Transaction)Activator.CreateInstance(typeof(Blueprint41.Blocking.Transaction), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object?[] { model, ReadWriteMode.ReadWrite, OptimizeFor.PartialSubGraphAccess, null }, null)!;
            GC.SuppressFinalize(transaction);
            current.Value = new Stack<TransactionBase>(new[] { transaction });
            try
            {
                var pattern = Datastore.Query.Node.Person.Alias(out _);
                QueryException error = Assert.Throws<QueryException>(() =>
                    Cypher.Match(pattern)
                        .Where(new QueryCondition(computed, Operator.Equals, Parameter.New<string>("value")))
                        .Return(computed)
                        .Compile())!;

                Assert.That(error.ErrorMessages, Has.Some.Contains("not compatible"));
            }
            finally
            {
                current.Value = previous;
            }
        }

        private static void ExecuteModel(MockModel model, string script)
        {
            _ = MockModel.Model;
            MethodInfo method = typeof(TestQueryPropertyMappings).GetMethod(script, BindingFlags.Static | BindingFlags.NonPublic)!;
            ((IDatastoreUnitTesting)model).Execute(false, method);
        }

        private static void CreateTextFirstModel(DatastoreModel model) => CreateDateModel(model, true);
        private static void CreateNumericFirstModel(DatastoreModel model) => CreateDateModel(model, false);

        private static void CreateDateModel(DatastoreModel model, bool stringFirst)
        {
            typeof(PersistenceProvider).GetMethod("RegisterStorageConversion", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(model.PersistenceProvider, new object[] { new DateTimeToLongStorageConversion() });
            Entity entity = model.Entities.New("QueryValues");
            if (stringFirst)
            {
                entity.AddProperty("TextDate", typeof(DateTime), nullable: false).WithStorageConversion(new TestStorageConversion.DateTimeToStringStorageConversion());
                entity.AddProperty("NumericDate", typeof(DateTime));
            }
            else
            {
                entity.AddProperty("NumericDate", typeof(DateTime));
                entity.AddProperty("TextDate", typeof(DateTime), nullable: false).WithStorageConversion(new TestStorageConversion.DateTimeToStringStorageConversion());
            }
        }

        private static void CreateAddressModel(DatastoreModel model) => model.Entities.New("QueryAddress")
            .AddProperty("Address", typeof(Uri), nullable: false).WithStorageConversion(new TestStorageConversion.UriToStringStorageConversion());

        private static void CreateSecretModel(DatastoreModel model) => model.Entities.New("QueryValues")
            .AddProperty("Secret", typeof(string), nullable: false).WithStorageConversion(new TestStorageConversion.PrefixStringStorageConversion());

        private static void CreateComputedModel(DatastoreModel model) => model.Entities.New("QueryComputed")
            .AddProperty("TextDate", typeof(DateTime), nullable: false).WithStorageConversion(new TestStorageConversion.DateTimeToStringStorageConversion());

        private static CompileState CreateState(MockModel model)
        {
            object translator = typeof(PersistenceProvider).GetProperty("Translator", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.PersistenceProvider)!;
            return (CompileState)Activator.CreateInstance(typeof(CompileState), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { model.PersistenceProvider.QueryTypeMappings, translator }, null)!;
        }

        private static void Compile(CompileState state, QueryCondition condition)
        {
            typeof(QueryCondition).GetMethod("Compile", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(condition, new object[] { state });
        }
    }
}
