namespace Rapidex.UnitTest.Data.TestContent;

public class ConcreteEntityWithTimeFields : DbConcreteEntityBase
{
    public string Name { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }
    public TimeSpan Duration { get; set; }
    public TimeSpan? OptionalDuration { get; set; }
}
