using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Blueprint41.Core;
using Blueprint41.Persistence;

namespace Blueprint41.Refactoring.Schema
{
    public class SchemaInfo_Neo4jV4 : SchemaInfo
    {
        internal SchemaInfo_Neo4jV4(DatastoreModel model) : base(model)
        {
        }

        internal SchemaInfo_Neo4jV4(DatastoreModel model, bool initialize) : base(model, initialize)
        {
        }

        protected override void Initialize()
        {
            using (DatastoreModel.PersistenceProvider.NewTransaction(ReadWriteMode.ReadWrite))
            {
                bool hasPlugin = DatastoreModel.PersistenceProvider.Translator.HasBlueprint41FunctionalidFnNext.Value;
                FunctionalIds     = hasPlugin ? LoadData("CALL blueprint41.functionalid.list()", record => NewFunctionalIdInfo(record)) : new List<FunctionalIdInfo>(0);
                Constraints       = LoadData("CALL db.constraints()", record => NewConstraintInfo(record, DatastoreModel.PersistenceProvider));
                Indexes           = LoadData("CALL db.indexes()", record => NewIndexInfo(record, DatastoreModel.PersistenceProvider));
                Labels            = LoadSimpleData("CALL db.labels()", "label");
                RelationshipTypes = LoadSimpleData("CALL db.relationshipTypes()", "relationshipType");
            }
        }

        internal void PreflightEmptySchemaConversion(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string? operationKey, string? scriptIdentity, string? signature, bool validateIntent) =>
            InspectEmptySchemaConversion(property, upgradeLock, operationKey, scriptIdentity, signature, persistIntent: false, validateIntent: validateIntent);

        internal void PersistEmptySchemaConversionIntent(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string operationKey, string scriptIdentity, string signature) =>
            InspectEmptySchemaConversion(property, upgradeLock, operationKey, scriptIdentity, signature, persistIntent: true, validateIntent: false);

        private void InspectEmptySchemaConversion(Property property, Blueprint41.Refactoring.UpgradeLock upgradeLock, string? operationKey, string? scriptIdentity, string? signature, bool persistIntent, bool validateIntent)
        {
            var provider = DatastoreModel.PersistenceProvider;
            if (!provider.IsNeo4j || provider.Major != 4 || property.Parent is not Entity || property.SystemReturnType is null)
                throw new NotSupportedException("Neo4j 4 batched conversion is supported only for node properties with no applicable indexes or constraints.");
            if (!ReferenceEquals(property.Parent.Parent, DatastoreModel) || !ReferenceEquals(Blueprint41.Refactoring.UpgradeLock.CurrentFor(DatastoreModel), upgradeLock))
                throw new InvalidOperationException("Recoverable schema checks require the owning model and active upgrade lock.");
            if ((operationKey is null) != (scriptIdentity is null) || (operationKey is null) != (signature is null) || (validateIntent && operationKey is null))
                throw new InvalidOperationException("Conversion schema intent requires the active operation identity.");

            IEntity[] entities = property.Parent.GetSubclassesOrSelf().Where(entity => !entity.IsVirtual).ToArray();
            if (entities.Any(entity => entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name && ReferenceEquals(item, property)) != 1 ||
                entity.GetPropertiesOfBaseTypesAndSelf().Count(item => item.Name == property.Name) != 1))
                throw new NotSupportedException("The converted property must be unambiguous on every affected label.");
            string[] labels = entities.Select(entity => entity.Neo4jName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            string[] suffixes = { "RangeIndex", "UniqueConstraint", "ExistsConstraint" };
            if (labels.Length == 0 || labels.Distinct(StringComparer.Ordinal).Count() != labels.Length)
                throw new NotSupportedException("The converted property must have distinct concrete node labels.");
            if (!IsBareSchemaIdentifier(property.Name) || labels.Any(label => !IsBareSchemaIdentifier(label) ||
                suffixes.Any(suffix => !IsBareSchemaIdentifier(label + "_" + property.Name + "_" + suffix))))
                throw new NotSupportedException("The model's schema identifiers cannot be safely recreated by ordinary Neo4j 4 reconciliation.");

            var expected = new List<string>();
            foreach (IEntity entity in entities)
                foreach (var command in ComputeCommands(entity, property.IndexType, property.Nullable, property.IsKey, Array.Empty<ConstraintInfo>(), Array.Empty<IndexInfo>()))
                {
                    string? entry = command.Item1 switch
                    {
                        ApplyConstraintAction.CreateIndex when provider.NodePropertyFeatures.Index => "I:" + entity.Neo4jName + "_" + property.Name + "_RangeIndex",
                        ApplyConstraintAction.CreateUniqueConstraint when provider.NodePropertyFeatures.Unique => "C:" + entity.Neo4jName + "_" + property.Name + "_UniqueConstraint",
                        ApplyConstraintAction.CreateExistsConstraint when provider.NodePropertyFeatures.Exists => "C:" + entity.Neo4jName + "_" + property.Name + "_ExistsConstraint",
                        _ => null
                    };
                    if (entry is not null)
                        expected.Add(entry);
                }
            string[] expectedEntries = expected.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
            string modelPlan = string.Join(",", labels.Select(Encode)) + ":" + Encode(property.Name);
            string expectedPlan = string.Join(",", expectedEntries.Select(Encode));

            string[] present;
            using (DriverSession session = provider.Driver.Session(config =>
            {
                if (provider.Database is not null)
                    config.WithDatabase(provider.Database);
                config.WithDefaultAccessMode(AccessMode.Read);
            }))
            {
                upgradeLock.Renew();
                string[] constraintLabels = GetConversionConstraintLabels(session, labels, property.Name);
#pragma warning disable CS0618
                List<ConstraintInfo> constraints = session.Run("CALL db.constraints()").ToList()
                    .Where(record => MayAffectNodePropertyConversion(record["description"].As<string>(), constraintLabels, property.Name))
                    .Select(record => NewConstraintInfo(record.RawValues, provider)).ToList();
                List<IndexInfo> indexes = session.Run("CALL db.indexes()").ToList()
                    .Where(record => MayAffectNodePropertyIndex(record.RawValues, constraintLabels, property.Name))
                    .Select(record => NewIndexInfo(record.RawValues, provider)).ToList();
#pragma warning restore CS0618
                bool HasApplicableSchema(IEnumerable<string> schemaLabels, IEnumerable<string> fields) =>
                    schemaLabels.Any(label => constraintLabels.Contains(label, StringComparer.Ordinal)) && fields.Contains(property.Name, StringComparer.Ordinal);
                if (constraints.Any(item => item.EntityType == "NODE" && HasApplicableSchema(item.Entity, item.Field)) ||
                    indexes.Any(item => item.EntityType == "NODE" && HasApplicableSchema(item.Entity, item.Field)))
                    throw new NotSupportedException("Neo4j 4 batched conversion requires no applicable node indexes or constraints; manual recovery handling is not available for this schema.");
                present = Array.Empty<string>();
            }

            if (validateIntent)
            {
                string saved = upgradeLock.GetConversionSchemaIntent(operationKey!, scriptIdentity!, signature!);
                ValidateEmptySchemaReplay(saved, modelPlan, expectedPlan, present);
            }
            if (persistIntent)
            {
                string payload = "schema-v4-empty\n" + modelPlan + "\n" + expectedPlan + "\n";
                string proposed = "v1:" + Encode(payload);
                string saved = upgradeLock.GetOrStartConversionSchemaIntent(operationKey!, scriptIdentity!, signature!, proposed);
                ValidateEmptySchemaReplay(saved, modelPlan, expectedPlan, present);
            }
        }

