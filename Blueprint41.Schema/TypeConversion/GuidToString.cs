using System;
using System.Collections.Generic;

using Blueprint41.Core;

namespace Blueprint41.TypeConversion
{
    internal class GuidToString : Conversion<Guid, string?>
    {
        public override string ReplayIdentity => "blueprint41:guid-to-string:v1";
        protected override string? Converter(Guid value)
        {
            return value.ToString("B");
        }
    }
}
