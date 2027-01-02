using Rapidex.Data.Query;
using Rapidex.UnitTest.Data.TestContent;
using Superpower;



namespace Rapidex.UnitTest.Data;

public class FilterProcessingTests : DbDependedTestsBase<DbSqlServerProvider>
{
	internal FilterTextParser CriteriaParser { get; }

	public FilterProcessingTests(EachTestClassIsolatedFixtureFactory<DbWithProviderFixture<DbSqlServerProvider>> factory) : base(factory)
	{
		this.CriteriaParser = new FilterTextParser();
	}

	[Fact]
	public void FilterParser_01()
	{
		//[FromKeyedServices(Rapidex.Common.ENV)] SimpleFlatCriteriaParser criteriaParser
		//this.Fixture.ClearCaches();

		var db = Database.Dbs.Db();

		db.Metadata.AddIfNotExist<ConcreteEntityForFilterTest>();
		db.Structure.ApplyEntityStructure<ConcreteEntityForFilterTest>();

		var query = db.GetQuery<ConcreteEntityForFilterTest>();

		//------------------------------------------------------------------------------
		string filter = "Name=abc12";
		var criteria = CriteriaParser.Parse(query, filter);

		IEnumerable<SqlKata.BasicCondition> conditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		SqlKata.BasicCondition cond01 = conditions.First();
		Assert.Contains(".Name", cond01.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("=", cond01.Operator);
		Assert.Equal("abc12", cond01.Value);

		//------------------------------------------------------------------------------
        //Like
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Address~addr1*";
		criteria = CriteriaParser.Parse(query, filter);

		conditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		SqlKata.BasicCondition cond02 = conditions.First();

		Assert.Contains(".Address", cond02.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("like", cond02.Operator);
		Assert.Equal("addr1%", cond02.Value);

		//------------------------------------------------------------------------------
		//NotLike with !~ operator
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Address!~addr1*";
		criteria = CriteriaParser.Parse(query, filter);

		var nestedCondition_notlike1 = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
		Assert.NotEmpty(nestedCondition_notlike1);
		Assert.Single(nestedCondition_notlike1);

		conditions = nestedCondition_notlike1.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		SqlKata.BasicCondition cond02_notlike1 = conditions.First();
		Assert.Contains(".Address", cond02_notlike1.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("like", cond02_notlike1.Operator);
		Assert.Equal("addr1%", cond02_notlike1.Value);

		//------------------------------------------------------------------------------
		//NotLike with notlike keyword
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Address notlike addr1*";
		criteria = CriteriaParser.Parse(query, filter);

		var nestedCondition_notlike2 = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
		Assert.NotEmpty(nestedCondition_notlike2);
		Assert.Single(nestedCondition_notlike2);

		conditions = nestedCondition_notlike2.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		SqlKata.BasicCondition cond02_notlike2 = conditions.First();
		Assert.Contains(".Address", cond02_notlike2.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("like", cond02_notlike2.Operator);
		Assert.Equal("addr1%", cond02_notlike2.Value);


		//------------------------------------------------------------------------------
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Age > 18 & Name like myName*";
		criteria = CriteriaParser.Parse(query, filter);

		var nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
		Assert.NotEmpty(nestedCondition);
		Assert.Single(nestedCondition);

		conditions = nestedCondition.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Equal(2, conditions.Count());

		SqlKata.BasicCondition cond02_1 = conditions.ElementAt(0);
		SqlKata.BasicCondition cond02_2 = conditions.ElementAt(1);

		Assert.Contains(".Age", cond02_1.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal(">", cond02_1.Operator);
		Assert.Equal("18", cond02_1.Value);

		Assert.Contains(".Name", cond02_2.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("like", cond02_2.Operator);
		Assert.Equal("myName%", cond02_2.Value);




		//------------------------------------------------------------------------------
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "(Name=abc12) & ((Date>today) | (date=null))";
		criteria = CriteriaParser.Parse(query, filter);

		nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
		Assert.NotEmpty(nestedCondition);
		Assert.Single(nestedCondition);

		//Two conditions 1: basic, 2: nested
		conditions = nestedCondition.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		var nestedCondition2 = nestedCondition.First().Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
		Assert.NotEmpty(nestedCondition);
		Assert.Single(nestedCondition);

		var conditions2 = nestedCondition2.First().Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
		Assert.NotEmpty(conditions2);
		Assert.Equal(2, conditions2.Count());


		SqlKata.BasicCondition cond03_1 = conditions.ElementAt(0);

		SqlKata.BasicCondition cond03_2_1 = conditions2.First().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>().FirstOrDefault();
		SqlKata.NullCondition cond03_2_2 = conditions2.Last().Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>().FirstOrDefault();
		Assert.NotNull(cond03_2_1);
		Assert.NotNull(cond03_2_2);

		Assert.Contains(".Name", cond03_1.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("=", cond03_1.Operator);
		Assert.Equal("abc12", cond03_1.Value);

		Assert.Contains(".Date", cond03_2_1.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal(">", cond03_2_1.Operator);
		Assert.IsType<string>(cond03_2_1.Value);
		Assert.True(DateTimeOffset.TryParse((string)cond03_2_1.Value, out DateTimeOffset _));

		Assert.Contains(".date", cond03_2_2.Column, StringComparison.InvariantCultureIgnoreCase);
		//Assert.Equal("=", cond03_2_2.Operator);
		//Assert.Equal("null", cond03_2_2.Value);


		//------------------------------------------------------------------------------
		//Enumerations
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "ContactType=Department";
		criteria = CriteriaParser.Parse(query, filter);

		conditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		SqlKata.BasicCondition cond04 = conditions.First();
		Assert.Contains(".ContactType", cond04.Column, StringComparison.InvariantCultureIgnoreCase);
		Assert.Equal("=", cond04.Operator);
		Assert.Equal(2L, cond04.Value);

		//------------------------------------------------------------------------------
		//Null
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Name=null";
		criteria = CriteriaParser.Parse(query, filter);

		var nullConditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>();
		Assert.NotEmpty(nullConditions);
		Assert.Single(nullConditions);

		SqlKata.NullCondition cond05 = nullConditions.First();
		Assert.Contains(".Name", cond05.Column, StringComparison.InvariantCultureIgnoreCase);
		//Assert.Equal("=", cond05.Operator);
		//Assert.Equal(2L, cond05.Value);

		//------------------------------------------------------------------------------
		//Caption -> Name
		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Caption=abc";
		criteria = CriteriaParser.Parse(query, filter);

		conditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
		Assert.NotEmpty(conditions);
		Assert.Single(conditions);

		SqlKata.BasicCondition cond06 = conditions.First();
		Assert.Contains(".Name", cond06.Column, StringComparison.InvariantCultureIgnoreCase);
        //Assert.Equal("=", cond06.Operator);
        //Assert.Equal(2L, cond06.Value);

        //------------------------------------------------------------------------------
        //between
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Age between 18 and 25";
        criteria = CriteriaParser.Parse(query, filter);

        nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        Assert.NotEmpty(nestedCondition);
        Assert.Single(nestedCondition);

        conditions = nestedCondition.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
        Assert.NotEmpty(conditions);
        Assert.Equal(2, conditions.Count());

        SqlKata.BasicCondition cond07_1 = conditions.ElementAt(0);
        SqlKata.BasicCondition cond07_2 = conditions.ElementAt(1);

        Assert.Contains(".Age", cond07_1.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal(">=", cond07_1.Operator);
        Assert.Equal("18", cond07_1.Value);

        Assert.Contains(".Age", cond07_2.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal("<=", cond07_2.Operator);
        Assert.Equal("25", cond07_2.Value);

        //------------------------------------------------------------------------------

        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Date between '2025-01-01' and '2025-12-31'";
        criteria = CriteriaParser.Parse(query, filter);


        nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        Assert.NotEmpty(nestedCondition);
        Assert.Single(nestedCondition);

        conditions = nestedCondition.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
        Assert.NotEmpty(conditions);
        Assert.Equal(2, conditions.Count());

        SqlKata.BasicCondition cond08_1 = conditions.ElementAt(0);
        SqlKata.BasicCondition cond08_2 = conditions.ElementAt(1);

        Assert.Contains(".Date", cond08_1.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal(">=", cond08_1.Operator);
        Assert.Equal("2025-01-01", cond08_1.Value);

        Assert.Contains(".Date", cond08_2.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal("<=", cond08_2.Operator);
        Assert.Equal("2025-12-31", cond08_2.Value);

        //------------------------------------------------------------------------------
        //Quoted string with spaces
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Name='Alice Smith'";
        criteria = CriteriaParser.Parse(query, filter);

        conditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
        Assert.NotEmpty(conditions);
        Assert.Single(conditions);

        SqlKata.BasicCondition cond09 = conditions.First();
        Assert.Contains(".Name", cond09.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal("=", cond09.Operator);
        Assert.Equal("Alice Smith", cond09.Value);

        //------------------------------------------------------------------------------
        //Mixed quoted and unquoted
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Name='Alice' and Age>18";
        criteria = CriteriaParser.Parse(query, filter);

        nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        Assert.NotEmpty(nestedCondition);
        Assert.Single(nestedCondition);

        conditions = nestedCondition.FirstOrDefault().Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
        Assert.NotEmpty(conditions);
        Assert.Equal(2, conditions.Count());

        SqlKata.BasicCondition cond10_1 = conditions.ElementAt(0);
        SqlKata.BasicCondition cond10_2 = conditions.ElementAt(1);

        Assert.Contains(".Name", cond10_1.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal("=", cond10_1.Operator);
        Assert.Equal("Alice", cond10_1.Value);

        Assert.Contains(".Age", cond10_2.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal(">", cond10_2.Operator);
        Assert.Equal("18", cond10_2.Value);

        //------------------------------------------------------------------------------
        //Quoted string with Url encoded spaces
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Name=Alice%20Smith";
        criteria = CriteriaParser.Parse(query, filter);

        conditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.BasicCondition).Cast<SqlKata.BasicCondition>();
        Assert.NotEmpty(conditions);
        Assert.Single(conditions);

        SqlKata.BasicCondition cond11 = conditions.First();
        Assert.Contains(".Name", cond11.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal("=", cond11.Operator);
        Assert.Equal("Alice Smith", cond11.Value);

        //------------------------------------------------------------------------------
        //NotIn with !: operator
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Age !: 18,25,30";
        criteria = CriteriaParser.Parse(query, filter);

        nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        Assert.NotEmpty(nestedCondition);
        Assert.Single(nestedCondition);

        //// NotIn creates a nested NOT condition with an IN clause inside
        //var notInNestedQuery = nestedCondition.First().Query;
        //var notInClauses = notInNestedQuery.Clauses.Where(cl => cl is SqlKata.InCondition<SqlKata.Query>).Cast<SqlKata.InCondition<SqlKata.Query>>();
        //Assert.NotEmpty(notInClauses);
        //Assert.Single(notInClauses);

        //------------------------------------------------------------------------------
        //In test for comparison - inspect clause types
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Age in 18,25,30";
        criteria = CriteriaParser.Parse(query, filter);

        // Check what type of clause is created
        //var allClauses = criteria.Query.Clauses.ToList();
        //Assert.NotEmpty(allClauses);
        //// Just verify that something was created
        //Assert.True(allClauses.Count > 0);

        //------------------------------------------------------------------------------
        //NotIn with notin keyword  
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Age notin 18,25,30";
        criteria = CriteriaParser.Parse(query, filter);

        //// NotIn creates a nested condition
        //nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        //Assert.NotEmpty(nestedCondition);
        //Assert.Single(nestedCondition);

        //------------------------------------------------------------------------------
        //Null check with "is null"
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Name isnull";
        criteria = CriteriaParser.Parse(query, filter);

        nullConditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>();
        Assert.NotEmpty(nullConditions);
        Assert.Single(nullConditions);

        SqlKata.NullCondition cond12 = nullConditions.First();
        Assert.Contains(".Name", cond12.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.False(cond12.IsNot);

        //------------------------------------------------------------------------------
        //Null check with "Address isnull"
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Address isnull";
        criteria = CriteriaParser.Parse(query, filter);

        nullConditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>();
        Assert.NotEmpty(nullConditions);
        Assert.Single(nullConditions);

        SqlKata.NullCondition cond13 = nullConditions.First();
        Assert.Contains(".Address", cond13.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.False(cond13.IsNot);

        //------------------------------------------------------------------------------
        //Not null check with "isnotnull"
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Name isnotnull";
        criteria = CriteriaParser.Parse(query, filter);

        nullConditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>();
        Assert.NotEmpty(nullConditions);
        Assert.Single(nullConditions);

        SqlKata.NullCondition cond14 = nullConditions.First();
        Assert.Contains(".Name", cond14.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.True(cond14.IsNot);

        //------------------------------------------------------------------------------
        //Not null check with "isnotnull"
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Address isnotnull";
        criteria = CriteriaParser.Parse(query, filter);

        nullConditions = criteria.Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>();
        Assert.NotEmpty(nullConditions);
        Assert.Single(nullConditions);

        SqlKata.NullCondition cond15 = nullConditions.First();
        Assert.Contains(".Address", cond15.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.True(cond15.IsNot);

        //------------------------------------------------------------------------------
        //Not null check with "!= null"
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "Name != null";
        criteria = CriteriaParser.Parse(query, filter);

        // != null creates a nested NOT condition with a null check inside
        nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        Assert.NotEmpty(nestedCondition);
        Assert.Single(nestedCondition);

        nullConditions = nestedCondition.First().Query.Clauses.Where(cl => cl is SqlKata.NullCondition).Cast<SqlKata.NullCondition>();
        Assert.NotEmpty(nullConditions);
        Assert.Single(nullConditions);

        SqlKata.NullCondition cond16 = nullConditions.First();
        Assert.Contains(".Name", cond16.Column, StringComparison.InvariantCultureIgnoreCase);

        //------------------------------------------------------------------------------
        //Combined null check in complex expression
        query = db.GetQuery<ConcreteEntityForFilterTest>();
        filter = "(Age>18) & (Name isnotnull)";
        criteria = CriteriaParser.Parse(query, filter);

        nestedCondition = criteria.Query.Clauses.Where(cl => cl is SqlKata.NestedCondition<SqlKata.Query>).Cast<SqlKata.NestedCondition<SqlKata.Query>>();
        Assert.NotEmpty(nestedCondition);
        Assert.Single(nestedCondition);

        var mixedClauses = nestedCondition.First().Query.Clauses.ToList();
        // The structure may vary, so just check that we have both types of conditions
        var basicCondInMix = mixedClauses.OfType<SqlKata.BasicCondition>().FirstOrDefault();
        var nullCondInMix = mixedClauses.OfType<SqlKata.NullCondition>().FirstOrDefault();

        Assert.NotNull(basicCondInMix);
        Assert.NotNull(nullCondInMix);

        Assert.Contains(".Age", basicCondInMix.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.Equal(">", basicCondInMix.Operator);
        Assert.Equal("18", basicCondInMix.Value);

        Assert.Contains(".Name", nullCondInMix.Column, StringComparison.InvariantCultureIgnoreCase);
        Assert.True(nullCondInMix.IsNot);

    }

    [Fact]
    public void FilterParser_02()
	{
		//this.Fixture.ClearCaches();

		var db = Database.Dbs.Db();
		db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest01>();
		db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest02>();

		db.Structure.DropEntity("ConcreteEntityForN2NTest01Junction");
		db.Structure.DropEntity<ConcreteEntityForN2NTest01>();
		db.Structure.DropEntity<ConcreteEntityForN2NTest02>();
		db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest01>();
		db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest02>();

		using var work = db.BeginWork();

		ConcreteEntityForN2NTest01 master01 = work.New<ConcreteEntityForN2NTest01>();
		master01.Name = "master01";
		master01.Save();

		ConcreteEntityForN2NTest02 detail01_01 = work.New<ConcreteEntityForN2NTest02>();
		detail01_01.Name = "detail01-01";
		detail01_01.Save();
		master01.Relation01.Add(detail01_01);

		//ConcreteEntityForN2NTest02 detail01_02 = database.New<ConcreteEntityForN2NTest02>();
		//detail01_02.Name = "detail01-02";
		//detail01_02.Save();
		//master01.Relation01.Add(detail01_02);


		ConcreteEntityForN2NTest01 master02 = work.New<ConcreteEntityForN2NTest01>();
		master02.Name = "master02";
		master02.Save();

		ConcreteEntityForN2NTest02 detail02_01 = work.New<ConcreteEntityForN2NTest02>();
		detail02_01.Name = "detail02-02";
		detail02_01.Save();
		master02.Relation01.Add(detail02_01);

		ConcreteEntityForN2NTest02 detail02_02 = work.New<ConcreteEntityForN2NTest02>();
		detail02_02.Name = "detail02-02";
		detail02_02.Save();
		master02.Relation01.Add(detail02_02);

		work.CommitChanges();


		long masterId01 = master01.Id;
		long masterId02 = master02.Id;

		/*
          
         
         EntityB yı getir, ancak EntityA'nin MyField field'ında olanları
         
         Releated = EntityA/123/MyField
         Releated = EntityA/123/MyField
         
         */

		var query01 = db.GetQuery<ConcreteEntityForN2NTest02>();
		string filter01 = $"related = ConcreteEntityForN2NTest01/{masterId01}/Relation01";
		this.CriteriaParser.Parse(query01, filter01);
		IEntityLoadResult<ConcreteEntityForN2NTest02> result01 = query01.Load().Result;
		Assert.Equal(1, result01.Count());


		var query02 = db.GetQuery<ConcreteEntityForN2NTest02>();
		string filter02 = $"related = ConcreteEntityForN2NTest01/{masterId02}/Relation01";
		this.CriteriaParser.Parse(query02, filter02);
		IEntityLoadResult<ConcreteEntityForN2NTest02> result02 = query02.Load().Result;
		Assert.Equal(2, result02.Count());

	}

	[Fact]
	public void FilterParser_All()
	{
		var db = Database.Dbs.Db();
		db.Metadata.AddIfNotExist<ConcreteEntityForFilterTest>();
		db.Structure.ApplyEntityStructure<ConcreteEntityForFilterTest>();

		var query = db.GetQuery<ConcreteEntityForFilterTest>();
		IDbFieldMetadata[] searchableFields = QueryTextSearchHelper.GetSearchableTextFields(query.EntityMetadata);
		Assert.Contains(searchableFields, fm => string.Equals(fm.Name, "Name", StringComparison.OrdinalIgnoreCase));
		Assert.Contains(searchableFields, fm => string.Equals(fm.Name, "Address", StringComparison.OrdinalIgnoreCase));
		Assert.Contains(searchableFields, fm => string.Equals(fm.Name, "Phone", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(searchableFields, fm => string.Equals(fm.Name, "Age", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(searchableFields, fm => string.Equals(fm.Name, "Date", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(searchableFields, fm => string.Equals(fm.Name, "ContactType", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(searchableFields, fm => string.Equals(fm.Name, "Id", StringComparison.OrdinalIgnoreCase));

		string filter = "All~*abc*";
		var criteria = this.CriteriaParser.Parse(query, filter);
		List<SqlKata.BasicCondition> likeConditions = CollectBasicConditions(criteria.Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Equal(searchableFields.Length, likeConditions.Count);
		foreach (IDbFieldMetadata fm in searchableFields)
		{
			Assert.Contains(likeConditions, c => c.Column.Contains("." + fm.Name, StringComparison.InvariantCultureIgnoreCase) && Equals(c.Value, "%abc%"));
		}
		Assert.DoesNotContain(likeConditions, c => c.Column.Contains(".Age", StringComparison.InvariantCultureIgnoreCase));

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "all like *abc*";
		criteria = this.CriteriaParser.Parse(query, filter);
		likeConditions = CollectBasicConditions(criteria.Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Equal(searchableFields.Length, likeConditions.Count);

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "All!~*abc*";
		criteria = this.CriteriaParser.Parse(query, filter);
		var nestedNot = criteria.Query.Clauses.OfType<SqlKata.NestedCondition<SqlKata.Query>>().ToList();
		Assert.NotEmpty(nestedNot);
		likeConditions = CollectBasicConditions(nestedNot.First().Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Equal(searchableFields.Length, likeConditions.Count);

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "All notlike *abc*";
		criteria = this.CriteriaParser.Parse(query, filter);
		nestedNot = criteria.Query.Clauses.OfType<SqlKata.NestedCondition<SqlKata.Query>>().ToList();
		Assert.NotEmpty(nestedNot);
		likeConditions = CollectBasicConditions(nestedNot.First().Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Equal(searchableFields.Length, likeConditions.Count);

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "(All~*abc*) & (Age>18)";
		criteria = this.CriteriaParser.Parse(query, filter);
		likeConditions = CollectBasicConditions(criteria.Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Equal(searchableFields.Length, likeConditions.Count);
		List<SqlKata.BasicCondition> ageConditions = CollectBasicConditions(criteria.Query)
			.Where(c => c.Column.Contains(".Age", StringComparison.InvariantCultureIgnoreCase))
			.ToList();
		Assert.Single(ageConditions);
		Assert.Equal(">", ageConditions[0].Operator);

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		filter = "Caption~*abc*";
		criteria = this.CriteriaParser.Parse(query, filter);
		likeConditions = CollectBasicConditions(criteria.Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Single(likeConditions);
		Assert.Contains(".Name", likeConditions[0].Column, StringComparison.InvariantCultureIgnoreCase);

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		query.All("*abc*");
		likeConditions = CollectBasicConditions(query.Query)
			.Where(c => string.Equals(c.Operator, "like", StringComparison.OrdinalIgnoreCase))
			.ToList();
		Assert.Equal(searchableFields.Length, likeConditions.Count);

		query = db.GetQuery<ConcreteEntityForFilterTest>();
		Assert.Throws<NotSupportedException>(() => this.CriteriaParser.Parse(query, "All=abc"));
	}

	[Fact]
	public void FilterParser_All_Load()
	{
		var db = Database.Dbs.Db();
		db.Metadata.AddIfNotExist<ConcreteEntityForFilterTest>();
		db.Structure.DropEntity<ConcreteEntityForFilterTest>();
		db.Structure.ApplyEntityStructure<ConcreteEntityForFilterTest>();

		string token = "AllTok" + Guid.NewGuid().ToString("N");

		using var work = db.BeginWork();
		ConcreteEntityForFilterTest matchName = work.New<ConcreteEntityForFilterTest>();
		matchName.Name = token + " Name";
		matchName.Address = "other-address";
		matchName.Age = 20;
		matchName.Save();

		ConcreteEntityForFilterTest matchAddress = work.New<ConcreteEntityForFilterTest>();
		matchAddress.Name = "other-name";
		matchAddress.Address = "addr " + token;
		matchAddress.Age = 21;
		matchAddress.Save();

		ConcreteEntityForFilterTest noMatch = work.New<ConcreteEntityForFilterTest>();
		noMatch.Name = "plain-name";
		noMatch.Address = "plain-address";
		noMatch.Age = 22;
		noMatch.Save();
		work.CommitChanges();

		var query = db.GetQuery<ConcreteEntityForFilterTest>();
		this.CriteriaParser.Parse(query, $"All~*{token}*");
		IEntityLoadResult<ConcreteEntityForFilterTest> result = query.Load().Result;
		Assert.Equal(2, result.Count());
		Assert.Contains(result, e => e.Name == token + " Name");
		Assert.Contains(result, e => e.Address == "addr " + token);

		var criteriaQuery = db.GetQuery<ConcreteEntityForFilterTest>().All("*" + token + "*");
		long count = criteriaQuery.Count().Result;
		Assert.Equal(2, count);
	}

	private static List<SqlKata.BasicCondition> CollectBasicConditions(SqlKata.Query query)
	{
		List<SqlKata.BasicCondition> result = new List<SqlKata.BasicCondition>();
		CollectBasicConditions(query.Clauses, result);
		return result;
	}

	private static void CollectBasicConditions(IEnumerable<SqlKata.AbstractClause> clauses, List<SqlKata.BasicCondition> result)
	{
		foreach (SqlKata.AbstractClause clause in clauses)
		{
			switch (clause)
			{
				case SqlKata.BasicCondition basicCondition:
					result.Add(basicCondition);
					break;
				case SqlKata.NestedCondition<SqlKata.Query> nestedCondition:
					CollectBasicConditions(nestedCondition.Query.Clauses, result);
					break;
			}
		}
	}

}
