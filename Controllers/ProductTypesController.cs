using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Domain;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductTypesController : ControllerBase
{
    private readonly IProductTypeService _productTypeService;

    public ProductTypesController(IProductTypeService productTypeService)
    {
        _productTypeService = productTypeService;
    }

    // ?ÑÏ≤¥ Ï°∞Ìöå
    [HttpGet]
    public async Task<IActionResult> GetProductTypes([FromQuery] ProductType_Req request, CancellationToken cancellationToken)
    {
        var ret = await _productTypeService.GetProductTypesAsync(request, cancellationToken);
        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    // ?®Í±¥ Ï°∞Ìöå
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProductType(int id, CancellationToken cancellationToken)
    {
        var ret = await _productTypeService.GetByIdAsync(id, cancellationToken);
        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    // ?±Î°ù
    [HttpPost]
    public async Task<IActionResult> CreateProductType([FromBody] ProductType_Req request, CancellationToken cancellationToken)
    {
        var ret = await _productTypeService.CreateAsync(request, cancellationToken);
        return ret.IsSuccess
            ? CreatedAtAction(nameof(GetProductType), new { id = ret.Item!.ProductTypeId }, ret)
            : StatusCode(ret.ResponseCode, ret);
    }

    // ?òÏ†ï
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProductType([FromBody] ProductType_Req request, int id, CancellationToken cancellationToken)
    {
        var ret = await _productTypeService.UpdateAsync(id, request, cancellationToken);

        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    // ??†ú
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProductType(int id, CancellationToken cancellationToken)
    {
        var ret = await _productTypeService.DeleteAsync(id, cancellationToken);

        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }
}

