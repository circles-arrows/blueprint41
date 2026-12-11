using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Blueprint41.Persistence;
using driver = Blueprint41.Persistence;
using Blueprint41.Blocking;

namespace Blueprint41.Refactoring.Schema
{
    public class SchemaInfo
    {
        internal SchemaInfo(DatastoreModel model) : this(model, true)
        {
        }

        internal SchemaInfo(DatastoreModel model, bool initialize)
        {
            DatastoreModel = model;
            if (initialize)
                Initialize();
        }

        protected virtual void Initialize()
        {
            using (DatastoreModel.PersistenceProvider.NewTransaction(ReadWriteMode.ReadWrite))
            {
                bool hasPlugin = DatastoreModel.PersistenceProvider.Translator.HasBlueprint41Plugin.Value;

                FunctionalIds     = hasPlugin ? LoadData("CALL blueprint41.functionalid.list()", record => NewFunctionalIdInfo(record)) : new List<FunctionalIdInfo>(0);
                Constraints       = LoadData("CALL db.constraints()", record => NewConstraintInfo(record, DatastoreModel.PersistenceProvider));
                Indexes           = LoadData("CALL db.indexes()", record => NewIndexInfo(record, DatastoreModel.PersistenceProvider));
                Labels            = LoadSimpleData("CALL db.labels()", "label");
                RelationshipTypes = LoadSimpleData("CALL db.relationshipTypes()", "relationshipType");
            }
        }
        protected IReadOnlyList<string> LoadSimpleData(string procedure, string resultname)
        {
            return LoadData<string>(procedure, record => record[resultname]?.As<string>()!);
        }
        protected IReadOnlyList<T> LoadData<T>(string procedure, Func<IReadOnlyDictionary<string, object>, T> processor)
        {
            IStatementRunner runner = SessionBase.Current as IStatementRunner ?? TransactionBase.Current as IStatementRunner ?? throw new InvalidOperationException("Either a Session or an Transaction should be started.");

            bool retry;
            IReadOnlyList<T>? data = null;
            do
            {
                try
                {
                    retry = false;
                    driver.ResultCursor result = runner.Run(procedure);
                    var records = result.ToList();
#pragma warning disable CS0618 // Type or member is obsolete
                    data = records.Select(item => processor.Invoke(item.RawValues)).ToArray();
#pragma warning restore CS0618 // Type or member is obsolete
                }
                catch (Exception clientException)
                {
                    if (!clientException.Message.Contains("is still populating"))
                        throw;

                    retry = true;
                    Thread.Sleep(500);
                }
            } while (retry);

            return data ?? throw new NotSupportedException("Could not load the data.");
        }

        public IReadOnlyList<FunctionalIdInfo> FunctionalIds { get; protected set; } = null!;
        public IReadOnlyList<ConstraintInfo>   Constraints   { get; protected set; } = null!;
        public IReadOnlyList<IndexInfo>        Indexes       { get; protected set; } = null!;

        public IReadOnlyList<string> Labels            { get; protected set; } = null!;
        public IReadOnlyList<string> RelationshipTypes { get; protected set; } = null!;
        protected readonly DatastoreModel DatastoreModel;

        protected static string[] GetConversionConstraintLabels(DriverSession session, string[] modelLabels, string propertyName)
        {
            string property = propertyName.Replace("`", "``");
            string cypher = $"MATCH (node) WHERE any(label IN labels(node) WHERE label IN $labels) AND node.`{property}` IS NOT NULL UNWIND labels(node) AS label RETURN DISTINCT label";
            return session.Run(cypher, new Dictionary<string, object?> { ["labels"] = modelLabels }).ToList()
                .Select(record => record["label"].As<string>()).Union(modelLabels, StringComparer.Ordinal).ToArray();
        }

        public IReadOnlyList<ApplyConstraintEntity> GetConstraintDifferences()
        {
            return DatastoreModel.Entities.Where(entity => !entity.IsVirtual).Select(GetConstraintDifferences).Union(DatastoreModel.Relations.Select(GetConstraintDifferences)).ToArray();
        }
        public ApplyConstraintEntity GetConstraintDifferences(IEntity entity)
        {
            return NewApplyConstraintEntity(entity);
        }

