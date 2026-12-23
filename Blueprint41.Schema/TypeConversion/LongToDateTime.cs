using System;
using System.Collections.Generic;

using Blueprint41.Core;

namespace Blueprint41.TypeConversion
{
    internal class LongToDateTime : Conversion<long, DateTime>
    {
        public override string ReplayIdentity => "blueprint41:long-to-datetime:v1";
        internal static DateTime ConvertValue(long value) => FixDateTime(FromTimeInMS(value));
        protected override DateTime Converter(long value) => ConvertValue(value);
    }
}
