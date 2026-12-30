using System;
using System.Globalization;
using Blueprint41.Core;

namespace Blueprint41.TypeConversion
{
    /// <summary>
    /// Stores a DateTime as milliseconds since 1970-01-01 UTC. Values are normalized to UTC and millisecond precision. This is the Blueprint41 v1 representation.
    /// </summary>
    public sealed class DateTimeToLongStorageConversion : StorageConversion<DateTime, long>
    {
        public override bool NormalizeOnAssignment => true;
        public override long ToStorage(DateTime value) => DateTimeToLong.ConvertValue(value);
        public override DateTime FromStorage(long value) => LongToDateTime.ConvertValue(value);
    }

    /// <summary>
    /// Stores a decimal as a long scaled by 10^8: values are rounded to 8 decimals and limited to about ±92 billion. This is the Blueprint41 v1 representation.
    /// </summary>
    public sealed class DecimalToLongStorageConversion : StorageConversion<decimal, long>
    {
        public override string ReplayIdentity => "blueprint41:decimal-long-storage:v1";
        public override bool NormalizeOnAssignment => true;
        public override long ToStorage(decimal value) => DecimalToLong.ConvertValue(value);
        public override decimal FromStorage(long value) => LongToDecimal.ConvertValue(value);
    }

    /// <summary>
    /// Stores a decimal as its invariant text without trailing zeros, for example "12.5". Lossless, but queries compare and sort the values as text.
    /// </summary>
    public sealed class DecimalToStringStorageConversion : StorageConversion<decimal, string>
    {
        public override string ReplayIdentity => "blueprint41:decimal-string-storage:v1";
        // Dividing by one with the maximum scale yields the smallest scale that represents the value, which removes trailing zeros.
        public override string ToStorage(decimal value) => (value / 1.0000000000000000000000000000m).ToString(CultureInfo.InvariantCulture);
        public override decimal FromStorage(string value) => decimal.Parse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Stores a Guid as text in one of the <see cref="GuidStorage"/> text formats. Database comparisons of the stored text are case-sensitive,
    /// so all values of a property must share one format and case. Reading accepts any Guid format and case.
    /// </summary>
    public sealed class GuidToStringStorageConversion : StorageConversion<Guid, string>
    {
        private readonly string format;
        private readonly bool upperCase;
        private readonly string name;

        /// <param name="storage">The text format and letter case to store, for example <see cref="GuidStorage.CanonicalLower"/>. <see cref="GuidStorage.NotSupported"/> is rejected.</param>
        public GuidToStringStorageConversion(GuidStorage storage)
        {
            (format, upperCase, name) = storage switch
            {
                GuidStorage.CompactLower   => ("N", false, "compact-lower"),
                GuidStorage.CompactUpper   => ("N", true, "compact-upper"),
                GuidStorage.CanonicalLower => ("D", false, "canonical-lower"),
                GuidStorage.CanonicalUpper => ("D", true, "canonical-upper"),
                GuidStorage.BracedLower    => ("B", false, "braced-lower"),
                GuidStorage.BracedUpper    => ("B", true, "braced-upper"),
                _                          => throw new ArgumentException($"'{storage}' is not a {nameof(GuidStorage)} text format.", nameof(storage)),
            };
            Storage = storage;
        }

        public GuidStorage Storage { get; }

        public override string ReplayIdentity => $"blueprint41:guid-string-storage:{name}:v1";
        public override string ToStorage(Guid value) => upperCase ? value.ToString(format).ToUpperInvariant() : value.ToString(format);
        public override Guid FromStorage(string value) => Guid.Parse(value);
    }
}
