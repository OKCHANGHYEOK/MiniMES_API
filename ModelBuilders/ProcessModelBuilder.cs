using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;

namespace MiniMES_API.ModelBuilders;

public class ProcessModelBuilder : IEntityModelBuilder
{
    public static void SetModelBuilder(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Process>(entity =>
        {
            entity.ToTable("process", "public");
            entity.HasKey(process => process.ProcessId);

            entity.Property(process => process.ProcessId)
                  .ValueGeneratedOnAdd();
            entity.Property(process => process.ProcessCode)
                  .HasMaxLength(10);
            entity.Property(process => process.ProcessName)
                  .HasMaxLength(50)
                  .IsRequired();
            entity.Property(process => process.ProcessDescription)
                  .HasColumnType("text");
            entity.Property(process => process.CreatedAt)
                  .HasColumnType("timestamp with time zone");
            entity.Property(process => process.UpdatedAt)
                  .HasColumnType("timestamp with time zone");
            entity.Property(process => process.IsActive)
                  .HasDefaultValue(true)
                  .IsRequired();

            entity.HasIndex(process => process.ProcessCode)
                  .IsUnique();
        });
    }
}
