using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Linq.Expressions;

using Blueprint41.Persistence;

namespace Blueprint41.Core
{
    public abstract class Data
    {
        public void Initialize(OGM parent)
        {
            if (wrapper is not null)
                throw new NotSupportedException("You should not call this method... Leave it to the professionals... Greetzz from the A Team.");

            wrapper = parent;
            InitializeCollections();

            if (wrapper.GetEntity().InheritedUnidentifiedProperties() is not null)
                UnidentifiedProperties = new UnidentifiedPropertyCollection(Wrapper);
        }
        protected abstract void InitializeCollections();


        private OGM? wrapper = null;
        public OGM Wrapper
        {
            get
            {
                if (wrapper is null)
                    throw new InvalidOperationException("The data class is not initialized, please initialize it first.");

                return wrapper;
            }
        }

        protected abstract Dictionary<string, PropertyDetail> PropertyDetails { get; }

        public virtual void MapFrom(IReadOnlyDictionary<string, object?> properties)
        {
            bool hasUnidentifiedProperties = (Wrapper.GetEntity().InheritedUnidentifiedProperties() is not null);
            if (hasUnidentifiedProperties)
            {
                if (UnidentifiedProperties is null)
                    UnidentifiedProperties = new UnidentifiedPropertyCollection(Wrapper);
                else 
                    UnidentifiedProperties.ClearInternal();
            }
            foreach (KeyValuePair<string, object?> property in properties)
            {
                PropertyDetail? info;
                if (PropertyDetails.TryGetValue(property.Key, out info))
                    info.SetValue(this, property.Value);
                else
                    if (UnidentifiedProperties is not null)
                        UnidentifiedProperties.AddInternal(property.Key, property.Value);
            }
        }

        public virtual IDictionary<string, object?> MapTo()
        {
            IDictionary<string, object?> dictionary = new Dictionary<string, object?>();

            foreach (PropertyDetail info in PropertyDetails.Values)
            {
                object? value = info.GetValue(this);
                if (value is not null)
                {
                    dictionary.Add(info.PropertyName, value);
                }
            }

            if (UnidentifiedProperties is not null)
                UnidentifiedProperties.ForEachInternal(item => dictionary.Add(item));

            return dictionary;
        }

        public object? GetValue(string propertyName, bool throwWhenMissing = false)
        {

            PropertyDetail? info;
            if (PropertyDetails.TryGetValue(propertyName, out info))
            {
                return info.GetValue(this);
            }
            else
            {
                if (UnidentifiedProperties is not null)
                {
                    object? value;
                    if (UnidentifiedProperties.TryGetValue(propertyName, out value))
                        return value;
                }
            }

            if (throwWhenMissing)
                throw new KeyNotFoundException(string.Format("A property with name '{0}' does not exist.", propertyName));

            return null;
        }

        public PersistenceState PersistenceState = PersistenceState.New;
        public PersistenceState OriginalPersistenceState = PersistenceState.New;

        protected class PropertyDetail
        {
            internal PropertyDetail(PersistenceProvider provider, PropertyInfo info)
            {
                PropertyName = info.Name;
                Mapping = provider.SupportedTypeMappings.FirstOrDefault(item => item.ReturnType == info.PropertyType) ?? throw new InvalidOperationException();

                Func<Data, object?> getValue = BuildGetAccessor(info);
                Action<Data, object?> setValue = BuildSetAccessor(info);
                GetValue = data => provider.ConvertToStoredType(info.PropertyType, getValue(data));
                SetValue = (data, value) => setValue(data, provider.ConvertFromStoredType(info.PropertyType, value));
            }

            public Func<Data, object?> GetValue;
            public Action<Data, object?> SetValue;

            public string PropertyName { get; private set; }
            public TypeMapping Mapping { get; private set; }

            private Func<Data, object?> BuildGetAccessor(PropertyInfo propertyInfo)
            {
                if (Mapping is null)
                    return delegate (Data d)
                    {
                        throw new NotSupportedException(string.Format("The property type '{0}' is not supported by the storage provider.", propertyInfo.PropertyType.Name));
                    };

                var instance = Expression.Parameter(typeof(Data), "i");
                var cast = Expression.TypeAs(instance, propertyInfo.DeclaringType!);
                var property = Expression.Property(cast, propertyInfo);
                var value = Expression.TypeAs(property, typeof(object));

                return (Func<Data, object?>)Expression.Lambda(value, instance).Compile();
            }
            private Action<Data, object?> BuildSetAccessor(PropertyInfo propertyInfo)
            {
                MethodInfo? method = propertyInfo.GetSetMethod(true);

                if (Mapping is null || method is null)
                    return delegate (Data d, object? o)
                    {
                        throw new NotSupportedException(string.Format("The property type '{0}' is not supported by the storage provider.", propertyInfo.PropertyType.Name));
                    };

                var obj = Expression.Parameter(typeof(Data), "o");
                var value = Expression.Parameter(typeof(object));
                var valueTypesafe = Expression.Convert(value, propertyInfo.PropertyType);

                Expression<Action<Data, object?>> expr =
                    Expression.Lambda<Action<Data, object?>>(
                        Expression.Call(
                            Expression.Convert(obj, method.DeclaringType!),
                            method,
                            valueTypesafe),
                        obj,
                        value);

                return expr.Compile();
            }
        }

        internal protected abstract void SetKey(object key);

        private UnidentifiedPropertyCollection? m_UnidentifiedProperties = null;
        public UnidentifiedPropertyCollection UnidentifiedProperties
        {
            get
            {
                if (m_UnidentifiedProperties is null)
                    throw new NotSupportedException("The database schema did not enable support for UnidentifiedProperties.");

                return m_UnidentifiedProperties;
            }
            set { m_UnidentifiedProperties = value; }
        }
    }
 }
