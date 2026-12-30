using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;
using MiniMES_API.Services.Authentication;

namespace MiniMES_API.Services.Domain;

public sealed class ProductService : IProductService
{
    private readonly AppDbContext _dbContext;
    private readonly IAuthenticatedUserService _authenticatedUserService;
    private readonly IProductProcessService _productProcessService;

    public ProductService(
        AppDbContext dbContext,
        IAuthenticatedUserService authenticatedUserService,
        IProductProcessService productProcessService)
    {
        _dbContext = dbContext;
        _authenticatedUserService = authenticatedUserService;
        _productProcessService = productProcessService;
    }

    public async Task<DataResponse<Product_Res>> GetProductsAsync(Product_Req request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
                              .AsNoTracking()
                              .AsQueryable();

        if (request.ProductTypeId > 0)
        {
            query = query.Where(product => product.ProductTypeId == request.ProductTypeId);
        }

        if (!string.IsNullOrWhiteSpace(request.ProductCode))
        {
            query = query.Where(product => product.ProductCode == request.ProductCode);
        }

        if (!string.IsNullOrWhiteSpace(request.ProductName))
        {
            query = query.Where(product => product.ProductName.Contains(request.ProductName));
        }

        if (!string.IsNullOrWhiteSpace(request.keyword))
        {
            query = query.Where(product => product.ProductCode.Contains(request.keyword) ||
                                           product.ProductName.Contains(request.keyword) ||
                                           (product.ProductMaterial != null && product.ProductMaterial.Contains(request.keyword)));
        }

        var pagination = PaginationMetadata.Create(
            await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);

        var orderedProducts = (request.SortBy?.ToLowerInvariant(), request.SortDir?.ToLowerInvariant()) switch
        {
            ("createdat", "asc") => query.OrderBy(product => product.CreatedAt),
            ("createdat", "desc") => query.OrderByDescending(product => product.CreatedAt),
            ("name", "asc") => query.OrderBy(product => product.ProductName),
            ("name", "desc") => query.OrderByDescending(product => product.ProductName),
            ("code", "asc")  => query.OrderBy(product => product.ProductCode),
            ("code", "desc") => query.OrderByDescending(product => product.ProductCode),
            _ => query.OrderBy(product => product.ProductId)
        };

        orderedProducts = orderedProducts.ThenBy(product => product.ProductId);

        var products = await (
            from product in orderedProducts.Skip(pagination.GetOffset()).Take(pagination.PageSize)
            join createdUser in _dbContext.CompanyUsers.AsNoTracking() on product.CreatedBy equals (int?)createdUser.CompanyUserId into createdUsers
            from createdUser in createdUsers.DefaultIfEmpty()
            join updatedUser in _dbContext.CompanyUsers.AsNoTracking() on product.UpdatedBy equals (int?)updatedUser.CompanyUserId into updatedUsers
            from updatedUser in updatedUsers.DefaultIfEmpty()
            join productType in _dbContext.ProductTypes.AsNoTracking() on product.ProductTypeId equals productType.ProductTypeId into productTypes
            from productType in productTypes.DefaultIfEmpty()
            select new
            {
                Product = product,
                CreatedByName = createdUser != null ? createdUser.UserName : null,
                UpdatedByName = updatedUser != null ? updatedUser.UserName : null,
                ProductTypeName = productType != null ? productType.ProductTypeName : null
            }).ToListAsync(cancellationToken);

        var responses = products.Select(item =>
        {
            var response = item.Product.ToResponse<Product_Res>()!;

            response.CreatedByName = item.CreatedByName;
            response.UpdatedByName = item.UpdatedByName;
            response.ProductTypeName = item.ProductTypeName;
            
            return response;

        }).ToList();

        return DataResponse<Product_Res>.Success(items: responses, pagination: pagination);
    }

    public async Task<DataResponse<Product_Res>> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
                                      .AsNoTracking()
                                      .SingleOrDefaultAsync(current => current.ProductId == productId,
                                                            cancellationToken);

        if (product is null)
        {
            return DataResponse<Product_Res>.Failure(404, "상품을 찾을 수 없습니다.");
        }

