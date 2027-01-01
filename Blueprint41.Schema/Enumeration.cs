using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using Blueprint41.Refactoring;

namespace Blueprint41
{
    public class Enumeration : IRefactorEnumeration
    {
        internal Enumeration(DatastoreModel parent, string name)
        {
            Parent = parent;
            Name = name;
            Guid = parent?.GenerateGuid(name) ?? Guid.Empty;
            PropertyReference = null!;
        }
        internal Enumeration(Property property, IEnumerable<string> names)
        {
            Parent = null!;
            Name = "Ad-hoc";
            Guid = Guid.Empty;
            PropertyReference = property;
            AddValuesInternal(names.ToArray());
        }

        public Property PropertyReference { get; internal set; }
        public DatastoreModel Parent { get; private set; }
        public string Name { get; private set; }
        public Guid Guid { get; private set; }

        public IReadOnlyList<EnumerationValue> Values { get { return values.AsReadOnly(); } }
        private List<EnumerationValue> values = new List<EnumerationValue>();

        public Enumeration AddValue(string name, int? value = null)
        {
            (Parent ?? PropertyReference.Parent.Parent).EnsureSchemaMigration();
            if (Parent is null)
                throw new InvalidOperationException("You cannot change an 'ad-hoc' enumeration.");

            if (!value.HasValue)
                value = values.Select(item => item.Value).DefaultIfEmpty(-1).Max(item => item) + 1;

            if (values.Any(item => item.Name == name || item.Value == value))
                return this;

            var added = new EnumerationValue(name, value.Value);
            EnsureUniqueMemberName(added);
            values.Add(added);

            return this;
        }
        public Enumeration AddValues(params string[] names)
        {
            (Parent ?? PropertyReference.Parent.Parent).EnsureSchemaMigration();
            //if (Parent is null)
            //    throw new InvalidOperationException("You cannot change an 'ad-hoc' enumeration.");

            AddValuesInternal(names);

            return this;
        }
        internal void AddValuesInternal(params string[] names)
        {
            int index = values.Select(item => item.Value).DefaultIfEmpty(-1).Max(item => item) + 1;

            foreach (string name in names)
            {
                var added = new EnumerationValue(name, index);
                EnsureUniqueMemberName(added);
                values.Add(added);
                index++;
            }
        }

        private void EnsureUniqueMemberName(EnumerationValue added)
        {
            EnumerationValue? existing = values.FirstOrDefault(item => item.MemberName == added.MemberName);
            if (existing is not null)
                throw new ArgumentException($"Enumeration values '{existing.Name}' and '{added.Name}' would both generate the C# member '{added.MemberName}'.");
        }

        public IRefactorEnumeration Refactor { get { return this; } }

        void IRefactorEnumeration.RemoveValue(string name, string? replaceWith)
        {
            (Parent ?? PropertyReference.Parent.Parent).EnsureSchemaMigration(allowBatchedOperation: true);
            EnsureValueExists(name);

            RemoveValueAndStoredData(name, replaceWith);
        }
        void IRefactorEnumeration.RemoveValues(params string[] names)
        {
            (Parent ?? PropertyReference.Parent.Parent).EnsureSchemaMigration(allowBatchedOperation: true);
            foreach (string name in names)
                EnsureValueExists(name);

            foreach (string name in names.Distinct())
                RemoveValueAndStoredData(name, null);
        }

        private void EnsureValueExists(string name)
        {
            if (!values.Any(item => item.Name == name))
                throw new ArgumentException($"Enumeration '{Name}' has no value '{name}'.", nameof(name));
        }

