using System;

namespace Blueprint41.Events
{
    public interface IEntityEvents
    {
        /// <summary>Raised synchronously when a blocking entity is instantiated.</summary>
        event EventHandler<EntityEventArgs> OnNewBlocking;
        /// <summary>Raised synchronously when an async-flavor entity is instantiated.</summary>
        event EventHandler<EntityEventArgs> OnNewAsync;
        /// <summary>Requires a handler for each registered generated flavor when any OnNew handler is registered. Defaults to true.</summary>
        bool RequireMatchingOnNewHandlers { get; set; }
        /// <summary>
        /// True when an OnNew event is registered.
        /// </summary>
        bool HasRegisteredOnNewHandlers { get; }
    }
}
