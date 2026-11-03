namespace ExpenseClassifier.Infrastructure.Ai;

internal sealed class InvalidClassificationResponseException(string message, Exception? innerException = null)
    : Exception(message, innerException);
