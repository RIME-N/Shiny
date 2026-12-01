using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.PhoneNumber).HasMaxLength(20);

        // L'adresse e-mail est unique, y compris en cas d'inscriptions simultanées.
        // "EmailIndex" est le nom de l'index déjà déclaré par Identity.
        builder.HasIndex(u => u.NormalizedEmail)
               .HasDatabaseName("EmailIndex")
               .IsUnique();
    }
}
