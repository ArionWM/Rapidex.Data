using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using static Rapidex.Data.Query.DbQueryBase;

namespace Rapidex.Data;

public enum OrderDirection
{
    Asc,
    Desc
}
public interface IDbCriteriaParser
{
    bool IsYours(string filterOrSqlClause);

    IQueryCriteria Parse(IQueryCriteria query, string filterOrSqlClause);
}

public interface IDbCriteriaProvider
{
    void Check<T>(T query) where T : IQueryCriteria;
}


public interface IQueryBase
{
    SqlKata.Query Query { get; set; }
    string TableName { get; }
    string Alias { get; set; }

    IDbSchemaScope Schema { get; set; }
    IDbEntityMetadata EntityMetadata { get; set; }
    QueryMode Mode { get; }
    DataUpdateType BulkOperationMode { get; }

    void EnterUpdateMode();


    void SetSchema(IDbSchemaScope schema)
    {
        this.Schema = schema;
    }

    void Map(IDbEntityMetadata em)
    {
        this.EntityMetadata = em;
    }
}

public interface IQueryCriteria : IQueryBase
{
    IQueryCriteria Not(Action<IQueryCriteria> act);

    IQueryCriteria Eq(string field, object value);
    IQueryCriteria Like(string field, object value);
    /// <summary>
    /// Applies Like on every searchable text field of the entity, combined with Or.
    /// </summary>
    /// <param name="value">Like pattern. Use * as wildcard.</param>
    IQueryCriteria All(object value);
    IQueryCriteria In(string field, params object[] values);
    IQueryCriteria Between(string field, object value1, object value2);

    IQueryCriteria Gt(string field, object value);
    IQueryCriteria GtEq(string field, object value);
    IQueryCriteria Lt(string field, object value);
    IQueryCriteria LtEq(string field, object value);

    IQueryCriteria And(params Action<IQueryCriteria>[] acts);
    IQueryCriteria Or(params Action<IQueryCriteria>[] acts);

    IQueryCriteria Nested(string referenceField, Action<IQueryCriteria> nestedCriteria);
    IQueryCriteria Nested(string entityAFieldName, string entityBFieldName, IDbEntityMetadata referenceEntityMetadata, Action<IQueryCriteria> nestedCriteria);


    //IQueryCriteria Releated(string releatedField, IEntity parentEntity, Action<IQueryCriteria> additionalCriteria = null);

}

public interface IQueryPager : IQueryCriteria
{
    IPaging Paging { get; set; }
    IQueryPager Page(long pageSize, long skip, bool includeTotalCount = true);
    IQueryPager ClearPagingAndLimit();
    IQueryPager Limit(long limit);
}

public class OrderInfo
{
    public string FieldOrExpression { get; set; }
    public OrderDirection Direction { get; set; }

    public OrderInfo()
    {

    }

    public OrderInfo(string fieldOrExpression, OrderDirection direction)
    {
        this.FieldOrExpression = fieldOrExpression;
        this.Direction = direction;
    }
}

public class OrderCollection : List<OrderInfo>
{
    public OrderCollection()
    {

    }

    public OrderCollection(params OrderInfo[] orders)
    {
        this.AddRange(orders);
    }
}

public interface IQueryOrder : IQueryPager
{
    OrderCollection Order { get; set; }
    IQueryOrder OrderBy(OrderDirection direction, params string[] fields);
}

public interface IQueryLoader : IQueryOrder, ICloneable
{
    bool ForceUseQueryCache { get; }

    bool ForceSkipQueryCache { get; }

    /// <summary>
    /// If entity metadata has EnableQueryCache = true, query cache will be used.
    /// If entity metadata has EnableQueryCache = false, first use query cache will not be used, but next calls will use query cache is called (With UseQueryCache()).
    /// </summary>
    /// <returns></returns>
    IQueryLoader UseQueryCache();

    IQueryLoader SkipQueryCache();
    Task<IEntityLoadResult> Load();
    Task<ILoadResult<DataRow>> LoadPartial(params string[] fields); //Şimdilik DataRow dönsün
    Task<IEntity> First();
    Task<ILoadResult<DbEntityId>> GetIds();
    IQueryLoader CheckFilters();
}

public interface IQueryLoader<T> : IQueryLoader, IQueryBase where T : IConcreteEntity
{

    new Task<IEntityLoadResult<T>> Load();

