using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Blueprint41.Core
{
    /// <summary>
    /// Ambient scope base class. It deliberately implements neither <see cref="IDisposable"/> nor <see cref="IAsyncDisposable"/>,
    /// derived classes expose exactly one of them so that a blocking scope cannot be disposed asynchronously and vice versa.
    /// </summary>
    public abstract class DisposableScope<T>
        where T : DisposableScope<T>
    {
        protected T Attach()
        {
            isDisposed = true;
            isInitialized = false;

            Initialize();
            isInitialized = true;

            if (current is null)
                current = new AsyncLocal<Stack<T>?>();

            if (current.Value is null)
                current.Value = new Stack<T>();

            current.Value.Push((T)this);

            isDisposed = false;

            return (T)this;
        }

        public static T? Current
        {
            get
            {
                if (current?.Value is null || current.Value.Count == 0)
                    return null;

                return current.Value.Peek();
            }
        }

        private static AsyncLocal<Stack<T>?> current = new AsyncLocal<Stack<T>?>();

        private bool isInitialized;
        private bool isDisposed;

        protected void DisposeScope()
        {
            try
            {
                if (isInitialized)
                    Cleanup();
            }
            finally
            {
                if (!isDisposed)
                {
                    if (current.Value is not null)
                    {
                        if (current.Value.Count > 0)
                            current.Value.Pop();

                        if (current.Value.Count == 0)
                            current.Value = null;
                    }

                    if (!IsDebug.Value)
                        GC.SuppressFinalize(this);

                    isDisposed = true;
                }
            }
        }
        protected async ValueTask DisposeScopeAsync()
        {
            try
            {
                if (isInitialized)
                    await CleanupAsync().ConfigureAwait(false);
            }
            finally
            {
                if (!isDisposed)
                {
                    if (current.Value is not null)
                    {
                        if (current.Value.Count > 0)
                            current.Value.Pop();

                        if (current.Value.Count == 0)
                            current.Value = null;
                    }

                    if (!IsDebug.Value)
                        GC.SuppressFinalize(this);

                    isDisposed = true;
                }
            }
        }

        protected abstract void Initialize();
        protected abstract void Cleanup();
        protected abstract Task CleanupAsync();

        /// <summary>
        /// Called by the finalizer when the scope was not disposed. Async scopes override this so the finalizer thread never blocks on database I/O.
        /// </summary>
        protected virtual void DisposeFromFinalizer() => DisposeScope();

        ~DisposableScope()
        {
            if (!isDisposed)
            {
                if (IsDebug.Value)
                    throw new InvalidOperationException($"The {GetType().Name} should be used with the using command: using ({GetType().Name}.Begin<TModel>()) {{ ... }}");
                else
                    DisposeFromFinalizer();
            }
        }
        private static readonly Lazy<bool> IsDebug = new Lazy<bool>(() => System.Diagnostics.Debugger.IsAttached, true);
    }
}
