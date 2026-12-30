using Microsoft.EntityFrameworkCore;
using MiniMES_API.DTOs;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class MasterDataService : IMasterDataService
{
    private readonly AppDbContext _dbContext;

    public MasterDataService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DataResponse<MasterDataDTO>> GetMasterDataCountsAsync(CancellationToken cancellationToken = default)
    {
        var counts = await _dbContext.Database.SqlQuery<MasterDataDTO>(
            $"""
                WITH master_counts AS (
                    SELECT
                        1 AS sort_order,
                        'product' AS category,
                        '제품' AS category_name,
                        COUNT(*) AS total_count
                    FROM product

                    UNION ALL

                    SELECT
                        2,
                        'product_type',
                        '제품유형',
                        COUNT(*)
                    FROM product_type

                    UNION ALL

                    SELECT
                        3,
                        'process',
                        '공정',
                        COUNT(*)
                    FROM process
                )
                SELECT  category, category_name, total_count
                FROM    master_counts
                ORDER BY sort_order;
            """).ToListAsync(cancellationToken);

        return DataResponse<MasterDataDTO>.Success(items: counts);
    }
}
