namespace Blueprint41
{
    /// <summary>
    /// How <see cref="System.DateTime"/> values are stored, selected through <see cref="StorageOptions.DateTime"/>.
    /// </summary>
    public enum DateTimeStorage
    {
        /// <summary>
        /// DateTime has no storage representation; properties of this type cannot be saved.
        /// </summary>
        NotSupported = 0,

        /// <summary>
        /// Milliseconds since 1970-01-01 UTC, stored as a long. Values are normalized to UTC and millisecond precision.
        /// This is the Blueprint41 v1 representation (<see cref="TypeConversion.DateTimeToLongStorageConversion"/>).
        /// </summary>
        UnixMilliseconds = 1,
    }
}
