using SqlKata;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Rapidex.Data.Query
{
    internal class DbQuery : DbQueryAggregate, IQuery
    {
        public ObjDictionary UpdateData { get; internal set; }

        public DbQuery(IDbSchemaScope schema, IDbEntityMetadata em, int aliasNo = 0) : base(schema, em, aliasNo)
        {
        }

        IQuery IQuery.And(params Action<IQueryCriteria>[] acts)
        {
            return (IQuery)base.And(acts);

        }

        IQuery IQuery.Between(string field, object value1, object value2)
        {
            return (IQuery)base.Between(field, value1, value2);

        }

        IQuery IQuery.Eq(string field, object value)
        {
            return (IQuery)base.Eq(field, value);
        }

        IQuery IQuery.Gt(string field, object value)
        {
            return (IQuery)base.Gt(field, value);
        }

        IQuery IQuery.GtEq(string field, object value)
        {
            return (IQuery)base.GtEq(field, value);
        }

        IQuery IQuery.In(string field, params object[] values)
        {
            return (IQuery)base.In(field, values);
        }

        IQuery IQuery.Like(string field, object value)
        {
            return (IQuery)base.Like(field, value);
        }

        IQuery IQuery.All(object value)
        {
            return (IQuery)base.All(value);
        }

        IQuery IQuery.Lt(string field, object value)
        {
            return (IQuery)base.Lt(field, value);

        }

        IQuery IQuery.LtEq(string field, object value)
        {
            return (IQuery)base.LtEq(field, value);

        }

        IQuery IQuery.Nested(string referenceField, Action<IQueryCriteria> nestedCriteria)
        {
            return (IQuery)base.Nested(referenceField, nestedCriteria);
        }

        IQuery IQuery.Nested(string entityAFieldName, string entityBFieldName, IDbEntityMetadata referenceEntityMetadata, Action<IQueryCriteria> nestedCriteria)
        {
            return (IQuery)base.Nested(entityAFieldName, entityBFieldName, referenceEntityMetadata, nestedCriteria);
        }

        //IQuery IQuery.Releated(string releatedField, IEntity parentEntity, Action<IQueryCriteria> additionalCriteria = null)
        //{
        //    return (IQuery)base.Releated(releatedField, parentEntity, additionalCriteria);
        //}

        IQuery IQuery.Not(Action<IQueryCriteria> act)
        {
            return (IQuery)base.Not(act);
        }

        IQuery IQuery.Or(params Action<IQueryCriteria>[] acts)
        {
            return (IQuery)base.Or(acts);
        }

        public override object Clone()
        {
            IQuery newQuery = (IQuery)base.Clone();
            return newQuery;
        }

        IQuery IQuery.OrderBy(OrderDirection direction, params string[] fields)
        {
            return (IQuery)base.OrderBy(direction, fields);

        }

        IQuery IQuery.Page(long pageSize, long skip, bool includeTotalCount)
        {
            return (IQuery)base.Page(pageSize, skip, includeTotalCount);
        }


        IQuery IQuery.Limit(long limit)
        {
            return (IQuery)base.Limit(limit);
        }

        IQuery IQuery.ClearPagingAndLimit()
        {
            return (IQuery)base.ClearPagingAndLimit();
        }

        public void Update(IDbDataModificationScope workScope, IDictionary<string, object> data)
        {
            if (this.Mode != QueryMode.BulkUpdate)
                throw new InvalidOperationException("Query is not in update mode");

            this.BulkOperationMode = DataUpdateType.Update;

            workScope.CheckActive();

            this.UpdateData = new ObjDictionary();

            this.Alias = null;
            this.Query.QueryAlias = null;
            this.Query.ClearComponent("from");
            this.Query.From(this.TableName);

            foreach (string fieldName in data.Keys)
            {
                if (!this.EntityMetadata.Fields.ContainsKey(fieldName))
                    throw new InvalidOperationException($"Field '{fieldName}' not found in entity '{this.EntityMetadata.Name}'");

                IDbFieldMetadata fm = this.EntityMetadata.Fields[fieldName];

                if (!fm.IsPersisted)
                    throw new InvalidOperationException($"Field '{fieldName}' is not persisted in entity '{this.EntityMetadata.Name}'");

                object rawValue = data[fieldName];
                object lowerValue = rawValue.EnsureLowerValue();

                string _fieldName = this.Schema.Structure.CheckObjectName(fieldName);

                this.UpdateData.Add(_fieldName, lowerValue);
            }

            workScope.Add(this);
        }

        public void Delete(IDbDataModificationScope workScope)
        {
            if (this.Mode != QueryMode.BulkUpdate)
                throw new InvalidOperationException("Query is not in update mode");

            this.BulkOperationMode = DataUpdateType.Delete;

            workScope.CheckActive();

            this.Alias = null;
            this.Query.QueryAlias = null;
            this.Query.ClearComponent("from");
            this.Query.From(this.TableName);
            this.Query.AsDelete();

            this.Query.Clauses.RemoveAll(c => c.Component == "select" || c.Component == "insert" || c.Component == "update");
            if (!this.Query.Clauses.Any(c => c.Component == "where"))
                throw new InvalidOperationException("Delete query should have where clause, use criteria to specify delete condition");

            workScope.Add(this);
        }

        public new IQuery EnterUpdateMode()
        {
            base.EnterUpdateMode();
            return this;
        }

        public new IQuery UseQueryCache()
        {
            base.UseQueryCache();
            return this;
        }

        public new IQuery SkipQueryCache()
        {
            base.SkipQueryCache();
            return this;
        }
    }

    internal class Query<T> : DbQuery, IQuery<T> where T : IConcreteEntity
    {
        public Query(IDbSchemaScope schema)
            : base(schema, schema.ParentDbScope.Metadata.Get<T>().NotNull($"'{typeof(T).Name}' metadata not found"))
        {
        }

        public Query(IDbSchemaScope schema, IDbEntityMetadata em, int aliasNo) : base(schema, em, aliasNo)
        {
        }

        public new async Task<T> Find(long id)
        {
            return await this.Schema.Find<T>(id);
        }



        IQuery<T> IQuery<T>.And(params Action<IQueryCriteria>[] acts)
        {
            return (IQuery<T>)base.And(acts);
        }

        IQuery<T> IQuery<T>.Between(string field, object value1, object value2)
        {
            return (IQuery<T>)base.Between(field, value1, value2);
        }

        IQuery<T> IQuery<T>.Eq(string field, object value)
        {
            return (IQuery<T>)base.Eq(field, value);
        }

        async Task<T> IQueryLoader<T>.First()
        {
            return (T)await base.First();
        }

        /// <summary>
        /// field > value
        /// </summary>
        /// <param name="field"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        IQuery<T> IQuery<T>.Gt(string field, object value)
        {
            return (IQuery<T>)base.Gt(field, value);
        }

        /// <summary>
        /// field >= value
        /// </summary>
        /// <param name="field"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        IQuery<T> IQuery<T>.GtEq(string field, object value)
        {
            return (IQuery<T>)base.GtEq(field, value);
        }

        IQuery<T> IQuery<T>.In(string field, params object[] values)
        {
            return (IQuery<T>)base.In(field, values);
        }

        IQuery<T> IQuery<T>.Like(string field, object value)
        {
            return (IQuery<T>)base.Like(field, value);
        }

        IQuery<T> IQuery<T>.All(object value)
        {
            return (IQuery<T>)base.All(value);
        }

        async Task<IEntityLoadResult<T>> IQueryLoader<T>.Load()
        {
            IEntityLoadResult res = await base.Load();
            var lres = res.CastTo<T>();
            return lres;
        }

        /// <summary>
        /// field < value
        /// </summary>
        /// <param name="field"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        IQuery<T> IQuery<T>.Lt(string field, object value)
        {
            return (IQuery<T>)base.Lt(field, value);
        }

        /// <summary>
        /// field <= value
        /// </summary>
        /// <param name="field"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        IQuery<T> IQuery<T>.LtEq(string field, object value)
        {
            return (IQuery<T>)base.LtEq(field, value);
        }

        IQuery<T> IQuery<T>.Nested(string referenceField, Action<IQueryCriteria> nestedCriteria)
        {
            return (IQuery<T>)base.Nested(referenceField, nestedCriteria);
        }

        IQuery<T> IQuery<T>.Nested(string entityAFieldName, string entityBFieldName, IDbEntityMetadata refEm, Action<IQueryCriteria> nestedCriteria)
        {
            return (IQuery<T>)base.Nested(entityAFieldName, entityBFieldName, refEm, nestedCriteria);
        }

        //IQuery<T> IQuery<T>.Releated(string releatedField, IEntity parentEntity, Action<IQueryCriteria> additionalCriteria = null)
        //{
        //    return (IQuery<T>)base.Releated(releatedField, parentEntity, additionalCriteria);
        //}

        IQuery<T> IQuery<T>.Not(Action<IQueryCriteria> act)
        {
            return (IQuery<T>)base.Not(act);
        }

        IQuery<T> IQuery<T>.Or(params Action<IQueryCriteria>[] acts)
        {
            return (IQuery<T>)base.Or(acts);
        }

        IQuery<T> IQuery<T>.OrderBy(OrderDirection direction, params string[] fields)
        {
            return (IQuery<T>)base.OrderBy(direction, fields);
        }

        IQuery<T> IQuery<T>.Page(long pageSize, long skip, bool includeTotalCount = true)
        {
            return (IQuery<T>)base.Page(pageSize, skip);
        }

        IQuery<T> IQuery<T>.Limit(long limit)
        {
            return (IQuery<T>)base.Limit(limit);
        }

        IQuery<T> IQuery<T>.ClearPagingAndLimit()
        {
            return (IQuery<T>)base.ClearPagingAndLimit();
        }

        public new IQuery<T> EnterUpdateMode()
        {
            base.EnterUpdateMode();
            return this;
        }

        public new IQuery<T> UseQueryCache()
        {
            base.UseQueryCache();
            return this;
        }

        public new IQuery<T> SkipQueryCache()
        {
            base.SkipQueryCache();
            return this;
        }




    }
}