    new Task<T> Find(long id);

    new Task<T> First();

}

public interface IQueryAggregate : IQueryLoader
{
    Task<bool> Exist();
    Task<long> Count();
    Task<object> Sum(string field);
    Task<object> Min(string field);
    Task<object> Max(string field);
    Task<object> Avg(string field);
}

public interface IQueryUpdater : IQueryCriteria
{
    ObjDictionary UpdateData { get; }
    void Update(IDbDataModificationScope workScope, IDictionary<string, object> data);
    //TODO: IDbDataModificationScope üzerinden çağırıldığında IDbDataModificationScope workScope parametresine gerek yok. 
    void Delete(IDbDataModificationScope workScope);
}

public interface IQuery : IQueryBase, IQueryCriteria, IQueryPager, IQueryOrder, IQueryLoader, IQueryAggregate, IQueryUpdater, ICloneable
{
    //new IQuery Add(IDbCriteria criteria);

    new IQuery Not(Action<IQueryCriteria> act);

    new IQuery Eq(string field, object value);
    new IQuery Like(string field, object value);
    new IQuery All(object value);
    new IQuery In(string field, params object[] values);
    new IQuery Between(string field, object value1, object value2);




    new IQuery Gt(string field, object value);
    new IQuery GtEq(string field, object value);
    new IQuery Lt(string field, object value);
    new IQuery LtEq(string field, object value);



    new IQuery And(params Action<IQueryCriteria>[] acts);
    new IQuery Or(params Action<IQueryCriteria>[] acts);

    new IQuery Nested(string referenceField, Action<IQueryCriteria> nestedCriteria);
    new IQuery Nested(string entityAFieldName, string entityBFieldName, IDbEntityMetadata referenceEntityMetadata, Action<IQueryCriteria> nestedCriteria);

    //new IQuery Releated(string releatedField, IEntity parentEntity, Action<IQueryCriteria> additionalCriteria = null);

    new IQuery OrderBy(OrderDirection direction, params string[] fields);
    new IQuery Page(long pageSize, long skip, bool includeTotalCount = true);
    new IQuery Limit(long limit);
    new IQuery ClearPagingAndLimit();

    new IQuery EnterUpdateMode();
    new IQuery UseQueryCache();
    new IQuery SkipQueryCache();

}

public interface IQuery<T> : IQuery, IQueryLoader<T> where T : IConcreteEntity
{
    //new IQuery<T> Add(IDbCriteria criteria);

    new IQuery<T> Not(Action<IQueryCriteria> act);

    new IQuery<T> Eq(string field, object value);
    new IQuery<T> Like(string field, object value);
    new IQuery<T> All(object value);
    new IQuery<T> In(string field, params object[] values);
    new IQuery<T> Between(string field, object value1, object value2);




    /// <summary>
    /// field > value
    /// </summary>
    /// <param name="field"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    new IQuery<T> Gt(string field, object value);

    /// <summary>
    /// field >= value
    /// </summary>
    /// <param name="field"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    new IQuery<T> GtEq(string field, object value);

    /// <summary>
    /// field < value
    /// </summary>
    /// <param name="field"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    new IQuery<T> Lt(string field, object value);

    /// <summary>
    /// field <= value
    /// </summary>
    /// <param name="field"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    new IQuery<T> LtEq(string field, object value);



    new IQuery<T> And(params Action<IQueryCriteria>[] acts);
    new IQuery<T> Or(params Action<IQueryCriteria>[] acts);

    new IQuery<T> Nested(string referenceField, Action<IQueryCriteria> nestedCriteria);
    new IQuery<T> Nested(string entityAFieldName, string entityBFieldName, IDbEntityMetadata referenceEntityMetadata, Action<IQueryCriteria> nestedCriteria);


    //new IQuery<T> Releated(string releatedField, IEntity parentEntity, Action<IQueryCriteria> additionalCriteria = null);


    new IQuery<T> OrderBy(OrderDirection direction, params string[] fields);
    new IQuery<T> Page(long pageSize, long skip, bool includeTotalCount = true);
    new IQuery<T> Limit(long limit);
    //TODO: Limit / Top (IncludeTotalItemCount: false)
    new IQuery<T> ClearPagingAndLimit();
    new IQuery<T> EnterUpdateMode();
    new IQuery<T> UseQueryCache();
    new IQuery<T> SkipQueryCache();
}
