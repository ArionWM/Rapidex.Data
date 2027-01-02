using Rapidex.UnitTest.Data.TestBase;

namespace Rapidex.UnitTest.Data.SqlServer;

public class SqlServer_11_TimeFieldTests : TimeFieldTestsBase<DbSqlServerProvider>
{
    public SqlServer_11_TimeFieldTests(EachTestClassIsolatedFixtureFactory<DbWithProviderFixture<DbSqlServerProvider>> factory) : base(factory)
    {
    }
}
