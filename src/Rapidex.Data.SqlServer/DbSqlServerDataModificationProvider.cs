using System;
using System.Collections.Generic;
using System.Data;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using SqlKata;
using SqlKata.Compilers;
using static Rapidex.Data.DbEntityFactory;


namespace Rapidex.Data.SqlServer;

internal class DbSqlServerDataModificationProvider : IDbDataModificationPovider, IDisposable
{
    protected DbSqlDdlGenerator DdlGenerator { get; set; } = new DbSqlDdlGenerator();
    internal DbSqlServerConnection Connection { get; set; }

    internal string ConnectionString { get; set; }

    public IDbSchemaScope ParentScope { get; }
    public IDbInternalTransactionScope CurrentTransaction { get; protected set; }
    public IDbProvider ParentProvider { get; protected set; }


    public DbSqlServerDataModificationProvider(IDbSchemaScope parentScope, IDbProvider parentProvider, string connectionString)
    {
        this.ParentScope = parentScope;
        this.ParentProvider = parentProvider;
        this.ConnectionString = connectionString;

        this.CheckConnection();

    }

    internal bool CheckConnection(bool tryMaster = false)
    {
        try
        {
            //if (this.Connectionbuilder == null)
            //    this.Connectionbuilder = new SqlConnectionStringBuilder(this.ConnectionString);

            if (this.Connection == null)
                this.Connection = new DbSqlServerConnection(this.ConnectionString);

            return true;
        }
        catch (Exception ex)
        {
            var tex = DbSqlServerProvider.SqlServerExceptionTranslator.Translate(ex) ?? ex;
            tex.Log();
            throw tex;
        }
    }

    public SqlKata.Compilers.Compiler GetCompiler()
    {
        return new SqlServerCompiler();
    }

    public IDbInternalTransactionScope BeginTransaction(string transactionName = null)
    {
        if (this.CurrentTransaction != null && this.CurrentTransaction.Live)
            throw new InvalidOperationException("Transaction already active");

        this.CurrentTransaction = new DbSqlInternalTransactionScope(this.Connection);
        return this.CurrentTransaction;
    }


    public async Task<IEntityLoadResult> Load(IDbEntityMetadata em, IEnumerable<DbEntityId> ids)
    {
        var query = this.ParentScope.GetQuery(em);

        var idArray = ids.Select(id => id.Id).ToArray();

        query.Query.WhereIn(em.PrimaryKey.Name, idArray);

        return await this.Load(query);
    }

    public async Task<IEntityLoadResult> Load(IDbEntityMetadata em, IQueryLoader loader, SqlResult compiledSql)
    {
        this.CheckConnection();

        string sql = compiledSql.Sql;
        DbVariable[] variables = DbVariable.Get(compiledSql.NamedBindings);

#if DEBUG
        Common.DefaultLogger?.LogDebug($"{sql} \r\n {variables.Select(v => $"{v.ParameterName}: {v.Value} ({v.Value?.GetType()})")}");
#endif

        //Satırlar reader üzerinden doğrudan entity'lere yazılır; ara DataTable üretilmez
        EntityMapper mapper = this.ParentScope.Mapper;
        IEntity[] entities = await this.Connection.ExecuteReader(
            sql,
            reader => mapper.MapToNew(em, reader, ent => { ent._loadSource = LoadSource.Database; }),
            variables);

        return new EntityLoadResult(entities);
    }

    public async Task<IEntityLoadResult> Load(IQueryLoader loader)
    {
        Compiler mySqlCompiler = this.GetCompiler();
        SqlResult result = mySqlCompiler.Compile(loader.Query);

        return await this.Load(loader.EntityMetadata, loader, result);
    }

    public async Task<ILoadResult<DataRow>> LoadRaw(IQueryLoader loader, SqlResult compiledSql)
    {
        this.CheckConnection();

        string sql = compiledSql.Sql;
        DbVariable[] variables = DbVariable.Get(compiledSql.NamedBindings);

#if DEBUG
        Common.DefaultLogger?.LogDebug($"{sql} \r\n {variables.Select(v => $"{v.ParameterName}: {v.Value} ({v.Value?.GetType()})")}");
#endif

        DataTable table = await this.Connection.Execute(sql, variables);
        return new LoadResult<DataRow>(table.Rows.AsEnumerable());
    }

    public async Task<ILoadResult<DataRow>> LoadRaw(IQueryLoader loader)
    {
        this.CheckConnection();

        Compiler mySqlCompiler = this.GetCompiler();
        SqlResult result = mySqlCompiler.Compile(loader.Query);
        return await this.LoadRaw(loader, result);
    }