        protected virtual long FindMaxId(FunctionalId functionalId)
        {
            bool first = true;
            string templateNumeric = "MATCH (node:{0}) WHERE toInt(node.{1}) IS NOT NULL WITH toInt(node.{1}) AS decoded RETURN case Max(decoded) WHEN NULL THEN 0 ELSE Max(decoded) END as MaxId";
            string templateHash = "MATCH (node:{0}) where node.{1} STARTS WITH '{2}' AND Length(node.{1}) >= {3} CALL blueprint41.hashing.decode(replace(node.{1}, '{2}', '')) YIELD value as decoded RETURN case Max(decoded) WHEN NULL THEN 0 ELSE Max(decoded) END as MaxId";
            string actualFidValue = "CALL blueprint41.functionalid.current('{0}') YIELD Sequence as sequence RETURN sequence";
            StringBuilder queryBuilder = new StringBuilder();
            foreach (var entity in DatastoreModel.Entities.Where(entity => entity.FunctionalId?.Label == functionalId.Label))
            {
                if (entity.Key is null)
                    continue;

                if (first)
                    first = false;
                else
                    queryBuilder.AppendLine("UNION ALL");

                if (functionalId.Format == IdFormat.Hash)
                    queryBuilder.AppendFormat(templateHash, entity.Label.Name, entity.Key.Name, functionalId.Prefix, functionalId.Prefix.Length + 6);
                else
                    queryBuilder.AppendFormat(templateNumeric, entity.Label.Name, entity.Key.Name);
                queryBuilder.AppendLine();
            }

            if (queryBuilder.Length != 0)
            {
                var ids = LoadData(queryBuilder.ToString(), record => record["MaxId"].As<long>());
                return ids.Count == 0 ? 0 : ids.Max() + 1;
            }
            else
            {
                return LoadData(string.Format(actualFidValue, functionalId.Label), record => record["sequence"].As<int?>()).FirstOrDefault() ?? 0;
            }
        }

        internal virtual IReadOnlyList<ApplyFunctionalId> GetFunctionalIdDifferences()
        {
            List<ApplyFunctionalId> actions = new List<Schema.ApplyFunctionalId>();
            foreach (var inMemory in DatastoreModel.FunctionalIds)
            {
                long maxNumber = FindMaxId(inMemory);
                long startFrom = maxNumber > inMemory.StartFrom ? maxNumber : inMemory.StartFrom;
                var inDb = FunctionalIds.FirstOrDefault(item => inMemory.Label == item.Label);
                if (inDb is null)
                {
                    actions.Add(NewApplyFunctionalId(inMemory.Label, inMemory.Prefix, startFrom, ApplyFunctionalIdAction.CreateFunctionalId));
                    continue;
                }

                if (inDb.Prefix != inMemory.Prefix || inDb.SequenceNumber < startFrom)
                {
                    startFrom = startFrom > inDb.SequenceNumber ? startFrom : inDb.SequenceNumber;
                    actions.Add(
                        NewApplyFunctionalId(
                            inDb.Label, 
                            inMemory.Prefix,
                            startFrom, 
                            ApplyFunctionalIdAction.UpdateFunctionalId));
                }
            }

            foreach (var inDb in FunctionalIds)
            {
                var inMemory = DatastoreModel.FunctionalIds.FirstOrDefault(item => inDb.Label == item.Label);
                if(inMemory is null)
                    actions.Add(new Schema.ApplyFunctionalId(this, inDb.Label, inDb.Prefix, inDb.SequenceNumber, ApplyFunctionalIdAction.DeleteFunctionalId));
            }

            return actions;
        }
        internal virtual void UpdateFunctionalIds()
        {
            using (DatastoreModel.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
            {
                foreach (var diff in GetFunctionalIdDifferences())
                {
                    DatastoreModel.Parser.Log(diff.ToString());
                    foreach (var query in diff.ToCypher())
                    {
                        Session.Run(query).Consume();
                    }
                }
                //Transaction.Commit();
            }
        }
        internal virtual void UpdateConstraints()
        {
            try
            {
                using (DatastoreModel.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
                {
                    foreach (var diff in GetConstraintDifferences())
                    {
                        foreach (var action in diff.Actions)
                        {
                            foreach (var cql in action.ToCypher())
                            {
                                DatastoreModel.Parser.Log(cql);
                                Session.Run(cql).Consume();
                            }
                        }
                    }
                }
            }
            finally
            {
                DatastoreModel.InvalidateSchemaInfo();
            }
        }

        internal virtual void RemoveIndexesAndContraints(Property property)
        {
            if (!property.Nullable || property.IndexType != IndexType.None)
            {
                property.Nullable = true;
                property.IndexType = IndexType.None;

                try
                {
                    foreach (var entity in property.Parent.GetSubclassesOrSelf())
                    {
                        ApplyConstraintEntity applyConstraint = NewApplyConstraintEntity(entity);
                        foreach (var action in applyConstraint.Actions.Where(c => c.Property == property.Name))
                        {
                            foreach (string query in action.ToCypher())
                            {
                                DatastoreModel.Parser.Execute(query, null, !DatastoreModel.PersistenceProvider.IsMemgraph, separateSchemaOperation: true);
                            }
                        }
                    }
                }
                finally
                {
                    DatastoreModel.InvalidateSchemaInfo();
                }
            }
        }

        internal virtual void RemoveConversionConstraints(Property property)
        {
            throw new NotSupportedException($"Batched constraint removal for '{property.Parent.Name}.{property.Name}' is disabled: externally managed or composite schema cannot yet be safely restored after interruption.");
        }

        protected virtual FunctionalIdInfo NewFunctionalIdInfo(IReadOnlyDictionary<string, object> rawRecord)                                               => new FunctionalIdInfo(rawRecord);
        protected virtual ConstraintInfo   NewConstraintInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider)   => new ConstraintInfo(rawRecord, persistenceProvider);
        protected virtual IndexInfo        NewIndexInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider)        => new IndexInfo(rawRecord, persistenceProvider);

