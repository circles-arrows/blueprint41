using System;

namespace Blueprint41.Core
{
    public abstract class StorageConversion
    {
        public abstract Type ModelType { get; }
        public abstract Type StorageType { get; }

        /// <summary>
        /// A nonsecret, stable identity for both conversion directions, or null when replay is unsupported.
        /// Override only when both directions are deterministic across retries, including external dependencies;
        /// update it whenever behavior or configuration changes. External state cannot be verified by the framework.
        /// </summary>
        public virtual string? ReplayIdentity => null;

        internal string? GetReplayIdentity() => Conversion.ComposeReplayIdentity(GetType(), ModelType, StorageType, ReplayIdentity);

        /// <summary>
        /// Whether generated setters replace an assigned model value with its storage round trip.
        /// Opt in only when replacing the value is appropriate, such as for an immutable model type.
        /// </summary>
        public virtual bool NormalizeOnAssignment => false;

        public abstract object? ToStorageObject(object? value);
        public abstract object? FromStorageObject(object? value);
    }

    public abstract class StorageConversion<TModel, TStorage> : StorageConversion
    {
        public sealed override Type ModelType => typeof(TModel);
        public sealed override Type StorageType => typeof(TStorage);

        public abstract TStorage ToStorage(TModel value);
        public abstract TModel FromStorage(TStorage value);

        public sealed override object? ToStorageObject(object? value)
        {
            if (value is null)
                return null;

            return ToStorage((TModel)value) ?? throw new InvalidOperationException($"Storage conversion '{GetType().FullName}' returned null for a non-null model value.");
        }

        public sealed override object? FromStorageObject(object? value)
        {
            if (value is null)
                return null;

            return FromStorage((TStorage)value) ?? throw new InvalidOperationException($"Storage conversion '{GetType().FullName}' returned null for a non-null stored value.");
        }
    }
}
