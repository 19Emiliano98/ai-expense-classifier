using System.Globalization;

namespace ExpenseClassifier.Web.Components;

public static class Display
{
    private const long Kilobyte = 1024;
    private const long Megabyte = Kilobyte * 1024;

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string Amount(decimal amount) => amount.ToString("#,##0.00", Culture);

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", Culture);

    public static string Percent(decimal share) => share.ToString("0.0%", Culture);

    public static string Count(int count) => count.ToString("N0", Culture);

    public static string FileSize(long bytes) => bytes switch
    {
        < Kilobyte => $"{bytes} B",
        < Megabyte => (bytes / (double)Kilobyte).ToString("0.# 'KB'", Culture),
        _ => (bytes / (double)Megabyte).ToString("0.# 'MB'", Culture),
    };
}
