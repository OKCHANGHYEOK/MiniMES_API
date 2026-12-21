using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;

namespace MiniMES_API.ModelBuilders;

public class RefreshTokenModelBuilder : IEntityModelBuilder
{
    public static void SetModelBuilder(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_token", "public", table =>
                table.HasCheckConstraint("ck_refresh_token_expiration", "expires_at > created_at"));
            entity.HasKey(refreshToken => refreshToken.RefreshTokenId);

            entity.Property(refreshToken => refreshToken.RefreshTokenId)
                  .ValueGeneratedOnAdd();
            entity.Property(refreshToken => refreshToken.CompanyUserId)
                  .IsRequired();
            entity.Property(refreshToken => refreshToken.TokenHash)
                  .HasMaxLength(64)
                  .IsRequired();
            entity.Property(refreshToken => refreshToken.ExpiresAt)
                  .IsRequired();
            entity.Property(refreshToken => refreshToken.CreatedAt)
                  .HasDefaultValueSql("CURRENT_TIMESTAMP")
                  .IsRequired();
            entity.Property(refreshToken => refreshToken.IsPersistent)
                  .HasDefaultValue(false)
                  .IsRequired();

            entity.HasIndex(refreshToken => refreshToken.TokenHash)
                  .IsUnique();

            entity.HasOne(refreshToken => refreshToken.CompanyUser)
                  .WithMany()
                  .HasForeignKey(refreshToken => refreshToken.CompanyUserId)
                  .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(refreshToken => refreshToken.ReplacedByToken)
                  .WithMany()
                  .HasForeignKey(refreshToken => refreshToken.ReplacedByTokenId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.Ignore(refreshToken => refreshToken.CreatedBy);
            entity.Ignore(refreshToken => refreshToken.UpdatedBy);
            entity.Ignore(refreshToken => refreshToken.UpdatedAt);
            entity.Ignore(refreshToken => refreshToken.IsActive);
        });
    }
}
