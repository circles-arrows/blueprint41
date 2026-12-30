namespace Blueprint41
{
    /// <summary>
    /// How <see cref="decimal"/> values are stored, selected through <see cref="StorageOptions.Decimal"/>.
    /// </summary>
    public enum DecimalStorage
    {
        /// <summary>
        /// Decimal has no storage representation; properties of this type cannot be saved.
        /// </summary>
        NotSupported = 0,

        /// <summary>
        /// A long scaled by 10^8: values are rounded to 8 decimals and limited to about ±92 billion. Queries compare and sort numerically.
        /// This is the Blueprint41 v1 representation (<see cref="TypeConversion.DecimalToLongStorageConversion"/>).
        /// </summary>
        ScaledLong = 1,

        /// <summary>
        /// Invariant text without trailing zeros, for example "12.5". Lossless, but queries compare and sort the values as text
        /// (<see cref="TypeConversion.DecimalToStringStorageConversion"/>).
        /// </summary>
        String = 2,
    }
}
