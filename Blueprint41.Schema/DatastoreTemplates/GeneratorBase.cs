using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using Blueprint41.Core;
using Blueprint41.Dynamic;
using Blueprint41.Persistence;

namespace Blueprint41.DatastoreTemplates
{
    public abstract partial class GeneratorBase
    {
        public static GeneratorBase? Get(EntityGenerationFlavor? flavor, string templateName)
        {
            if (templateCache.Count == 0)
                InitTemplateCache();

            Dictionary<string, Type>? flavorCache;
            if (!templateCache.TryGetValue(flavor ?? EntityGenerationFlavor.Both, out flavorCache))
            {
                flavorCache = new Dictionary<string, Type>();
                templateCache.Add(flavor ?? EntityGenerationFlavor.Both, flavorCache);
            }

            if (flavorCache.TryGetValue(templateName, out Type? generator))
                return (GeneratorBase?)Activator.CreateInstance(generator);

            return null;
        }
        private static void InitTemplateCache()
        {
            lock (templateCache)
            {
                if (templateCache.Count == 0)
                {
                    string bp41Schema = Assembly.GetExecutingAssembly().Location;
                    string folder = Path.GetDirectoryName(bp41Schema) ?? string.Empty;

                    foreach (string filePath in Directory.EnumerateFiles(folder, "*.dll"))
                    {
                        string fileName = Path.GetFileName(filePath);
                        if (filePath == bp41Schema || !fileName.StartsWith("Blueprint41."))
                            continue;

#pragma warning disable S3885 // "Assembly.Load" should be used
                        Assembly assembly = Assembly.LoadFile(filePath);
#pragma warning restore S3885 // "Assembly.Load" should be used

                        Type?[] types;
                        try
                        {
                            types = assembly.GetTypes();
                        }
                        catch (ReflectionTypeLoadException ex)
                        {
                            types = ex.Types;
                        }

                        foreach (Type? type in types.Where(type => typeof(GeneratorBase).IsAssignableFrom(type)))
                        {
                            if (type is not null)
                            {
                                GeneratorBase? template = (GeneratorBase?)Activator.CreateInstance(type);
                                if (template is null)
                                    continue;

                                Dictionary<string, Type>? flavorCache;
                                if (!templateCache.TryGetValue(template.Flavor ?? EntityGenerationFlavor.Both, out flavorCache))
                                {
                                    flavorCache = new Dictionary<string, Type>();
                                    templateCache.Add(template.Flavor ?? EntityGenerationFlavor.Both, flavorCache);
                                }

                                flavorCache.Add(type.Name, type);
                            }
                        }
                    }
                }

                if (templateCache.Count == 0)
                    throw new InvalidOperationException("Templates missing. You should add a reference to at least 'Blueprint41.OGM', 'Blueprint41.Query' or both.");
            }
        }
        private static readonly Dictionary<EntityGenerationFlavor, Dictionary<string, Type>> templateCache = new Dictionary<EntityGenerationFlavor, Dictionary<string, Type>>();

        public abstract string TransformText();
        public Entity? DALModel { get; set; }
        public Relationship? DALRelation { get; set; }
        public DatastoreModel? Datastore { get; set; }
        public IReadOnlyList<TypeMapping> SupportedTypeMappings => Datastore?.PersistenceProvider?.SupportedTypeMappings ?? throw new InvalidOperationException("");

        public GeneratorFlavorSettings? Settings
        {
            get => _settings;
            set
            {
                _settings = value;

                BlockingSettings = value?.Parent.Blocking;
                AsyncSettings    = value?.Parent.Async;
                AnySettings      = value?.Parent.Any;
            }
        }
        private GeneratorFlavorSettings? _settings;

        public GeneratorFlavorSettings? BlockingSettings { get; set; }
        public GeneratorFlavorSettings? AsyncSettings { get; set; }
        public GeneratorFlavorSettings? AnySettings { get; set; }

        public void Log(string text, params object[] arguments) => _log?.Invoke(this, text, arguments);
        internal void SetLog(Action<GeneratorBase, string, object[]> log) => _log = log;
        private Action<GeneratorBase, string, object[]>? _log = null;

        public GeneratorBase()
        {
        }

        public class MappingIssue
        {
            internal MappingIssue(string propertyName)
            {
                PropertyName = propertyName;
            }

            public string PropertyName { get; private set; }
            public Type? ReturnType { get; set; }
            public Type? DatastoreType { get; set; }
            public bool IsNullable { get; set; }
            public bool MapFrom { get; set; }
            public bool MapTo { get; set; }
        }

        protected struct TypeSafeStaticData
        {
            internal TypeSafeStaticData(string propertyName, DynamicEntity item)
            {
                PropertyName = propertyName;
                object? key = null;
                if (item is not null)
                {
                    Entity entity = item.GetEntity();
                    Property keyProperty = entity.Key ?? throw new InvalidOperationException($"No key exists for entity '{entity.Name}'.");
                    item.TryGetMember(keyProperty.Name, out key);
                }
                KeyValue = key is null ? null : Convert.ToString(key, System.Globalization.CultureInfo.InvariantCulture);
                SafeValue = null;
                OriginalValue = null;

                object? value = null;
                if (item is not null && item.TryGetMember(propertyName, out value) && value is not null)
                {
                    OriginalValue = value.ToString();
                    SafeValue = SafeCSharpName(value.ToString()!);
                }
            }

