namespace MiniMES_API.Entities;

public sealed class ProductProcess : BaseEntity
{
    public int ProductProcessId { get; set; }
    public int ProductId { get; set; }
    public int ProcessId { get; set; }
    public int ProcessSequence { get; set; }
    public int? ProcessDuration { get; set; }
    public decimal? ProcessUnitCost { get; set; }

    public Product Product { get; set; } = null!;
    public Process Process { get; set; } = null!;
}
