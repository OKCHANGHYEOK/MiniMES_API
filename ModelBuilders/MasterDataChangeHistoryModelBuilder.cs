using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;

namespace MiniMES_API.ModelBuilders;

public sealed class MasterDataChangeHistoryModelBuilder : IEntityModelBuilder
{
    public static void SetModelBuilder(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MasterDataChangeHistory>(entity =>
        {
            entity.ToTable("master_data_change_history", "public", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "chk_master_data_change_history_type",
                    "change_type IN ('created', 'updated')");
                tableBuilder.HasCheckConstraint(
                    "chk_master_data_change_history_data",
                    "(change_type = 'created' AND before_data IS NULL) OR " +
                    "(change_type = 'updated' AND before_data IS NOT NULL)");
            });

            entity.HasKey(history => history.HistoryId);

            entity.Property(history => history.HistoryId)
                  .ValueGeneratedOnAdd();
            entity.Property(history => history.Category)
                  .HasMaxLength(30)
                  .IsRequired();
            entity.Property(history => history.SourceId)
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

            entity.HasIndex(history => new
            {
                history.Category,
                history.SourceId,
                history.ChangedAt,
                history.HistoryId
            })
            .HasDatabaseName("idx_master_data_change_history_category_reference");

            entity.HasIndex(history => new
            {
                history.ChangedAt,
                history.HistoryId
            })
            .HasDatabaseName("idx_master_data_change_history_changed_at");

            entity.Ignore(history => history.CreatedBy);
            entity.Ignore(history => history.CreatedAt);
            entity.Ignore(history => history.UpdatedBy);
            entity.Ignore(history => history.UpdatedAt);
            entity.Ignore(history => history.IsActive);
        });
    }
}
