using ExpenseClassifier.Domain.Categories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseClassifier.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public const string CaseInsensitiveCollation = "utf8mb4_0900_ai_ci";

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.Name)
            .HasMaxLength(Category.MaxNameLength)
            .UseCollation(CaseInsensitiveCollation)
            .IsRequired();
        builder.HasIndex(category => category.Name).IsUnique();

        builder.Ignore(category => category.IsUncategorized);

        builder.HasData(DefaultCategories.All.Select(category => new { category.Id, category.Name }));
    }
}
