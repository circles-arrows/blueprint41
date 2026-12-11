using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Blueprint41.Core;
using Blueprint41.Persistence;
using Blueprint41.Blocking;

namespace Blueprint41.Refactoring.Schema
{
    public class SchemaInfo_MemgraphV1 : SchemaInfo_Neo4jV5
    {
        internal SchemaInfo_MemgraphV1(DatastoreModel model) : base(model) { }
        internal SchemaInfo_MemgraphV1(DatastoreModel model, bool initialize) : base(model, initialize) { }

        internal void RemoveAdoptedConversionSchema(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string operationKey, string scriptIdentity, string signature) =>
            InspectAdoptedConversionSchema(property, upgradeLock, operationKey, scriptIdentity, signature, preflightOnly: false);

        internal void PreflightAdoptedConversionSchema(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string? operationKey = null, string? scriptIdentity = null, string? signature = null, bool validateIntent = false) =>
            InspectAdoptedConversionSchema(property, upgradeLock, operationKey ?? string.Empty, scriptIdentity ?? string.Empty, signature ?? string.Empty, preflightOnly: true, validateIntent: validateIntent);

        private void InspectAdoptedConversionSchema(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string operationKey, string scriptIdentity, string signature, bool preflightOnly, bool validateIntent = false)
        {
            try
            {
                bool relationshipProperty = property.Parent is Relationship;
                if (!DatastoreModel.PersistenceProvider.IsMemgraph || (property.Parent is not Entity && !relationshipProperty) || property.SystemReturnType is null)
                    throw new NotSupportedException("Recoverable Memgraph schema drops require a node or relationship property.");
                if (relationshipProperty && (property.IsKey || property.IndexType == IndexType.Unique))
                    throw new NotSupportedException("Recoverable Memgraph relationship conversions support indexes only; relationship uniqueness and keys are unsupported.");
                if (!ReferenceEquals(property.Parent.Parent, DatastoreModel) || !ReferenceEquals(Blueprint41.Refactoring.UpgradeLock.CurrentFor(DatastoreModel), upgradeLock))
                    throw new InvalidOperationException("Recoverable schema drops require the owning model and active upgrade lock.");

                IEntity[] entities = property.Parent.GetSubclassesOrSelf().Where(entity => !entity.IsVirtual).ToArray();
                if (entities.Any(entity => entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name && ReferenceEquals(item, property)) != 1 ||
                    entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name) != 1))
                    throw new NotSupportedException("The converted property must be unambiguous on every affected label.");
                string[] labels = entities.Select(entity => entity.Neo4jName).OrderBy(label => label, StringComparer.Ordinal).ToArray();
                if (!IsBareConversionIdentifier(property.Name) || labels.Any(label => !IsBareConversionIdentifier(label)) || labels.Distinct(StringComparer.Ordinal).Count() != labels.Length)
                    throw new NotSupportedException("Ordinary reconciliation cannot safely recreate these schema identifiers.");
                var expected = new List<string>();
                var features = relationshipProperty
                    ? DatastoreModel.PersistenceProvider.RelationshipPropertyFeatures
                    : DatastoreModel.PersistenceProvider.NodePropertyFeatures;
                foreach (IEntity entity in entities)
                    foreach (var command in ComputeCommands(entity, property.IndexType, property.Nullable, property.IsKey, Array.Empty<ConstraintInfo>(), Array.Empty<IndexInfo>()))
                    {
                        string? kind = command.Item1 switch
                        {
                            ApplyConstraintAction.CreateIndex when features.Index => "I:",
                            ApplyConstraintAction.CreateUniqueConstraint when features.Unique => "U:",
                            ApplyConstraintAction.CreateExistsConstraint when features.Exists => "E:",
                            _ => null
                        };
                        if (kind is not null) expected.Add(kind + entity.Neo4jName);
                    }
                string[] expectedEntries = expected.OrderBy(value => value, StringComparer.Ordinal).ToArray();
                string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
                string modelPlan = relationshipProperty
                    ? "RELATIONSHIP:" + string.Join(",", labels.Select(Encode)) + ":" + Encode(property.Name)
                    : string.Join(",", labels.Select(Encode)) + ":" + Encode(property.Name);
                string format = relationshipProperty ? "memgraph-v2" : "memgraph-v1";
                string expectedPlan = string.Join(",", expectedEntries.Select(Encode));
                using (DriverSession session = DatastoreModel.PersistenceProvider.Driver.Session(config =>
                {
                    if (DatastoreModel.PersistenceProvider.Database is not null) config.WithDatabase(DatastoreModel.PersistenceProvider.Database);
                    config.WithDefaultAccessMode(AccessMode.Write);
                }))
                {
                    upgradeLock.Renew();
#pragma warning disable CS0618
                    var indexes = session.Run("SHOW INDEX INFO").ToList().Select(record => record.RawValues).ToArray();
                    var constraints = session.Run("SHOW CONSTRAINT INFO").ToList().Select(record => record.RawValues).ToArray();
#pragma warning restore CS0618
                    string[] constraintLabels = relationshipProperty ? Array.Empty<string>() : GetConversionConstraintLabels(session, labels, property.Name);
                    if (!relationshipProperty)
                        PreflightConversionSchema(Array.Empty<IReadOnlyDictionary<string, object>>(), constraints, constraintLabels, property.Name, expectedEntries);
                    string[] current = PreflightConversionSchema(indexes, relationshipProperty ? Array.Empty<IReadOnlyDictionary<string, object>>() : constraints,
                        labels, property.Name, expectedEntries, relationshipProperty);
                    if (preflightOnly)
                    {
                        if (validateIntent)
                            ValidateConversionSchemaReplay(upgradeLock.GetConversionSchemaIntent(operationKey, scriptIdentity, signature), modelPlan, expectedPlan, current);
                        return;
                    }
                    string payload = format + "\n" + modelPlan + "\n" + expectedPlan + "\n" + string.Join(",", current.Select(Encode));
                    string saved = upgradeLock.GetOrStartConversionSchemaIntent(operationKey, scriptIdentity, signature, "v1:" + Encode(payload));
                    ValidateConversionSchemaReplay(saved, modelPlan, expectedPlan, current);
                    foreach (string entry in current)
                    {
                        upgradeLock.Renew();
                        string label = entry.Substring(2);
                        string query = entry[0] switch
                        {
                            'I' when relationshipProperty => $"DROP EDGE INDEX ON :{label}({property.Name})",
                            'I' => $"DROP INDEX ON :{label}({property.Name})",
                            'U' when !relationshipProperty => $"DROP CONSTRAINT ON (node:{label}) ASSERT node.{property.Name} IS UNIQUE",
                            'E' when !relationshipProperty => $"DROP CONSTRAINT ON (node:{label}) ASSERT EXISTS (node.{property.Name})",
                            _ => throw new InvalidOperationException("Unknown schema intent entry.")
                        };
                        session.Run(query).Consume();
                    }
                }
            }
            finally { DatastoreModel.InvalidateSchemaInfo(); }
        }

        private static void ValidateConversionSchemaReplay(string saved, string modelPlan, string expectedPlan, string[] current)
        {
            string[] parts = Encoding.UTF8.GetString(Convert.FromBase64String(saved.Substring(3))).Split('\n');
            string expectedFormat = modelPlan.StartsWith("RELATIONSHIP:", StringComparison.Ordinal) ? "memgraph-v2" : "memgraph-v1";
            if (parts.Length != 4 || parts[0] != expectedFormat || parts[1] != modelPlan || parts[2] != expectedPlan)
                throw new InvalidOperationException("Persisted conversion schema intent does not match the current model.");
            string[] expected = expectedPlan.Length == 0 ? Array.Empty<string>() : expectedPlan.Split(',')
                .Select(item => Encoding.UTF8.GetString(Convert.FromBase64String(item))).ToArray();
            string[] authorized = parts[3].Length == 0 ? Array.Empty<string>() : parts[3].Split(',')
                .Select(item => Encoding.UTF8.GetString(Convert.FromBase64String(item))).ToArray();
            if (authorized.Distinct(StringComparer.Ordinal).Count() != authorized.Length ||
                authorized.Any(item => !expected.Contains(item, StringComparer.Ordinal)) ||
                current.Any(item => !authorized.Contains(item, StringComparer.Ordinal)))
                throw new InvalidOperationException("Conversion schema differs from the preflighted drop intent.");
        }

        private static string[] PreflightConversionSchema(IEnumerable<IReadOnlyDictionary<string, object>> indexes, IEnumerable<IReadOnlyDictionary<string, object>> constraints, string[] labels, string property, string[] expected, bool relationshipProperty = false)
        {
            var entries = new List<string>();
            void Inspect(IReadOnlyDictionary<string, object> row, bool isIndex)
            {
                if (!row.TryGetValue("label", out object? labelValue))
                    throw new NotSupportedException("Schema metadata has no label field.");
                if (labelValue is not null && labelValue is not string)
                    throw new NotSupportedException("Schema metadata has an unrecognized label.");
                string? label = labelValue as string;
                string typeField = isIndex ? "index type" : "constraint type";
                string propertyField = isIndex ? "property" : "properties";
                if (!row.TryGetValue(typeField, out object? typeValue) || typeValue is not string type || !row.TryGetValue(propertyField, out object? value))
                    throw new NotSupportedException("Schema metadata is missing its type or properties.");
                if (relationshipProperty)
                {
                    if (!isIndex)
                        return;
                    if (string.Equals(type, "edge-type", StringComparison.OrdinalIgnoreCase))
                        return;
                    bool edgePropertyIndex = string.Equals(type, "edge-type+property", StringComparison.OrdinalIgnoreCase);
                    bool globalEdgeIndex = string.Equals(type, "global edge property", StringComparison.OrdinalIgnoreCase);
                    if (!edgePropertyIndex && !globalEdgeIndex)
                    {
                        if (type.IndexOf("edge", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            (label is null || labels.Contains(label, StringComparer.Ordinal)))
                        {
                            if (value is null)
                                throw new NotSupportedException("Unsupported edge index metadata does not identify its properties.");
                            string[] unsupportedFields;
                            if (value is string unsupportedText) unsupportedFields = new[] { unsupportedText };
                            else if (value is IEnumerable<object> unsupportedValues && unsupportedValues.All(item => item is string)) unsupportedFields = unsupportedValues.Cast<string>().ToArray();
                            else throw new NotSupportedException("Unsupported edge index metadata has unrecognized properties.");
                            if (unsupportedFields.Contains(property, StringComparer.Ordinal))
                                throw new NotSupportedException("An unsupported edge index uses the converted relationship property.");
                        }
                        return;
                    }
                    string[] edgeFields;
                    if (value is string edgeText) edgeFields = new[] { edgeText };
                    else if (value is IEnumerable<object> edgeValues && edgeValues.All(item => item is string)) edgeFields = edgeValues.Cast<string>().ToArray();
                    else throw new NotSupportedException("Edge index metadata has unrecognized properties.");
                    if (!edgeFields.Contains(property, StringComparer.Ordinal)) return;
                    if (globalEdgeIndex || label is null || edgeFields.Length != 1)
                        throw new NotSupportedException("Global or composite edge schema on the converted property cannot be reconstructed.");
                    if (!labels.Contains(label, StringComparer.Ordinal)) return;
                    if (row.Any(item => item.Value is not null && item.Key != "label" && item.Key != typeField && item.Key != propertyField && item.Key != "count"))
                        throw new NotSupportedException("Edge index metadata contains unsupported options or fields.");
                    string edgeEntry = "I:" + label;
                    if (!edgePropertyIndex || !expected.Contains(edgeEntry, StringComparer.Ordinal) || entries.Contains(edgeEntry, StringComparer.Ordinal))
                        throw new NotSupportedException("Edge schema on the converted property is unsupported or conflicts with the model.");
                    entries.Add(edgeEntry);
                    return;
                }
                bool global = isIndex && type.IndexOf("global", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!global && label is not null && !labels.Contains(label, StringComparer.Ordinal)) return;
                if (isIndex && type == "label" && label is not null && value is null) return;
                string[] fields;
                if (value is string text) fields = new[] { text };
                else if (value is IEnumerable<object> values && values.All(item => item is string)) fields = values.Cast<string>().ToArray();
                else throw new NotSupportedException("Schema metadata has unrecognized properties.");
                if (fields.Length == 0 || fields.Any(field => !IsBareConversionIdentifier(field)))
                    throw new NotSupportedException("Schema metadata has ambiguous properties.");
                if (!fields.Contains(property, StringComparer.Ordinal)) return;
                if (label is null || fields.Length != 1)
                    throw new NotSupportedException("Global or composite schema on the converted property cannot be reconstructed.");
                if (row.Any(item => item.Value is not null && item.Key != "label" && item.Key != typeField && item.Key != propertyField &&
                    !(isIndex && item.Key == "count") && !(!isIndex && (type == "unique" || type == "exists") && item.Key == "data_type" && item.Value is string metadataType && metadataType.Length == 0)))
                    throw new NotSupportedException("Schema metadata contains unsupported options or fields.");
                string? prefix = isIndex ? (type == "label+property" ? "I:" : null) : type == "unique" ? "U:" : type == "exists" ? "E:" : null;
                string entry = prefix + label;
                if (prefix is null || !expected.Contains(entry, StringComparer.Ordinal) || entries.Contains(entry, StringComparer.Ordinal))
                    throw new NotSupportedException("Schema on the converted property is unsupported or conflicts with the model.");
                entries.Add(entry);
            }
            foreach (var row in indexes) Inspect(row, true);
            foreach (var row in constraints) Inspect(row, false);
            return entries.OrderBy(item => item, StringComparer.Ordinal).ToArray();
        }

        private static bool IsBareConversionIdentifier(string value) => !string.IsNullOrEmpty(value) &&
            ((value[0] >= 'A' && value[0] <= 'Z') || (value[0] >= 'a' && value[0] <= 'z') || value[0] == '_') &&
            value.All(character => (character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z') || (character >= '0' && character <= '9') || character == '_');

        protected override void Initialize()
        {
            using (DatastoreModel.PersistenceProvider.NewSession(ReadWriteMode.ReadWrite))
            {
                Indexes = LoadData("SHOW INDEX INFO", record => NewIndexInfo(record, DatastoreModel.PersistenceProvider)).Where(item => item.Entity is not null && item.Field is not null).ToArray();
                Constraints = LoadData("SHOW CONSTRAINT INFO", record => NewConstraintInfo(record, DatastoreModel.PersistenceProvider)).Where(item => item.Entity is not null && item.Field is not null).ToArray();
                Labels = LoadData("SHOW NODE_LABELS INFO", record => record["node labels"].As<string>());
                RelationshipTypes = LoadData("SHOW EDGE_TYPES INFO", record => record["edge types"].As<string>());
            }
            FunctionalIds = new List<FunctionalIdInfo>(0);
        }
        protected override long FindMaxId(FunctionalId functionalId) => throw new NotSupportedException("FunctionalIds are not supported on Memgraph.");

        protected override ConstraintInfo NewConstraintInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider neo4JPersistenceProvider) => new ConstraintInfo_MemgraphV1(rawRecord, neo4JPersistenceProvider);
        protected override IndexInfo NewIndexInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider) => new IndexInfo_MemgraphV1(rawRecord, persistenceProvider);
        internal override ApplyConstraintProperty NewApplyConstraintProperty(ApplyConstraintEntity parent, Property property, List<(ApplyConstraintAction, string?)> commands) => new ApplyConstraintProperty_MemgraphV1(parent, property, commands);
        internal override ApplyConstraintProperty NewApplyConstraintProperty(ApplyConstraintEntity parent, string property, List<(ApplyConstraintAction, string?)> commands) => new ApplyConstraintProperty_MemgraphV1(parent, property, commands);

        internal override IReadOnlyList<ApplyFunctionalId> GetFunctionalIdDifferences()
        {
            return new List<Schema.ApplyFunctionalId>();
        }
        internal override void UpdateFunctionalIds()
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
            }
        }
        //internal override void RemoveIndexesAndContraints(Property property)
        //{
        //    if (!property.Nullable || property.IndexType != IndexType.None)
        //    {
        //        property.Nullable = true;
        //        property.IndexType = IndexType.None;

        //        foreach (var entity in property.Parent.GetSubclassesOrSelf())
        //        {
        //            ApplyConstraintEntity applyConstraint = NewApplyConstraintEntity(entity);
        //            foreach (var action in applyConstraint.Actions.Where(c => c.Property == property.Name))
        //            {
        //                foreach (string query in action.ToCypher())
        //                {
        //                    Parser.Execute(query, null, !PersistenceProvider.IsMemgraph);
        //                }
        //            }
        //        }
        //    }
        //}
        internal override List<(ApplyConstraintAction, string?)> ComputeCommands(
            IEntity entity,
            IndexType indexType,
            bool nullable,
            bool isKey,
            IEnumerable<ConstraintInfo> constraints,
            IEnumerable<IndexInfo> indexes)
        {
            var commands = new List<(ApplyConstraintAction, string?)>();
            var constraintsAndIndex = GetRelevantConstraintsAndIndex(entity, constraints, indexes);

            indexType = AdjustIndexTypeBasedOnContext(entity, indexType, isKey);
            ManageIndexConstraints(commands, indexType, constraintsAndIndex.Unique, constraintsAndIndex.Index);
            HandleMandatoryConstraints(commands, (!isKey && nullable), constraintsAndIndex.Mandatory);

            return commands;
        }

        private IndexType AdjustIndexTypeBasedOnContext(IEntity entity, IndexType indexType, bool isKey)
        {
            if (entity.IsAbstract && indexType == IndexType.Unique)
                return IndexType.Indexed;

            return isKey ? IndexType.Unique : indexType;
        }

        private void ManageIndexConstraints(
            List<(ApplyConstraintAction, string?)> commands,
            IndexType indexType,
            ConstraintInfo? uniqueConstraint,
            IndexInfo? indexInfo)
        {
            switch (indexType)
            {
                case IndexType.None:
                    DeleteUniqueConstraintIfPresent(commands, uniqueConstraint);
                    DeleteIndexIfNoOwningConstraint(commands, indexInfo);
                    break;
                case IndexType.Indexed:
                    TransitionToIndexed(commands, uniqueConstraint, indexInfo);
                    break;
                case IndexType.Unique:
                    TransitionToUnique(commands, uniqueConstraint, indexInfo);
                    break;
            }
        }

        private void DeleteUniqueConstraintIfPresent(List<(ApplyConstraintAction, string?)> commands, ConstraintInfo? constraint)
        {
            if (constraint != null)
                commands.Add((ApplyConstraintAction.DeleteUniqueConstraint, constraint.Name));
        }

        private void DeleteIndexIfNoOwningConstraint(List<(ApplyConstraintAction, string?)> commands, IndexInfo? indexInfo)
        {
            if (indexInfo != null && indexInfo.OwningConstraint == null)
                commands.Add((ApplyConstraintAction.DeleteIndex, indexInfo.Name));
        }

        private void TransitionToIndexed(List<(ApplyConstraintAction, string?)> commands, ConstraintInfo? uniqueConstraint, IndexInfo? indexInfo)
        {
            DeleteUniqueConstraintIfPresent(commands, uniqueConstraint);
            if (uniqueConstraint != null || indexInfo == null)
                commands.Add((ApplyConstraintAction.CreateIndex, null));
        }

        private void TransitionToUnique(List<(ApplyConstraintAction, string?)> commands, ConstraintInfo? uniqueConstraint, IndexInfo? indexInfo)
        {
            if (uniqueConstraint == null)
            {
                DeleteIndexIfNoOwningConstraint(commands, indexInfo);
                commands.Add((ApplyConstraintAction.CreateUniqueConstraint, null));
                commands.Add((ApplyConstraintAction.CreateIndex, null));
            }
        }

        private void HandleMandatoryConstraints(List<(ApplyConstraintAction, string?)> commands, bool nullable, ConstraintInfo? mandatoryConstraint)
        {
            if (nullable && mandatoryConstraint != null)
                commands.Add((ApplyConstraintAction.DeleteExistsConstraint, mandatoryConstraint.Name));
            else if (!nullable && mandatoryConstraint == null)
                commands.Add((ApplyConstraintAction.CreateExistsConstraint, null));
        }

        private (ConstraintInfo? Unique, ConstraintInfo? Mandatory, ConstraintInfo? Key, IndexInfo? Index) GetRelevantConstraintsAndIndex(
            IEntity entity,
            IEnumerable<ConstraintInfo> constraints,
            IEnumerable<IndexInfo> indexes)
        {
            if (entity.IsVirtual)
                return (null, null, null, null);

            return (
                constraints.FirstOrDefault(c => c.IsUnique),
                constraints.FirstOrDefault(c => c.IsMandatory),
                constraints.FirstOrDefault(c => c.IsKey),
                indexes.FirstOrDefault(i => i.IsIndexed)
            );
        }
    }
}