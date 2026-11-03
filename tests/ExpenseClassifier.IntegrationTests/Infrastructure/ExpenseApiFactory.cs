using ExpenseClassifier.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ExpenseClassifier.IntegrationTests.Infrastructure;

public sealed class ExpenseApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    public KeywordChatClient ChatClient { get; } = new();

    public async Task ResetStateAsync()
    {
        ChatClient.Reset();

        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ExpenseDbContext>();
        await dbContext.Expenses.IgnoreAutoIncludes().ExecuteDeleteAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:ConnectionString", connectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Ai:BatchSize", "10");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IChatClient>();
            services.AddSingleton<IChatClient>(ChatClient);
        });
    }
}
