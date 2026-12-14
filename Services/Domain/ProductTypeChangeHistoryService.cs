using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class ProductTypeChangeHistoryService : IProductTypeChangeHistoryService
{
    private readonly AppDbContext _dbContext;

    public ProductTypeChangeHistoryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DataResponse<ProductTypeChangeHistory_Res>> GetHistoriesAsync(
        ProductTypeChangeHistory_Req request,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ProductTypeChangeHistories
                              .AsNoTracking()
                              .AsQueryable();

        if (request.ProductTypeId.HasValue)
        {
            query = query.Where(history => history.ProductTypeId == request.ProductTypeId.Value);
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
            query, request.SortBy, request.SortDir, nameof(ProductTypeChangeHistory.HistoryId),
            [nameof(ProductTypeChangeHistory.HistoryId), nameof(ProductTypeChangeHistory.ProductTypeId),
             nameof(ProductTypeChangeHistory.ChangeType), nameof(ProductTypeChangeHistory.ChangedBy),
             nameof(ProductTypeChangeHistory.ChangedAt)],
            (nameof(ProductTypeChangeHistory.ChangedAt), true),
            (nameof(ProductTypeChangeHistory.HistoryId), true));
        var histories = await orderedHistories
                                   .Skip(pagination.GetOffset())
                                   .Take(pagination.PageSize)
                                   .ToListAsync(cancellationToken);

        return DataResponse<ProductTypeChangeHistory_Res>.Success(
            items: histories.Select(ToResponse).ToList(),
            pagination: pagination);
    }

    public async Task<DataResponse<ProductTypeChangeHistory_Res>> GetByIdAsync(
        long historyId,
        CancellationToken cancellationToken = default)
    {
        var history = await _dbContext.ProductTypeChangeHistories
                                      .AsNoTracking()
                                      .SingleOrDefaultAsync(item => item.HistoryId == historyId, cancellationToken);

        return history is null
            ? DataResponse<ProductTypeChangeHistory_Res>.Failure(404, "제품 유형 변경 이력을 찾을 수 없습니다.")
            : DataResponse<ProductTypeChangeHistory_Res>.Success(item: ToResponse(history));
    }

    public async Task<DataResponse<ProductTypeChangeHistory_Res>> CreateAsync(
        ProductTypeChangeHistory_Req request,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = await ValidateRequestAsync(request, cancellationToken);
        if (validationMessage is not null)
        {
            return DataResponse<ProductTypeChangeHistory_Res>.Failure(400, validationMessage);
        }

        try
        {
            var history = new ProductTypeChangeHistory
            {
                ProductTypeId = request.ProductTypeId!.Value,
                ChangeType = request.ChangeType!,
                ChangedBy = request.ChangedBy!,
                ChangedAt = request.ChangedAt ?? DateTimeOffset.UtcNow,
                BeforeData = ToJsonDocument(request.BeforeData),
                AfterData = ToJsonDocument(request.AfterData)!
            };

            await _dbContext.ProductTypeChangeHistories.AddAsync(history, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return DataResponse<ProductTypeChangeHistory_Res>.Success(
                item: ToResponse(history),
                responseCode: 201,
                message: "제품 유형 변경 이력이 생성되었습니다.");
        }
        catch (JsonException)
        {
            return DataResponse<ProductTypeChangeHistory_Res>.Failure(400, "JSON 데이터 형식이 올바르지 않습니다.");
        }
    }

    public async Task<DataResponse<ProductTypeChangeHistory_Res>> UpdateAsync(
        long historyId,
        ProductTypeChangeHistory_Req request,
        CancellationToken cancellationToken = default)
    {
        var history = await _dbContext.ProductTypeChangeHistories
                                      .SingleOrDefaultAsync(item => item.HistoryId == historyId, cancellationToken);
        if (history is null)
        {
            return DataResponse<ProductTypeChangeHistory_Res>.Failure(404, "제품 유형 변경 이력을 찾을 수 없습니다.");
        }

        var validationMessage = await ValidateRequestAsync(request, cancellationToken);
        if (validationMessage is not null)
        {
            return DataResponse<ProductTypeChangeHistory_Res>.Failure(400, validationMessage);
        }

        try
        {
            history.ProductTypeId = request.ProductTypeId!.Value;
            history.ChangeType = request.ChangeType!;
            history.ChangedBy = request.ChangedBy!;
            history.ChangedAt = request.ChangedAt ?? history.ChangedAt;
            history.BeforeData = ToJsonDocument(request.BeforeData);
            history.AfterData = ToJsonDocument(request.AfterData)!;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return DataResponse<ProductTypeChangeHistory_Res>.Success(
                item: ToResponse(history),
                message: "제품 유형 변경 이력이 수정되었습니다.");
        }
        catch (JsonException)
        {
            return DataResponse<ProductTypeChangeHistory_Res>.Failure(400, "JSON 데이터 형식이 올바르지 않습니다.");
        }
    }

    public async Task<DataResponse<ProductTypeChangeHistory_Res>> DeleteAsync(
        long historyId,
        CancellationToken cancellationToken = default)
    {
        var history = await _dbContext.ProductTypeChangeHistories
                                      .SingleOrDefaultAsync(item => item.HistoryId == historyId, cancellationToken);
        if (history is null)
        {
            return DataResponse<ProductTypeChangeHistory_Res>.Failure(404, "제품 유형 변경 이력을 찾을 수 없습니다.");
        }

        _dbContext.ProductTypeChangeHistories.Remove(history);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<ProductTypeChangeHistory_Res>.Success(
            message: "제품 유형 변경 이력이 삭제되었습니다.");
    }

    private async Task<string?> ValidateRequestAsync(
        ProductTypeChangeHistory_Req request,
        CancellationToken cancellationToken)
    {
        if (!request.ProductTypeId.HasValue)
        {
            return "제품 유형 ID는 필수입니다.";
        }

        if (!await _dbContext.ProductTypes.AnyAsync(
                productType => productType.ProductTypeId == request.ProductTypeId.Value,
                cancellationToken))
        {
            return "제품 유형을 찾을 수 없습니다.";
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

    private static JsonDocument? ToJsonDocument(ProductType? productType)
    {
        return productType is null
            ? null
            : JsonSerializer.SerializeToDocument(productType);
    }

    private static ProductTypeChangeHistory_Res ToResponse(ProductTypeChangeHistory history)
    {
        return new ProductTypeChangeHistory_Res
        {
            HistoryId = history.HistoryId,
            ProductTypeId = history.ProductTypeId,
            ChangeType = history.ChangeType,
            ChangedBy = history.ChangedBy,
            ChangedAt = history.ChangedAt,
            BeforeData = history.BeforeData is null
                ? null
                : JsonSerializer.Deserialize<ProductType>(history.BeforeData.RootElement.GetRawText()),
            AfterData = JsonSerializer.Deserialize<ProductType>(history.AfterData.RootElement.GetRawText())!
        };
    }
}
