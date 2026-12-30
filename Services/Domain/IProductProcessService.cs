using MiniMES_API.DTOs;

namespace MiniMES_API.Services.Domain;

public interface IProductProcessService
{
    Task<string?> ValidateRequestAsync(bool usesProcess, IReadOnlyCollection<ProductProcess_Req>? processes, CancellationToken cancellationToken = default);

    Task SyncAsync(int productId, IReadOnlyCollection<ProductProcess_Req>? processes, int createdBy, CancellationToken cancellationToken = default);

    Task<List<ProductProcess_Res>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default);

    Task RemoveByProductIdAsync(int productId, CancellationToken cancellationToken = default);
}
