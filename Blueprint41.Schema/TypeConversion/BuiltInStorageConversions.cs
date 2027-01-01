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
        public override string ReplayIdentity => "bp41:datetime-unix-milliseconds";
        public override bool NormalizeOnAssignment => true;
        public override bool IsImmutable => true;
        public override bool IsDeterministic => true;
        public override long ToStorage(DateTime value) => DateTimeToLong.ConvertValue(value);
        public override DateTime FromStorage(long value) => LongToDateTime.ConvertValue(value);
    }

    /// <summary>
    /// Stores a decimal as a long scaled by 10^scale: values are rounded to <see cref="Scale"/> decimals and limited to about ±9.2 × 10^(18 - scale).
    /// Queries compare and sort numerically. Scale 8 is the Blueprint41 v1 representation.
    /// </summary>
    public sealed class DecimalToLongStorageConversion : StorageConversion<decimal, long>
    {
        private readonly decimal factor;

        /// <param name="scale">The number of decimals to store, from 0 to 18. Each extra decimal divides the range by 10.</param>
        public DecimalToLongStorageConversion(int scale)
        {
            if (scale < 0 || scale > 18)
                throw new ArgumentOutOfRangeException(nameof(scale), scale, "The scale must be between 0 and 18.");

            Scale = scale;
            factor = 1m;
            for (int index = 0; index < scale; index++)
                factor *= 10m;
        }

        public int Scale { get; }

        public override string ReplayIdentity => "bp41:decimal-scaled-long-" + Scale.ToString(CultureInfo.InvariantCulture);
        public override bool NormalizeOnAssignment => true;
        public override bool IsImmutable => true;
        public override bool IsDeterministic => true;
        public override long ToStorage(decimal value) => DecimalToLong.ConvertValue(value, factor);
        public override decimal FromStorage(long value) => LongToDecimal.ConvertValue(value, factor);
    }

    /// <summary>
    /// Stores a decimal as its invariant text without trailing zeros, for example "12.5". Lossless, but queries compare and sort the values as text.
    /// </summary>
    public sealed class DecimalToStringStorageConversion : StorageConversion<decimal, string>
    {
        public override string ReplayIdentity => "bp41:decimal-string";
        public override bool IsImmutable => true;
        public override bool IsDeterministic => true;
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

        public override string ReplayIdentity => "bp41:guid-" + name;
        public override bool IsImmutable => true;
        public override bool IsDeterministic => true;
        public override string ToStorage(Guid value) => upperCase ? value.ToString(format).ToUpperInvariant() : value.ToString(format);
        public override Guid FromStorage(string value) => Guid.Parse(value);
    }
}
