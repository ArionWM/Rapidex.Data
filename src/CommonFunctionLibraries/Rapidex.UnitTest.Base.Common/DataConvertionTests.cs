using Microsoft.Extensions.Logging;
using Rapidex.UnitTest.Base.Common.Fixtures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Rapidex.UnitTest.Base.Common;

public class DataConvertionTests : IClassFixture<EachTestClassIsolatedFixtureFactory<DefaultEmptyFixture>>
{
    DefaultEmptyFixture Fixture { get; }
    public ILogger Logger => this.Fixture.Logger;

    public DataConvertionTests(EachTestClassIsolatedFixtureFactory<DefaultEmptyFixture> factory)
    {
        this.Fixture = factory.GetFixture(this.GetType());
        this.Logger?.LogInformation("DataConvertionTests initialized.");
    }

    [Fact]
    public void DateTime_01_Offset()
    {
        var date = new DateTime(2019, 1, 1);
        var offset = new DateTimeOffset(date, TimeSpan.Zero);

        var converter = new RapidexTypeConverter();

        DateTime dt = (DateTime)converter.Convert(offset, typeof(DateTime));
        Assert.Equal(date, dt);

        DateTime dt2 = offset.As<DateTime>();
        Assert.Equal(date, dt2);

        var date2 = default(DateTime);
        DateTimeOffset dto3 = (DateTimeOffset)converter.Convert(date2, typeof(DateTimeOffset));
        Assert.Equal(DateTimeOffset.MinValue, dto3);

        //var date2 = offset.DateTime;
        //Assert.Equal(date, date2);
    }

    [Fact]
    public void TimeOnly_01_Convert()
    {
        TimeOnly expected = new TimeOnly(9, 15, 30);

        Assert.Equal(expected, "09:15:30".As<TimeOnly>());
        Assert.Equal(expected, "09:15:30".As<TimeOnly?>());
        Assert.Equal(new TimeOnly(9, 0, 0), "09:00".As<TimeOnly>());
        Assert.Equal(expected, TimeSpan.FromHours(9).Add(TimeSpan.FromMinutes(15)).Add(TimeSpan.FromSeconds(30)).As<TimeOnly>());
        Assert.Equal(expected.ToTimeSpan(), expected.As<TimeSpan>());
    }

    [Fact]
    public void TimeSpan_01_Int64Ticks()
    {
        TimeSpan expected = TimeSpan.FromHours(30) + TimeSpan.FromMinutes(5);

        Assert.Equal(expected.Ticks, expected.As<long>());
        Assert.Equal(expected, expected.Ticks.As<TimeSpan>());
        Assert.Equal(expected, "1.06:05:00".As<TimeSpan>());
    }
}
