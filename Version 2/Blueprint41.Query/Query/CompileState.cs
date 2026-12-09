using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Query
{
    public class CompileState
    {
        internal CompileState(IEnumerable<TypeMapping> typeMappings, QueryTranslator translator)
        {
            Translator = translator;
            Dictionary<Type, TypeMapping> mappings = typeMappings.ToDictionary(item => item.ReturnType, item => item);
            IEnumerable<Property> properties = translator.PersistenceProvider.DatastoreModel.Entities
                .SelectMany(entity => entity.Properties.Cast<Property>())
                .Concat(translator.PersistenceProvider.DatastoreModel.Relations.SelectMany(relationship => relationship.Properties.Cast<Property>()));

            foreach (Property property in properties)
            {
                Type? modelType = property.SystemReturnType;
                StorageConversion? conversion = translator.PersistenceProvider.GetStorageConversion(property);
                if (modelType is null || conversion is null ||
                    (mappings.TryGetValue(modelType, out TypeMapping? currentMapping) && currentMapping.PersistedType == conversion.StorageType))
                    continue;

                Type? storageType = Nullable.GetUnderlyingType(conversion.StorageType) ?? conversion.StorageType;
                TypeMapping? storageMapping = typeMappings.FirstOrDefault(item => item.ReturnType == conversion.StorageType) ??
                    typeMappings.FirstOrDefault(item => item.ReturnType == storageType) ??
                    typeMappings.FirstOrDefault(item => item.PersistedType == storageType);
                if (storageMapping is not null)
                    mappings[modelType] = new TypeMapping(modelType, conversion.StorageType, storageMapping.ComparisonGroup);
            }
            TypeMappings = mappings;
        }
        internal CompileState(IReadOnlyDictionary<Type, TypeMapping> typeMappings, QueryTranslator translator)
        {
            TypeMappings = typeMappings;
            Translator = translator;
        }

        public StringBuilder Text = new StringBuilder();
        public List<Parameter> Parameters = new List<Parameter>();
        public List<Parameter> Values = new List<Parameter>();
        public List<string> Errors = new List<string>();
        public int patternSeq = 0;
        public int paramSeq = 0;

        public IReadOnlyDictionary<Type, TypeMapping> TypeMappings;
        public QueryTranslator Translator { get; private set; }
        internal readonly Dictionary<Parameter, bool> TimestampParameterBindings = new Dictionary<Parameter, bool>();
        internal readonly Dictionary<Parameter, bool> RawParameterBindings = new Dictionary<Parameter, bool>();
        internal readonly Dictionary<Parameter, bool> CollectionParameterBindings = new Dictionary<Parameter, bool>();
        internal readonly Dictionary<Parameter, Property> PropertyParameterBindings = new Dictionary<Parameter, Property>();

        internal void BindParameter(FieldResult field, object? operand, bool collection = false)
        {
            if (operand is not Parameter parameter)
                return;

            if (CollectionParameterBindings.TryGetValue(parameter, out bool existingCollection) && existingCollection != collection)
                Errors.Add($"Parameter '{parameter.Name}' is used for both a collection and a scalar; use separate parameters.");
            else
                CollectionParameterBindings[parameter] = collection;

            if (RawParameterBindings.TryGetValue(parameter, out bool raw) && raw != field.IsComputed)
                Errors.Add($"Parameter '{parameter.Name}' is used for both a computed expression and a property; use separate parameters.");
            else
                RawParameterBindings[parameter] = field.IsComputed;

            if (!field.IsComputed)
            {
                BindTimestampParameter(field, parameter);
                Property? property = field.Property;
                Type? resultType = field.GetResultType();
                if (property?.SystemReturnType is not null && resultType is not null &&
                    (Nullable.GetUnderlyingType(resultType) ?? resultType) == property.SystemReturnType)
                {
                    if (PropertyParameterBindings.TryGetValue(parameter, out Property? existing) &&
                        HasIncompatiblePropertyConversions(existing, property))
                        Errors.Add($"Parameter '{parameter.Name}' is used for properties with different storage conversions; use separate parameters.");
                    else
                        PropertyParameterBindings[parameter] = property;
                }
            }
        }

        internal bool HasIncompatiblePropertyConversions(Property left, Property right)
        {
            return Translator.PersistenceProvider.HasIncompatibleStorageConversions(left, right);
        }

        internal void BindTimestampParameter(FieldResult field, object? operand)
        {
            if (field.IsComputed || operand is not Parameter parameter || field.Property is null ||
                field.Property.SystemReturnType != typeof(DateTime) ||
                (field.GetResultType() != typeof(DateTime) && field.GetResultType() != typeof(DateTime?)))
                return;

            bool framework = PersistenceProvider.IsFrameworkTimestamp(field.Property);
            if (TimestampParameterBindings.TryGetValue(parameter, out bool existing) && existing != framework)
                Errors.Add($"Parameter '{parameter.Name}' is used for both framework and model timestamps; use separate parameters.");
            else
                TimestampParameterBindings[parameter] = framework;
        }

        internal string Preview(Action<CompileState> compile, CompileState? state = null)
        {
            string compiled;

            if (state is null)
            {
                CompileState tempState = new CompileState(TypeMappings, Translator);
                compile.Invoke(tempState);
                compiled = tempState.Text.ToString();
            }
            else
            {
                StringBuilder old = state.Text;
                state.Text = new StringBuilder();
                compile.Invoke(state);
                compiled = state.Text.ToString();
                state.Text = old;
            }
         
            return compiled;
        }
    }
}
