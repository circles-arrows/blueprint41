using System;
using System.Collections.Generic;

namespace Blueprint41.Events
{
    public enum EventTypeEnum
    {
        OnNew,
        OnBegin,
        OnAfterCommit,
        OnAfterRollback,
        OnBeforeFlush,
        OnBeforeCommit
    }
}
