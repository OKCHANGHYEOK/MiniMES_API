using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Domain;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProducts([FromQuery] Product_Req request, CancellationToken cancellationToken)
    {
        var ret = await _productService.GetProductsAsync(request, cancellationToken);
        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    // ?®Í±¥ Ï°∞Ìöå
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProduct(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        return product.IsSuccess ? Ok(product) : StatusCode(product.ResponseCode, product);
    }

    [HttpGet("images")]
    public async Task<IActionResult> GetProductImages([FromQuery] Product_Req request, CancellationToken cancellationToken)
    {
        var ret = await _productService.GetProductImagesAsync(request, cancellationToken);
        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    // ?±Î°ù
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] Product_Req request, CancellationToken cancellationToken)
    {
        var ret = await _productService.CreateAsync(request, cancellationToken);
        return ret.IsSuccess
            ? CreatedAtAction(nameof(GetProduct), new { id = ret.Item!.ProductId }, ret)
            : StatusCode(ret.ResponseCode, ret);
    }

    // ?òÏ†ï
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProduct([FromBody] Product_Req request, int id, CancellationToken cancellationToken)
    {
        var ret = await _productService.UpdateAsync(id, request, cancellationToken);

        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    // ??†ú
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var deleted = await _productService.DeleteAsync(id, cancellationToken);
        return deleted.IsSuccess ? Ok(deleted) : StatusCode(deleted.ResponseCode, deleted);
    }
}

