namespace Blueprint41
{
    /// <summary>
    /// How an attribute property's value is stored, which decides whether generated code can compare it, whether it can change in place, and whether
    /// it can be indexed: only <see cref="Scalar"/> properties can have an index, a unique constraint or be a key.
    /// </summary>
    public enum PropertyValueKind
    {
        /// <summary>An immutable model value with a deterministic stored form, so database equality is meaningful.</summary>
        Scalar,

        /// <summary>A native database list. The model value may change in place, like a <c>List&lt;T&gt;</c> or a <c>Stack&lt;T&gt;</c> stored as a list.</summary>
        List,

        /// <summary>One opaque stored value, such as JSON or bytes: database equality is not meaningful, and the model value may change in place.</summary>
        Blob,
    }
}
