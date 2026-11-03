using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Expenses;
using Microsoft.EntityFrameworkCore;

namespace ExpenseClassifier.Infrastructure.Persistence;

public sealed class ExpenseDbContext(DbContextOptions<ExpenseDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Expense> Expenses => Set<Expense>();

    public DbSet<Category> Categories => Set<Category>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        await SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ExpenseDbContext).Assembly);
}
