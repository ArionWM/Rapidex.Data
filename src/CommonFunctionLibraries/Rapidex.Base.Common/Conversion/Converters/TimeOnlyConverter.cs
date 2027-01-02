using System;
using System.Globalization;

namespace Rapidex;

internal static class TimeOnlyConversion
{
    public static TimeOnly FromString(string value)
    {
        if (TimeOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly timeOnly))
            return timeOnly;
        throw new FormatException($"Invalid time format: {value}");
    }

    public static bool TryFromString(string value, out TimeOnly timeOnly)
    {
        return TimeOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out timeOnly);
    }

    public static TimeOnly FromTimeSpan(TimeSpan value)
    {
        if (value < TimeSpan.Zero || value >= TimeSpan.FromDays(1))
            throw new FormatException($"TimeSpan '{value}' is outside the time-of-day range");
        return TimeOnly.FromTimeSpan(value);
    }
}

internal class StringToTimeOnlyConverter : ConverterBase<string, TimeOnly>
{
    public override object Convert(object from, Type toType)
    {
        return TimeOnlyConversion.FromString((string)from);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        if (TimeOnlyConversion.TryFromString((string)from, out TimeOnly timeOnly))
        {
            to = timeOnly;
            return true;
        }

        to = null;
        return false;
    }
}

internal class TimeSpanToTimeOnlyConverter : ConverterBase<TimeSpan, TimeOnly>
{
    public override object Convert(object from, Type toType)
    {
        return TimeOnlyConversion.FromTimeSpan((TimeSpan)from);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        TimeSpan value = (TimeSpan)from;
        if (value < TimeSpan.Zero || value >= TimeSpan.FromDays(1))
        {
            to = null;
            return false;
        }

        to = TimeOnly.FromTimeSpan(value);
        return true;
    }
}

internal class DateTimeToTimeOnlyConverter : ConverterBase<DateTime, TimeOnly>
{
    public override object Convert(object from, Type toType)
    {
        return TimeOnly.FromDateTime((DateTime)from);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = TimeOnly.FromDateTime((DateTime)from);
        return true;
    }
}

internal class DateTimeOffsetToTimeOnlyConverter : ConverterBase<DateTimeOffset, TimeOnly>
{
    public override object Convert(object from, Type toType)
    {
        return TimeOnly.FromDateTime(((DateTimeOffset)from).DateTime);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = TimeOnly.FromDateTime(((DateTimeOffset)from).DateTime);
        return true;
    }
}

internal class TimeOnlyToTimeSpanConverter : ConverterBase<TimeOnly, TimeSpan>
{
    public override object Convert(object from, Type toType)
    {
        return ((TimeOnly)from).ToTimeSpan();
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = ((TimeOnly)from).ToTimeSpan();
        return true;
    }
}

internal class TimeOnlyToStringConverter : ConverterBase<TimeOnly, string>
{
    public override object Convert(object from, Type toType)
    {
        return ((TimeOnly)from).ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = ((TimeOnly)from).ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture);
        return true;
    }
}
