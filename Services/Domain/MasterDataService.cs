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
        var counts = new MasterDataDTO
        {
            ProductsCount = await _dbContext.Products.CountAsync(cancellationToken),
            ProductTypesCount = await _dbContext.ProductTypes.CountAsync(cancellationToken),
            ProcessesCount = await _dbContext.Processes.CountAsync(cancellationToken)
        };

        return DataResponse<MasterDataDTO>.Success(item: counts);
    }
}
