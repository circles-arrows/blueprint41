using System;
using System.Collections.Generic;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.TypeConversion
{
    internal class DecimalToLong : Conversion<decimal, long>
    {
        internal static long ConvertValue(decimal value) => ConvertValue(value, PersistenceProvider.DECIMAL_FACTOR);
        internal static long ConvertValue(decimal value, decimal factor) => (long)Math.Round(value * factor, 0);
        protected override long Converter(decimal value) => ConvertValue(value);
    }
}