    protected DbVariable GetDbVariable(IDbFieldMetadata fm, IEntity entity, string parameterPostfix)
    {
        object lowerValue = fm.ValueGetterLower(entity, fm.Name);
        DbVariable dbVariable = DbSqlServerHelper.GetData(fm, lowerValue);
        if (parameterPostfix.IsNOTNullOrEmpty())
            dbVariable.ParameterName += parameterPostfix;

        return dbVariable;
    }

    protected DbVariable[] GetDbVariables(IDbEntityMetadata em, IEntity entity, string parameterPostfix, params string[] excludes)
    {
        List<DbVariable> dbVariables = new List<DbVariable>();
        foreach (IDbFieldMetadata fm in em.Fields.Values)
        {
            if (!fm.IsPersisted || excludes.Contains(fm.Name))
                continue;

            DbVariable dbVariable = this.GetDbVariable(fm, entity, parameterPostfix);

            dbVariables.Add(dbVariable);
        }

#if DEBUG
        //Common.DefaultLogger?.LogDebug(dbVariables.ToLogStr());
#endif

        return dbVariables.ToArray();
    }

    protected DataTable GetDbVariableTable(IDbEntityMetadata em, string parameterPostfix)
    {
        DataTable table = new DataTable();

        var sortedFields = em.Fields.Values.OrderBy(f => f.Name);

        DbVariable dbVariableId = DbSqlServerHelper.GetData(em.PrimaryKey, null);
        if (parameterPostfix.IsNOTNullOrEmpty())
            dbVariableId.ParameterName += parameterPostfix;

        table.Columns.Add(dbVariableId.FieldName, em.PrimaryKey.BaseType);

        foreach (IDbFieldMetadata fm in sortedFields)
        {
            if (!fm.IsPersisted)
                continue;

            if (fm == em.PrimaryKey)
                continue;

            DbVariable dbVariable = DbSqlServerHelper.GetData(fm, null);
            if (parameterPostfix.IsNOTNullOrEmpty())
                dbVariable.ParameterName += parameterPostfix;

            table.Columns.Add(dbVariable.FieldName, DbSqlServerHelper.GetDataColumnType(fm.BaseType));
        }

        return table;
    }

    protected DbVariable[] GetDbVariables(IDbEntityMetadata em, IPartialEntity entity, string parameterPostfix, params string[] excludes)
    {
        PartialEntity partialEntity = (PartialEntity)entity;
        ObjDictionary values = partialEntity.GetAllValues();

        List<DbVariable> dbVariables = new List<DbVariable>();

        foreach (var kv in values)
        {
            IDbFieldMetadata fm = em.Fields[kv.Key];
            if (!fm.IsPersisted || excludes.Contains(fm.Name))
                continue;

            DbVariable dbVariable = this.GetDbVariable(fm, entity, parameterPostfix);
            dbVariables.Add(dbVariable);
        }

#if DEBUG
        //Common.DefaultLogger?.LogDebug(dbVariables.ToLogStr());
#endif

        return dbVariables.ToArray();
    }

    //https://timdeschryver.dev/blog/faster-sql-bulk-inserts-with-csharp#table-valued-parameter
    //https://timdeschryver.dev/blog/faster-sql-bulk-inserts-with-csharp

    protected async Task<IEntityUpdateResult> InsertV2(IDbEntityMetadata em, IEnumerable<IEntity> entities)
    {
        this.CheckConnection();

        EntityUpdateResult result = new EntityUpdateResult();


        TemplateInfo info = Database.EntityFactory.GetTemplate(em, this.ParentScope);

        //Request ids ...
        int requiredIdCount = entities.Count(ent => ((long)ent.GetId()).IsPrematureOrEmptyId());
        long[] ids = new long[0];
        if (requiredIdCount > 0)
        {
            if (requiredIdCount == 1)
                ids = new long[] { await this.ParentScope.Data.Sequence(info.PersistentSequence).GetNext() };
            else
                ids = await this.ParentScope.Data.Sequence(info.PersistentSequence).GetNextN(requiredIdCount);
        }

        DataTable variableTable = this.GetDbVariableTable(em, null);

        int idCount = 0;
        foreach (IEntity entity in entities)
        {
            if (entity is IPartialEntity)
                throw new InvalidOperationException($"Partial entities cannot be inserted ('{entity.GetType().Name}')");

            EntityChangeResultItem ures = new EntityChangeResultItem();
            ures.Name = em.Name;
            long oldId = entity.GetId() is long oldIdLong && oldIdLong < 0 ? oldIdLong : entity._VirtualId.As<long>();

            ures.OldId = oldId;
            ures.Id = (long)entity.GetId();

            try
            {
                if (ures.Id.IsPersistedRecordId())
                    continue;

                long id = ids[idCount];
                idCount++;
                ures.Id = id;
                entity.SetId(id);
            }
            finally
            {
                result.Added(ures);
            }
        }

        foreach (IEntity entity in entities)
        {
            DataRow row = variableTable.NewRow();
            foreach (IDbFieldMetadata fm in em.Fields.Values)
            {
                if (!fm.IsPersisted)
                    continue;

                object lowerValue = fm.ValueGetterLower(entity, fm.Name);
                row[fm.Name] = DbSqlServerHelper.CheckValue(fm, lowerValue);
            }
            variableTable.Rows.Add(row);
        }



        string sql = this.DdlGenerator.InsertWithValueTable(this.ParentScope.SchemaName, em.TableName, variableTable);
        //InsertWithValueTable

        await this.Connection.Execute(sql, variableTable);

        foreach (IEntity entity in entities)
        {
            entity._IsNew = false;
        }

        return result;
    }

