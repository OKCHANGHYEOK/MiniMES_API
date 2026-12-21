using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;

namespace MiniMES_API.ModelBuilders;

public class CommonCodeModelBuilder : IEntityModelBuilder
{
    public static void SetModelBuilder(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CommonCode>(entity =>
        {
            entity.ToTable("common_code", "public");
            entity.HasKey(commonCode => commonCode.CommonCodeId);

            entity.Property(commonCode => commonCode.CommonCodeId)
                  .ValueGeneratedOnAdd();
            entity.Property(commonCode => commonCode.CommonCodeCategory)
                  .HasMaxLength(30)
                  .IsRequired();
            entity.Property(commonCode => commonCode.CommonCodeGroup)
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(commonCode => commonCode.CommonCodeValue)
                  .HasMaxLength(50)
                  .IsRequired();
            entity.Property(commonCode => commonCode.CommonCodeName)
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(commonCode => commonCode.SortOrder)
                  .HasDefaultValue(0)
                  .IsRequired();

            entity.Ignore(commonCode => commonCode.CreatedBy);
            entity.Ignore(commonCode => commonCode.CreatedAt);
            entity.Ignore(commonCode => commonCode.UpdatedBy);
            entity.Ignore(commonCode => commonCode.UpdatedAt);
            entity.Ignore(commonCode => commonCode.IsActive);
        });
    }
}
