namespace MiniMES_API.DTOs;

public class ProductDTO : BaseDTOWithUserInfo
{
    public int ProductTypeId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? ProductMaterial { get; set; }
    public string? ProductDescription { get; set; }
    public decimal? ProductWidth { get; set; }
    public decimal? ProductHeight { get; set; }
    public decimal? ProductWeight { get; set; }
    public decimal? ProductThickness { get; set; }
    public decimal? ProductUnitCost { get; set; }
    public bool UsesProcess { get; set; }
    public bool IsActive { get; set; }
}

public class Product_Req : ProductDTO
{
    public byte[]? ProductImage { get; set; } // 제품 이미지는 응답시 별도의 API에서 반환하도록 처리하므로 Product_Res 에는 제외
    public List<ProductProcess_Req>? Processes { get; set; }
}

public class Product_Res : ProductDTO
{
    public int ProductId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public List<ProductProcess_Res> Processes { get; set; } = [];
}

// 제품 이미지 반환용 응답
public class Product_Image_Res
{
    public int ProductId { get; set; }
    public byte[] ProductImage { get; set; } = [];
}
