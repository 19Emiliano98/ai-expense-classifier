namespace ExpenseClassifier.Application.Abstractions.Excel;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
public sealed class ExcelSheetAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
