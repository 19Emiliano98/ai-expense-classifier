using ExpenseClassifier.Application.Categories;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ExpenseClassifier.Api.Endpoints;

internal static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/categories", GetCategoriesAsync)
            .WithTags("Categories")
            .WithName("GetCategories")
            .WithSummary("Lists the categories available for classification.");

        return app;
    }

    private static async Task<Ok<IReadOnlyList<CategoryDto>>> GetCategoriesAsync(
        GetCategoriesUseCase useCase,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await useCase.ExecuteAsync(cancellationToken));
}
