using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Query
{
    [DebuggerDisplay("{DebuggerDisplay}")]
    public class CompiledQueryInfo : ICompiledQueryInfo
    {
        internal CompiledQueryInfo(CompileState state, AsResult[] resultColumns)
        {
            QueryText = state.Text.ToString();
            Parameters = state.Parameters.ToList();
            DefaultValues = state.Values.Where(item => !item.IsConstant).ToList();
            ConstantValues = state.Values.Where(item => item.IsConstant).ToList();
            ResultColumns = resultColumns;
            ResultColumnTypeByName = resultColumns.ToDictionary(key => key.GetFieldName()!, item => item.GetResultType());
            var timestampBindings = new Dictionary<string, bool>();
            foreach (var binding in state.TimestampParameterBindings)
            {
                string name = binding.Key.Name;
                if (name is null)
                    continue;
                if (timestampBindings.TryGetValue(name, out bool existing) && existing != binding.Value)
                    state.Errors.Add($"Parameter '{name}' is used for both framework and model timestamps; use separate parameters.");
                else
                    timestampBindings[name] = binding.Value;
            }
            FrameworkTimestampParameters = new HashSet<string>(timestampBindings.Where(item => item.Value).Select(item => item.Key));
            var rawBindings = new Dictionary<string, bool>();
            foreach (var binding in state.RawParameterBindings)
            {
                string name = binding.Key.Name;
                if (name is null)
                    continue;
                if (rawBindings.TryGetValue(name, out bool raw) && raw != binding.Value)
                    state.Errors.Add($"Parameter '{name}' is used for both a computed expression and a property; use separate parameters.");
                else
                    rawBindings[name] = binding.Value;
            }
            RawParameters = new HashSet<string>(rawBindings.Where(item => item.Value).Select(item => item.Key));
            var collectionBindings = new Dictionary<string, bool>();
            foreach (var binding in state.CollectionParameterBindings)
            {
                string name = binding.Key.Name;
                if (name is null)
                    continue;
                if (collectionBindings.TryGetValue(name, out bool collection) && collection != binding.Value)
                    state.Errors.Add($"Parameter '{name}' is used for both a collection and a scalar; use separate parameters.");
                else
                    collectionBindings[name] = binding.Value;
            }
            CollectionParameters = new HashSet<string>(collectionBindings.Where(item => item.Value).Select(item => item.Key));
            PropertyParameters = new Dictionary<string, Property>();
            foreach (var binding in state.PropertyParameterBindings)
            {
                string name = binding.Key.Name;
                if (name is null)
                    continue;
                if (PropertyParameters.TryGetValue(name, out Property? existing) && state.HasIncompatiblePropertyConversions(existing, binding.Value))
                    state.Errors.Add($"Parameter '{name}' is used for properties with different storage conversions; use separate parameters.");
                else
                    PropertyParameters[name] = binding.Value;
            }
            EnumAliasParameters = new Dictionary<string, Type>();
            foreach (var binding in state.EnumAliasParameterBindings)
            {
                string name = binding.Key.Name;
                if (name is null)
                    continue;
                if (EnumAliasParameters.TryGetValue(name, out Type? existing) && existing != binding.Value)
                    state.Errors.Add($"Parameter '{name}' is used for different enum types; use separate parameters.");
                else
                    EnumAliasParameters[name] = binding.Value;
            }
            CompiledResultColumns = resultColumns
                .Where(item => item.GetFieldName() is not null)
                .Select(item => new FieldInfo(TransactionBase.RunningTransaction, item))
                .ToList();
            Errors = new List<string>(state.Errors);
        }

        public string QueryText { get; private set; }

        public IReadOnlyList<Parameter> Parameters { get; private set; }
        IReadOnlyList<IParameter> ICompiledQueryInfo.Parameters => Parameters;

        public IReadOnlyList<Parameter> DefaultValues { get; private set; }
        IReadOnlyList<IParameter> ICompiledQueryInfo.DefaultValues => DefaultValues;

        public IReadOnlyList<Parameter> ConstantValues { get; private set; }
        IReadOnlyList<IParameter> ICompiledQueryInfo.ConstantValues => ConstantValues;
        public IReadOnlyList<AsResult> ResultColumns { get; private set; }
        internal IReadOnlyList<FieldInfo> CompiledResultColumns { get; private set; }
        internal HashSet<string> FrameworkTimestampParameters { get; private set; }
        internal HashSet<string> RawParameters { get; private set; }
        internal HashSet<string> CollectionParameters { get; private set; }
        internal Dictionary<string, Property> PropertyParameters { get; private set; }
        internal Dictionary<string, Type> EnumAliasParameters { get; private set; }
        public IReadOnlyDictionary<string, Type?> ResultColumnTypeByName { get; private set; }

        public IReadOnlyList<string> Errors { get; private set; }

        internal object? ConvertParameter(PersistenceProvider provider, string name, Type? type, object? value)
        {
            if (value is null || RawParameters.Contains(name))
                return value;
            if (EnumAliasParameters.TryGetValue(name, out Type? enumType))
            {
                IEnumerable<object?> items = value is IEnumerable values && value is not string ? values.Cast<object?>() : new[] { value };
                return items.Where(item => item is not null).SelectMany(item => Conversion.GetEnumTexts(enumType, item!)).Distinct().Cast<object?>().ToList();
            }
            bool frameworkTimestamp = FrameworkTimestampParameters.Contains(name);
            if (CollectionParameters.Contains(name))
            {
                if (value is not IEnumerable values || value is string)
                    throw new ArgumentException($"Parameter '{name}' must be a collection.", nameof(value));
                var converted = new List<object?>();
                foreach (object? item in values)
                    converted.Add(ConvertValue(item, item?.GetType()));
                return converted;
            }
            return ConvertValue(value, type);

            object? ConvertValue(object? item, Type? itemType)
            {
                if (item is null)
                    return null;
                if (frameworkTimestamp)
                    return Conversion<DateTime, long>.Convert((DateTime)item);
                if (PropertyParameters.TryGetValue(name, out Property? property))
                {
                    if (property.SystemReturnType!.IsInstanceOfType(item))
                        return provider.ConvertToStoredType(property, item);
                    if (provider.HasStorageConversion(property))
                        throw new ArgumentException($"Parameter '{name}' must contain values of type '{property.SystemReturnType}'.", nameof(value));
                }
                return provider.ConvertToStoredType(itemType ?? item.GetType(), item);
            }
        }

        public override string ToString()
        {
            TransactionBase transaction = TransactionBase.RunningTransaction;
            string cypherQuery = this.QueryText;
            Dictionary<string, object?> parameterValues = new Dictionary<string, object?>();

            foreach (var queryParameter in this.ConstantValues)
            {
                parameterValues.Add(string.Format("${0}", queryParameter.Name),
                    ConvertParameter(transaction.PersistenceProvider, queryParameter.Name, queryParameter.Type, queryParameter.Value));
            }

            foreach (var queryParam in parameterValues.OrderByDescending(item => item.Key.Length))
            {
                object paramValue = queryParam.Value?.GetType() == typeof(string) ? string.Format("'{0}'", queryParam.Value.ToString()) : queryParam.Value?.ToString() ?? "NULL";
                cypherQuery = cypherQuery.Replace(queryParam.Key, paramValue.ToString());
            }
            return cypherQuery;
        }
        private string DebuggerDisplay { get => ToString(); }

        internal class FieldInfo
        {
            internal FieldInfo(TransactionBase transaction, AsResult field)
            {
                Field      = field;
                FieldName  = field.GetFieldName() ?? throw new InvalidOperationException("GetFieldName() cannot be null here.");
                TargetType = field.GetResultType();
                ResultType = field.Result.GetType();
                Info       = ResultHelper.Of(ResultType);

                PersistenceProvider provider = transaction.PersistenceProvider;
                Type? targetType             = TargetType;
                if (field.Result is FieldResult result)
                    ConvertMethod = result.GetResultConverter(provider, targetType);
                else
                    ConvertMethod = targetType is null ? null : value => provider.ConvertFromStoredType(targetType, value);
                Entity? entity              = null;
                MethodInfo? getEntityMethod = ResultType.GetProperty("Entity")?.GetGetMethod();
                if (getEntityMethod is not null)
                    entity                  = getEntityMethod.Invoke(field.Result, null) as Entity;

                MapMethod     = new RuntimeRegistered<Func<NodeResult, string, Dictionary<string, object?>?, NodeMapping, EntityFlavor, OGM?>?>();
                NewList       = new RuntimeRegistered<Func<int, IList>?>();
                NewJaggedList = new RuntimeRegistered<Func<int, IList>?>();

                MethodInfo? blockedMethod = (entity is null) ? null : entity!.RuntimeClassType.Blocking?.GetMethod("Map", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy, null, new Type[] { typeof(NodeResult), typeof(string), typeof(Dictionary<string, object>), typeof(NodeMapping), typeof(EntityFlavor) }, null);
                MethodInfo? asyncMethod   = (entity is null) ? null : entity!.RuntimeClassType.Async?.   GetMethod("Map", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy, null, new Type[] { typeof(NodeResult), typeof(string), typeof(Dictionary<string, object>), typeof(NodeMapping), typeof(EntityFlavor) }, null);
                MapMethod.Blocking        = (blockedMethod is null) ? null : (Func<NodeResult, string, Dictionary<string, object?>?, NodeMapping, EntityFlavor, OGM?>?)Delegate.CreateDelegate(typeof(Func<NodeResult, string, Dictionary<string, object?>?, NodeMapping, EntityFlavor, OGM?>), blockedMethod, true);
                MapMethod.Async           = (asyncMethod is null)   ? null : (Func<NodeResult, string, Dictionary<string, object?>?, NodeMapping, EntityFlavor, OGM?>?)Delegate.CreateDelegate(typeof(Func<NodeResult, string, Dictionary<string, object?>?, NodeMapping, EntityFlavor, OGM?>), asyncMethod,   true);

                if (entity is null)
                    return;

                (NewList.Blocking, NewJaggedList.Blocking) = GetListFunctions(entity.RuntimeReturnType.Blocking);
                (NewList.Async,    NewJaggedList.Async)    = GetListFunctions(entity.RuntimeReturnType.Async);

                return;

                (Func<int, IList>? newList, Func<int, IList>? newJaggedList) GetListFunctions(Type? runtimeType)
                {
                    if (runtimeType is null)
                        return (null, null);

                    Type listType = typeof(List<>).MakeGenericType(runtimeType);
                    Type jaggedListType = typeof(List<>).MakeGenericType(listType);
                    ConstructorInfo listCtor = listType.GetConstructor(new Type[] { typeof(int) })!;
                    ConstructorInfo jaggedListCtor = jaggedListType.GetConstructor(new Type[] { typeof(int) })!;

                    ParameterExpression capacity1 = Expression.Parameter(typeof(int), "capacity");
                    ParameterExpression capacity2 = Expression.Parameter(typeof(int), "capacity");

                    return (
                            Expression.Lambda<Func<int, IList>>(Expression.New(listCtor, capacity1), capacity1).Compile(),
                            Expression.Lambda<Func<int, IList>>(Expression.New(jaggedListCtor, capacity2), capacity2).Compile()
                        );
                }
            }

            public AsResult Field { get; private set; }
            public string FieldName { get; private set; }
            public Type? TargetType { get; private set; }
            public Type ResultType { get; private set; }
            public ResultHelper Info { get; private set; }
            public Func<object?, object?>? ConvertMethod { get; private set; }
            public readonly RuntimeRegistered<Func<NodeResult, string, Dictionary<string, object?>?, NodeMapping, EntityFlavor, OGM?>?> MapMethod;
            public readonly RuntimeRegistered<Func<int, IList>?> NewList;
            public readonly RuntimeRegistered<Func<int, IList>?> NewJaggedList;
        }
    }
}
