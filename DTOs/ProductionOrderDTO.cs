namespace MiniMES_API.DTOs;

public class ProductionOrderDTO : BaseDTO
{
    public int ProductId { get; set; }
    public string ProductionOrderCode { get; set; } = string.Empty;
    public string ProductionOrderStatus { get; set; } = string.Empty;
    public int ProductionQuantity { get; set; }
    public DateTime? PlannedStartAt { get; set; }
    public DateTime? PlannedEndAt { get; set; }
}

public sealed class ProductionOrder_Req : ProductionOrderDTO
{
}

public sealed class ProductionOrder_Res : ProductionOrderDTO
{
    public int ProductionOrderId { get; set; }
}

