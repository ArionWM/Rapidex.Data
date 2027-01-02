using System;
using System.Globalization;

namespace Rapidex;

internal class StringToTimeSpanConverter : ConverterBase<string, TimeSpan>
{
    public override object Convert(object from, Type toType)
    {
        string value = (string)from;
        if (TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out TimeSpan timeSpan))
            return timeSpan;
        throw new FormatException($"Invalid timespan format: {value}");
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        if (TimeSpan.TryParse((string)from, CultureInfo.InvariantCulture, out TimeSpan timeSpan))
        {
            to = timeSpan;
            return true;
        }

        to = null;
        return false;
    }
}

internal class Int64ToTimeSpanConverter : ConverterBase<long, TimeSpan>
{
    public override object Convert(object from, Type toType)
    {
        return TimeSpan.FromTicks((long)from);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = TimeSpan.FromTicks((long)from);
        return true;
    }
}

internal class Int32ToTimeSpanConverter : ConverterBase<int, TimeSpan>
{
    public override object Convert(object from, Type toType)
    {
        return TimeSpan.FromTicks((int)from);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = TimeSpan.FromTicks((int)from);
        return true;
    }
}

internal class TimeSpanToInt64Converter : ConverterBase<TimeSpan, long>
{
    public override object Convert(object from, Type toType)
    {
        return ((TimeSpan)from).Ticks;
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = ((TimeSpan)from).Ticks;
        return true;
    }
}

internal class TimeSpanToStringConverter : ConverterBase<TimeSpan, string>
{
    public override object Convert(object from, Type toType)
    {
        return ((TimeSpan)from).ToString("c", CultureInfo.InvariantCulture);
    }

    public override bool TryConvert(object from, Type toType, out object to)
    {
        to = ((TimeSpan)from).ToString("c", CultureInfo.InvariantCulture);
        return true;
    }
}
