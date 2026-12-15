namespace MiniMES_API.DTOs;

public class CommonCodeDTO : BaseDTO
{
    public string CommonCodeCategory { get; set; } = string.Empty;
    public string CommonCodeGroup { get; set; } = string.Empty;
    public string CommonCodeValue { get; set; } = string.Empty;
    public string CommonCodeName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public sealed class CommonCode_Req : CommonCodeDTO
{
}

public sealed class CommonCode_Res : CommonCodeDTO
{
    public int CommonCodeId { get; set; }
}

