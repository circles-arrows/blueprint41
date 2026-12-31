using System;
using System.Collections.Generic;

namespace Blueprint41.Refactoring
{
    public interface IRefactorEnumeration
    {
        /// <summary>
        /// Removes the value. Stored values (database and static data) of properties that use this enumeration are replaced with <paramref name="replaceWith"/>,
        /// or removed when it is null; a mandatory property requires a replacement.
        /// </summary>
        void RemoveValue(string name, string? replaceWith = null);
        /// <summary>Removes the values, and removes them from the stored data as <see cref="RemoveValue"/> does without a replacement.</summary>
        void RemoveValues(params string[] names);
        void Rename(string newName);
        void Deprecate();
    }
}
