using System;
using System.Collections.Generic;

namespace Blueprint41.Events
{
    public enum EventTypeEnum
    {
        OnNew,
        OnBegin,
        OnCommit,
        OnAfterCommit,
        OnAfterRollback,
        OnBeforeFlush,
        OnBeforeCommit
    }
}
