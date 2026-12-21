namespace MiniMES_API.Entities;

public sealed class Process : BaseEntity
{
    public int ProcessId { get; set; }
    public string? ProcessCode { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public string? ProcessDescription { get; set; }
}
