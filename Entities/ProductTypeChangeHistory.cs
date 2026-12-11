using System.Text.Json;

namespace MiniMES_API.Entities;

public sealed class ProductTypeChangeHistory : BaseEntity
{
    public long HistoryId { get; set; }
    public int ProductTypeId { get; set; }
    public string ChangeType { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public JsonDocument? BeforeData { get; set; }
    public JsonDocument AfterData { get; set; } = null!;

    public ProductType ProductType { get; set; } = null!;
}
