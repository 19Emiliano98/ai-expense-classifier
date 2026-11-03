using System.Globalization;
using ClosedXML.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal static class ExcelCellValueConverter
{
    public static XLCellValue Convert(object? value) => value switch
    {
        null => Blank.Value,
        string text => text,
        bool flag => flag,
        DateOnly date => date.ToDateTime(TimeOnly.MinValue),
        DateTime dateTime => dateTime,
        DateTimeOffset dateTimeOffset => dateTimeOffset.UtcDateTime,
        TimeSpan duration => duration,
        Enum enumValue => enumValue.ToString(),
        _ when IsNumeric(value) => System.Convert.ToDouble(value, CultureInfo.InvariantCulture),
        _ => System.Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
    };

    private static bool IsNumeric(object value) =>
        value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
}
