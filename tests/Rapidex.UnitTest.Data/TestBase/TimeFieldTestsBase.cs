using Rapidex.UnitTest.Data.TestContent;

namespace Rapidex.UnitTest.Data.TestBase;

public abstract class TimeFieldTestsBase<T> : DbDependedTestsBase<T> where T : IDbProvider
{
    protected TimeFieldTestsBase(EachTestClassIsolatedFixtureFactory<DbWithProviderFixture<T>> factory) : base(factory)
    {
    }

    [Fact]
    public virtual void Time_01_Metadata()
    {
        this.Fixture.ClearCaches();

        var db = Database.Dbs.Db();
        db.Metadata.AddIfNotExist<ConcreteEntityWithTimeFields>();

        IDbEntityMetadata em = db.Metadata.Get<ConcreteEntityWithTimeFields>();
        Assert.Equal(typeof(TimeOnly), em.Fields["OpensAt"].Type);
        Assert.Equal(typeof(TimeOnly), em.Fields["OpensAt"].BaseType);
        Assert.Equal(DbFieldType.Time, em.Fields["OpensAt"].DbType);
        Assert.Equal("time", em.Fields["OpensAt"].TypeName);

        Assert.Equal(typeof(TimeOnly), em.Fields["ClosesAt"].Type);
        Assert.Equal(DbFieldType.Time, em.Fields["ClosesAt"].DbType);

        Assert.Equal(typeof(TimeSpan), em.Fields["Duration"].Type);
        Assert.Equal(typeof(TimeSpan), em.Fields["Duration"].BaseType);
        Assert.Equal(DbFieldType.Int64, em.Fields["Duration"].DbType);
        Assert.Equal("timespan", em.Fields["Duration"].TypeName);
    }

    [Fact]
    public virtual void Time_02_SaveAndLoad()
    {
        this.Fixture.ClearCaches();

        var db = Database.Dbs.Db();
        db.ReAddReCreate<ConcreteEntityWithTimeFields>();

        TimeOnly opensAt = new TimeOnly(9, 0, 0);
        TimeOnly closesAt = new TimeOnly(18, 30, 15);
        TimeSpan duration = TimeSpan.FromHours(30) + TimeSpan.FromMinutes(5);
        TimeSpan optionalDuration = TimeSpan.FromMinutes(45);

        using (var work = db.BeginWork())
        {
            ConcreteEntityWithTimeFields entity = work.New<ConcreteEntityWithTimeFields>();
            entity.Name = "Shift 01";
            entity.OpensAt = opensAt;
            entity.ClosesAt = closesAt;
            entity.Duration = duration;
            entity.OptionalDuration = optionalDuration;
            entity.Save();
            work.CommitChanges();
        }

        ConcreteEntityWithTimeFields loaded = db.GetQuery<ConcreteEntityWithTimeFields>().First().Result;
        Assert.Equal("Shift 01", loaded.Name);
        Assert.Equal(opensAt, loaded.OpensAt);
        Assert.Equal(closesAt, loaded.ClosesAt);
        Assert.Equal(duration, loaded.Duration);
        Assert.Equal(optionalDuration, loaded.OptionalDuration);

        TimeOnly updatedOpensAt = new TimeOnly(10, 45, 0);
        TimeSpan updatedDuration = TimeSpan.FromHours(3);
        using (var work = db.BeginWork())
        {
            loaded.OpensAt = updatedOpensAt;
            loaded.Duration = updatedDuration;
            loaded.Save();
            work.CommitChanges();
        }

        ConcreteEntityWithTimeFields updated = db.Find<ConcreteEntityWithTimeFields>(loaded.Id).Result;
        Assert.Equal(updatedOpensAt, updated.OpensAt);
        Assert.Equal(updatedDuration, updated.Duration);
    }

    [Fact]
    public virtual void Time_03_MidnightAndNull()
    {
        this.Fixture.ClearCaches();

        var db = Database.Dbs.Db();
        db.ReAddReCreate<ConcreteEntityWithTimeFields>();

        using (var work = db.BeginWork())
        {
            ConcreteEntityWithTimeFields entity = work.New<ConcreteEntityWithTimeFields>();
            entity.Name = "Midnight";
            entity.OpensAt = TimeOnly.MinValue;
            entity.ClosesAt = null;
            entity.Duration = TimeSpan.Zero;
            entity.OptionalDuration = null;
            entity.Save();
            work.CommitChanges();
        }

        ConcreteEntityWithTimeFields loaded = db.GetQuery<ConcreteEntityWithTimeFields>().First().Result;
        Assert.Equal(TimeOnly.MinValue, loaded.OpensAt);
        Assert.Null(loaded.ClosesAt);
        Assert.Equal(TimeSpan.Zero, loaded.Duration);
        Assert.Null(loaded.OptionalDuration);
    }

