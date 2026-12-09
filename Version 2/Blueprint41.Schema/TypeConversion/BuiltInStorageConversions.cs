using System;
using Blueprint41.Core;

namespace Blueprint41.TypeConversion
{
    public sealed class DateTimeToLongStorageConversion : StorageConversion<DateTime, long>
    {
        public override bool NormalizeOnAssignment => true;
        public override long ToStorage(DateTime value) => DateTimeToLong.ConvertValue(value);
        public override DateTime FromStorage(long value) => LongToDateTime.ConvertValue(value);
    }

    public sealed class DecimalToLongStorageConversion : StorageConversion<decimal, long>
    {
        public override bool NormalizeOnAssignment => true;
        public override long ToStorage(decimal value) => DecimalToLong.ConvertValue(value);
        public override decimal FromStorage(long value) => LongToDecimal.ConvertValue(value);
    }

    public sealed class GuidToStringStorageConversion : StorageConversion<Guid, string>
    {
        public override string ToStorage(Guid value) => value.ToString("B");
        public override Guid FromStorage(string value) => Guid.Parse(value);
    }
}
