namespace Blueprint41
{
    /// <summary>
    /// How <see cref="System.Guid"/> values are stored, selected through <see cref="StorageOptions.Guid"/>.
    /// <para>All text options use <see cref="TypeConversion.GuidToStringStorageConversion"/>. Database comparisons of the stored text are case-sensitive:
    /// values written by other systems only match when they use the same format and letter case.</para>
    /// </summary>
    public enum GuidStorage
    {
        /// <summary>
        /// Guid has no storage representation; properties of this type cannot be saved.
        /// </summary>
        NotSupported = 0,

        /// <summary>
        /// Text without hyphens or braces in lower case, for example "c5d601e083124aa39c44c804720a950b".
        /// </summary>
        CompactLower = 1,

        /// <summary>
        /// Text without hyphens or braces in upper case, for example "C5D601E083124AA39C44C804720A950B".
        /// </summary>
        CompactUpper = 2,

        /// <summary>
        /// Hyphenated text without braces in lower case, for example "c5d601e0-8312-4aa3-9c44-c804720a950b".
        /// This is the standard text form of RFC 9562.
        /// </summary>
        CanonicalLower = 3,

        /// <summary>
        /// Hyphenated text without braces in upper case, for example "C5D601E0-8312-4AA3-9C44-C804720A950B".
        /// </summary>
        CanonicalUpper = 4,

        /// <summary>
        /// Hyphenated text in braces in lower case, for example "{c5d601e0-8312-4aa3-9c44-c804720a950b}". This is the Blueprint41 v1 representation.
        /// </summary>
        BracedLower = 5,

        /// <summary>
        /// Hyphenated text in braces in upper case, for example "{C5D601E0-8312-4AA3-9C44-C804720A950B}".
        /// </summary>
        BracedUpper = 6,
    }
}