    [Fact]
    public virtual void Time_04_QueryByTimeAndDuration()
    {
        this.Fixture.ClearCaches();

        var db = Database.Dbs.Db();
        db.ReAddReCreate<ConcreteEntityWithTimeFields>();

        using (var work = db.BeginWork())
        {
            ConcreteEntityWithTimeFields morning = work.New<ConcreteEntityWithTimeFields>();
            morning.Name = "Morning";
            morning.OpensAt = new TimeOnly(8, 0, 0);
            morning.Duration = TimeSpan.FromHours(4);
            morning.Save();

            ConcreteEntityWithTimeFields evening = work.New<ConcreteEntityWithTimeFields>();
            evening.Name = "Evening";
            evening.OpensAt = new TimeOnly(18, 0, 0);
            evening.Duration = TimeSpan.FromHours(8);
            evening.Save();

            work.CommitChanges();
        }

        long morningCount = db.GetQuery<ConcreteEntityWithTimeFields>().Eq("OpensAt", new TimeOnly(8, 0, 0)).Count().Result;
        Assert.Equal(1, morningCount);

        long afterNoonCount = db.GetQuery<ConcreteEntityWithTimeFields>().Gt("OpensAt", new TimeOnly(12, 0, 0)).Count().Result;
        Assert.Equal(1, afterNoonCount);

        long longShiftCount = db.GetQuery<ConcreteEntityWithTimeFields>().GtEq("Duration", TimeSpan.FromHours(8)).Count().Result;
        Assert.Equal(1, longShiftCount);
    }

    [Fact]
    public virtual void Time_05_FilterText()
    {
        this.Fixture.ClearCaches();

        var db = Database.Dbs.Db();
        db.ReAddReCreate<ConcreteEntityWithTimeFields>();

        using (var work = db.BeginWork())
        {
            ConcreteEntityWithTimeFields entity = work.New<ConcreteEntityWithTimeFields>();
            entity.Name = "Filter";
            entity.OpensAt = new TimeOnly(9, 15, 0);
            entity.Duration = TimeSpan.FromHours(2);
            entity.Save();
            work.CommitChanges();
        }

        FilterTextParser parser = new FilterTextParser();
        var query = db.GetQuery<ConcreteEntityWithTimeFields>();
        parser.Parse(query, "OpensAt='09:15:00'");
        long count = query.Count().Result;
        Assert.Equal(1, count);

        query = db.GetQuery<ConcreteEntityWithTimeFields>();
        parser.Parse(query, "Duration='02:00:00'");
        count = query.Count().Result;
        Assert.Equal(1, count);
    }

    [Fact]
    public virtual void Time_06_JsonDefinitionAndStringAssignment()
    {
        this.Fixture.ClearCaches();

        var db = Database.Dbs.Db();
        string json = """
            {
              "type": "EntityDefinition",
              "name": "JsonTimeEntity01",
              "fields": [
                { "name": "Name", "type": "string" },
                { "name": "OpensAt", "type": "time" },
                { "name": "Duration", "type": "timespan" }
              ]
            }
            """;

        db.Metadata.AddJson(json);
        IDbEntityMetadata em = db.Metadata.Get("JsonTimeEntity01");
        db.Structure.DropEntity(em);
        db.Structure.ApplyEntityStructure(em);
        Assert.Equal(typeof(TimeOnly), em.Fields["OpensAt"].Type);
        Assert.Equal(DbFieldType.Time, em.Fields["OpensAt"].DbType);
        Assert.Equal(typeof(TimeSpan), em.Fields["Duration"].Type);
        Assert.Equal(DbFieldType.Int64, em.Fields["Duration"].DbType);

        using (var work = db.BeginWork())
        {
            IEntity entity = work.New("JsonTimeEntity01");
            entity.SetValue("Name", "Json");
            entity.SetValue("OpensAt", "09:00");
            entity.SetValue("Duration", "01:30:00");
            entity.Save();
            work.CommitChanges();
        }

        IEntity loaded = db.GetQuery(em).First().Result;
        Assert.Equal(new TimeOnly(9, 0, 0), loaded.GetValue("OpensAt").As<TimeOnly>());
        Assert.Equal(TimeSpan.FromMinutes(90), loaded.GetValue("Duration").As<TimeSpan>());
    }
}
