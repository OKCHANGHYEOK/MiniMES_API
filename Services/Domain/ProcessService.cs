using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;
using MiniMES_API.Services.Authentication;

namespace MiniMES_API.Services.Domain;

public sealed class ProcessService : IProcessService
{
    private readonly AppDbContext _dbContext;
    private readonly IAuthenticatedUserService _authenticatedUserService;

    public ProcessService(AppDbContext dbContext, IAuthenticatedUserService authenticatedUserService)
    {
        _dbContext = dbContext;
        _authenticatedUserService = authenticatedUserService;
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
        var processes = await (
            from process in orderedProcesses.Skip(pagination.GetOffset()).Take(pagination.PageSize)
            join createdUser in _dbContext.CompanyUsers.AsNoTracking()
                on process.CreatedBy equals (int?)createdUser.CompanyUserId into createdUsers
            from createdUser in createdUsers.DefaultIfEmpty()
            join updatedUser in _dbContext.CompanyUsers.AsNoTracking()
                on process.UpdatedBy equals (int?)updatedUser.CompanyUserId into updatedUsers
            from updatedUser in updatedUsers.DefaultIfEmpty()
            select new
            {
                Process = process,
                CreatedByName = createdUser != null ? createdUser.UserName : null,
                UpdatedByName = updatedUser != null ? updatedUser.UserName : null
            }).ToListAsync(cancellationToken);

        var responses = processes.Select(item =>
        {
            var response = item.Process.ToResponse<Process_Res>()!;
            response.CreatedByName = item.CreatedByName;
            response.UpdatedByName = item.UpdatedByName;
            return response;
        }).ToList();

        return DataResponse<Process_Res>.Success(
            items: responses,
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
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<Process_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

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

        process.CreatedBy = user.CompanyUserId;
        process.UpdatedBy = null;
        process.CreatedAt = DateTimeOffset.UtcNow;
        _dbContext.Processes.Add(process);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _dbContext.MasterDataChangeHistories.AddAsync(new MasterDataChangeHistory
        {
            Category = "process",
            SourceId = process.ProcessId,
            ChangeType = "created",
            ChangedBy = _authenticatedUserService.GetUser()?.UserName ?? "system",
            ChangedAt = DateTimeOffset.UtcNow,
            AfterData = JsonSerializer.SerializeToDocument(process, JsonSerializationOptions.CamelCase)
        }, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Process_Res>.Success(
            process.ToResponse<Process_Res>(),
            responseCode: 201,
            message: "공정이 생성되었습니다.");
    }

    public async Task<DataResponse<Process_Res>> UpdateAsync(int processId, Process_Req request, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<Process_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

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

        var beforeData = JsonSerializer.SerializeToDocument(process, JsonSerializationOptions.CamelCase);
        process.ProcessCode = request.ProcessCode;
        process.ProcessName = request.ProcessName;
        process.ProcessDescription = request.ProcessDescription;
        process.IsActive = request.IsActive;
        process.UpdatedBy = user.CompanyUserId;
        process.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _dbContext.MasterDataChangeHistories.AddAsync(new MasterDataChangeHistory
        {
            Category = "process",
            SourceId = process.ProcessId,
            ChangeType = "updated",
            ChangedBy = _authenticatedUserService.GetUser()?.UserName ?? "system",
            ChangedAt = DateTimeOffset.UtcNow,
            BeforeData = beforeData,
            AfterData = JsonSerializer.SerializeToDocument(process, JsonSerializationOptions.CamelCase)
        }, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Process_Res>.Success(
            process.ToResponse<Process_Res>(),
            message: "공정이 수정되었습니다.");
    }

    public async Task<DataResponse<Process_Res>> DeleteAsync(int processId, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<Process_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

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
