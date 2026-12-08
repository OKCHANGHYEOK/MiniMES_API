using MiniMES_API.DTOs;

namespace MiniMES_API.Services.Domain;

public interface IProcessService
{
    Task<DataResponse<Process_Res>> GetProcessesAsync(Process_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<Process_Res>> GetByIdAsync(int processId, CancellationToken cancellationToken = default);

    Task<DataResponse<Process_Res>> CreateAsync(Process_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<Process_Res>> UpdateAsync(int processId, Process_Req request, CancellationToken cancellationToken = default);

    Task<DataResponse<Process_Res>> DeleteAsync(int processId, CancellationToken cancellationToken = default);
}
