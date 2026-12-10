using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.HasIndex(h => new { h.OrderId, h.ChangedAt });
        builder.Property(h => h.OldStatus).HasConversion<int?>();
        builder.Property(h => h.NewStatus).HasConversion<int>();

        builder.HasOne(h => h.Order)
               .WithMany()
               .HasForeignKey(h => h.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

        // Compte administrateur supprimé : on garde la ligne d'historique.
        builder.HasOne(h => h.ChangedByUser)
               .WithMany()
               .HasForeignKey(h => h.ChangedByUserId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.ToTable("OrderStatusHistory");
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        // Liste d'un client, plus récentes d'abord, et compteur des non lues.
        builder.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });

        builder.HasOne(n => n.User)
               .WithMany()
               .HasForeignKey(n => n.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(n => n.Order)
               .WithMany()
               .HasForeignKey(n => n.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable("Notifications");
    }
}
