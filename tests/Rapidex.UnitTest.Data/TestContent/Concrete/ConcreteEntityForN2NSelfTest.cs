namespace Rapidex.UnitTest.Data.TestContent;

internal class ConcreteEntityForN2NSelfTest : DbConcreteEntityBase
{
    public string Name { get; set; }
    public RelationN2N<ConcreteEntityForN2NSelfTest> Friends { get; set; }
}
