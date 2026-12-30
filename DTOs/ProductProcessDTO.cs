namespace MiniMES_API.DTOs;

public sealed class ProductProcess_Req
{
    public int ProcessId { get; set; }
    public int ProcessSequence { get; set; }
    public int? ProcessDuration { get; set; }
    public decimal? ProcessUnitCost { get; set; }
}

public sealed class ProductProcess_Res : BaseDTO
{
    public int ProductProcessId { get; set; }
    public int ProductId { get; set; }
    public int ProcessId { get; set; }
    public int ProcessSequence { get; set; }
    public int? ProcessDuration { get; set; }
    public decimal? ProcessUnitCost { get; set; }
    public string ProcessName { get; set; } = string.Empty;
}
