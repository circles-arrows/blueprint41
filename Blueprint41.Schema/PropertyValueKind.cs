namespace Blueprint41
{
    /// <summary>How an attribute property's value is stored, which decides whether generated code can compare it and whether it can change in place.</summary>
    public enum PropertyValueKind
    {
        /// <summary>An immutable model value with a deterministic stored form, so database equality is meaningful.</summary>
        Scalar,

        /// <summary>A native database list.</summary>
        List,

        /// <summary>One opaque stored value, such as JSON or bytes: database equality is not meaningful, and the model value may change in place.</summary>
        Blob,
    }
}
