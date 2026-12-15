using MiniMES_API.DTOs;

namespace MiniMES_API.Services.Domain;

public interface IMasterDataChangeHistoryService
{
    Task<DataResponse<MasterDataChangeHistory_Res>> GetHistoriesAsync(MasterDataChangeHistory_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<MasterDataChangeHistory_Res>> GetByIdAsync(long historyId, CancellationToken cancellationToken = default);

    Task<DataResponse<MasterDataChangeHistory_Res>> CreateAsync(MasterDataChangeHistory_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<MasterDataChangeHistory_Res>> UpdateAsync(long historyId, MasterDataChangeHistory_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<MasterDataChangeHistory_Res>> DeleteAsync(long historyId, CancellationToken cancellationToken = default);
}
