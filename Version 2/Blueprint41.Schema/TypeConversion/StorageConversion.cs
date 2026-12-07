using System;

namespace Blueprint41.Core
{
    public abstract class StorageConversion
    {
        public abstract Type ModelType { get; }
        public abstract Type StorageType { get; }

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
            return value is null ? null : ToStorage((TModel)value);
        }

        public sealed override object? FromStorageObject(object? value)
        {
            return value is null ? null : FromStorage((TStorage)value);
        }
    }
}
