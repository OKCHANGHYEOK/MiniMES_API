using MiniMES_API.Entities;

namespace MiniMES_API.DTOs;

public sealed class AuthResponse
{
    public CompanyUser? User { get; set; }
    public string? AccessToken { get; set; }
    public bool IsAuthenticated { get; set; }
}

public sealed class AuthResult
{
    public AuthResponse AuthResponse { get; set; } = default!;
    public string? RefreshToken { get; set; }
    public DateTimeOffset? RefreshTokenExpiresAt { get; set; }

    public void ClearRefreshTokens()
    {
        this.RefreshToken = null;
        this.RefreshTokenExpiresAt = null;
    }
}