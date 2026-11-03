using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ExpenseClassifier.Infrastructure.Persistence.Configurations;

internal sealed class UtcDateTimeConverter() : ValueConverter<DateTimeOffset, DateTime>(
    value => value.UtcDateTime,
    value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)))
{
    public static UtcDateTimeConverter Instance { get; } = new();
}