        private static void ValidateEmptySchemaReplay(string saved, string modelPlan, string expectedPlan, string[] present)
        {
            string payload = Encoding.UTF8.GetString(Convert.FromBase64String(saved.Substring(3)));
            string expected = "schema-v4-empty\n" + modelPlan + "\n" + expectedPlan + "\n";
            if (!string.Equals(payload, expected, StringComparison.Ordinal) || present.Length != 0)
                throw new InvalidOperationException("Neo4j 4 conversion schema differs from the persisted empty-schema intent.");
        }

        private static bool MayAffectNodePropertyIndex(IReadOnlyDictionary<string, object> record, string[] labels, string propertyName)
        {
            IEnumerable<string> entities = ReadStringList(record["labelsOrTypes"]);
            return entities.Any(label => labels.Contains(label, StringComparer.Ordinal)) &&
                ReadStringList(record["properties"]).Contains(propertyName, StringComparer.Ordinal);
        }

        private static IEnumerable<string> ReadStringList(object value)
        {
            if (value is IEnumerable<string> strings)
                return strings;
            if (value is IEnumerable<object> objects)
                return objects.Select(item => item as string ?? throw new InvalidOperationException("Neo4j 4 schema metadata contains a non-string identifier."));
            throw new InvalidOperationException("Neo4j 4 schema metadata contains an unsupported identifier list.");
        }

        private static bool MayAffectNodePropertyConversion(string description, string[] labels, string propertyName)
        {
            const System.Text.RegularExpressions.RegexOptions options = System.Text.RegularExpressions.RegexOptions.IgnoreCase |
                System.Text.RegularExpressions.RegexOptions.CultureInvariant | System.Text.RegularExpressions.RegexOptions.Singleline;
            if (System.Text.RegularExpressions.Regex.IsMatch(description, @"\bON\s*\(\s*\)\s*-\s*\[", options))
                return false;

            bool References(string delimiter, string identifier)
            {
                string escaped = System.Text.RegularExpressions.Regex.Escape(identifier);
                string token = @"(?:`" + escaped + @"`(?=\W|$)|" + escaped + @"\b)";
                return System.Text.RegularExpressions.Regex.IsMatch(description, delimiter + @"\s*" + token, options);
            }

            return labels.Any(label => References(":", label)) && References(@"\.", propertyName);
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
            string templateNumeric = "MATCH (node:{0}) WHERE toInteger(node.{1}) IS NOT NULL WITH toInteger(node.{1}) AS decoded RETURN case Max(decoded) WHEN NULL THEN 0 ELSE Max(decoded) END as MaxId";
            string templateHash = "MATCH (node:{0}) where node.{1} STARTS WITH '{2}' AND SIZE(node.{1}) = {3} CALL blueprint41.hashing.decode(replace(node.{1}, '{2}', '')) YIELD value as decoded RETURN case Max(decoded) WHEN NULL THEN 0 ELSE Max(decoded) END as MaxId";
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

        protected override ConstraintInfo   NewConstraintInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider)   => new ConstraintInfo(rawRecord, persistenceProvider);
        protected override IndexInfo        NewIndexInfo(IReadOnlyDictionary<string, object> rawRecord, PersistenceProvider persistenceProvider)        => new IndexInfo_Neo4jV4(rawRecord, persistenceProvider);

        internal  override ApplyConstraintProperty NewApplyConstraintProperty(ApplyConstraintEntity parent, Property property, List<(ApplyConstraintAction, string?)> commands) => new ApplyConstraintProperty_Neo4jV4(parent, property, commands);
        internal  override ApplyConstraintProperty NewApplyConstraintProperty(ApplyConstraintEntity parent, string property, List<(ApplyConstraintAction, string?)> commands)   => new ApplyConstraintProperty_Neo4jV4(parent, property, commands);
    }
}