using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace MiniMES_API.Services.Authentication;

public sealed class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _dbContext;

    public TokenService(IConfiguration configuration, AppDbContext dbContext)
    {
        _configuration = configuration;
        _dbContext = dbContext;
    }

    public string CreateAccessToken(CompanyUser user)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var secretKey = _configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("Jwt SecretKey 설정이 올바르지 않습니다.");

        var claimns = new[]
        {
            new Claim("CompanyId", user.CompanyId.ToString()),
            new Claim("CompanyUserId", user.CompanyUserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Sub, user.LoginId),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Role, user.Position ?? "USR"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var crendentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)), SecurityAlgorithms.HmacSha256);
        var expires = DateTime.Now.AddMinutes(jwtSection.GetValue<int>("AccessTokentMinutes"));
        var token = new JwtSecurityToken(issuer: jwtSection["Issuer"], audience: jwtSection["Audience"], claims: claimns, expires: expires, signingCredentials: crendentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<DataResponse<AuthResult>> SetRefreshToken(CompanyUser user, bool isPersistent = false)
    {
        var result = new DataResponse<AuthResult>
        {
            IsSuccess = false
        };

        var refreshTokenDays = _configuration.GetValue<int?>("Jwt:RefreshTokenDays") ?? 7;

        if (refreshTokenDays <= 0)
        {
            result.Message = "Refresh Token 만료 기간 설정이 올바르지 않습니다.";
            result.ResponseCode = 500;
            return result;
        }

        var refreshToken = CreateRefreshToken();

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            result.Message = "Refresh Token 생성 중 오류가 발생했습니다.";
            result.ResponseCode = 500;
            return result;
        }

        var now = DateTimeOffset.UtcNow;

        var refreshTokenEntity = new RefreshToken
        {
            CompanyUserId = user.CompanyUserId,
            TokenHash = HashRefreshToken(refreshToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(refreshTokenDays),
            IsPersistent = isPersistent
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);

        await _dbContext.SaveChangesAsync();

        result.Item = new AuthResult
        {
            RefreshToken = refreshTokenEntity
        };

        refreshTokenEntity.Token = refreshToken;

        result.IsSuccess = true;
        result.ResponseCode = 200;

        return result;
    }


    public async Task DiscardRefreshToken(string refreshToken)
    {
        var tokenHash = HashRefreshToken(refreshToken);

        var savedToken = await _dbContext.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == tokenHash);
        if (savedToken != null && savedToken.RevokedAt == null)
        {
            savedToken.RevokedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
        }
    }

    public static string HashRefreshToken(string refreshToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    private static string CreateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}
