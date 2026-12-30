using Microsoft.EntityFrameworkCore;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class ProductProcessService : IProductProcessService
{
    private readonly AppDbContext _dbContext;

    public ProductProcessService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string?> ValidateRequestAsync(bool usesProcess, IReadOnlyCollection<ProductProcess_Req>? processes, CancellationToken cancellationToken = default)
    {
        if (usesProcess && (processes is null || processes.Count == 0))
        {
            return "공정 사용 제품에는 하나 이상의 공정이 필요합니다.";
        }

        if (!usesProcess && processes is { Count: > 0 })
        {
            return "공정을 사용하지 않는 제품에는 공정 목록을 전달할 수 없습니다.";
        }

        if (processes is null)
        {
            return null;
        }

        if (processes.Any(process => process.ProcessSequence < 1))
        {
            return "공정 순서는 1 이상의 값이어야 합니다.";
        }

        if (processes.Select(process => process.ProcessSequence).Distinct().Count() != processes.Count)
        {
            return "공정 순서는 중복될 수 없습니다.";
        }

        var processIds = processes.Select(process => process.ProcessId).Distinct().ToList();
        var existingProcessCount = await _dbContext.Processes
                                                    .CountAsync(process => processIds.Contains(process.ProcessId), cancellationToken);
        return existingProcessCount == processIds.Count
            ? null
            : "존재하지 않는 공정이 포함되어 있습니다.";
    }

    public async Task SyncAsync(int productId, IReadOnlyCollection<ProductProcess_Req>? processes, int createdBy, CancellationToken cancellationToken = default)
    {
        await RemoveByProductIdAsync(productId, cancellationToken);

        if (processes is not { Count: > 0 })
        {
            return;
        }

        var createdAt = DateTimeOffset.UtcNow;
        var productProcesses = processes.Select(process => new ProductProcess
        {
            ProductId = productId,
            ProcessId = process.ProcessId,
            ProcessSequence = process.ProcessSequence,
            ProcessDuration = process.ProcessDuration,
            ProcessUnitCost = process.ProcessUnitCost,
            CreatedAt = createdAt,
            CreatedBy = createdBy,
            IsActive = true
        });

        await _dbContext.ProductProcesses.AddRangeAsync(productProcesses, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<ProductProcess_Res>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        var processes = await (
            from productProcess in _dbContext.ProductProcesses.AsNoTracking()
            join process in _dbContext.Processes.AsNoTracking()
                on productProcess.ProcessId equals process.ProcessId
            where productProcess.ProductId == productId
            orderby productProcess.ProcessSequence
            select new ProductProcess_Res
            {
                ProductProcessId = productProcess.ProductProcessId,
                ProductId = productProcess.ProductId,
                ProcessId = productProcess.ProcessId,
                ProcessName = process.ProcessName,
                ProcessSequence = productProcess.ProcessSequence,
                ProcessDuration = productProcess.ProcessDuration,
                ProcessUnitCost = productProcess.ProcessUnitCost,

                CreatedAt = productProcess.CreatedAt,
                CreatedBy = productProcess.CreatedBy,
                UpdatedAt = productProcess.UpdatedAt,
                UpdatedBy = productProcess.UpdatedBy,
            })
            .ToListAsync(cancellationToken);

        return processes;
    }

    public async Task RemoveByProductIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        var productProcesses = await _dbContext.ProductProcesses
                                               .Where(productProcess => productProcess.ProductId == productId)
                                               .ToListAsync(cancellationToken);
        _dbContext.ProductProcesses.RemoveRange(productProcesses);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
