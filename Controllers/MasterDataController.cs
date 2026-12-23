using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMES_API.Services.Domain;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MasterDataController : ControllerBase
{
    private readonly IMasterDataService _masterDataService;

    public MasterDataController(IMasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet("counts")]
    public async Task<IActionResult> GetMasterDataCounts(CancellationToken cancellationToken)
    {
        var response = await _masterDataService.GetMasterDataCountsAsync(cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }
}
