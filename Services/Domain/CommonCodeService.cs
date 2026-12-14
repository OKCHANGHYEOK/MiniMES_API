using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class CommonCodeService : ICommonCodeService
{
    private readonly AppDbContext _dbContext;

    public CommonCodeService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DataResponse<CommonCode_Res>> GetCommonCodesAsync(CommonCode_Req request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CommonCodes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.CommonCodeCategory))
        {
            query = query.Where(x => x.CommonCodeCategory == request.CommonCodeCategory);
        }

        if (!string.IsNullOrWhiteSpace(request.CommonCodeGroup))
        {
            query = query.Where(x => x.CommonCodeGroup == request.CommonCodeGroup);
        }

        if (!string.IsNullOrWhiteSpace(request.CommonCodeValue))
        {
            query = query.Where(x => x.CommonCodeValue == request.CommonCodeValue);
        }

        if (!string.IsNullOrWhiteSpace(request.CommonCodeName))
        {
            query = query.Where(x => x.CommonCodeName == request.CommonCodeName);
        }

        if (!string.IsNullOrWhiteSpace(request.keyword))
        {
            query = query.Where(x => x.CommonCodeCategory.Contains(request.keyword) ||
                                     x.CommonCodeGroup.Contains(request.keyword) ||
                                     x.CommonCodeValue.Contains(request.keyword) ||
                                     x.CommonCodeName.Contains(request.keyword));
        }

        var pagination = PaginationMetadata.Create(
            await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);
        var orderedCommonCodes = QuerySorting.Apply(
            query, request.SortBy, request.SortDir, nameof(CommonCode.CommonCodeId),
            [nameof(CommonCode.CommonCodeId), nameof(CommonCode.CommonCodeCategory),
             nameof(CommonCode.CommonCodeGroup), nameof(CommonCode.CommonCodeValue),
             nameof(CommonCode.CommonCodeName), nameof(CommonCode.SortOrder)],
            (nameof(CommonCode.CommonCodeCategory), false),
            (nameof(CommonCode.CommonCodeGroup), false),
            (nameof(CommonCode.SortOrder), false),
            (nameof(CommonCode.CommonCodeId), false));
        var commonCodes = await orderedCommonCodes
                                      .Skip(pagination.GetOffset())
                                      .Take(pagination.PageSize)
                                      .ToListAsync(cancellationToken);

        return DataResponse<CommonCode_Res>.Success(
            items: commonCodes.Select(x => x.ToResponse<CommonCode_Res>()!).ToList(),
            pagination: pagination);
    }

    public async Task<DataResponse<CommonCode_Res>> GetByIdAsync(int commonCodeId, CancellationToken cancellationToken = default)
    {
        var commonCode = await _dbContext.CommonCodes.AsNoTracking()
                                                     .SingleOrDefaultAsync(x => x.CommonCodeId == commonCodeId, cancellationToken);

        return commonCode is null
            ? DataResponse<CommonCode_Res>.Failure(404, "공통 코드를 찾을 수 없습니다.")
            : DataResponse<CommonCode_Res>.Success(item: commonCode.ToResponse<CommonCode_Res>());
    }
}