    [Obsolete("Use InsertV2", true)]
    protected async Task<IEntityUpdateResult> Insert(IDbEntityMetadata em, IEnumerable<IEntity> entities)
    {
        this.CheckConnection();

        EntityUpdateResult result = new EntityUpdateResult();

        TemplateInfo info = Database.EntityFactory.GetTemplate(em, this.ParentScope);

        //Request ids ...
        int requiredIdCount = entities.Count(ent => ((long)ent.GetId()).IsPrematureOrEmptyId());
        long[] ids = new long[0];
        if (requiredIdCount > 0)
        {
            if (requiredIdCount == 1)
                ids = new long[] { await this.ParentScope.Data.Sequence(info.PersistentSequence).GetNext() };
            else
                ids = await this.ParentScope.Data.Sequence(info.PersistentSequence).GetNextN(requiredIdCount);
        }

        int idCount = 0;
        foreach (IEntity entity in entities)
        {
            if (entity is IPartialEntity)
                throw new InvalidOperationException($"Partial entities cannot be inserted ('{entity.GetType().Name}')");

            EntityChangeResultItem ures = new EntityChangeResultItem();
            ures.Name = em.Name;
            long oldId = entity.GetId() is long oldIdLong && oldIdLong < 0 ? oldIdLong : entity._VirtualId.As<long>();

            ures.OldId = oldId;
            ures.Id = (long)entity.GetId();

            try
            {
                if (ures.Id.IsPersistedRecordId())
                    continue;

                long id = ids[idCount];
                idCount++;
                ures.Id = id;
                entity.SetId(id);
            }
            finally
            {
                result.Added(ures);
            }
        }



        int count = entities.Count();

        if (count > 1)
        {
            DbVariable[] majorVariables = this.GetDbVariables(em, entities.First(), null);

            List<DbVariable[]> fields = new List<DbVariable[]>();
            List<DbVariable> flatFields = new List<DbVariable>();

            for (int i = 0; i < count; i++)
            {
                IEntity entity = entities.ElementAt(i);
                DbVariable[] variables = this.GetDbVariables(em, entity, i.ToString("0000"));
                fields.Add(variables);
                flatFields.AddRange(variables);
            }

            string sql = this.DdlGenerator.Insert(this.ParentScope.SchemaName, em.TableName, majorVariables, fields);

            await this.Connection.Execute(sql, flatFields.ToArray());
        }
        else
        {
            IEntity entity = entities.First();
            DbVariable[] variables = this.GetDbVariables(em, entity, null);


            string sql = this.DdlGenerator.Insert(this.ParentScope.SchemaName, em.TableName, variables);
            await this.Connection.Execute(sql, variables);
        }

        foreach (IEntity entity in entities)
        {
            entity._IsNew = false;
        }

        return result;
    }

    protected async Task Update(IDbEntityMetadata em, IEntity entity)
    {

        this.CheckConnection();

        //Eğer partial ise ?
        DbVariable[] variables;

        if (entity is IPartialEntity pentity)
            variables = this.GetDbVariables(em, pentity, null);
        else
            variables = this.GetDbVariables(em, entity, null);

        DbVariable idVariable = this.GetDbVariable(em.PrimaryKey, entity, null);

        string sql = this.DdlGenerator.Update(this.ParentScope.SchemaName, em, idVariable, variables, em.PrimaryKey.Name);
        DataTable table = await this.Connection.Execute(sql, variables);
        int updatedRecordCount = 0;
        updatedRecordCount = table.Rows[0].To<int>(0);
        updatedRecordCount.MustBe(count => count == 1, 
            $"Entity '{entity}' can't update. Possible not found with id: {entity.GetId()}");
    }

    protected async Task<IEntityUpdateResult> Update(IDbEntityMetadata em, IEnumerable<IEntity> entities)
    {
        this.CheckConnection();

        EntityUpdateResult result = new EntityUpdateResult();

        //Eğer IPartial ise???

        //Todo: Bulk update?

        foreach (IEntity entity in entities)
        {
            if (entity is IPartialEntity pentity && !pentity.IsAnyValueContained())
                continue;

            await this.Update(em, entity);
            entity.DbVersion++;
            result.Modified(entity);
        }

        return result;
    }

