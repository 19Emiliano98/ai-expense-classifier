using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using ExpenseClassifier.Application.Abstractions.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal sealed class ExcelSheetLayout<T>
{
    private const string FallbackSheetName = "Sheet";

    private static readonly Lazy<ExcelSheetLayout<T>> CachedLayout = new(Create);

    private ExcelSheetLayout(string defaultSheetName, IReadOnlyList<ExcelColumn<T>> columns)
    {
        DefaultSheetName = defaultSheetName;
        Columns = columns;
    }

    public static ExcelSheetLayout<T> Instance => CachedLayout.Value;

    public string DefaultSheetName { get; }

    public IReadOnlyList<ExcelColumn<T>> Columns { get; }

    public bool HasAggregates => Columns.Any(column => column.HasAggregate);

    private static ExcelSheetLayout<T> Create()
    {
        var columns = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(IsExportable)
            .Select(property => (Property: property, Attribute: property.GetCustomAttribute<ExcelColumnAttribute>()))
            .OrderBy(entry => entry.Attribute?.Order ?? int.MaxValue)
            .ThenBy(entry => entry.Property.MetadataToken)
            .Select(entry => CreateColumn(entry.Property, entry.Attribute))
            .ToList();

        if (columns.Count == 0)
        {
            throw new InvalidOperationException($"Type '{typeof(T).Name}' does not expose any exportable public properties.");
        }

        return new ExcelSheetLayout<T>(ResolveDefaultSheetName(), columns);
    }

    private static bool IsExportable(PropertyInfo property) =>
        property.CanRead
        && property.GetIndexParameters().Length == 0
        && !property.IsDefined(typeof(ExcelIgnoreAttribute));

    private static ExcelColumn<T> CreateColumn(PropertyInfo property, ExcelColumnAttribute? attribute) =>
        new(
            Header: attribute?.Header ?? ExcelHeaderText.FromPropertyName(property.Name),
            Format: attribute?.Format ?? ExcelDefaultFormats.For(property.PropertyType),
            Width: attribute?.Width ?? 0,
            Aggregate: attribute?.Aggregate ?? ExcelAggregate.None,
            GetValue: CompileGetter(property));

    private static Func<T, object?> CompileGetter(PropertyInfo property)
    {
        var instance = Expression.Parameter(typeof(T), "row");
        var body = Expression.Convert(Expression.Property(instance, property), typeof(object));

        return Expression.Lambda<Func<T, object?>>(body, instance).Compile();
    }

    private static string ResolveDefaultSheetName()
    {
        var type = typeof(T);

        if (type.GetCustomAttribute<ExcelSheetAttribute>() is { } sheet)
        {
            return sheet.Name;
        }

        return type.IsDefined(typeof(CompilerGeneratedAttribute)) || type.IsGenericType
            ? FallbackSheetName
            : type.Name;
    }
}
