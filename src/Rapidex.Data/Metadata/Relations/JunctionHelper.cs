using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using static Rapidex.Data.RelationN2N;

namespace Rapidex.Data.Metadata.Relations;

internal class JunctionHelper
{
    public const string JUNCTION_ENTITY_SUFFIX = "Junction";
    public const string SELF_RELATION_TARGET_FIELD_SUFFIX = "Target";

    public static string GetJunctionEntityName(string sourceEntityName)
    {
        sourceEntityName.NotEmpty();
        return sourceEntityName.ToFriendly() + JUNCTION_ENTITY_SUFFIX;
    }

    public static string GetJunctionFieldName(string propertyName, string entityName)
    {
        propertyName.NotEmpty();
        entityName.NotEmpty();
        return propertyName.ToFriendly() + "_" + entityName.ToFriendly();
    }

    public static string GetJunctionSourceFieldName(VirtualRelationN2NDbFieldMetadata fm)
    {
        return fm.JunctionSourceFieldName;
    }

    public static string GetJunctionTargetFieldName(VirtualRelationN2NDbFieldMetadata fm)
    {
        return fm.JunctionTargetFieldName;
    }

    public static void AlignJunctionMetadata(IDbEntityMetadata sourceEm)
    {
        sourceEm.NotNull();
        IEnumerable<VirtualRelationN2NDbFieldMetadata> n2nFields = sourceEm.Fields.Values.OfType<VirtualRelationN2NDbFieldMetadata>();
        foreach (VirtualRelationN2NDbFieldMetadata fm in n2nFields)
        {
            IDbEntityMetadata junctionEm = sourceEm.Parent.Get(fm.JunctionEntityName);
            if (junctionEm == null)
                continue;

            ApplySourcePlacement(junctionEm, sourceEm);
        }
    }

    public static void AddJunctionFields(IDbEntityMetadata sourceEm, IDbEntityMetadata targetEm, string propertyName)
    {
        sourceEm.NotNull();
        targetEm.NotNull();
        propertyName.NotEmpty();

        string junctionEntityName = GetJunctionEntityName(sourceEm.Name);
        IDbEntityMetadata junctionEm = EnsureJunctionEntityMetadata(sourceEm, junctionEntityName);
        string sourceFieldName = GetJunctionFieldName(propertyName, sourceEm.Name);
        string targetFieldName = GetJunctionFieldName(propertyName, targetEm.Name);
        if (sourceFieldName.Equals(targetFieldName, StringComparison.OrdinalIgnoreCase))
            targetFieldName = targetFieldName + SELF_RELATION_TARGET_FIELD_SUFFIX;

        junctionEm.AddFieldIfNotExist(sourceFieldName, "reference",
            new ObjDictionary
            {
                ["reference"] = sourceEm.Name,
            }
        );

        junctionEm.AddFieldIfNotExist(targetFieldName, "reference",
                new ObjDictionary
                {
                    ["reference"] = targetEm.Name,
                }
            );
    }

    public static void AddJunctionFields(VirtualRelationN2NDbFieldMetadata fm)
    {
        fm.ParentMetadata.NotNull("Parent metadata cannot be null");

        IDbEntityMetadata junctionEm = EnsureJunctionEntityMetadata(fm.ParentMetadata, fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        junctionEm.AddFieldIfNotExist(sourceFieldName, "reference",
            new ObjDictionary
            {
                ["reference"] = fm.ParentMetadata.Name,
            }
        );

        junctionEm.AddFieldIfNotExist(targetFieldName, "reference",
                new ObjDictionary
                {
                    ["reference"] = fm.TargetEntityName,
                }
            );
    }

    public static async Task<bool> Exist(IDbSchemaScope dbScema, IDbEntityMetadata jEm, string sourceFieldName, string targetFieldName, long entityAId, long entityBId) //TODO: Additional query
    {
        //Self relation?
        //Eski cift yonlu sorgu:
        //bool isExist = await dbScema.GetQuery(jEm)
        //      .Or(
        //          q => q.And(
        //              q1 => q1.Eq(sourceFieldName, entityAId),
        //              q2 => q2.Eq(targetFieldName, entityBId)
        //          ),
        //          q => q.And(
        //              q1 => q1.Eq(sourceFieldName, entityBId),
        //              q2 => q2.Eq(targetFieldName, entityAId)
        //          )
        //      )
        //      .Exist();
        bool isExist = await dbScema.GetQuery(jEm)
              .And(
                  q1 => q1.Eq(sourceFieldName, entityAId),
                  q2 => q2.Eq(targetFieldName, entityBId)
              )
              .Exist();

        return isExist;
    }

    public static async Task<bool> Exist(IDbSchemaScope dbSchema, IDbEntityMetadata jEm, string sourceFieldName, string targetFieldName, IEntity entityA, IEntity entityB) //TODO: Additional query
    {
        //Self relation?
        //Eski cift yonlu sorgu:
        //bool isExist = await dbSchema.GetQuery(jEm)
        //      .Or(
        //          q => q.And(
        //              q1 => q1.Eq(sourceFieldName, entityA),
        //              q2 => q2.Eq(targetFieldName, entityB)
        //          ),
        //          q => q.And(
        //              q1 => q1.Eq(sourceFieldName, entityB),
        //              q2 => q2.Eq(targetFieldName, entityA)
        //          )
        //      )
        //      .Exist();
        bool isExist = await dbSchema.GetQuery(jEm)
              .And(
                  q1 => q1.Eq(sourceFieldName, entityA),
                  q2 => q2.Eq(targetFieldName, entityB)
              )
              .Exist();

        return isExist;
    }

    public static async Task<bool> Exist(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, IEntity entityA, IEntity entityB)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);

