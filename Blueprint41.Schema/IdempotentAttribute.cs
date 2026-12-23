using System;

namespace Blueprint41
{
    /// <summary>Identifies a framework operation whose database effects are safe to replay.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    internal sealed class IdempotentAttribute : Attribute
    {
    }
}