            public string PropertyName;
            public string? KeyValue;
            public string? SafeValue;
            public string? OriginalValue;
            private string SafeCSharpName(string name)
            {
                if (string.IsNullOrWhiteSpace(name))
                    return "_";

                StringBuilder safe = new StringBuilder();
                if (name.Length == 0 || NeedsUnderscore(name[0]))
                    safe.Append("_");

                foreach (char c in name)
                {
                    if (IsSafeChar(c))
                        safe.Append(c);
                    else if (c == ' ' || c == '-')
                        safe.Append('_');
                    else if (c == '+')
                        safe.Append("_plus_");
                }

                return safe.ToString().Replace("__", "_");
            }
            private bool NeedsUnderscore(char c)
            {
                return !(('A' <= c && c <= 'Z') || ('a' <= c && c <= 'z') || (c == '_'));
            }
            private bool IsSafeChar(char c)
            {
                return (('0' <= c && c <= '9') || ('A' <= c && c <= 'Z') || ('a' <= c && c <= 'z') || (c == '_'));
            }
        }
        protected string EmitConstantValue(string value, Type type)
        {
            if (type == typeof(string))
            {
                StringBuilder literal = new StringBuilder("\"");
                foreach (char character in value)
                {
                    if (character == '\\' || character == '"')
                        literal.Append('\\').Append(character);
                    else if (char.IsControl(character) || character == '\u2028' || character == '\u2029')
                        literal.Append("\\u").Append(((int)character).ToString("X4"));
                    else
                        literal.Append(character);
                }
                return literal.Append('"').ToString();
            }

            if (type == typeof(Guid))
                return string.Concat("new System.Guid(", EmitConstantValue(value, typeof(string)), ")");

            if (type == typeof(bool))
                return bool.Parse(value) ? "true" : "false";

            if (type == typeof(int) || type == typeof(short) || type == typeof(ushort) || type == typeof(byte) || type == typeof(sbyte))
                return value;

            if (type == typeof(uint))
                return string.Concat(value, "U");

            if (type == typeof(long))
                return string.Concat(value, "L");

            if (type == typeof(ulong))
                return string.Concat(value, "UL");

            if (type == typeof(decimal))
                return string.Concat(value, "M");

            if (type == typeof(double))
                return string.Concat(value, "D");

            if (type == typeof(float))
                return string.Concat(value, "F");

            throw new NotSupportedException();
        }

        protected bool SupportedKeyType(Type type)
        {
            return (
                type == typeof(string) ||
                type == typeof(int) ||
                type == typeof(short) ||
                type == typeof(ushort) ||
                type == typeof(byte) ||
                type == typeof(sbyte) ||
                type == typeof(bool) ||
                type == typeof(uint) ||
                type == typeof(long) ||
                type == typeof(ulong) ||
                type == typeof(decimal) ||
                type == typeof(double) ||
                type == typeof(float)
            );
        }

        /// <summary>
        /// The query result type for an attribute property. A property stored as a native list gets a list result for its stored items, also when a
        /// storage conversion produces the list; a <c>List</c> that a conversion stores as a single value, such as JSON, gets <c>MiscResult</c>.
        /// </summary>
        protected string GetResultType(Property property)
        {
            Type type = property.SystemReturnType ?? throw new InvalidOperationException($"Property '{property.Parent.Name}.{property.Name}' has no CLR type.");
            if (property.ValueKind == PropertyValueKind.List)
                return GetResultType(property.Parent.Parent.PersistenceProvider.GetStorageConversion(property)?.StorageType ?? type);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                return "MiscResult";
            return GetResultType(type);
        }

        protected string GetResultType(Type type)
        {
            switch (type.Name)
            {
                case "Boolean":
                    return "BooleanResult";
                case "Int16":
                case "Int32":
                case "Int64":
                case "Decimal":
                    return "NumericResult";
                case "Single":
                case "Double":
                    return "FloatResult";
                case "Guid":
                case "String":
                    return "StringResult";
                case "DateTime":
                    return "DateTimeResult";
                case "List`1":
                    if (type.GenericTypeArguments[0] == typeof(string) || type.GenericTypeArguments[0].IsEnum)
                        return "StringListResult";
                    else
                        return "ListResult";
                case "String[]":                   
                    return "StringListResult";
                default:
                    if (type.IsEnum)
                        return "StringResult";

                    return "MiscResult";
            }
        }

        protected internal virtual EntityGenerationFlavor? Flavor => null;
    }

    public abstract class GeneratorBaseBlocking : GeneratorBase
    {
        protected internal override EntityGenerationFlavor? Flavor => EntityGenerationFlavor.Blocking;
    }
    public abstract class GeneratorBaseAsync : GeneratorBase
    {
        protected internal override EntityGenerationFlavor? Flavor => EntityGenerationFlavor.Async;
    }
}
