namespace MiniMES_API.DTOs;

public class ProcessDTO : BaseDTOWithUserInfo
{
    public string? ProcessCode { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public string? ProcessDescription { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Process_Req : ProcessDTO
{
}

public sealed class Process_Res : ProcessDTO
{
    public int ProcessId { get; set; }
}

