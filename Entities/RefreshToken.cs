using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MiniMES_API.Entities;

public class RefreshToken : BaseEntity
{
    public int RefreshTokenId { get; set; }
    public int CompanyUserId { get; set; }

    [MaxLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    [NotMapped]
    [JsonIgnore]
    public string? Token { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public int? ReplacedByTokenId { get; set; }
    public bool IsPersistent { get; set; }

    public CompanyUser CompanyUser { get; set; } = null!;
    public RefreshToken? ReplacedByToken { get; set; }
}
