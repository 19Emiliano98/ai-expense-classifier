using System.Net.Mime;
using ExpenseClassifier.Application.Categories;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseClassifier.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Produces(MediaTypeNames.Application.Json)]
public sealed class CategoriesController : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lists the categories available for classification.")]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetCategories(
        [FromServices] GetCategoriesUseCase useCase,
        CancellationToken cancellationToken) =>
        Ok(await useCase.ExecuteAsync(cancellationToken));
}
