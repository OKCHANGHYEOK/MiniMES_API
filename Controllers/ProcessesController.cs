using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Domain;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProcessesController : ControllerBase
{
    private readonly IProcessService _processService;

    public ProcessesController(IProcessService processService)
    {
        _processService = processService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProcesses([FromQuery] Process_Req request, CancellationToken cancellationToken)
    {
        var response = await _processService.GetProcessesAsync(request, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProcess(int id, CancellationToken cancellationToken)
    {
        var response = await _processService.GetByIdAsync(id, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProcess([FromBody] Process_Req request, CancellationToken cancellationToken)
    {
        var response = await _processService.CreateAsync(request, cancellationToken);
        return response.IsSuccess
            ? CreatedAtAction(nameof(GetProcess), new { id = response.Item!.ProcessId }, response)
            : StatusCode(response.ResponseCode, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProcess(
        [FromBody] Process_Req request,
        int id,
        CancellationToken cancellationToken)
    {
        var response = await _processService.UpdateAsync(id, request, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProcess(int id, CancellationToken cancellationToken)
    {
        var response = await _processService.DeleteAsync(id, cancellationToken);
        return response.IsSuccess ? Ok(response) : StatusCode(response.ResponseCode, response);
    }
}

