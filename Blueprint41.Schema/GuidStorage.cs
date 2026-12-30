namespace Blueprint41
{
    /// <summary>
    /// How <see cref="System.Guid"/> values are stored, selected through <see cref="StorageOptions.Guid"/>.
    /// </summary>
    public enum GuidStorage
    {
        /// <summary>
        /// Guid has no storage representation; properties of this type cannot be saved.
        /// </summary>
        NotSupported = 0,

        /// <summary>
        /// Braced text, for example "{c5d601e0-8312-4aa3-9c44-c804720a950b}".
        /// This is the Blueprint41 v1 representation (<see cref="TypeConversion.GuidToBracedStringStorageConversion"/>).
        /// </summary>
        BracedString = 1,

        /// <summary>
        /// Hyphenated text without braces, for example "c5d601e0-8312-4aa3-9c44-c804720a950b"
        /// (<see cref="TypeConversion.GuidToStringStorageConversion"/>).
        /// </summary>
        String = 2,
    }
}
