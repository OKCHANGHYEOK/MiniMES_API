using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Domain;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CommonCodesController : ControllerBase
{
    private readonly ICommonCodeService _commonCodeService;

    public CommonCodesController(ICommonCodeService commonCodeService)
    {
        _commonCodeService = commonCodeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCommonCodes([FromQuery] CommonCode_Req request, CancellationToken cancellationToken)
    {
        var ret = await _commonCodeService.GetCommonCodesAsync(request, cancellationToken);
        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCommonCode(int id, CancellationToken cancellationToken)
    {
        var ret = await _commonCodeService.GetByIdAsync(id, cancellationToken);
        return ret.IsSuccess ? Ok(ret) : StatusCode(ret.ResponseCode, ret);
    }
}

