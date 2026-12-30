namespace MiniMES_API.DTOs;

public sealed class MasterDataDTO
{
    public long TotalCount { get; set; }
    public string Category { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
}