        /// <summary>
        /// Removes the value and replaces it in the database and in static data of every property that uses this enumeration, so no stored value is left that
        /// the enumeration no longer defines. Without a replacement the stored value is removed, which a mandatory property does not allow.
        /// A mandatory default that names the removed value moves to the replacement.
        /// </summary>
        private void RemoveValueAndStoredData(string name, string? replaceWith)
        {
            if (replaceWith is not null && (replaceWith == name || !values.Any(item => item.Name == replaceWith)))
                throw new ArgumentException($"The replacement '{replaceWith}' must be another value of enumeration '{Name}'.", nameof(replaceWith));

            Property[] properties = GetProperties();
            Property? mandatory = replaceWith is null ? properties.FirstOrDefault(property => !property.Nullable) : null;
            if (mandatory is not null)
                throw new InvalidOperationException($"Enumeration value '{name}' cannot be removed without a replacement, because the mandatory property '{mandatory.Parent.Name}.{mandatory.Name}' may hold it.");

            foreach (Property property in properties)
            {
                property.Parent.Parent.PersistenceProvider.ReplaceStoredEnumerationValue(property, name, replaceWith);
                property.Parent.DynamicEntityPropertyConverted(property, value => value is string text && text == name ? replaceWith : value, allowNull: true);
                property.ReplaceRemovedEnumerationDefault(name, replaceWith);
            }

            values.RemoveAll(item => item.Name == name);
        }

        private Property[] GetProperties()
        {
            if (Parent is null)
                return new[] { PropertyReference };

            return Parent.Entities.SelectMany(entity => entity.Properties.Cast<Property>())
                .Concat(Parent.Relations.SelectMany(relationship => relationship.Properties.Cast<Property>()))
                .Where(property => ReferenceEquals(property.Enumeration, this))
                .ToArray();
        }
        void IRefactorEnumeration.Rename(string newName)
        {
            (Parent ?? PropertyReference.Parent.Parent).EnsureSchemaMigration();
            if (Parent is null)
                throw new InvalidOperationException("You cannot change an 'ad-hoc' enumeration.");

            Parent.Enumerations.Remove(Name);
            Name = newName;
            Parent.Enumerations.Add(Name, this);
        }
        void IRefactorEnumeration.Deprecate()
        {
            (Parent ?? PropertyReference.Parent.Parent).EnsureSchemaMigration();
            if (Parent is null)
                throw new InvalidOperationException("You cannot change an 'ad-hoc' enumeration.");

            foreach (Entity entity in Parent.Entities)
            {
                foreach (Property property in entity.Properties)
                {
                    if (property.Enumeration is null || property.Enumeration != this)
                        continue;

                    property.ConvertToAdhocEnum();
                }
            }

            Parent.Enumerations.Remove(Name);
        }
    }
    public class EnumerationValue
    {
        internal EnumerationValue(string name, int value)
        {
            Name = name;
            Value = value;
            MemberName = ToMemberName(name);
        }

        /// <summary>The value as it is stored.</summary>
        public string Name { get; private set; }
        public int Value { get; private set; }

        /// <summary>
        /// The member name of the generated C# enum. When it differs from <see cref="Name"/> (other than an '@' prefix), the member gets an
        /// <see cref="EnumValueAttribute"/> so that <see cref="Name"/> is still the stored value.
        /// </summary>
        public string MemberName { get; private set; }

        /// <summary>Whether the generated member needs an <see cref="EnumValueAttribute"/> to store <see cref="Name"/>.</summary>
        public bool NeedsEnumValueAttribute => MemberName != Name && MemberName != "@" + Name;

        private static string ToMemberName(string name)
        {
            var sb = new StringBuilder(name.Length + 1);
            foreach (char c in name)
                sb.Append(IsIdentifierPart(c) ? c : '_');
            if (sb.Length == 0 || !IsIdentifierStart(sb[0]))
                sb.Insert(0, '_');

            string member = sb.ToString();
            return keywords.Contains(member) ? "@" + member : member;
        }
        private static bool IsIdentifierStart(char c) => c == '_' || char.IsLetter(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.LetterNumber;
        private static bool IsIdentifierPart(char c)
        {
            if (IsIdentifierStart(c))
                return true;
            switch (CharUnicodeInfo.GetUnicodeCategory(c))
            {
                case UnicodeCategory.DecimalDigitNumber:
                case UnicodeCategory.ConnectorPunctuation:
                case UnicodeCategory.NonSpacingMark:
                case UnicodeCategory.SpacingCombiningMark:
                case UnicodeCategory.Format:
                    return true;
                default:
                    return false;
            }
        }
        private static readonly HashSet<string> keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal", "default",
            "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
            "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
            "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc",
            "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
            "using", "virtual", "void", "volatile", "while"
        };
    }
}
