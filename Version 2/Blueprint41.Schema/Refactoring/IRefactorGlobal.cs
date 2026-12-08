using System;
using System.Collections.Generic;

using Blueprint41.Core;

namespace Blueprint41.Refactoring
{
    public interface IRefactorGlobal
    {
        /// <summary>
        /// Register a paired storage conversion in an upgrade script before defining properties of its model type.
        /// Built-in DateTime, decimal and Guid conversions remain automatic without registration.
        /// </summary>
        void RegisterStorageConversion(StorageConversion conversion);

        /// <summary>
        /// Remove a model-wide storage conversion so matching properties use their supported native storage representation.
        /// </summary>
        /// <param name="modelType">The CLR model type whose conversion is removed</param>
        void RemoveStorageConversion(Type modelType);

        /// <summary>
        /// Register the version 1 compatible built-in storage conversions for DateTime, decimal and Guid.
        /// </summary>
        void UseV1Conversions();

        /// <summary>
        /// (Re-)Create FunctionalId definitions in the database and set the initial seed to the max value found in the database.
        /// </summary>
        [Obsolete("Under normal conditions, you should not need to execute this method manually. It is executed automatically.", false)]
        void ApplyFunctionalIds();

        /// <summary>
        /// Apply any missing constraint or index to the database
        /// </summary>
        void ApplyConstraints();

        /// <summary>
        /// Apply any missing full-text-index to the database
        /// </summary>
        void ApplyFullTextSearchIndexes();

        /// <summary>
        /// Apply any missing full-text-index to the database
        /// (force apply when shouldRun = true)
        /// </summary>
        void ApplyFullTextSearchIndexes(bool shouldRun);

        /// <summary>
        /// Scans the data model if any full-text-indexes exist
        /// </summary>
        bool HasFullTextSearchIndexes();
    }
}
