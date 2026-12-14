using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class ProcessService : IProcessService
{
    private readonly AppDbContext _dbContext;

    public ProcessService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DataResponse<Process_Res>> GetProcessesAsync(Process_Req request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Processes
                              .AsNoTracking()
                              .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.ProcessCode))
        {
            query = query.Where(process => process.ProcessCode == request.ProcessCode);
        }

        if (!string.IsNullOrWhiteSpace(request.ProcessName))
        {
            query = query.Where(process => process.ProcessName.Contains(request.ProcessName));
        }

        if (!string.IsNullOrWhiteSpace(request.keyword))
        {
            query = query.Where(process => (process.ProcessCode != null && process.ProcessCode.Contains(request.keyword)) ||
                                           process.ProcessName.Contains(request.keyword) ||
                                           (process.ProcessDescription != null && process.ProcessDescription.Contains(request.keyword)));
        }

        var pagination = PaginationMetadata.Create(
            await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);
        var orderedProcesses = QuerySorting.Apply(
            query, request.SortBy, request.SortDir, nameof(Process.ProcessId),
            [nameof(Process.ProcessId), nameof(Process.ProcessCode), nameof(Process.ProcessName),
             nameof(Process.ProcessDescription), nameof(Process.IsActive)],
            (nameof(Process.ProcessId), false));
        var processes = await orderedProcesses
                                   .Skip(pagination.GetOffset())
                                   .Take(pagination.PageSize)
                                   .ToListAsync(cancellationToken);

        return DataResponse<Process_Res>.Success(
            items: processes.Select(process => process.ToResponse<Process_Res>()!).ToList(),
            pagination: pagination);
    }

    public async Task<DataResponse<Process_Res>> GetByIdAsync(int processId, CancellationToken cancellationToken = default)
    {
        var process = await _dbContext.Processes
                                      .AsNoTracking()
                                      .SingleOrDefaultAsync(current => current.ProcessId == processId,
                                                            cancellationToken);

        return process is null
            ? DataResponse<Process_Res>.Failure(404, "공정을 찾을 수 없습니다.")
            : DataResponse<Process_Res>.Success(item: process.ToResponse<Process_Res>());
    }

    public async Task<DataResponse<Process_Res>> CreateAsync(Process_Req request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ProcessName))
        {
            return DataResponse<Process_Res>.Failure(400, "공정명은 필수입니다.");
        }

        if (await IsProcessCodeDuplicatedAsync(request.ProcessCode, null, cancellationToken))
        {
            return DataResponse<Process_Res>.Failure(409, "이미 사용 중인 공정 코드입니다.");
        }

        var process = request.ToEntity<Process>();
        if (process is null)
        {
            return DataResponse<Process_Res>.Failure(400, "공정 정보를 생성할 수 없습니다.");
        }

        process.CreatedAt = DateTimeOffset.UtcNow;
        _dbContext.Processes.Add(process);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Process_Res>.Success(
            process.ToResponse<Process_Res>(),
            responseCode: 201,
            message: "공정이 생성되었습니다.");
    }

    public async Task<DataResponse<Process_Res>> UpdateAsync(int processId, Process_Req request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ProcessName))
        {
            return DataResponse<Process_Res>.Failure(400, "공정명은 필수입니다.");
        }

        var process = await _dbContext.Processes
                                      .SingleOrDefaultAsync(current => current.ProcessId == processId,
                                                            cancellationToken);
        if (process is null)
        {
            return DataResponse<Process_Res>.Failure(404, "공정을 찾을 수 없습니다.");
        }

        if (await IsProcessCodeDuplicatedAsync(request.ProcessCode, processId, cancellationToken))
        {
            return DataResponse<Process_Res>.Failure(409, "이미 사용 중인 공정 코드입니다.");
        }

        process.ProcessCode = request.ProcessCode;
        process.ProcessName = request.ProcessName;
        process.ProcessDescription = request.ProcessDescription;
        process.IsActive = request.IsActive;
        process.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Process_Res>.Success(
            process.ToResponse<Process_Res>(),
            message: "공정이 수정되었습니다.");
    }

    public async Task<DataResponse<Process_Res>> DeleteAsync(int processId, CancellationToken cancellationToken = default)
    {
        var process = await _dbContext.Processes
                                      .SingleOrDefaultAsync(current => current.ProcessId == processId,
                                                            cancellationToken);
        if (process is null)
        {
            return DataResponse<Process_Res>.Failure(404, "공정을 찾을 수 없습니다.");
        }

        _dbContext.Processes.Remove(process);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Process_Res>.Success(message: "공정이 삭제되었습니다.");
    }

    private Task<bool> IsProcessCodeDuplicatedAsync(
        string? processCode,
        int? excludedProcessId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(processCode))
        {
            return Task.FromResult(false);
        }

        return _dbContext.Processes.AnyAsync(
            process => process.ProcessCode == processCode &&
                       (!excludedProcessId.HasValue || process.ProcessId != excludedProcessId.Value),
            cancellationToken);
    }
}
