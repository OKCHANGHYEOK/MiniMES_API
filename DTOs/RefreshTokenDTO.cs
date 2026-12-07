namespace MiniMES_API.DTOs;

public class RefreshTokenDTO : BaseDTO
{
    public int CompanyUserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public int? ReplacedByTokenId { get; set; }
    public bool IsPersistent { get; set; }
}

public sealed class RefreshToken_Req : RefreshTokenDTO
{
}

public sealed class RefreshToken_Res : RefreshTokenDTO
{
    public int RefreshTokenId { get; set; }
}
