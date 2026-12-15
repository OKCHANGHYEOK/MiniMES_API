namespace MiniMES_API.Entities;

public sealed class CommonCode : BaseEntity
{
    public int CommonCodeId { get; set; }
    public string CommonCodeCategory { get; set; } = string.Empty;
    public string CommonCodeGroup { get; set; } = string.Empty;
    public string CommonCodeValue { get; set; } = string.Empty;
    public string CommonCodeName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

