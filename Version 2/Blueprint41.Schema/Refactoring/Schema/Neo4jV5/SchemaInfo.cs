using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Refactoring.Schema
{
    public class SchemaInfo_Neo4jV5 : SchemaInfo_Neo4jV4
    {
        internal SchemaInfo_Neo4jV5(DatastoreModel model) : base(model)
        {
        }

        internal SchemaInfo_Neo4jV5(DatastoreModel model, bool initialize) : base(model, initialize)
        {
        }

        protected override void Initialize()
        {
            // TODO: Fix case where constraint is for a property on a relationship
            //       https://neo4j.com/docs/cypher-manual/current/constraints/
            using (DatastoreModel.PersistenceProvider.NewTransaction(ReadWriteMode.ReadWrite))
            {
                bool hasPlugin = DatastoreModel.PersistenceProvider.Translator.HasBlueprint41FunctionalidFnNext.Value;
                FunctionalIds     = hasPlugin ? LoadData("CALL blueprint41.functionalid.list()", record => NewFunctionalIdInfo(record)) : new List<FunctionalIdInfo>(0);
                Constraints       = LoadData("show constraints", record => NewConstraintInfo(record, DatastoreModel.PersistenceProvider)).Where(item => item.Entity is not null && item.Field is not null).ToArray();
                Indexes           = LoadData("show indexes", record => NewIndexInfo(record, DatastoreModel.PersistenceProvider)).Where(item => item.Entity is not null && item.Field is not null).ToArray();
                Labels            = LoadSimpleData("CALL db.labels()", "label");
                RelationshipTypes = LoadSimpleData("CALL db.relationshipTypes()", "relationshipType");
            }
        }

        internal void RemoveAdoptedConversionIndexes(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string operationKey, string scriptIdentity, string signature) =>
            InspectAdoptedConversionIndexes(property, upgradeLock, operationKey, scriptIdentity, signature, preflightOnly: false);

        internal void PreflightAdoptedConversionIndexes(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string? operationKey = null, string? scriptIdentity = null, string? signature = null, bool validateIntent = false) =>
            InspectAdoptedConversionIndexes(property, upgradeLock, operationKey ?? string.Empty, scriptIdentity ?? string.Empty, signature ?? string.Empty, preflightOnly: true, validateIntent: validateIntent);

        private void InspectAdoptedConversionIndexes(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string operationKey, string scriptIdentity, string signature, bool preflightOnly, bool validateIntent = false)
        {
            bool nodeProperty = property.Parent is Entity;
            bool relationshipProperty = property.Parent is Relationship;
            if (!DatastoreModel.PersistenceProvider.IsNeo4j || DatastoreModel.PersistenceProvider.Major < 5 || (!nodeProperty && !relationshipProperty) || property.SystemReturnType is null)
                throw new NotSupportedException("Recoverable Neo4j schema drops support only Neo4j 5+ node or relationship properties.");
            if (!ReferenceEquals(property.Parent.Parent, DatastoreModel) || !ReferenceEquals(Blueprint41.Refactoring.UpgradeLock.CurrentFor(DatastoreModel), upgradeLock))
                throw new InvalidOperationException("Recoverable schema drops require the owning model and active upgrade lock.");
            var features = nodeProperty ? DatastoreModel.PersistenceProvider.NodePropertyFeatures : DatastoreModel.PersistenceProvider.RelationshipPropertyFeatures;
            // Reconciliation otherwise attempts both a key and an existence constraint.
            if (property.IsKey && !property.Nullable && features.Key && features.Exists)
                throw new NotSupportedException("Non-nullable keys cannot safely be reconstructed by current reconciliation.");
            IEntity[] entities = property.Parent.GetSubclassesOrSelf().Where(entity => !entity.IsVirtual).ToArray();
            if (entities.Any(entity => entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name && ReferenceEquals(item, property)) != 1 ||
                entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name) != 1))
                throw new NotSupportedException("The converted property must be unambiguous on every affected label.");
            string[] labels = entities.Select(entity => entity.Neo4jName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            string[] suffixes = { "RangeIndex", "UniqueConstraint", "ExistsConstraint", "KeyConstraint" };
            if (labels.Distinct(StringComparer.Ordinal).Count() != labels.Length || !IsBareSchemaIdentifier(property.Name) ||
                labels.Any(label => !IsBareSchemaIdentifier(label) || suffixes.Any(suffix => !IsBareSchemaIdentifier(label + "_" + property.Name + "_" + suffix))))
                throw new NotSupportedException("The model's schema identifiers cannot be safely recreated by ordinary reconciliation.");
            var expected = new List<string>();
            foreach (IEntity entity in entities)
                foreach (var command in ComputeCommands(entity, property.IndexType, property.Nullable, property.IsKey, Array.Empty<ConstraintInfo>(), Array.Empty<IndexInfo>()))
                {
                    string? suffix = command.Item1 switch
                    {
                        ApplyConstraintAction.CreateIndex when features.Index => "I:RangeIndex",
                        ApplyConstraintAction.CreateUniqueConstraint when features.Unique => "C:UniqueConstraint",
                        ApplyConstraintAction.CreateExistsConstraint when features.Exists => "C:ExistsConstraint",
                        ApplyConstraintAction.CreateKeyConstraint when features.Key => "C:KeyConstraint",
                        _ => null
                    };
                    if (suffix is not null)
                        expected.Add(suffix.Substring(0, 2) + entity.Neo4jName + "_" + property.Name + "_" + suffix.Substring(2));
                }
            string[] expectedEntries = expected.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string entityType = nodeProperty ? "NODE" : "RELATIONSHIP";
            string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
            string modelPlan = nodeProperty
                ? string.Join(",", labels.Select(Encode)) + ":" + Encode(property.Name)
                : entityType + ":" + string.Join(",", labels.Select(Encode)) + ":" + Encode(property.Name);
            string expectedPlan = string.Join(",", expectedEntries.Select(Encode));
            bool legacyIndexPlan = nodeProperty && property.IndexType == IndexType.Indexed && property.Nullable && !property.IsKey && features.Index;
            try
            {
                using (DriverSession session = DatastoreModel.PersistenceProvider.Driver.Session(config =>
                {
                    if (DatastoreModel.PersistenceProvider.Database is not null)
                        config.WithDatabase(DatastoreModel.PersistenceProvider.Database);
                    config.WithDefaultAccessMode(AccessMode.Write);
                }))
                {
                    upgradeLock.Renew();
                    string[] constraintLabels = nodeProperty
                        ? GetConversionConstraintLabels(session, labels, property.Name)
                        : GetConversionConstraintRelationshipTypes(session, labels, property.Name);
                    string[] current = ReadAdoptedConversionSchema(session, entityType, labels, constraintLabels, property.Name, expectedEntries);
                    if (preflightOnly)
                    {
                        if (validateIntent)
                            ValidateConversionSchemaReplay(upgradeLock.GetConversionSchemaIntent(operationKey, scriptIdentity, signature), modelPlan, expectedPlan, expectedEntries, current, legacyIndexPlan);
                        return;
                    }
                    string payload = legacyIndexPlan
                        ? "indexes-v1\n" + modelPlan + "\n" + string.Join(",", current.Select(entry => Encode(entry.Substring(2))))
                        : (nodeProperty ? "schema-v2\n" : "schema-v3\n") + modelPlan + "\n" + expectedPlan + "\n" + string.Join(",", current.Select(Encode));
                    string saved = upgradeLock.GetOrStartConversionSchemaIntent(operationKey, scriptIdentity, signature, "v1:" + Encode(payload));
                    ValidateConversionSchemaReplay(saved, modelPlan, expectedPlan, expectedEntries, current, legacyIndexPlan);
                    foreach (string entry in current)
                    {
                        upgradeLock.Renew();
                        string kind = entry.StartsWith("C:", StringComparison.Ordinal) ? "CONSTRAINT" : "INDEX";
                        session.Run("DROP " + kind + " `" + entry.Substring(2) + "` IF EXISTS").Consume();
                    }
                }
            }
            finally { DatastoreModel.InvalidateSchemaInfo(); }
        }

        private static void ValidateConversionSchemaReplay(string saved, string modelPlan, string expectedPlan, string[] expectedEntries, string[] current, bool legacyIndexPlan)
        {
            string[] parts = Encoding.UTF8.GetString(Convert.FromBase64String(saved.Substring(3))).Split('\n');
            string[] authorized;
            if (legacyIndexPlan && parts.Length == 3 && parts[0] == "indexes-v1" && parts[1] == modelPlan)
                authorized = parts[2].Length == 0 ? Array.Empty<string>() : parts[2].Split(',').Select(item => "I:" + Encoding.UTF8.GetString(Convert.FromBase64String(item))).ToArray();
            else if (parts.Length == 4 && (parts[0] == "schema-v2" || parts[0] == "schema-v3") && parts[1] == modelPlan && parts[2] == expectedPlan)
                authorized = parts[3].Length == 0 ? Array.Empty<string>() : parts[3].Split(',').Select(item => Encoding.UTF8.GetString(Convert.FromBase64String(item))).ToArray();
            else
                throw new InvalidOperationException("Persisted conversion schema intent does not match the current model.");
            if (authorized.Any(entry => !expectedEntries.Contains(entry, StringComparer.Ordinal)) || current.Any(entry => !authorized.Contains(entry, StringComparer.Ordinal)))
                throw new InvalidOperationException("Conversion schema differs from the preflighted drop intent.");
        }

        private static string[] GetConversionConstraintRelationshipTypes(DriverSession session, string[] types, string propertyName)
        {
            string property = propertyName.Replace("`", "``");
            string query = $"MATCH ()-[rel]-() WHERE type(rel) IN $types AND rel.`{property}` IS NOT NULL RETURN DISTINCT type(rel) AS type";
            return session.Run(query, new Dictionary<string, object?> { ["types"] = types })
                .ToList().Select(record => record["type"].As<string>()).Union(types, StringComparer.Ordinal).ToArray();
        }

        private static string[] ReadAdoptedConversionSchema(DriverSession session, string entityType, string[] labels, string[] constraintLabels, string propertyName, string[] expected)
        {
            string[] suffixes = { "RangeIndex", "UniqueConstraint", "ExistsConstraint", "KeyConstraint" };
            var parameters = new Dictionary<string, object?> { ["entityType"] = entityType, ["labels"] = labels, ["constraintLabels"] = constraintLabels, ["property"] = propertyName,
                ["names"] = labels.SelectMany(label => suffixes.Select(suffix => label + "_" + propertyName + "_" + suffix)).ToArray() };
            string constraintQuery = "SHOW CONSTRAINTS YIELD name, type, entityType, labelsOrTypes, properties, ownedIndex, options WHERE (entityType = $entityType AND any(label IN labelsOrTypes WHERE label IN $constraintLabels) AND $property IN properties) OR name IN $names RETURN name, type, entityType, labelsOrTypes, properties, ownedIndex, options";
            var entries = new List<string>();
            var backed = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Record record in session.Run(constraintQuery, parameters).ToList())
            {
                string[] entityNames = record["labelsOrTypes"].As<List<object>>().Cast<string>().ToArray();
                string[] properties = record["properties"].As<List<object>>().Cast<string>().ToArray();
                string name = record["name"].As<string>();
                string type = record["type"].As<string>();
                bool unique = type == "UNIQUENESS" || type == "NODE_PROPERTY_UNIQUENESS" || type == "RELATIONSHIP_UNIQUENESS";
                bool key = type == "NODE_KEY" || type == "RELATIONSHIP_KEY";
                bool exists = type == "NODE_PROPERTY_EXISTENCE" || type == "RELATIONSHIP_PROPERTY_EXISTENCE";
                string suffix = unique ? "UniqueConstraint" : key ? "KeyConstraint" : exists ? "ExistsConstraint" : "";
                bool hasIndex = unique || key;
                if (record["entityType"].As<string>() != entityType || entityNames.Length != 1 || !labels.Contains(entityNames[0], StringComparer.Ordinal) ||
                    properties.Length != 1 || properties[0] != propertyName || suffix.Length == 0 || name != entityNames[0] + "_" + propertyName + "_" + suffix ||
                    !expected.Contains("C:" + name, StringComparer.Ordinal) ||
                    (hasIndex ? record["ownedIndex"]?.As<string>() != name || !HasDefaultRangeOptions(record["options"]) : record["ownedIndex"] is not null || record["options"] is not null))
                    throw new NotSupportedException($"Constraint '{name}' is not an exact, reconstructable model-defined single-property constraint.");
                entries.Add("C:" + name);
                if (hasIndex) backed.Add(name, entityNames[0]);
            }
            string indexQuery = "SHOW INDEXES YIELD name, type, state, entityType, labelsOrTypes, properties, owningConstraint, options WHERE (entityType = $entityType AND any(label IN labelsOrTypes WHERE label IN $labels) AND $property IN properties) OR name IN $names RETURN name, type, state, entityType, labelsOrTypes, properties, owningConstraint, options";
            var observed = new HashSet<string>(StringComparer.Ordinal);
            foreach (Record record in session.Run(indexQuery, parameters).ToList())
            {
                string[] entityNames = record["labelsOrTypes"].As<List<object>>().Cast<string>().ToArray();
                string[] properties = record["properties"].As<List<object>>().Cast<string>().ToArray();
                string name = record["name"].As<string>();
                string? owner = record["owningConstraint"]?.As<string>();
                bool backing = owner is not null && owner == name && backed.TryGetValue(name, out string? backingLabel) && entityNames.Length == 1 && entityNames[0] == backingLabel;
                if (record["entityType"].As<string>() != entityType || entityNames.Length != 1 || !labels.Contains(entityNames[0], StringComparer.Ordinal) ||
                    properties.Length != 1 || properties[0] != propertyName || record["type"].As<string>() != "RANGE" || record["state"].As<string>() != "ONLINE" ||
                    !HasDefaultRangeOptions(record["options"]) || (!backing && (owner is not null || name != entityNames[0] + "_" + propertyName + "_RangeIndex" || !expected.Contains("I:" + name, StringComparer.Ordinal))))
                    throw new NotSupportedException($"Index '{name}' is not an exact, reconstructable model-defined single-property range index.");
                if (backing) observed.Add(name); else entries.Add("I:" + name);
            }
            if (!observed.SetEquals(backed.Keys) || entries.Distinct(StringComparer.Ordinal).Count() != entries.Count)
                throw new NotSupportedException("Constraint backing indexes are missing, ambiguous or inconsistent.");
            return entries.OrderBy(name => name, StringComparer.Ordinal).ToArray();
        }

        private static bool HasDefaultRangeOptions(object? value)
        {
            if (value is null) return false;
            var options = value.As<Dictionary<string, object>>();
            return options.Count == 2 && options.TryGetValue("indexProvider", out object? provider) && provider.As<string>() == "range-1.0" &&
                options.TryGetValue("indexConfig", out object? config) && config.As<Dictionary<string, object>>().Count == 0;
        }
        private static bool IsBareSchemaIdentifier(string value)
        {
            if (string.IsNullOrEmpty(value) || !((value[0] >= 'A' && value[0] <= 'Z') || (value[0] >= 'a' && value[0] <= 'z') || value[0] == '_'))
                return false;
            return value.All(character => (character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z') ||
                (character >= '0' && character <= '9') || character == '_');
        }

        protected override long FindMaxId(FunctionalId functionalId)
        {
            bool first = true;
            string templateNumeric = "MATCH (node:{0}) WHERE toInteger(node.{1}) IS NOT NULL WITH toInteger(node.{1}) AS decoded RETURN CASE WHEN Max(decoded) IS NULL THEN 0 ELSE Max(decoded) END as MaxId";
            string templateHash = "MATCH (node:{0}) where node.{1} STARTS WITH '{2}' AND SIZE(node.{1}) = {3} CALL blueprint41.hashing.decode(replace(node.{1}, '{2}', '')) YIELD value as decoded RETURN CASE WHEN Max(decoded) IS NULL THEN 0 ELSE Max(decoded) END as MaxId";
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

        protected override ConstraintInfo NewConstraintInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider) => new ConstraintInfo_Neo4jV5(rawRecord, persistenceProvider);
        protected override IndexInfo NewIndexInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider) => new IndexInfo_Neo4jV5(rawRecord, persistenceProvider);
        internal override ApplyConstraintProperty NewApplyConstraintProperty(ApplyConstraintEntity parent, Property property, List<(ApplyConstraintAction, string?)> commands) => new ApplyConstraintProperty_Neo4jV5(parent, property, commands);
        internal override ApplyConstraintProperty NewApplyConstraintProperty(ApplyConstraintEntity parent, string property, List<(ApplyConstraintAction, string?)> commands) => new ApplyConstraintProperty_Neo4jV5(parent, property, commands);
        internal override List<(ApplyConstraintAction, string?)> ComputeCommands(IEntity entity, IndexType indexType, bool nullable, bool isKey, IEnumerable<ConstraintInfo> constraints, IEnumerable<IndexInfo> indexes)
        {
            // TODO: Fix case where constraint is for a property on a relationship
            //       https://neo4j.com/docs/cypher-manual/current/constraints/
            ConstraintInfo? uniqueConstraint = entity.IsVirtual ? null : constraints.FirstOrDefault(item => item.IsUnique);
            ConstraintInfo? mandatoryConstraint = entity.IsVirtual ? null : constraints.FirstOrDefault(item => item.IsMandatory);
            ConstraintInfo? keyConstraint = entity.IsVirtual ? null : constraints.FirstOrDefault(item => item.IsKey);
            IndexInfo? indexInfo = entity.IsVirtual ? null : indexes.FirstOrDefault(item => item.IsIndexed);

            List<(ApplyConstraintAction, string?)> commands = new List<(ApplyConstraintAction, string?)>();

            if (entity.IsAbstract && indexType == IndexType.Unique)
                indexType = IndexType.Indexed;

            if (isKey)
                indexType = IndexType.None;

            // This MUST go before the switch!!!!
            if (indexInfo is not null && indexInfo.State != "ONLINE")
            {
                commands.Add((ApplyConstraintAction.DeleteIndex, indexInfo.Name));
                indexInfo = null;
            }

            switch (indexType)
            {
                case IndexType.None:
                    if (uniqueConstraint is not null)
                    {
                        // Database has an unique index, but we want no index at all
                        commands.Add((ApplyConstraintAction.DeleteUniqueConstraint, uniqueConstraint.Name));
                    }
                    else if (indexInfo is not null && indexInfo.OwningConstraint is null)
                    {
                        // Database has an index, but we want no index at all
                        commands.Add((ApplyConstraintAction.DeleteIndex, indexInfo.Name));
                    }
                    break;
                case IndexType.Indexed:
                    if (uniqueConstraint is not null)
                    {
                        // Database has an unique index, but we want a normal index instead
                        commands.Add((ApplyConstraintAction.DeleteUniqueConstraint, uniqueConstraint.Name));
                        commands.Add((ApplyConstraintAction.CreateIndex, null));
                    }
                    else if (indexInfo is null)
                    {
                        // Database has no index, but we want a normal index instead
                        commands.Add((ApplyConstraintAction.CreateIndex, null));
                    }
                    break;
                case IndexType.Unique:
                    if (uniqueConstraint is null)
                    {
                        if (indexInfo is not null && indexInfo.OwningConstraint is null)
                        {
                            // Database has a normal index, but we want a unique index instead
                            commands.Add((ApplyConstraintAction.DeleteIndex, indexInfo.Name));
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

            if (!isKey && keyConstraint is not null)
            {
                // Database has has a exists constraint, but we want a nullable field instead
                commands.Add((ApplyConstraintAction.DeleteKeyConstraint, keyConstraint.Name));
            }    
            else if (isKey && keyConstraint is null)
            {
                // Database has has no exists constraint, but we want a non-nullable field instead
                commands.Add((ApplyConstraintAction.CreateKeyConstraint, null));
            }
            if (nullable && mandatoryConstraint is not null)
            {
                // Database has has a exists constraint, but we want a nullable field instead
                commands.Add((ApplyConstraintAction.DeleteExistsConstraint, mandatoryConstraint.Name));
            }
            else if (!nullable && mandatoryConstraint is null)
            {
                // Database has has no exists constraint, but we want a non-nullable field instead
                commands.Add((ApplyConstraintAction.CreateExistsConstraint, null));
            }

            return commands;
        }
    }
}