        return await Exist(dbSchema, jEm, sourceFieldName, targetFieldName, entityA, entityB);
    }

    public static async Task<IEntity> AddRelation(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, long entityAId, long entityBID, bool directSave)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);

        bool isExist = await Exist(dbSchema, jEm, sourceFieldName, targetFieldName, entityAId, entityBID);

        if (!isExist)
        {
            var junctionEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);
            IEntity jEntity = Database.EntityFactory.Create(junctionEm, dbSchema, true);
            jEntity[sourceFieldName] = entityAId;
            jEntity[targetFieldName] = entityBID;

            jEntity.EnsureDataTypeInitialization();

            if (directSave)
            {
                dbSchema.CurrentWork.Attach(jEntity);
                jEntity.Save();
            }

            return jEntity;
        }

        return null;
    }

    public static async Task<IEntity> AddRelation(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, IEntity entityA, IEntity entityB, bool directSave = false)
    {
        if (entityA == null || entityB == null)
            throw new ArgumentNullException("Entity A or Entity B cannot be null");

        return await AddRelation(dbSchema, fm, entityA.GetId().As<long>(), entityB.GetId().As<long>(), directSave);

    }

    public static async Task<IEntity> Get(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, long entityAId, long entityBId)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);

        //Eski cift yonlu sorgu:
        //IEntity ent = await dbSchema.GetQuery(jEm)
        //     .Or(
        //         q => q.And(
        //             q1 => q1.Eq(sourceFieldName, entityAId),
        //             q2 => q2.Eq(targetFieldName, entityBId)
        //         ),
        //         q => q.And(
        //             q1 => q1.Eq(sourceFieldName, entityBId),
        //             q2 => q2.Eq(targetFieldName, entityAId)
        //         )
        //     )
        //     .First();
        IEntity ent = await dbSchema.GetQuery(jEm)
             .And(
                 q1 => q1.Eq(sourceFieldName, entityAId),
                 q2 => q2.Eq(targetFieldName, entityBId)
             )
             .First();

        return ent;
    }


    public static IQuery GetJunctionQuery(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, long entityAId, long[] entityBIds)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);

        //Eski cift yonlu sorgu:
        //var query = dbSchema
        //      .GetQuery(jEm)
        //      .EnterUpdateMode()
        //      .Or(
        //           q => q.And(
        //               q1 => q1.Eq(sourceFieldName, entityAId),
        //               q2 => q2.In(targetFieldName, entityBIds)
        //           ),
        //           q => q.And(
        //               q1 => q1.In(sourceFieldName, entityBIds),
        //               q2 => q2.Eq(targetFieldName, entityAId)
        //           )
        //       );
        var query = dbSchema
              .GetQuery(jEm)
              .EnterUpdateMode()
              .Eq(sourceFieldName, entityAId)
              .In(targetFieldName, entityBIds);

        return query;
    }

    public static IQuery GetJunctionQuery(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, long entityAId)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);

        //Eski cift yonlu sorgu:
        //var query = dbSchema
        //      .GetQuery(jEm)
        //      .EnterUpdateMode()
        //      .Or(
        //           q => q.And(
        //               q1 => q1.Eq(sourceFieldName, entityAId),
        //               q2 => q2.NotEq(targetFieldName, null)
        //           ),
        //           q => q.And(
        //               q1 => q1.NotEq(sourceFieldName, null),
        //               q2 => q2.Eq(targetFieldName, entityAId)
        //           )
        //       );
        var query = dbSchema
              .GetQuery(jEm)
              .EnterUpdateMode()
              .Eq(sourceFieldName, entityAId)
              .NotEq(targetFieldName, null);

        return query;
    }

    public static async Task<IPartialEntity> RemoveRelation(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, long entityAId, long entityBId, bool directSave)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        var ent = await Get(dbSchema, fm, entityAId, entityBId);

        if (ent != null)
        {
            if (directSave)
            {
                dbSchema.CurrentWork.Delete(ent);
            }
            else
            {
                IPartialEntity entForDelete = Database.EntityFactory.CreatePartial(jEm, dbSchema, false, true).NotNull(); //TODO: PartialEntityFactory kullanılacak
                entForDelete.SetId(entForDelete.GetId());

                return entForDelete;
            }

        }

        return null;
    }

    public static async Task RemoveRelation(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, IEntity entityA, IEntity entityB, bool directSave)
    {
        if (entityA == null || entityB == null)
            throw new ArgumentNullException("Entity A or Entity B cannot be null");

        await RemoveRelation(dbSchema, fm, entityA.GetId().As<long>(), entityB.GetId().As<long>(), directSave);
    }


    public static async Task<IEntityLoadResult> GetJunctionEntities(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, IEntity entityA, Action<IQueryCriteria> additionalCriterias = null)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName);

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);

        IQuery query = dbSchema.GetQuery(jEm)
              .And(
                     q1 => q1.Eq(sourceFieldName, entityA),
                     q2 => q2.NotEq(targetFieldName, null)
                 );

        additionalCriterias?.Invoke(query);

        var loadResult = await query.Load();

        return loadResult;
    }

    public static void SetEntitiesCriteria(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, IEntity entityA, IQueryCriteria query, Action<IQueryCriteria> additionalCriterias = null)
    {
        var jEm = dbSchema.ParentDbScope.Metadata.Get(fm.JunctionEntityName).NotNull();
        var tEm = dbSchema.ParentDbScope.Metadata.Get(fm.TargetEntityName).NotNull();

        string sourceFieldName = GetJunctionSourceFieldName(fm);
        string targetFieldName = GetJunctionTargetFieldName(fm);

        sourceFieldName = dbSchema.Structure.CheckObjectName(sourceFieldName);
        targetFieldName = dbSchema.Structure.CheckObjectName(targetFieldName);
        string primaryKeyName = dbSchema.Structure.CheckObjectName(tEm.PrimaryKey.Name);

        query
                .Nested(primaryKeyName, targetFieldName, jEm,
                    q => q.And(
                         q1 => q1.Eq(sourceFieldName, entityA),
                         q2 => q2.NotEq(targetFieldName, null)
                     ));

        additionalCriterias?.Invoke(query);

    }

    public static async Task<IEntityLoadResult> GetEntities(IDbSchemaScope dbSchema, VirtualRelationN2NDbFieldMetadata fm, IEntity entityA, Action<IQueryCriteria> additionalCriterias = null)
    {
        var tEm = dbSchema.ParentDbScope.Metadata.Get(fm.TargetEntityName).NotNull();
        IQueryCriteria query = dbSchema.GetQuery(tEm);
        SetEntitiesCriteria(dbSchema, fm, entityA, query, additionalCriterias);

        var loadResult = await ((IQuery)query).Load();

        return loadResult;
    }

    static IDbEntityMetadata EnsureJunctionEntityMetadata(IDbEntityMetadata sourceEm, string junctionEntityName)
    {
        IDbMetadataContainer container = sourceEm.Parent.NotNull();
        IDbEntityMetadata existingEm = container.Get(junctionEntityName);
        if (existingEm != null && !existingEm.IsPremature)
        {
            ApplySourcePlacement(existingEm, sourceEm);
            return existingEm;
        }

        IDbEntityMetadata junctionEm = Database.EntityMetadataFactory.Create(junctionEntityName, sourceEm.ModuleName, sourceEm.Prefix);
        container.Add(junctionEm);
        junctionEm.IsPremature = false;
        ApplySourcePlacement(junctionEm, sourceEm);
        return junctionEm;
    }

    static void ApplySourcePlacement(IDbEntityMetadata junctionEm, IDbEntityMetadata sourceEm)
    {
        if (sourceEm.ModuleName.IsNOTNullOrEmpty())
            junctionEm.ModuleName = sourceEm.ModuleName;
        if (sourceEm.Prefix.IsNOTNullOrEmpty())
            junctionEm.Prefix = sourceEm.Prefix;
        junctionEm.Check();
    }

}