        var response = product.ToResponse<Product_Res>()!;
        response.Processes = await _productProcessService.GetByProductIdAsync(productId, cancellationToken);
        return DataResponse<Product_Res>.Success(item: response);
    }

    public async Task<DataResponse<Product_Image_Res>> GetProductImagesAsync(Product_Req request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
                              .AsNoTracking()
                              .Where(product => product.ProductImage != null);

        if (request.ProductTypeId > 0)
        {
            query = query.Where(product => product.ProductTypeId == request.ProductTypeId);
        }

        if (!string.IsNullOrWhiteSpace(request.ProductCode))
        {
            query = query.Where(product => product.ProductCode == request.ProductCode);
        }

        if (!string.IsNullOrWhiteSpace(request.ProductName))
        {
            query = query.Where(product => product.ProductName.Contains(request.ProductName));
        }

        if (!string.IsNullOrWhiteSpace(request.keyword))
        {
            query = query.Where(product => product.ProductCode.Contains(request.keyword) ||
                                           product.ProductName.Contains(request.keyword) ||
                                           (product.ProductMaterial != null && product.ProductMaterial.Contains(request.keyword)));
        }

        var pagination = PaginationMetadata.Create(await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);

        var orderedImages = QuerySorting.Apply(
            query, request.SortBy, request.SortDir, nameof(Product.ProductId),
            [nameof(Product.ProductId), nameof(Product.ProductTypeId), nameof(Product.ProductCode),
             nameof(Product.ProductName), nameof(Product.ProductMaterial), nameof(Product.ProductWidth),
             nameof(Product.ProductHeight), nameof(Product.ProductWeight), nameof(Product.ProductThickness),
             nameof(Product.ProductUnitCost), nameof(Product.IsActive)],
            (nameof(Product.ProductId), false));

        var images = await orderedImages
                                .Skip(pagination.GetOffset())
                                .Take(pagination.PageSize)
                                .Select(product => new Product_Image_Res
                                {
                                    ProductId = product.ProductId,
                                    ProductImage = product.ProductImage!
                                })
                                .ToListAsync(cancellationToken);

        return DataResponse<Product_Image_Res>.Success(items: images, pagination: pagination);
    }

    public async Task<DataResponse<Product_Res>> CreateAsync(Product_Req request, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<Product_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

        var validationMessage = await _productProcessService.ValidateRequestAsync(
            request.UsesProcess, request.Processes, cancellationToken);
        if (validationMessage is not null)
        {
            return DataResponse<Product_Res>.Failure(400, validationMessage);
        }

        var product = request.ToEntity<Product>();
        if (product is null)
        {
            return DataResponse<Product_Res>.Failure(400, "상품 정보를 생성할 수 없습니다.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            product.CreatedBy = user.CompanyUserId;
            product.UpdatedBy = null;

            await _dbContext.Products.AddAsync(product, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            await _productProcessService.SyncAsync(
                product.ProductId, request.UsesProcess ? request.Processes : null,
                user.CompanyUserId, cancellationToken);

            await _dbContext.MasterDataChangeHistories.AddAsync(new MasterDataChangeHistory
            {
                Category = "product",
                SourceId = product.ProductId,
                ChangeType = "created",
                ChangedBy = user.UserName,
                ChangedAt = DateTimeOffset.UtcNow,
                AfterData = JsonSerializer.SerializeToDocument(product, JsonSerializationOptions.CamelCase)
            }, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var response = product.ToResponse<Product_Res>()!;
            response.Processes = await _productProcessService.GetByProductIdAsync(product.ProductId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return DataResponse<Product_Res>.Success(response, responseCode: 201, message: "상품이 생성되었습니다.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<DataResponse<Product_Res>> UpdateAsync(int productId, Product_Req request, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<Product_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

        var validationMessage = await _productProcessService.ValidateRequestAsync(request.UsesProcess, request.Processes, cancellationToken);
        if (validationMessage is not null)
        {
            return DataResponse<Product_Res>.Failure(400, validationMessage);
        }

        var product = request.ToEntity<Product>();
        if (product is null)
        {
            return DataResponse<Product_Res>.Failure(400, "상품 정보를 수정할 수 없습니다.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existingProduct = await _dbContext.Products
                                                  .SingleOrDefaultAsync(current => current.ProductId == productId, cancellationToken);
            if (existingProduct is null)
            {
                return DataResponse<Product_Res>.Failure(404, "상품을 찾을 수 없습니다.");
            }

            var beforeData = JsonSerializer.SerializeToDocument(existingProduct, JsonSerializationOptions.CamelCase);
            var createdBy = existingProduct.CreatedBy;

            EntityMapper.Map(existingProduct, product);

            existingProduct.CreatedBy = createdBy;
            existingProduct.UpdatedBy = user.CompanyUserId;
            existingProduct.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            await _productProcessService.SyncAsync(
                productId, request.UsesProcess ? request.Processes : null,
                user.CompanyUserId, cancellationToken);

            await _dbContext.MasterDataChangeHistories.AddAsync(new MasterDataChangeHistory
            {
                Category = "product",
                SourceId = existingProduct.ProductId,
                ChangeType = "updated",
                ChangedBy = user.UserName,
                ChangedAt = DateTimeOffset.UtcNow,
                BeforeData = beforeData,
                AfterData = JsonSerializer.SerializeToDocument(existingProduct, JsonSerializationOptions.CamelCase)
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);

            var response = existingProduct.ToResponse<Product_Res>()!;
            response.Processes = await _productProcessService.GetByProductIdAsync(productId, cancellationToken);
            
            await transaction.CommitAsync(cancellationToken);

            return DataResponse<Product_Res>.Success(response, message: "상품이 수정되었습니다.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<DataResponse<Product_Res>> DeleteAsync(int productId, CancellationToken cancellationToken = default)
    {
        var user = _authenticatedUserService.GetUser();
        if (user is null)
        {
            return DataResponse<Product_Res>.Failure(401, "유저 정보가 올바르지 않습니다.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var product = await _dbContext.Products.SingleOrDefaultAsync(current => current.ProductId == productId, cancellationToken);
            if (product is null)
            {
                return DataResponse<Product_Res>.Failure(404, "상품을 찾을 수 없습니다.");
            }

            await _productProcessService.RemoveByProductIdAsync(productId, cancellationToken);

            _dbContext.Products.Remove(product);

            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return DataResponse<Product_Res>.Success(message: "상품이 삭제되었습니다.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
