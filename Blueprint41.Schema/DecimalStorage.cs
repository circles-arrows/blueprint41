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
        /// A long scaled by 10^2: values are rounded to 2 decimals and limited to about ±92 quadrillion. Queries compare and sort numerically
        /// (<see cref="TypeConversion.DecimalToLongStorageConversion"/> with scale 2).
        /// </summary>
        ScaledLong2 = 1,

        /// <summary>
        /// A long scaled by 10^4: values are rounded to 4 decimals and limited to about ±922 trillion. Queries compare and sort numerically
        /// (<see cref="TypeConversion.DecimalToLongStorageConversion"/> with scale 4).
        /// </summary>
        ScaledLong4 = 2,

        /// <summary>
        /// A long scaled by 10^6: values are rounded to 6 decimals and limited to about ±9.2 trillion. Queries compare and sort numerically
        /// (<see cref="TypeConversion.DecimalToLongStorageConversion"/> with scale 6).
        /// </summary>
        ScaledLong6 = 3,

        /// <summary>
        /// A long scaled by 10^8: values are rounded to 8 decimals and limited to about ±92 billion. Queries compare and sort numerically.
        /// This is the Blueprint41 v1 representation (<see cref="TypeConversion.DecimalToLongStorageConversion"/> with scale 8).
        /// </summary>
        ScaledLong8 = 4,

        /// <summary>
        /// Invariant text without trailing zeros, for example "12.5". Lossless, but queries compare and sort the values as text
        /// (<see cref="TypeConversion.DecimalToStringStorageConversion"/>).
        /// </summary>
        String = 5,
    }
}
