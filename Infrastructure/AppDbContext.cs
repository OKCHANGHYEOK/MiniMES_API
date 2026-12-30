using Microsoft.EntityFrameworkCore;
using MiniMES_API.Entities;
using MiniMES_API.ModelBuilders;

namespace MiniMES_API.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductProcess> ProductProcesses => Set<ProductProcess>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<CommonCode> CommonCodes => Set<CommonCode>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyUser> CompanyUsers => Set<CompanyUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Process> Processes => Set<Process>();
    public DbSet<MasterDataChangeHistory> MasterDataChangeHistories => Set<MasterDataChangeHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ProductModelBuilder.SetModelBuilder(modelBuilder);
        ProductProcessModelBuilder.SetModelBuilder(modelBuilder);
        ProductTypeModelBuilder.SetModelBuilder(modelBuilder);
        CommonCodeModelBuilder.SetModelBuilder(modelBuilder);
        CompanyModelBuilder.SetModelBuilder(modelBuilder);
        CompanyUserModelBuilder.SetModelBuilder(modelBuilder);
        RefreshTokenModelBuilder.SetModelBuilder(modelBuilder);
        ProcessModelBuilder.SetModelBuilder(modelBuilder);
        MasterDataChangeHistoryModelBuilder.SetModelBuilder(modelBuilder);
    }
}
