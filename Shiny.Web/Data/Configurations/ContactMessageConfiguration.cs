using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        // La boîte de réception filtre par statut et trie par date.
        builder.HasIndex(m => new { m.Status, m.CreatedAt });

        // Anti-spam : on compte les messages récents d'une même adresse.
        builder.HasIndex(m => m.Email);

        // Si le compte est supprimé, le message est conservé (UserId devient null).
        builder.HasOne(m => m.User)
               .WithMany()
               .HasForeignKey(m => m.UserId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
