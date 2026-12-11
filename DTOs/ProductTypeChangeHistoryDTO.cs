using MiniMES_API.Entities;
using System.Text.Json;

namespace MiniMES_API.DTOs;

public class ProductTypeChangeHistoryDTO : BaseDTO
{
    public int? ProductTypeId { get; set; }
    public string? ChangeType { get; set; }
    public string? ChangedBy { get; set; }
    public DateTimeOffset? ChangedAt { get; set; }
    public ProductType? BeforeData { get; set; }
    public ProductType? AfterData { get; set; }
}

public sealed class ProductTypeChangeHistory_Req : ProductTypeChangeHistoryDTO
{
}

public sealed class ProductTypeChangeHistory_Res : ProductTypeChangeHistoryDTO
{
    public long HistoryId { get; set; }
}
