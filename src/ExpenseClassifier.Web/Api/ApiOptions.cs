using System.ComponentModel.DataAnnotations;

namespace ExpenseClassifier.Web.Api;

public sealed class ApiOptions
{
    public const string SectionName = "Api";

    [Required]
    public Uri? BaseUrl { get; init; }

    [Range(typeof(TimeSpan), "00:00:05", "00:30:00")]
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(5);
}
