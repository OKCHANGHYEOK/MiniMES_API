using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;

namespace MiniMES_API.ModelBuilders;

public class ProductProcessModelBuilder : IEntityModelBuilder
{
    public static void SetModelBuilder(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductProcess>(entity =>
        {
            entity.ToTable("product_process", "public");
            entity.HasKey(productProcess => productProcess.ProductProcessId);

            entity.Property(productProcess => productProcess.ProductProcessId).ValueGeneratedOnAdd();
            entity.Property(productProcess => productProcess.ProcessUnitCost).HasPrecision(15, 2);
            entity.Property(productProcess => productProcess.CreatedAt)
                  .HasDefaultValueSql("CURRENT_TIMESTAMP")
                  .IsRequired();
            entity.Property(productProcess => productProcess.IsActive)
                  .HasDefaultValue(true)
                  .IsRequired();

            entity.HasIndex(productProcess => new { productProcess.ProductId, productProcess.ProcessSequence })
                  .IsUnique()
                  .HasDatabaseName("uq_product_process_sequence");

            entity.HasOne(productProcess => productProcess.Product)
                  .WithMany()
                  .HasForeignKey(productProcess => productProcess.ProductId)
                  .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(productProcess => productProcess.Process)
                  .WithMany()
                  .HasForeignKey(productProcess => productProcess.ProcessId)
                  .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
