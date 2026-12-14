using Microsoft.EntityFrameworkCore;
using MiniMES_API.Common;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Domain;

public sealed class ProductService : IProductService
{
    private readonly AppDbContext _dbContext;

    public ProductService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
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

        var products = await orderedProducts
                                  .Skip(pagination.GetOffset())
                                  .Take(pagination.PageSize)
                                  .ToListAsync(cancellationToken);

        return DataResponse<Product_Res>.Success(
            items: products.Select(product => product.ToResponse<Product_Res>()!).ToList(),
            pagination: pagination);
    }

    public async Task<DataResponse<Product_Res>> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
                                      .AsNoTracking()
                                      .SingleOrDefaultAsync(current => current.ProductId == productId,
                                                            cancellationToken);

        return product is null
            ? DataResponse<Product_Res>.Failure(404, "상품을 찾을 수 없습니다.")
            : DataResponse<Product_Res>.Success(item: product.ToResponse<Product_Res>());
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

        var pagination = PaginationMetadata.Create(
            await query.CountAsync(cancellationToken), request.PageIndex, request.PageSize);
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
        var product = request.ToEntity<Product>();
        if (product is null)
            return DataResponse<Product_Res>.Failure(400, "상품 정보를 생성할 수 없습니다.");

        _dbContext.Products.Add(product);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Product_Res>.Success(product.ToResponse<Product_Res>(), responseCode: 201, message: "상품이 생성되었습니다.");
    }

    public async Task<DataResponse<Product_Res>> UpdateAsync(int productId, Product_Req request, CancellationToken cancellationToken = default)
    {
        var existingProduct = await _dbContext.Products
                                              .SingleOrDefaultAsync(current => current.ProductId == productId, cancellationToken);

        if (existingProduct is null)
        {
            return DataResponse<Product_Res>.Failure(404, "상품을 찾을 수 없습니다.");
        }

        var product = request.ToEntity<Product>();
        if (product is null)
            return DataResponse<Product_Res>.Failure(400, "상품 정보를 수정할 수 없습니다.");
        
        EntityMapper.Map(existingProduct, product);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Product_Res>.Success(existingProduct.ToResponse<Product_Res>(), message: "상품이 수정되었습니다.");
    }

    public async Task<DataResponse<Product_Res>> DeleteAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.SingleOrDefaultAsync(current => current.ProductId == productId, cancellationToken);

        if (product is null)
        {
            return DataResponse<Product_Res>.Failure(404, "상품을 찾을 수 없습니다.");
        }

        _dbContext.Products.Remove(product);
        
        await _dbContext.SaveChangesAsync(cancellationToken);

        return DataResponse<Product_Res>.Success(message: "상품이 삭제되었습니다.");
    }
}
