using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;
using MiniMES_API.Middleware;
using MiniMES_API.Services.Authentication;
using Npgsql;

namespace MiniMES_API.Services.Domain;

public sealed class ProductTypeService : IProductTypeService
{
    private readonly AppDbContext _dbContext;
    private readonly IAuthenticatedUserService _authenticatedUserService;

    private string changed_by
    {
        get
        {
            return _authenticatedUserService.GetUser()?.UserName ?? "system";
        }
    }

    public ProductTypeService(AppDbContext dbContext, IAuthenticatedUserService authenticatedUserService)
    {
        _dbContext = dbContext;
        _authenticatedUserService = authenticatedUserService;
    }

    public async Task<DataResponse<ProductType_Res>> GetProductTypesAsync(ProductType_Req request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ProductTypes.AsNoTracking()
                                           .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.ProductTypeCode))
        {
            query = query.Where(x => x.ProductTypeCode == request.ProductTypeCode);
        }

        if (!string.IsNullOrWhiteSpace(request.ProductTypeName))
        {
            query = query.Where(x => x.ProductTypeName == request.ProductTypeName);
        }

        if (!string.IsNullOrWhiteSpace(request.keyword))
        {
            query = query.Where(x => x.ProductTypeName.Contains(request.keyword) ||
                                     x.ProductTypeCode.Contains(request.keyword) ||
                                     x.ProductTypeDescription.Contains(request.keyword));
        }

        var pagination = PaginationMetadata.Create(await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);
        var orderedProductTypes = QuerySorting.Apply(query, request.SortBy, request.SortDir, 
                                                     tieBreakerField: nameof(ProductType.ProductTypeId),
                                                     allowedSortFields: [nameof(ProductType.ProductTypeId), nameof(ProductType.ProductTypeCode),
                                                                         nameof(ProductType.ProductTypeName), nameof(ProductType.ProductTypeDescription), nameof(ProductType.IsActive)],
                                                     defaultSortFields: (nameof(ProductType.ProductTypeId), false));

        var productTypes = await (
            from productType in orderedProductTypes.Skip(pagination.GetOffset()).Take(pagination.PageSize)
            join createdUser in _dbContext.CompanyUsers.AsNoTracking() on productType.CreatedBy equals (int?)createdUser.CompanyUserId into createdUsers
            from createdUser in createdUsers.DefaultIfEmpty() join updatedUser in _dbContext.CompanyUsers.AsNoTracking() on productType.UpdatedBy equals (int?)updatedUser.CompanyUserId into updatedUsers
            from updatedUser in updatedUsers.DefaultIfEmpty()
            select new
            {
                ProductType = productType,
                CreatedByName = createdUser != null ? createdUser.UserName : null,
                UpdatedByName = updatedUser != null ? updatedUser.UserName : null
            }).ToListAsync(cancellationToken);

        var responses = productTypes.Select(item =>
        {
            var response = item.ProductType.ToResponse<ProductType_Res>()!;
            response.CreatedByName = item.CreatedByName;
            response.UpdatedByName = item.UpdatedByName;
            return response;
        }).ToList();

        return DataResponse<ProductType_Res>.Success(items: responses, pagination: pagination);
    }

    public async Task<DataResponse<ProductType_Res>> GetByIdAsync(int productTypeId, CancellationToken cancellationToken = default)
    {
        var query = await _dbContext.ProductTypes.AsNoTracking().SingleOrDefaultAsync(x => x.ProductTypeId == productTypeId, cancellationToken);

        return query is null
            ? DataResponse<ProductType_Res>.Failure(404, "상품 유형을 찾을 수 없습니다.")
            : DataResponse<ProductType_Res>.Success(item: query.ToResponse<ProductType_Res>());
    }

    public async Task<DataResponse<ProductType_Res>> CreateAsync(ProductType_Req request, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<ProductType_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

        var item = request.ToEntity<ProductType>();
        if (item is null)
        {
            return DataResponse<ProductType_Res>.Failure(400, "상품 유형 정보를 생성할 수 없습니다.");
        }

        item.CreatedBy = user.CompanyUserId;
        item.UpdatedBy = null;

        try
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            await _dbContext.ProductTypes.AddAsync(item, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var history = new MasterDataChangeHistory
            {
                Category = "product_type",
                SourceId = item.ProductTypeId,
                ChangeType = "created",
                ChangedBy = changed_by,
                ChangedAt = DateTimeOffset.UtcNow,
                 AfterData = JsonSerializer.SerializeToDocument(item, JsonSerializationOptions.CamelCase)
            };

            await _dbContext.MasterDataChangeHistories.AddAsync(history, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException e)
        {
            HandleDbUpdateException(e, SaveMode.Insert);
        }

        return DataResponse<ProductType_Res>.Success(item.ToResponse<ProductType_Res>(), responseCode: 201, message: "상품 유형이 생성되었습니다.");
    }

    public async Task<DataResponse<ProductType_Res>> UpdateAsync(int productTypeId, ProductType_Req request, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<ProductType_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

        var newItem = request.ToEntity<ProductType>();
        if (newItem is null)
            return DataResponse<ProductType_Res>.Failure(400, "상품 유형 정보를 수정할 수 없습니다.");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var oldItem = await _dbContext.ProductTypes.SingleOrDefaultAsync(x => x.ProductTypeId == productTypeId, cancellationToken);
        if (oldItem is null)
            return DataResponse<ProductType_Res>.Failure(404, "상품 유형을 찾을 수 없습니다.");

        var beforeData = new ProductType
        {
            ProductTypeId = oldItem.ProductTypeId,
            ProductTypeCode = oldItem.ProductTypeCode,
            ProductTypeName = oldItem.ProductTypeName,
            ProductTypeDescription = oldItem.ProductTypeDescription,
            CreatedAt = oldItem.CreatedAt,
            CreatedBy = oldItem.CreatedBy,
            UpdatedAt = oldItem.UpdatedAt,
            UpdatedBy = oldItem.UpdatedBy,
            IsActive = oldItem.IsActive
        };

        EntityMapper.Map(oldItem, newItem);
        oldItem.CreatedBy = beforeData.CreatedBy;
        oldItem.UpdatedBy = user.CompanyUserId;
        oldItem.UpdatedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var history = new MasterDataChangeHistory
        {
            Category = "product_type",
            SourceId = oldItem.ProductTypeId,
            ChangeType = "updated",
            ChangedBy = changed_by,
            ChangedAt = DateTimeOffset.UtcNow,
             BeforeData = JsonSerializer.SerializeToDocument(beforeData, JsonSerializationOptions.CamelCase),
             AfterData = JsonSerializer.SerializeToDocument(oldItem, JsonSerializationOptions.CamelCase)
        };

        await _dbContext.MasterDataChangeHistories.AddAsync(history, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return DataResponse<ProductType_Res>.Success(oldItem.ToResponse<ProductType_Res>(), message: "상품 유형이 수정되었습니다.");
    }

    public async Task<DataResponse<ProductType_Res>> DeleteAsync(int productTypeId, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<ProductType_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

        try
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var delItem = await _dbContext.ProductTypes.SingleOrDefaultAsync(x => x.ProductTypeId == productTypeId, cancellationToken);
            if (delItem is null)
                return DataResponse<ProductType_Res>.Failure(404, "상품 유형을 찾을 수 없습니다.");

            var histories = await _dbContext.MasterDataChangeHistories
                                             .Where(history => history.Category == "product_type" &&
                                                               history.SourceId == productTypeId)
                                             .ToListAsync(cancellationToken);

            _dbContext.MasterDataChangeHistories.RemoveRange(histories);
            _dbContext.ProductTypes.Remove(delItem);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException e)
        {
            HandleDbUpdateException(e, SaveMode.Delete);
        }

        return DataResponse<ProductType_Res>.Success(message: "상품 유형이 삭제되었습니다.");
    }

    private void HandleDbUpdateException(DbUpdateException e, SaveMode saveMode)
    {
        if (e.InnerException is PostgresException postgresException)
        {
            string defaultErrorMsg = "알 수 없는 오류가 발생했습니다.";
            string errorMsg = "";

            switch (saveMode)
            {
                case SaveMode.Insert:
                    errorMsg = postgresException.SqlState switch
                    {
                        PostgresErrorCodes.UniqueViolation => "제품 유형 코드가 중복된 데이터가 존재합니다.",
                        _ => defaultErrorMsg
                    };

                    break;

                case SaveMode.Delete:
                    errorMsg = postgresException.SqlState switch
                    {
                        PostgresErrorCodes.ForeignKeyViolation => "연결된 제품이 존재하는 제품 유형은 삭제할 수 없습니다.",
                        _ => defaultErrorMsg
                    };

                    break;
            }

            throw new ApiException<ProductType>(StatusCodes.Status409Conflict, errorMsg);
        }
    }
}
