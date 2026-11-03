using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Application.Abstractions.Import;
using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Validation;
using ExpenseClassifier.Domain.Common;
using ExpenseClassifier.Domain.Expenses;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExpenseClassifier.Application.Expenses.Import;

public sealed partial class ImportExpensesUseCase(
    IExpenseFileParser parser,
    IExpenseClassifier classifier,
    ICategoryRepository categoryRepository,
    IExpenseRepository expenseRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<ImportOptions> options,
    ILogger<ImportExpensesUseCase> logger)
{
    private const string AllowedExtension = ".csv";

    public async Task<ImportExpensesResult> ExecuteAsync(ImportExpensesCommand command, CancellationToken cancellationToken)
    {
        ValidateFile(command);

        var parseResult = await parser.ParseAsync(command.Content, cancellationToken);
        var catalog = new CategoryCatalog(await categoryRepository.GetAllAsync(cancellationToken));
        var (expenses, domainErrors) = CreateExpenses(parseResult.Expenses, catalog);

        await ClassifyAsync(expenses, catalog, cancellationToken);
        await PersistAsync(expenses, cancellationToken);

        var result = ImportExpensesResult.Create(parseResult.TotalRows, expenses, parseResult.Errors.Concat(domainErrors));
        LogImportCompleted(logger, command.FileName, result.ImportedCount, result.FailedCount, result.UncategorizedCount);

        return result;
    }

    private void ValidateFile(ImportExpensesCommand command)
    {
        var maxFileSize = options.Value.MaxFileSizeBytes;

        new ValidationErrorCollector()
            .AddIf(!HasAllowedExtension(command.FileName), "file", $"Only '{AllowedExtension}' files are supported.")
            .AddIf(command.Length == 0, "file", "The file is empty.")
            .AddIf(command.Length > maxFileSize, "file", $"The file exceeds the maximum allowed size of {maxFileSize} bytes.")
            .ThrowIfAny();
    }

    private static bool HasAllowedExtension(string fileName) =>
        string.Equals(Path.GetExtension(fileName), AllowedExtension, StringComparison.OrdinalIgnoreCase);

    private (List<Expense> Expenses, List<ImportRowError> Errors) CreateExpenses(
        IReadOnlyList<ParsedExpense> parsedExpenses,
        CategoryCatalog catalog)
    {
        var importedAt = timeProvider.GetUtcNow();
        var expenses = new List<Expense>(parsedExpenses.Count);
        var errors = new List<ImportRowError>();

        foreach (var parsed in parsedExpenses)
        {
            try
            {
                expenses.Add(CreateUncategorizedExpense(parsed, catalog, importedAt));
            }
            catch (DomainException exception)
            {
                errors.Add(new ImportRowError(parsed.RowNumber, [exception.Message]));
            }
        }

        return (expenses, errors);
    }

    private static Expense CreateUncategorizedExpense(ParsedExpense parsed, CategoryCatalog catalog, DateTimeOffset importedAt) =>
        Expense.Create(
            parsed.Date,
            parsed.Description,
            parsed.Amount,
            catalog.Uncategorized,
            ClassificationSource.Fallback,
            importedAt);

    private async Task ClassifyAsync(List<Expense> expenses, CategoryCatalog catalog, CancellationToken cancellationToken)
    {
        if (expenses.Count == 0)
        {
            return;
        }

        var requests = expenses
            .Select((expense, index) => new ExpenseToClassify(index, expense.Description, expense.Amount))
            .ToList();

        var classifications = await classifier.ClassifyAsync(requests, catalog.AssignableNames, cancellationToken);

        foreach (var classification in classifications.Where(classification => !classification.IsFallback))
        {
            ApplyClassification(expenses, classification, catalog);
        }
    }

    private void ApplyClassification(List<Expense> expenses, ExpenseClassification classification, CategoryCatalog catalog)
    {
        var category = catalog.Find(classification.Category);

        if (category is null || classification.Id < 0 || classification.Id >= expenses.Count)
        {
            LogUnknownClassification(logger, classification.Id, classification.Category);
            return;
        }

        expenses[classification.Id].ApplyAiClassification(category);
    }

    private async Task PersistAsync(List<Expense> expenses, CancellationToken cancellationToken)
    {
        if (expenses.Count == 0)
        {
            return;
        }

        await expenseRepository.AddRangeAsync(expenses, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {ImportedCount} expenses from {FileName} ({FailedCount} failed rows, {UncategorizedCount} uncategorized)")]
    private static partial void LogImportCompleted(ILogger logger, string fileName, int importedCount, int failedCount, int uncategorizedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ignoring classification {ClassificationId} with unknown category {Category}")]
    private static partial void LogUnknownClassification(ILogger logger, int classificationId, string category);
}