    public async Task<IEntityUpdateResult> InsertOrUpdate(IDbEntityMetadata em, IEnumerable<IEntity> entities)
    {
        this.CheckConnection();

        EntityUpdateResult result = new EntityUpdateResult();


        var division = entities.GroupBy(ent => ent._IsNew);

        var newEntities = division.FirstOrDefault(d => d.Key == true);
        var updatedEntities = division.FirstOrDefault(d => d.Key == false);

        if (newEntities != null && newEntities.Any())
        {
            result.MergeWith(await this.InsertV2(em, newEntities));
        }

        if (updatedEntities != null && updatedEntities.Any())
        {
            result.MergeWith(await this.Update(em, updatedEntities)); //TODO: Diffset?
        }

        return result;
    }

    public IIntSequence Sequence(string name)
    {
        this.CheckConnection();

        return new DbSqlSequence(this, name);
    }

    protected async Task<IEntityUpdateResult> InternalDelete(IDbEntityMetadata em, IEnumerable<long> ids)
    {
        this.CheckConnection();
        EntityUpdateResult result = new EntityUpdateResult();

        string sql = this.DdlGenerator.Delete(this.ParentScope.SchemaName, em, ids);
        await this.Connection.Execute(sql);

        foreach (long id in ids)
        {
            result.Deleted(em.Name, id);
        }
        return result;
    }

    public async Task<IEntityUpdateResult> Delete(IDbEntityMetadata em, IEnumerable<long> ids)
    {
        EntityUpdateResult result = new EntityUpdateResult();
        var parts = ids.Split(10);
        foreach (var part in parts)
            result.MergeWith(
               await this.InternalDelete(em, part));

        return result;
    }

    protected async Task<IEntityUpdateResult> BulkUpdateInternal(IDbEntityMetadata em, IQueryUpdater query)
    {
        SqlKata.Query _updateQuery = query.Query.Clone();
        _updateQuery.AsUpdate(query.UpdateData);

        Compiler mySqlCompiler = this.GetCompiler();
        SqlResult result = mySqlCompiler.Compile(_updateQuery);
        string sql = result.ToString();

        string topPart, wherePart;

        int whereIndex = sql.IndexOf("where", StringComparison.InvariantCultureIgnoreCase);
        if (whereIndex > -1)
        {
            topPart = sql.Substring(0, whereIndex);
            wherePart = sql.Substring(whereIndex);
        }
        else
        {
            topPart = sql;
            wherePart = null;
        }

        //Add output
        string outputPart = " OUTPUT INSERTED.Id ";
        sql = topPart + outputPart + wherePart;
        DataTable table = await this.Connection.Execute(sql);

        EntityUpdateResult uResult = new EntityUpdateResult();
        foreach (DataRow row in table.Rows)
        {
            long id = row.To<long>("Id");
            uResult.Modified(id);
        }

        return uResult;
    }

    protected async Task<IEntityUpdateResult> BulkDeleteInternal(IDbEntityMetadata em, IQueryUpdater query)
    {
        SqlKata.Query _updateQuery = query.Query.Clone();
        _updateQuery.AsDelete();

        Compiler mySqlCompiler = this.GetCompiler();
        SqlResult result = mySqlCompiler.Compile(_updateQuery);
        string sql = result.ToString();

        string topPart, wherePart;

        int whereIndex = sql.IndexOf("where", StringComparison.InvariantCultureIgnoreCase);
        if (whereIndex > -1)
        {
            topPart = sql.Substring(0, whereIndex);
            wherePart = sql.Substring(whereIndex);
        }
        else
        {
            topPart = sql;
            wherePart = null;
        }

        //Add output
        string outputPart = " OUTPUT DELETED.Id ";
        sql = topPart + outputPart + wherePart;
        DataTable table = await this.Connection.Execute(sql);

        EntityUpdateResult uResult = new EntityUpdateResult();
        foreach (DataRow row in table.Rows)
        {
            long id = row.To<long>("Id");
            uResult.Modified(id);
        }

        return uResult;
    }


    public Task<IEntityUpdateResult> BulkUpdate(IDbEntityMetadata em, IQueryUpdater query)
    {
        this.CheckConnection();

        SqlKata.Query _updateQuery = query.Query.Clone();
        _updateQuery.ClearComponent("select");

        switch (query.BulkOperationMode)
        {
            case DataUpdateType.Update:
                return this.BulkUpdateInternal(em, query);
            case DataUpdateType.Delete:
                return this.BulkDeleteInternal(em, query);
        }

        return this.BulkUpdateInternal(em, query);


    }

    public void Dispose()
    {
        this.Connection?.Dispose();
        this.Connection = null;
    }
}
