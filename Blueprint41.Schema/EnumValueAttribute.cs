using System;
using System.Linq;

namespace Blueprint41
{
    /// <summary>
    /// Sets the text that Blueprint41 stores for an enum member, instead of the member name.
    /// <para>Values are matched exactly and case-sensitively. <see cref="Aliases"/> are accepted when a stored value is read, but never written,
    /// so a member can be renamed while the database still contains the old text.</para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
    public sealed class EnumValueAttribute : Attribute
    {
        public EnumValueAttribute(string value, params string[] aliases)
        {
            Value = value ?? throw new ArgumentNullException(nameof(value));
            Aliases = aliases ?? Array.Empty<string>();
            if (Aliases.Any(alias => alias is null))
                throw new ArgumentNullException(nameof(aliases), "An enum value alias cannot be null.");
        }

        /// <summary>The text that is written to the database.</summary>
        public string Value { get; }

        /// <summary>Other texts that are read as this member, for example the value before a rename.</summary>
        public string[] Aliases { get; }
    }
}
