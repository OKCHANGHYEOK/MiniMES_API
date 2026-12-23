using MiniMES_API.DTOs;

namespace MiniMES_API.Services.Domain;

public interface IMasterDataService
{
    Task<DataResponse<MasterDataDTO>> GetMasterDataCountsAsync(CancellationToken cancellationToken = default);
}
