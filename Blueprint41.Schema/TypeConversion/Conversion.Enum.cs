using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Blueprint41.Core
{
    public abstract partial class Conversion
    {
        #region Enum Text

        // Enums are stored as text: the member name, or the value of its EnumValueAttribute. Aliases are only accepted when reading.
        private static readonly AtomicDictionary<Type, (Dictionary<object, string[]> Texts, Dictionary<string, object> Members)> enumTextMaps =
            new AtomicDictionary<Type, (Dictionary<object, string[]> Texts, Dictionary<string, object> Members)>();

        /// <summary>Whether values of <paramref name="type"/> (or its nullable form) are stored as text when no storage conversion applies.</summary>
        internal static bool IsTextEnum(Type? type)
        {
            if (type is null)
                return false;
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), false);
        }

        /// <summary>Throws when <paramref name="enumType"/> cannot be stored as text: a [Flags] enum, members that share a numeric value, or duplicate values and aliases.</summary>
        internal static void ValidateTextEnum(Type enumType) => GetEnumTextMap(enumType);

        internal static string GetEnumText(Type enumType, object value)
        {
            if (value.GetType() != enumType)
                value = Enum.ToObject(enumType, value);
            if (!GetEnumTextMap(enumType).Texts.TryGetValue(value, out string[]? texts))
                throw new ArgumentException($"'{value}' is not a defined member of enum '{enumType.FullName}', so it cannot be stored.", nameof(value));
            return texts[0];
        }

        internal static bool TryParseEnumText(Type enumType, string text, out object? value)
        {
            return GetEnumTextMap(enumType).Members.TryGetValue(text, out value);
        }

        internal static object ParseEnumText(Type enumType, string text)
        {
            if (!TryParseEnumText(enumType, text, out object? value))
                throw new FormatException($"'{text}' is not a value or alias of enum '{enumType.FullName}'.");
            return value!;
        }

        internal static bool HasEnumAliases(Type enumType) => GetEnumTextMap(enumType).Texts.Values.Any(texts => texts.Length > 1);

        /// <summary>
        /// The stored value and aliases that match <paramref name="value"/>: an enum member, or text that is a value or alias of a member.
        /// Other text is returned as is, so it only matches itself.
        /// </summary>
        internal static string[] GetEnumTexts(Type enumType, object value)
        {
            if (value is string text)
            {
                if (!TryParseEnumText(enumType, text, out object? member))
                    return new[] { text };
                value = member!;
            }
            else if (value.GetType() != enumType)
            {
                value = Enum.ToObject(enumType, value);
            }

            if (!GetEnumTextMap(enumType).Texts.TryGetValue(value, out string[]? texts))
                throw new ArgumentException($"'{value}' is not a defined member of enum '{enumType.FullName}'.", nameof(value));
            return texts;
        }

        private static (Dictionary<object, string[]> Texts, Dictionary<string, object> Members) GetEnumTextMap(Type enumType)
        {
            enumType = Nullable.GetUnderlyingType(enumType) ?? enumType;
            if (!enumType.IsEnum)
                throw new ArgumentException($"'{enumType.FullName}' is not an enum.", nameof(enumType));
            return enumTextMaps.TryGetOrAdd(enumType, BuildEnumTextMap);
        }

        private static (Dictionary<object, string[]> Texts, Dictionary<string, object> Members) BuildEnumTextMap(Type enumType)
        {
            if (enumType.IsDefined(typeof(FlagsAttribute), false))
                throw new NotSupportedException($"The [Flags] enum '{enumType.FullName}' cannot be stored as text. Register a storage conversion for it.");

            var texts = new Dictionary<object, string[]>();
            var members = new Dictionary<string, object>(StringComparer.Ordinal);
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (FieldInfo field in enumType.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                object value = field.GetValue(null)!;
                EnumValueAttribute? attribute = field.GetCustomAttribute<EnumValueAttribute>(false);
                string[] memberTexts = attribute is null ? new[] { field.Name } : new[] { attribute.Value }.Concat(attribute.Aliases).ToArray();

                if (texts.ContainsKey(value))
                    throw new NotSupportedException($"The members of enum '{enumType.FullName}' must have distinct numeric values to be stored as text, but '{field.Name}' shares the value of '{Enum.GetName(enumType, value)}'.");
                foreach (string text in memberTexts)
                {
                    if (text.Length == 0)
                        throw new NotSupportedException($"Enum member '{enumType.FullName}.{field.Name}' has an empty value or alias.");
                    if (owners.TryGetValue(text, out string? owner))
                        throw new NotSupportedException($"The text '{text}' of enum member '{enumType.FullName}.{field.Name}' is already used by '{owner}'. Values and aliases must be unique.");
                    owners.Add(text, field.Name);
                    members.Add(text, value);
                }
                texts.Add(value, memberTexts);
            }
            return (texts, members);
        }

        #endregion
    }
}
