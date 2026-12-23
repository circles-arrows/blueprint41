using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blueprint41.Core
{
#pragma warning disable S101 // Types should be named in PascalCase
#pragma warning disable VSSpell001 // Spell Check
    public interface OGM
#pragma warning restore VSSpell001 // Spell Check
#pragma warning restore S101 // Types should be named in PascalCase
    {
        object? GetKey();
        void SetKey(object key);
        DateTime GetRowVersion();
        void SetRowVersion(DateTime? value);
        IDictionary<string, object?> GetData();
        void SetData(IReadOnlyDictionary<string, object?> data);
        void Delete(bool force);
        void Save();
        Task SaveAsync();
        void ValidateSave();
        Task ValidateSaveAsync();
        void ValidateDelete();
        Task ValidateDeleteAsync();

        PersistenceState OriginalPersistenceState { get; set; }
        PersistenceState PersistenceState { get; set; }
        TransactionBase? Transaction { get; set; }
        TransactionBase RunningTransaction { get; }

        Entity GetEntity();
        EntityFlavor Flavor { get; }

        void SetChanged();
    }
}