using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExpenseClassifier.Infrastructure.Persistence;

internal sealed class DesignTimeExpenseDbContextFactory : IDesignTimeDbContextFactory<ExpenseDbContext>
{
    private const string ConnectionStringVariable = "EXPENSES_DESIGN_TIME_CONNECTION";
    private const string LocalConnectionString = "Server=localhost;Port=3306;Database=expense_classifier;User=expense_app;Password=expense_app";

    public ExpenseDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? LocalConnectionString;
        var options = new DbContextOptionsBuilder<ExpenseDbContext>();

        DependencyInjection.ConfigureDbContext(options, connectionString);

        return new ExpenseDbContext(options.Options);
    }
}
