using MiniMES_API.Entities;
using System.ComponentModel.DataAnnotations;

public class ProductionOrder : BaseEntity
{
    public int ProductionOrderId { get; set; }

    public int ProductId { get; set; }

    [MaxLength(30)]
    public string ProductionOrderCode { get; set; } = string.Empty;

    [MaxLength(20)]
    public string ProductionOrderStatus { get; set; } = string.Empty;

    public int ProductionQuantity { get; set; }

    public DateTime? PlannedStartAt { get; set; }

    public DateTime? PlannedEndAt { get; set; }
}