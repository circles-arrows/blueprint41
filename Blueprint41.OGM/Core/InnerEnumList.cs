using System;
using System.Collections.Generic;
using System.Linq;

namespace Blueprint41.Core
{
    /// <summary>
    /// Inner data of a <c>List</c> of enum property: the stored text, read without validation, plus the enum list that the property exposes.
    /// Once <see cref="ListInstance"/> is set it is the source of truth: <see cref="SyncText"/> copies it back to the text before the text is used.
    /// </summary>
    public sealed class InnerEnumList<TEnum> : List<string>
        where TEnum : struct, Enum
    {
        public InnerEnumList() { }
        public InnerEnumList(IEnumerable<string> texts) : base(texts) { }

        /// <summary>The list that the property returns. It is created on the first read or is the assigned list, so in-place changes are kept.</summary>
        public List<TEnum>? ListInstance { get; set; }

        /// <summary>Keeps the stored items as text without validating them, so loading never fails on an unknown enum value.</summary>
        public static InnerEnumList<TEnum>? Read(Property property, object? stored)
        {
            if (stored is null)
                return null;
            if (stored is not System.Collections.IEnumerable items || stored is string)
                throw new InvalidCastException($"Cannot read {property.Parent.Name}.{property.Name}: the stored value is not a list.");

            return new InnerEnumList<TEnum>(items.Cast<object?>().Select(item => property.ReadStoredEnumText(item)!));
        }

        /// <summary>Maps <paramref name="value"/> to stored text; throws an <see cref="ArgumentException"/> for an undefined member.</summary>
        public static InnerEnumList<TEnum>? Format(Property property, List<TEnum>? value)
        {
            if (value is null)
                return null;

            return new InnerEnumList<TEnum>(value.Select(item => property.FormatEnum<TEnum>(item)!)) { ListInstance = value };
        }

        /// <summary>Returns the enum list, mapping the text on the first call; throws a <see cref="PersistenceException"/> when an item is not a value or alias.</summary>
        public List<TEnum> Parse(Property property)
        {
            return ListInstance ??= this.Select(text => property.ParseEnum<TEnum>(text)!.Value).ToList();
        }

        /// <summary>Copies <see cref="ListInstance"/> back to the text, so in-place changes are saved; throws an <see cref="ArgumentException"/> for an undefined member.</summary>
        public InnerEnumList<TEnum> SyncText(Property property)
        {
            if (ListInstance is not null)
            {
                string[] texts = ListInstance.Select(item => property.FormatEnum<TEnum>(item)!).ToArray();
                Clear();
                AddRange(texts);
            }
            return this;
        }
    }
}
