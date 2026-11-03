namespace ExpenseClassifier.Application.Abstractions.Excel;

[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class ExcelIgnoreAttribute : Attribute;
