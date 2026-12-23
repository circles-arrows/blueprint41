using System;

namespace Blueprint41
{
    /// <summary>Marks a versioned schema script for restartable batched execution.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class BatchedAttribute : Attribute
    {
    }
}
