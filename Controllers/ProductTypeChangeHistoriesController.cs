using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Domain;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductTypeChangeHistoriesController : ControllerBase
{
    private readonly IProductTypeChangeHistoryService _historyService;

    public ProductTypeChangeHistoriesController(IProductTypeChangeHistoryService historyService)
    {
        _historyService = historyService;
    }

    [HttpGet]
    public async Task<IActionResult> GetHistories(
        [FromQuery] ProductTypeChangeHistory_Req request,
        CancellationToken cancellationToken)
    {
        var response = await _historyService.GetHistoriesAsync(request, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetHistory(long id, CancellationToken cancellationToken)
    {
        var response = await _historyService.GetByIdAsync(id, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateHistory(
        [FromBody] ProductTypeChangeHistory_Req request,
        CancellationToken cancellationToken)
    {
        var response = await _historyService.CreateAsync(request, cancellationToken);
        return response.IsSuccess
            ? CreatedAtAction(nameof(GetHistory), new { id = response.Item!.HistoryId }, response)
            : StatusCode(response.ResponseCode, response);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateHistory(
        [FromBody] ProductTypeChangeHistory_Req request,
        long id,
        CancellationToken cancellationToken)
    {
        var response = await _historyService.UpdateAsync(id, request, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteHistory(long id, CancellationToken cancellationToken)
    {
        var response = await _historyService.DeleteAsync(id, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }
}
