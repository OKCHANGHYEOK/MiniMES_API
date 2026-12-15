using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class MasterDataChangeHistoryService : IMasterDataChangeHistoryService
{
    private readonly AppDbContext _dbContext;

    public MasterDataChangeHistoryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DataResponse<MasterDataChangeHistory_Res>> GetHistoriesAsync(
        MasterDataChangeHistory_Req request,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MasterDataChangeHistories
                              .AsNoTracking()
                              .AsQueryable();

        if (request.SourceId.HasValue)
        {
            query = query.Where(history => history.SourceId == request.SourceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            query = query.Where(history => history.Category == request.Category);
        }

        if (!string.IsNullOrWhiteSpace(request.ChangeType))
        {
            query = query.Where(history => history.ChangeType == request.ChangeType);
        }

        if (!string.IsNullOrWhiteSpace(request.ChangedBy))
        {
            query = query.Where(history => history.ChangedBy == request.ChangedBy);
        }

        if (!string.IsNullOrWhiteSpace(request.keyword))
        {
            query = query.Where(history => history.ChangedBy.Contains(request.keyword) ||
                                           history.ChangeType.Contains(request.keyword));
        }

        var pagination = PaginationMetadata.Create(
            await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);
        var orderedHistories = QuerySorting.Apply(
            query, request.SortBy, request.SortDir, nameof(MasterDataChangeHistory.HistoryId),
            [nameof(MasterDataChangeHistory.HistoryId), nameof(MasterDataChangeHistory.Category),
             nameof(MasterDataChangeHistory.SourceId),
             nameof(MasterDataChangeHistory.ChangeType), nameof(MasterDataChangeHistory.ChangedBy),
             nameof(MasterDataChangeHistory.ChangedAt)],
            (nameof(MasterDataChangeHistory.ChangedAt), true),
            (nameof(MasterDataChangeHistory.HistoryId), true));
        var histories = await orderedHistories
                                   .Skip(pagination.GetOffset())
                                   .Take(pagination.PageSize)
                                   .ToListAsync(cancellationToken);

        return DataResponse<MasterDataChangeHistory_Res>.Success(
            items: histories.Select(ToResponse).ToList(),
            pagination: pagination);
    }

    public async Task<DataResponse<MasterDataChangeHistory_Res>> GetByIdAsync(
        long historyId,
        CancellationToken cancellationToken = default)
    {
        var history = await _dbContext.MasterDataChangeHistories
                                      .AsNoTracking()
                                      .SingleOrDefaultAsync(item => item.HistoryId == historyId, cancellationToken);

        return history is null
            ? DataResponse<MasterDataChangeHistory_Res>.Failure(404, "제품 유형 변경 이력을 찾을 수 없습니다.")
            : DataResponse<MasterDataChangeHistory_Res>.Success(item: ToResponse(history));
    }

    public async Task<DataResponse<MasterDataChangeHistory_Res>> CreateAsync(
        MasterDataChangeHistory_Req request,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = await ValidateRequestAsync(request, cancellationToken);
        if (validationMessage is not null)
        {
            return DataResponse<MasterDataChangeHistory_Res>.Failure(400, validationMessage);
        }

        try
        {
            var history = new MasterDataChangeHistory
            {
                Category = request.Category!,
                SourceId = request.SourceId!.Value,
                ChangeType = request.ChangeType!,
                ChangedBy = request.ChangedBy!,
                ChangedAt = request.ChangedAt ?? DateTimeOffset.UtcNow,
                BeforeData = ToJsonDocument(request.BeforeData),
                AfterData = ToJsonDocument(request.AfterData)!
            };

            await _dbContext.MasterDataChangeHistories.AddAsync(history, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return DataResponse<MasterDataChangeHistory_Res>.Success(
                item: ToResponse(history),
                responseCode: 201,
                message: "제품 유형 변경 이력이 생성되었습니다.");
        }
        catch (JsonException)
        {
            return DataResponse<MasterDataChangeHistory_Res>.Failure(400, "JSON 데이터 형식이 올바르지 않습니다.");
        }
    }

    public async Task<DataResponse<MasterDataChangeHistory_Res>> UpdateAsync(
        long historyId,
        MasterDataChangeHistory_Req request,
        CancellationToken cancellationToken = default)
    {
        var history = await _dbContext.MasterDataChangeHistories
                                      .SingleOrDefaultAsync(item => item.HistoryId == historyId, cancellationToken);
        if (history is null)
        {
            return DataResponse<MasterDataChangeHistory_Res>.Failure(404, "제품 유형 변경 이력을 찾을 수 없습니다.");
        }

        var validationMessage = await ValidateRequestAsync(request, cancellationToken);
        if (validationMessage is not null)
        {
            return DataResponse<MasterDataChangeHistory_Res>.Failure(400, validationMessage);
        }

        try
        {
            history.Category = request.Category!;
            history.SourceId = request.SourceId!.Value;
            history.ChangeType = request.ChangeType!;
            history.ChangedBy = request.ChangedBy!;
            history.ChangedAt = request.ChangedAt ?? history.ChangedAt;
            history.BeforeData = ToJsonDocument(request.BeforeData);
            history.AfterData = ToJsonDocument(request.AfterData)!;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return DataResponse<MasterDataChangeHistory_Res>.Success(
                item: ToResponse(history),
                message: "제품 유형 변경 이력이 수정되었습니다.");
        }
        catch (JsonException)
        {
            return DataResponse<MasterDataChangeHistory_Res>.Failure(400, "JSON 데이터 형식이 올바르지 않습니다.");
        }
    }

    public async Task<DataResponse<MasterDataChangeHistory_Res>> DeleteAsync(
        long historyId,
        CancellationToken cancellationToken = default)
    {
        var history = await _dbContext.MasterDataChangeHistories
                                      .SingleOrDefaultAsync(item => item.HistoryId == historyId, cancellationToken);
        if (history is null)
        {
            return DataResponse<MasterDataChangeHistory_Res>.Failure(404, "제품 유형 변경 이력을 찾을 수 없습니다.");
        }

        _dbContext.MasterDataChangeHistories.Remove(history);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<MasterDataChangeHistory_Res>.Success(
            message: "제품 유형 변경 이력이 삭제되었습니다.");
    }

    private async Task<string?> ValidateRequestAsync(
        MasterDataChangeHistory_Req request,
        CancellationToken cancellationToken)
    {
        if (request.Category is not ("product" or "product_type" or "process"))
        {
            return "Category는 product, product_type 또는 process여야 합니다.";
        }

        if (!request.SourceId.HasValue)
        {
            return "SourceId는 필수입니다.";
        }

        var hasReference = request.Category switch
        {
            "product" => await _dbContext.Products.AnyAsync(item => item.ProductId == request.SourceId.Value, cancellationToken),
            "product_type" => await _dbContext.ProductTypes.AnyAsync(item => item.ProductTypeId == request.SourceId.Value, cancellationToken),
            "process" => await _dbContext.Processes.AnyAsync(item => item.ProcessId == request.SourceId.Value, cancellationToken),
            _ => false
        };

        if (!hasReference)
        {
            return "Category에 해당하는 마스터 데이터를 찾을 수 없습니다.";
        }

        if (request.ChangeType is not ("created" or "updated"))
        {
            return "변경 유형은 created 또는 updated여야 합니다.";
        }

        if (string.IsNullOrWhiteSpace(request.ChangedBy) || request.ChangedBy.Length > 100)
        {
            return "변경 작업자는 필수이며 100자 이내여야 합니다.";
        }

        if (request.AfterData is null)
        {
            return "변경 이후 데이터는 필수입니다.";
        }

        if (request.ChangeType == "created" && request.BeforeData != null)
        {
            return "created 변경 이력에는 변경 이전 데이터가 없어야 합니다.";
        }

        if (request.ChangeType == "updated" && request.BeforeData == null)
        {
            return "updated 변경 이력에는 변경 이전 데이터가 필요합니다.";
        }

        return null;
    }

    private static JsonDocument? ToJsonDocument(JsonDocument? data)
    {
        return data is null
            ? null
            : JsonDocument.Parse(data.RootElement.GetRawText());
    }

    private static MasterDataChangeHistory_Res ToResponse(MasterDataChangeHistory history)
    {
        return new MasterDataChangeHistory_Res
        {
            HistoryId = history.HistoryId,
            Category = history.Category,
            SourceId = history.SourceId,
            ChangeType = history.ChangeType,
            ChangedBy = history.ChangedBy,
            ChangedAt = history.ChangedAt,
            BeforeData = history.BeforeData,
            AfterData = history.AfterData
        };
    }
}
