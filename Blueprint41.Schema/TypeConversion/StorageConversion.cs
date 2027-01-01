using System;

namespace Blueprint41.Core
{
    public abstract class StorageConversion
    {
        public abstract Type ModelType { get; }
        public abstract Type StorageType { get; }

        /// <summary>
        /// A nonsecret, stable identity for both conversion directions, for example "mycompany:uri-text". Within a model, an identity belongs to one
        /// conversion class; registering a different class with the same identity is rejected. Identities starting with "bp41:" are reserved for
        /// Blueprint41's own conversions.
        /// <para>Batched upgrade scripts use the identity to resume an interrupted migration safely. Use a new identity whenever the stored representation
        /// changes, including through constructor arguments, and never reuse a retired one. The framework cannot verify external state.</para>
        /// </summary>
        public abstract string ReplayIdentity { get; }

        /// <summary>
        /// Whether generated setters replace an assigned model value with its storage round trip.
        /// Opt in only when replacing the value is appropriate, such as when <see cref="IsImmutable"/> is true.
        /// </summary>
        public virtual bool NormalizeOnAssignment => false;

        /// <summary>
        /// Whether a model value can never change in place, so saving never has to inspect it for changes. Defaults to false.
        /// A property is <see cref="PropertyValueKind.Scalar"/> only when both this and <see cref="IsDeterministic"/> are true; otherwise it is
        /// <see cref="PropertyValueKind.Blob"/>.
        /// </summary>
        public virtual bool IsImmutable => false;

        /// <summary>
        /// Whether equal model values always produce equal stored values, so comparing stored values in the database is meaningful. Defaults to false.
        /// For example, a decimal stored as text must not keep trailing zeros, because 1.0 and 1.00 are equal but "1.0" and "1.00" are not.
        /// Generated <c>Where</c> methods only have a parameter for the property when it is <see cref="PropertyValueKind.Scalar"/>.
        /// </summary>
        public virtual bool IsDeterministic => false;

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
