using Rapidex.Data.PostgreServer;
using Rapidex.UnitTest.Data.TestBase;

namespace Rapidex.UnitTest.Data.PostgreServer;

public class PostgreServer_11_TimeFieldTests : TimeFieldTestsBase<PostgreSqlServerProvider>
{
    public PostgreServer_11_TimeFieldTests(EachTestClassIsolatedFixtureFactory<DbWithProviderFixture<PostgreSqlServerProvider>> factory) : base(factory)
    {
    }
}
