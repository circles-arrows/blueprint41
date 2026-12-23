using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Blueprint41.Core
{
    public abstract class Data<TSelf, TKey> : Data where TSelf : Data<TSelf, TKey>
    {
        protected override Dictionary<string, PropertyDetail> PropertyDetails => LazyInitializer.EnsureInitialized(ref propertyDetails, delegate()
        {
            Entity entity = Wrapper.GetEntity();
            var provider = entity.Parent.PersistenceProvider;
            var details = new Dictionary<string, PropertyDetail>();
            PropertyInfo[] infos = typeof(TSelf).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (Property property in entity.GetPropertiesOfBaseTypesAndSelf())
            {
                if (property.PropertyType != PropertyType.Attribute)
                    continue;

                PropertyInfo? info = infos.FirstOrDefault(item => item.Name == property.Name);
                if (info is null)
                    throw new MissingFieldException("The field {0} does not exist, please regenerate the data access classes.");

                details.Add(info.Name, new PropertyDetail(provider, property, info));
            }

            return details;
        });
        private static Dictionary<string, PropertyDetail> propertyDetails = null!;

        public abstract TKey GetKey();
        public bool HasKey
        {
            get
            {
                TKey key = GetKey();
                if (key is null)
                    return false;

                return !key.Equals(default(TKey)!);
            }
        }

        sealed internal protected override void SetKey(object? key)
        {
            SetKey((TKey)key!);
        }
        protected virtual void SetKey(TKey key)
        {
            if (PersistenceState != PersistenceState.New && PersistenceState != PersistenceState.NewAndChanged)
                throw new InvalidOperationException("You cannot set the key after it was already assigned.");

            PersistenceState = PersistenceState.HasUid;
            if (Wrapper.Flavor != EntityFlavor.Async)
                TransactionBase.RunningTransaction.Register(Wrapper.GetEntity().Name, Wrapper.Flavor, Wrapper);
        }
    }
}
