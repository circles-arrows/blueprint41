using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Blueprint41.Core
{
    public abstract class StorageConversion
    {
        public abstract Type ModelType { get; }

        /// <summary>
        /// The type written to the database: a type the database stores as itself (bool, long, double, string, and byte[] on Neo4j), or a <c>List</c> of
        /// bool, long, double or string, which is stored as a native list. Other storage types are rejected when the conversion is registered.
        /// </summary>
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
        /// A property stored as a list is <see cref="PropertyValueKind.List"/> and one stored as byte[] is <see cref="PropertyValueKind.Blob"/>, whatever this returns.
        /// Otherwise it is <see cref="PropertyValueKind.Scalar"/> only when both this and <see cref="IsDeterministic"/> are true, and
        /// <see cref="PropertyValueKind.Blob"/> when either is false.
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

            TStorage stored = value is TStorage typed ? typed : CoerceStoredValue(value);
            return FromStorage(stored) ?? throw new InvalidOperationException($"Storage conversion '{GetType().FullName}' returned null for a non-null stored value.");
        }

        // The database returns a list as List<object>; copy its items into the declared List<T>.
        private static TStorage CoerceStoredValue(object value)
        {
            Type storageType = typeof(TStorage);
            if (value is not IEnumerable items || value is string || !storageType.IsGenericType || storageType.GetGenericTypeDefinition() != typeof(List<>))
                return (TStorage)value;

            Type itemType = storageType.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(storageType)!;
            foreach (object? item in items)
                list.Add(item is null || itemType.IsInstanceOfType(item) ? item : Convert.ChangeType(item, itemType, CultureInfo.InvariantCulture));
            return (TStorage)list;
        }
    }
}
