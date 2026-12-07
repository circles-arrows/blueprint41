using System;
using System.Collections.Generic;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.TypeConversion
{
    internal class DecimalToLong : Conversion<decimal, long>
    {
        internal static long ConvertValue(decimal value) => (long)Math.Round(value * PersistenceProvider.DECIMAL_FACTOR, 0);
        protected override long Converter(decimal value) => ConvertValue(value);
    }
}
