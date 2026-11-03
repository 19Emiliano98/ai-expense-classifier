namespace ExpenseClassifier.Application.Abstractions.Persistence;

public sealed record CategoryTotal(string Category, int ExpenseCount, decimal TotalAmount);
