using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasIndex(c => c.Name).IsUnique();

        // Date fixe : une valeur variable créerait un changement à chaque migration.
        var createdAt = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            new Category { Id = 1, Name = "Maquillage", CreatedAt = createdAt },
            new Category { Id = 2, Name = "Lèvres", CreatedAt = createdAt },
            new Category { Id = 3, Name = "Visage", CreatedAt = createdAt },
            new Category { Id = 4, Name = "Yeux", CreatedAt = createdAt },
            new Category { Id = 5, Name = "Soins de la peau", CreatedAt = createdAt },
            new Category { Id = 6, Name = "Parfums", CreatedAt = createdAt },
            new Category { Id = 7, Name = "Accessoires", CreatedAt = createdAt });
    }
}
