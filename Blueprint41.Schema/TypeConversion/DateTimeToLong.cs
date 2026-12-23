using System;
using System.Collections.Generic;

using Blueprint41.Core;

namespace Blueprint41.TypeConversion
{
    internal class DateTimeToLong : Conversion<DateTime, long>
    {
        internal static long ConvertValue(DateTime value) => ToTimeInMS(FixDateTime(value));
        protected override long Converter(DateTime value) => ConvertValue(value);
    }
}
