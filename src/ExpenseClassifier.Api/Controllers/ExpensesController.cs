using System.Net.Mime;
using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Export;
using ExpenseClassifier.Application.Expenses.Import;
using ExpenseClassifier.Application.Expenses.Queries;
using ExpenseClassifier.Application.Expenses.Summary;
using ExpenseClassifier.Application.Expenses.UpdateCategory;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseClassifier.Api.Controllers;

[ApiController]
[Route("api/expenses")]
[Produces(MediaTypeNames.Application.Json)]
public sealed class ExpensesController : ControllerBase
{
    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [EndpointSummary("Imports a CSV file (Date, Description, Amount) and classifies every expense with AI.")]
    [ProducesResponseType<ImportExpensesResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImportExpensesResult>> Import(
        IFormFile file,
        [FromServices] ImportExpensesUseCase useCase,
        CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var command = new ImportExpensesCommand(content, file.FileName, file.Length);

        return Ok(await useCase.ExecuteAsync(command, cancellationToken));
    }

    [HttpGet]
    [EndpointSummary("Lists expenses with pagination and optional category and date range filters.")]
    [ProducesResponseType<PagedResult<ExpenseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ExpenseDto>>> GetExpenses(
        [FromQuery] GetExpensesQuery query,
        [FromServices] GetExpensesUseCase useCase,
        CancellationToken cancellationToken) =>
        Ok(await useCase.ExecuteAsync(query, cancellationToken));

    [HttpGet("summary")]
    [EndpointSummary("Returns the total amount per category.")]
    [ProducesResponseType<ExpenseSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExpenseSummaryDto>> GetSummary(
        [FromQuery] ExpenseFilter filter,
        [FromServices] GetExpenseSummaryUseCase useCase,
        CancellationToken cancellationToken) =>
        Ok(await useCase.ExecuteAsync(filter, cancellationToken));

    [HttpPut("{id:guid}/category")]
    [EndpointSummary("Manually corrects the category assigned by the AI.")]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseDto>> UpdateCategory(
        Guid id,
        UpdateExpenseCategoryRequest request,
        [FromServices] UpdateExpenseCategoryUseCase useCase,
        CancellationToken cancellationToken) =>
        Ok(await useCase.ExecuteAsync(id, request, cancellationToken));

    [HttpGet("export")]
    [EndpointSummary("Exports the expenses and a summary per category to an Excel workbook.")]
    [Produces(ExportExpensesUseCase.ExcelContentType)]
    [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK, ExportExpensesUseCase.ExcelContentType)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Export(
        [FromQuery] ExpenseFilter filter,
        [FromServices] ExportExpensesUseCase useCase,
        CancellationToken cancellationToken)
    {
        var file = await useCase.ExecuteAsync(filter, cancellationToken);

        return File(file.Content, file.ContentType, file.FileName);
    }
}
