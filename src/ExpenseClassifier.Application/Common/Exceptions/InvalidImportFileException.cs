namespace ExpenseClassifier.Application.Common.Exceptions;

public sealed class InvalidImportFileException(string message) : Exception(message);
