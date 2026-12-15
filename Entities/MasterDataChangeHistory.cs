using System.Text.Json;

namespace MiniMES_API.Entities;

public sealed class MasterDataChangeHistory : BaseEntity
{
    public long HistoryId { get; set; }
    public string Category { get; set; } = string.Empty;
    public int SourceId { get; set; }
    public string ChangeType { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public JsonDocument? BeforeData { get; set; }
    public JsonDocument AfterData { get; set; } = null!;

}
