using ExpenseClassifier.Domain.Expenses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseClassifier.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    private const int ClassificationSourceMaxLength = 20;

    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("expenses");

        builder.HasKey(expense => expense.Id);
        builder.Property(expense => expense.Id).ValueGeneratedNever();
        builder.Property(expense => expense.Date)
            .HasConversion(DateOnlyConverter.Instance)
            .HasColumnType("date")
            .IsRequired();
        builder.Property(expense => expense.Description).HasMaxLength(Expense.MaxDescriptionLength).IsRequired();
        builder.Property(expense => expense.Amount).HasPrecision(18, 2);
        builder.Property(expense => expense.ImportedAt)
            .HasConversion(UtcDateTimeConverter.Instance)
            .HasColumnType("datetime(6)")
            .IsRequired();
        builder.Property(expense => expense.ClassificationSource)
            .HasConversion<string>()
            .HasMaxLength(ClassificationSourceMaxLength);

        builder.Ignore(expense => expense.IsManuallyClassified);

        builder.HasOne(expense => expense.Category)
            .WithMany()
            .HasForeignKey(expense => expense.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(expense => expense.Category).AutoInclude();

        builder.HasIndex(expense => expense.Date);
        builder.HasIndex(expense => expense.CategoryId);
    }
}
