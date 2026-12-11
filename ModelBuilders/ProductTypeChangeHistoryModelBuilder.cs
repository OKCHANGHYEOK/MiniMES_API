using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;

namespace MiniMES_API.ModelBuilders;

public sealed class ProductTypeChangeHistoryModelBuilder : IEntityModelBuilder
{
    public static void SetModelBuilder(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductTypeChangeHistory>(entity =>
        {
            entity.ToTable("product_type_change_history", "public", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "chk_product_type_change_history_type",
                    "change_type IN ('created', 'updated')");
                tableBuilder.HasCheckConstraint(
                    "chk_product_type_change_history_data",
                    "(change_type = 'created' AND before_data IS NULL) OR " +
                    "(change_type = 'updated' AND before_data IS NOT NULL)");
            });

            entity.HasKey(history => history.HistoryId);

            entity.Property(history => history.HistoryId)
                  .ValueGeneratedOnAdd();
            entity.Property(history => history.ProductTypeId)
                  .IsRequired();
            entity.Property(history => history.ChangeType)
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(history => history.ChangedBy)
                  .HasMaxLength(100)
                  .IsRequired();
            entity.Property(history => history.ChangedAt)
                  .HasColumnType("timestamp with time zone")
                  .HasDefaultValueSql("CURRENT_TIMESTAMP")
                  .IsRequired();
            entity.Property(history => history.BeforeData)
                  .HasColumnType("jsonb");
            entity.Property(history => history.AfterData)
                  .HasColumnType("jsonb")
                  .IsRequired();

            entity.HasOne(history => history.ProductType)
                  .WithMany()
                  .HasForeignKey(history => history.ProductTypeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(history => new
            {
                history.ProductTypeId,
                history.ChangedAt,
                history.HistoryId
            })
            .HasDatabaseName("idx_product_type_change_history_product_type");

            entity.HasIndex(history => new
            {
                history.ChangedAt,
                history.HistoryId
            })
            .HasDatabaseName("idx_product_type_change_history_changed_at");
        });
    }
}
