namespace ExpenseClassifier.Application.Expenses.Export;

public sealed record ExportedFile(byte[] Content, string FileName, string ContentType);
