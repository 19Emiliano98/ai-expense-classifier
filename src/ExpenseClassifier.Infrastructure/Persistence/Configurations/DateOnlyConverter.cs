using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ExpenseClassifier.Infrastructure.Persistence.Configurations;

internal sealed class DateOnlyConverter() : ValueConverter<DateOnly, DateTime>(
    value => value.ToDateTime(TimeOnly.MinValue),
    value => DateOnly.FromDateTime(value))
{
    public static DateOnlyConverter Instance { get; } = new();
}
