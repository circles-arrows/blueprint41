using System;

namespace Blueprint41
{
    /// <summary>Marks a versioned script that migrates data without changing the model.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class DataMigrationAttribute : Attribute
    {
    }
}
