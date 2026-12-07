using System;
using System.Collections.Generic;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.TypeConversion
{
    internal class LongToDecimal : Conversion<long, decimal>
    {
        internal static decimal ConvertValue(long value) => ((decimal)value) / PersistenceProvider.DECIMAL_FACTOR;
        protected override decimal Converter(long value) => ConvertValue(value);
    }
}
