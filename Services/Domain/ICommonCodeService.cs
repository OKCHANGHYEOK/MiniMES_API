using MiniMES_API.DTOs;

namespace MiniMES_API.Services.Domain;

public interface ICommonCodeService
{
    Task<DataResponse<CommonCode_Res>> GetCommonCodesAsync(CommonCode_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<CommonCode_Res>> GetByIdAsync(int commonCodeId, CancellationToken cancellationToken = default);
}
