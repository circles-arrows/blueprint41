using System;
using System.Collections.Generic;
using System.Linq;

using Blueprint41.Core;
using Blueprint41.TypeConversion;

namespace Blueprint41
{
    /// <summary>
    /// The storage representations a model starts with, returned by <see cref="DatastoreModel.InitialStorageConversions"/>.
    /// <para>Each field selects how one CLR type is stored. A field that is not set is <c>NotSupported</c>: the type gets no storage representation.</para>
    /// <para>The options describe the initial state of the database only. They are recorded in the database on the first upgrade and checked on every later upgrade.
    /// To change a representation afterwards, register a conversion with <c>Refactor.RegisterStorageConversion</c> in an upgrade script, which migrates the existing data.</para>
    /// <para>The options are not checked against the capabilities of the connected database.</para>
    /// </summary>
    public struct StorageOptions
    {
        private const string NotSupportedIdentity = "not-supported";

        /// <summary>
        /// How <see cref="System.DateTime"/> values are stored. Framework-managed timestamps keep their fixed representation regardless of this option.
        /// </summary>
        public DateTimeStorage DateTime { get; set; }

        /// <summary>
        /// How <see cref="decimal"/> values are stored.
        /// </summary>
        public DecimalStorage Decimal { get; set; }

        /// <summary>
        /// How <see cref="System.Guid"/> values are stored.
        /// </summary>
        public GuidStorage Guid { get; set; }

        /// <summary>
        /// The representations used by Blueprint41 version 1: DateTime as Unix milliseconds, decimal as a long scaled by 10^8 and Guid as braced lower-case text.
        /// Use these for databases created with Blueprint41 version 1.
        /// </summary>
        public static StorageOptions UseV1Conversions() => new StorageOptions
        {
            DateTime = DateTimeStorage.UnixMilliseconds,
            Decimal = DecimalStorage.ScaledLong8,
            Guid = GuidStorage.BracedLower,
        };

        internal IEnumerable<StorageConversion> GetConversions()
        {
            return Selections().Select(item => item.Conversion).OfType<StorageConversion>();
        }

        /// <summary>
        /// A readable description of the selected options, stored in the database, for example "DateTime=unix-milliseconds;Decimal=scaled-long-8;Guid=braced-lower".
        /// The identities are fixed per option, so renaming an enum value does not change the signature.
        /// </summary>
        internal string GetSignature()
        {
            return string.Join(";", Selections().Select(item => item.Field + "=" + item.Identity));
        }

        /// <summary>
        /// Describes how a stored signature differs from the current one, or returns null when both select the same representations.
        /// A field missing from a signature counts as not supported, so adding a field later does not invalidate existing databases.
        /// </summary>
        internal static string? GetSignatureDifference(string stored, string current)
        {
            Dictionary<string, string> storedFields = ParseSignature(stored);
            Dictionary<string, string> currentFields = ParseSignature(current);
            List<string> differences = new List<string>();
            foreach (string field in storedFields.Keys.Union(currentFields.Keys))
            {
                string storedIdentity = storedFields.TryGetValue(field, out string? value) ? value : NotSupportedIdentity;
                string currentIdentity = currentFields.TryGetValue(field, out value) ? value : NotSupportedIdentity;
                if (storedIdentity != currentIdentity)
                    differences.Add($"{field}: database '{storedIdentity}', model '{currentIdentity}'");
            }
            return differences.Count == 0 ? null : string.Join("; ", differences);
        }

        private static Dictionary<string, string> ParseSignature(string signature)
        {
            Dictionary<string, string> fields = new Dictionary<string, string>();
            foreach (string part in signature.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int separator = part.IndexOf('=');
                if (separator <= 0)
                    throw new InvalidOperationException($"The stored initial storage conversions '{signature}' are not in the expected format.");
                fields[part.Substring(0, separator)] = part.Substring(separator + 1);
            }
            return fields;
        }

        private IEnumerable<(string Field, string Identity, StorageConversion? Conversion)> Selections()
        {
            yield return DateTime switch
            {
                DateTimeStorage.NotSupported => (nameof(DateTime), NotSupportedIdentity, null),
                DateTimeStorage.UnixMilliseconds => (nameof(DateTime), "unix-milliseconds", new DateTimeToLongStorageConversion()),
                _ => throw Undefined(nameof(DateTime), DateTime),
            };
            yield return Decimal switch
            {
                DecimalStorage.NotSupported => (nameof(Decimal), NotSupportedIdentity, null),
                DecimalStorage.ScaledLong2 => (nameof(Decimal), "scaled-long-2", new DecimalToLongStorageConversion(2)),
                DecimalStorage.ScaledLong4 => (nameof(Decimal), "scaled-long-4", new DecimalToLongStorageConversion(4)),
                DecimalStorage.ScaledLong6 => (nameof(Decimal), "scaled-long-6", new DecimalToLongStorageConversion(6)),
                DecimalStorage.ScaledLong8 => (nameof(Decimal), "scaled-long-8", new DecimalToLongStorageConversion(8)),
                DecimalStorage.String => (nameof(Decimal), "string", new DecimalToStringStorageConversion()),
                _ => throw Undefined(nameof(Decimal), Decimal),
            };
            yield return Guid switch
            {
                GuidStorage.NotSupported => (nameof(Guid), NotSupportedIdentity, null),
                GuidStorage.CompactLower => (nameof(Guid), "compact-lower", new GuidToStringStorageConversion(Guid)),
                GuidStorage.CompactUpper => (nameof(Guid), "compact-upper", new GuidToStringStorageConversion(Guid)),
                GuidStorage.CanonicalLower => (nameof(Guid), "canonical-lower", new GuidToStringStorageConversion(Guid)),
                GuidStorage.CanonicalUpper => (nameof(Guid), "canonical-upper", new GuidToStringStorageConversion(Guid)),
                GuidStorage.BracedLower => (nameof(Guid), "braced-lower", new GuidToStringStorageConversion(Guid)),
                GuidStorage.BracedUpper => (nameof(Guid), "braced-upper", new GuidToStringStorageConversion(Guid)),
                _ => throw Undefined(nameof(Guid), Guid),
            };
        }

        private static InvalidOperationException Undefined(string field, Enum value)
        {
            return new InvalidOperationException($"'{value}' is not a defined {nameof(StorageOptions)}.{field} option.");
        }
    }
}
