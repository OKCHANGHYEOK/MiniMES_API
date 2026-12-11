using MiniMES_API.DTOs;

namespace MiniMES_API.Services.Domain;

public interface IProductTypeChangeHistoryService
{
    Task<DataResponse<ProductTypeChangeHistory_Res>> GetHistoriesAsync(ProductTypeChangeHistory_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<ProductTypeChangeHistory_Res>> GetByIdAsync(long historyId, CancellationToken cancellationToken = default);

    Task<DataResponse<ProductTypeChangeHistory_Res>> CreateAsync(ProductTypeChangeHistory_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<ProductTypeChangeHistory_Res>> UpdateAsync(long historyId, ProductTypeChangeHistory_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<ProductTypeChangeHistory_Res>> DeleteAsync(long historyId, CancellationToken cancellationToken = default);
}
