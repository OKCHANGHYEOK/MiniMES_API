using System.Text.Json;

namespace MiniMES_API.DTOs;

public class MasterDataChangeHistoryDTO : BaseDTO
{
    public string? Category { get; set; }
    public int? SourceId { get; set; }
    public string? ChangeType { get; set; }
    public string? ChangedBy { get; set; }
    public DateTimeOffset? ChangedAt { get; set; }
    public JsonDocument? BeforeData { get; set; }
    public JsonDocument? AfterData { get; set; }
}

public sealed class MasterDataChangeHistory_Req : MasterDataChangeHistoryDTO
{
}

public sealed class MasterDataChangeHistory_Res : MasterDataChangeHistoryDTO
{
    public long HistoryId { get; set; }
}

