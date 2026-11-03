using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Export;
using ExpenseClassifier.Application.Expenses.Import;
using ExpenseClassifier.Application.Expenses.Queries;
using ExpenseClassifier.Application.Expenses.Summary;
using ExpenseClassifier.Application.Expenses.UpdateCategory;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ExpenseClassifier.Api.Endpoints;

internal static class ExpenseEndpoints
{
    public static IEndpointRouteBuilder MapExpenseEndpoints(this IEndpointRouteBuilder app)
    {
        var expenses = app.MapGroup("/api/expenses").WithTags("Expenses");

        expenses.MapPost("/import", ImportAsync)
            .DisableAntiforgery()
            .WithName("ImportExpenses")
            .WithSummary("Imports a CSV file (Date, Description, Amount) and classifies every expense with AI.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        expenses.MapGet("/", GetExpensesAsync)
            .WithName("GetExpenses")
            .WithSummary("Lists expenses with pagination and optional category and date range filters.")
            .ProducesValidationProblem();

        expenses.MapGet("/summary", GetSummaryAsync)
            .WithName("GetExpenseSummary")
            .WithSummary("Returns the total amount per category.")
            .ProducesValidationProblem();

        expenses.MapPut("/{id:guid}/category", UpdateCategoryAsync)
            .WithName("UpdateExpenseCategory")
            .WithSummary("Manually corrects the category assigned by the AI.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        expenses.MapGet("/export", ExportAsync)
            .WithName("ExportExpenses")
            .WithSummary("Exports the expenses and a summary per category to an Excel workbook.")
            .Produces(StatusCodes.Status200OK, contentType: ExportExpensesUseCase.ExcelContentType)
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<Ok<ImportExpensesResult>> ImportAsync(
        IFormFile file,
        ImportExpensesUseCase useCase,
        CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var command = new ImportExpensesCommand(content, file.FileName, file.Length);

        return TypedResults.Ok(await useCase.ExecuteAsync(command, cancellationToken));
    }

    private static async Task<Ok<PagedResult<ExpenseDto>>> GetExpensesAsync(
        [AsParameters] GetExpensesQuery query,
        GetExpensesUseCase useCase,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await useCase.ExecuteAsync(query, cancellationToken));

    private static async Task<Ok<ExpenseSummaryDto>> GetSummaryAsync(
        [AsParameters] ExpenseFilter filter,
        GetExpenseSummaryUseCase useCase,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await useCase.ExecuteAsync(filter, cancellationToken));

    private static async Task<Ok<ExpenseDto>> UpdateCategoryAsync(
        Guid id,
        UpdateExpenseCategoryRequest request,
        UpdateExpenseCategoryUseCase useCase,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await useCase.ExecuteAsync(id, request, cancellationToken));

    private static async Task<FileContentHttpResult> ExportAsync(
        [AsParameters] ExpenseFilter filter,
        ExportExpensesUseCase useCase,
        CancellationToken cancellationToken)
    {
        var file = await useCase.ExecuteAsync(filter, cancellationToken);

        return TypedResults.File(file.Content, file.ContentType, file.FileName);
    }
}
