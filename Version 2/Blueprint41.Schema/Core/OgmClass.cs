using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blueprint41.Events;
using Blueprint41.Persistence;

namespace Blueprint41.Core
{
    public abstract class OgmClass : OGM
    {
        protected const string Param0 = "P0";
        protected const string Param1 = "P1";
        protected const string Param2 = "P2";
        protected const string Param3 = "P3";
        protected const string Param4 = "P4";
        protected const string Param5 = "P5";
        protected const string Param6 = "P6";
        protected const string Param7 = "P7";
        protected const string Param8 = "P8";
        protected const string Param9 = "P9";

        protected OgmClass()
        {
            TransactionBase? transaction = TransactionBase.Current;

            if (!GetEntity().Parent.HasExecuted)
                throw new InvalidOperationException("You cannot use entity inside the upgrade script.");

            if (transaction?.InTransaction ?? false)
            {
                if (transaction.FireEntityEvents)
                    GetEntity().ValidateOnNewHandlers();

                Transaction = transaction;
                transaction.Register(this);
            }
        }

        public abstract PersistenceProvider PersistenceProvider { get; set; }

        public abstract PersistenceState OriginalPersistenceState { get; set; }
        public abstract PersistenceState PersistenceState { get; set; }
        public TransactionBase RunningTransaction
        {
            get
            {
                TransactionBase? trans = Transaction;

                if (trans is null)
                    throw new InvalidOperationException(TransactionBase.NoTransactionMessage);

                if (!trans.InTransaction)
                    throw new InvalidOperationException("The transaction was already committed or rolled back.");

                return trans;
            }
        }

        protected internal TransactionBase? Transaction { get; private set; }
        protected internal abstract Entity GetEntity();
        protected abstract IDictionary<string, object?> GetData();
        protected abstract object? GetKey();
        protected abstract DateTime GetRowVersion();
        protected abstract void SetChanged();
        protected abstract void SetData(IReadOnlyDictionary<string, object?> data);
        protected internal virtual void SetKey(object key) => throw new NotImplementedException();

        protected abstract void SetRowVersion(DateTime? value);
        protected abstract void ValidateDelete();
        protected abstract void ValidateSave();
        protected virtual Task ValidateSaveAsync()
        {
            ValidateSave();
            return Task.CompletedTask;
        }
        protected virtual Task ValidateDeleteAsync()
        {
            ValidateDelete();
            return Task.CompletedTask;
        }

        protected void EnsureFlavor(bool async, [System.Runtime.CompilerServices.CallerMemberName] string? member = null)
        {
            if (async && Flavor != EntityFlavor.Async)
                throw new NotSupportedException($"{GetType().Name} is a {Flavor} entity, the async method '{member}' can only be used on {EntityFlavor.Async} entities.");
            if (!async && Flavor == EntityFlavor.Async)
                throw new NotSupportedException($"{GetType().Name} is an {Flavor} entity, the sync method '{member}' cannot be used, call its Async counterpart instead.");
        }

        public abstract void Save();
        public abstract Task SaveAsync();
        public abstract void Delete(bool force);

        #region OGM

        TransactionBase? OGM.Transaction { get => Transaction; set => Transaction = value; }
        object? OGM.GetKey() => GetKey();
        void OGM.SetKey(object key) => SetKey(key);
        DateTime OGM.GetRowVersion() => GetRowVersion();
        void OGM.SetRowVersion(DateTime? value) => SetRowVersion(value);
        IDictionary<string, object?> OGM.GetData() => GetData();
        void OGM.SetData(IReadOnlyDictionary<string, object?> data) => SetData(data);
        void OGM.ValidateSave() { EnsureFlavor(false, nameof(ValidateSave)); ValidateSave(); }
        Task OGM.ValidateSaveAsync() { EnsureFlavor(true, nameof(ValidateSaveAsync)); return ValidateSaveAsync(); }
        void OGM.ValidateDelete() { EnsureFlavor(false, nameof(ValidateDelete)); ValidateDelete(); }
        Task OGM.ValidateDeleteAsync() { EnsureFlavor(true, nameof(ValidateDeleteAsync)); return ValidateDeleteAsync(); }
        Entity OGM.GetEntity() => GetEntity();
        void OGM.SetChanged() => SetChanged();
        public abstract EntityFlavor Flavor { get; }

        #endregion

        #region Events

        private Dictionary<string, object?>? customState = null;
        internal IDictionary<string, object?> CustomState
        {
            get
            {
                if (customState is null)
                {
                    lock (this)
                    {
                        if (customState is null)
                            customState = new Dictionary<string, object?>();
                    }
                }
                return customState;
            }
        }

        public IReadOnlyList<EntityEventArgs> EventHistory
        {
            get
            {
                return eventHistory;
            }
        }
        internal void AppendEventHistory(EntityEventArgs args)
        {
            eventHistory.Add(args);
        }
        private readonly List<EntityEventArgs> eventHistory = new List<EntityEventArgs>(16);

        #endregion
    }
}
