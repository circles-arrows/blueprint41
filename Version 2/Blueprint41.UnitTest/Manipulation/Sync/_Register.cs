#nullable disable
#pragma warning disable S101 // Types should be named in PascalCase
#pragma warning disable CS8981 // Names should not be lower type only
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable VSSpell001 // Spell Check

using System;
using Blueprint41.Core;
using Blueprint41.Events;

[assembly: System.Reflection.AssemblyMetadata("Blueprint41.GeneratedFlavor", "Blueprint41.UnitTest.DataStore.MockModel|Blocking")]

namespace Datastore.Manipulation.Sync
{
    internal class Register
    {
        [Obsolete]
        public static void Types()
        {
            if (Blueprint41.UnitTest.DataStore.MockModel.Model.TypesRegistered.Blocking)
                return;

            lock (typeof(Register))
            {
                if (Blueprint41.UnitTest.DataStore.MockModel.Model.TypesRegistered.Blocking)
                    return;

                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["BaseEntity"]).SetRuntimeTypes(typeof(IBaseEntity), typeof(BaseEntity), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["City"]).SetRuntimeTypes(typeof(City), typeof(City), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Document"]).SetRuntimeTypes(typeof(IDocument), typeof(Document), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Invoice"]).SetRuntimeTypes(typeof(Invoice), typeof(Invoice), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Movie"]).SetRuntimeTypes(typeof(Movie), typeof(Movie), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Person"]).SetRuntimeTypes(typeof(Person), typeof(Person), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Picture"]).SetRuntimeTypes(typeof(Picture), typeof(Picture), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Rating"]).SetRuntimeTypes(typeof(Rating), typeof(Rating), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["Restaurant"]).SetRuntimeTypes(typeof(Restaurant), typeof(Restaurant), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StaticLookup"]).SetRuntimeTypes(typeof(StaticLookup), typeof(StaticLookup), EntityFlavor.Blocking);
                ((ISetRuntimeType)Blueprint41.UnitTest.DataStore.MockModel.Model.Entities["StreamingService"]).SetRuntimeTypes(typeof(StreamingService), typeof(StreamingService), EntityFlavor.Blocking);
            }
        }
    }
}