        internal virtual ApplyConstraintEntity    NewApplyConstraintEntity(IEntity entity)                                                                              => new ApplyConstraintEntity(this, entity);
        internal virtual ApplyFunctionalId        NewApplyFunctionalId(string label, string prefix, long startFrom, ApplyFunctionalIdAction action)                     => new ApplyFunctionalId(this, label, prefix, startFrom, action);
        internal virtual ApplyConstraintProperty  NewApplyConstraintProperty(ApplyConstraintEntity parent, Property property, List<(ApplyConstraintAction, string?)> commands) => new ApplyConstraintProperty(parent, property, commands);
        internal virtual ApplyConstraintProperty  NewApplyConstraintProperty(ApplyConstraintEntity parent, string property, List<(ApplyConstraintAction, string?)> commands)   => new ApplyConstraintProperty(parent, property, commands);

        internal virtual List<(ApplyConstraintAction, string?)> ComputeCommands(IEntity entity, IndexType indexType, bool nullable, bool isKey, IEnumerable<ConstraintInfo> constraints, IEnumerable<IndexInfo> indexes)
        {
            //bool isFailedUnique = entity.IsVirtual ? false : constraints.Any(item => item.State != "ONLINE" && item.IsUnique);
            bool isFailedIndex = entity.IsVirtual ? false : indexes.Any(item => item.State != "ONLINE" && item.IsIndexed);

            bool isUnique = entity.IsVirtual ? false : constraints.Any(item => item.IsUnique);
            bool isIndexed = entity.IsVirtual ? false : (!isFailedIndex && indexes.Any(item => item.IsIndexed));
            bool isMandatory = entity.IsVirtual ? false : constraints.Any(item => item.IsMandatory);

            string? uniqueConstraintName = constraints.FirstOrDefault(item => item.IsUnique)?.Name;
            string? existsConstraintName = constraints.FirstOrDefault(item => item.IsMandatory)?.Name;
            string? indexName = indexes.FirstOrDefault(item => item.IsIndexed)?.Name;

            List<(ApplyConstraintAction, string?)> commands = new List<(ApplyConstraintAction, string?)>();

            if (entity.IsAbstract && indexType == IndexType.Unique)
                indexType = IndexType.Indexed;

            // This MUST go before the switch!!!!
            if (isFailedIndex)
                commands.Add((ApplyConstraintAction.DeleteIndex, indexName));

            switch (indexType)
            {
                case IndexType.None:
                    if (isUnique)
                    {
                        // Database has an unique index, but we want no index at all
                        commands.Add((ApplyConstraintAction.DeleteUniqueConstraint, uniqueConstraintName));
                    }
                    else if (isIndexed)
                    {
                        // Database has an index, but we want no index at all
                        commands.Add((ApplyConstraintAction.DeleteIndex, indexName));
                    }
                    break;
                case IndexType.Indexed:
                    if (isUnique)
                    {
                        // Database has an unique index, but we want a normal index instead
                        commands.Add((ApplyConstraintAction.DeleteUniqueConstraint, uniqueConstraintName));
                        commands.Add((ApplyConstraintAction.CreateIndex, null));
                    }
                    else if (!isIndexed)
                    {
                        // Database has no index, but we want a normal index instead
                        commands.Add((ApplyConstraintAction.CreateIndex, null));
                    }
                    break;
                case IndexType.Unique:
                    if (!isUnique)
                    {
                        if (isIndexed)
                        {
                            // Database has a normal index, but we want a unique index instead
                            commands.Add((ApplyConstraintAction.DeleteIndex, indexName));
                            commands.Add((ApplyConstraintAction.CreateUniqueConstraint, null));
                        }
                        else
                        {
                            // Database has no index, but we want a unique index instead
                            commands.Add((ApplyConstraintAction.CreateUniqueConstraint, null));
                        }
                    }
                    break;
            }

            if (isMandatory && nullable)
            {
                // Database has a exists constraint, but we want a nullable field instead
                commands.Add((ApplyConstraintAction.DeleteExistsConstraint, existsConstraintName));
            }
            else if (!isMandatory && !nullable)
            {
                // Database has has no exists constraint, but we want a non-nullable field instead
                commands.Add((ApplyConstraintAction.CreateExistsConstraint, null));
            }

            return commands;
        }
    }
}