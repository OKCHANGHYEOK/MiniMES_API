using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Authentication;

public class AuthenticationService : IAuthenticationService
{
	private readonly AppDbContext _dbContext;
	private readonly ITokenService _tokenService;
    private readonly IPasswordHasher<CompanyUser> _passwordHasher;
	private readonly IConfiguration _configuration;

	public AuthenticationService(
		AppDbContext dbContext,
        ITokenService tokenService,
		IPasswordHasher<CompanyUser> passwordHasher,
		IConfiguration configuration)
	{
		_dbContext = dbContext;
		_tokenService = tokenService;
		_passwordHasher = passwordHasher;
		_configuration = configuration;
	}

    public async Task<DataResponse<AuthResult>> SetAutentication(CompanyUser_Req request)
	{
		var response = new DataResponse<AuthResult>
		{
			IsSuccess = false
		};

		var user = request.ToEntity<CompanyUser>();

		if (user is null)
		{
			response.Message = "로그인 중 오류가 발생했습니다.";
			response.ResponseCode = 500;
			return response;
		}

		var loginUser = await _dbContext.CompanyUsers.SingleOrDefaultAsync(c => c.LoginId == user.LoginId);

		if (loginUser is null)
		{
			response.Message = "해당하는 사용자를 찾을 수 없습니다.";
			response.ResponseCode = 404;
			return response;
		}

		var validatePassword = _passwordHasher.VerifyHashedPassword(
			loginUser,
			loginUser.PasswordHash,
			user.PasswordOrigin
		);

		if (validatePassword == PasswordVerificationResult.Failed)
		{
			response.Message = "아이디 또는 비밀번호가 올바르지 않습니다.";
			response.ResponseCode = 401;
			return response;
		}

		if (!loginUser.IsActive)
		{
			response.Message = "비활성화된 사용자입니다.";
			response.ResponseCode = 403;
			return response;
		}

		if (validatePassword == PasswordVerificationResult.SuccessRehashNeeded)
		{
			loginUser.PasswordHash = _passwordHasher.HashPassword(
				loginUser,
				user.PasswordOrigin
			);
		}

		loginUser.LastLoginAt = DateTime.UtcNow;

		var accessToken = _tokenService.CreateAccessToken(loginUser);

		if (string.IsNullOrWhiteSpace(accessToken))
		{
			response.Message = "Access Token 생성 중 오류가 발생했습니다.";
			response.ResponseCode = 500;
			return response;
		}

		var refreshTokenResult = await _tokenService.SetRefreshToken(loginUser);

		if (!refreshTokenResult.IsSuccess || refreshTokenResult.Item is null)
		{
			response.Message = refreshTokenResult.Message;
			response.ResponseCode = refreshTokenResult.ResponseCode;
			return response;
		}

		// 민감한 사용자 정보 응답 제외
		loginUser.PasswordHash = string.Empty;
		loginUser.PasswordOrigin = string.Empty;

		var authResponse = new AuthResponse
		{
			User = loginUser,
			AccessToken = accessToken,
			IsAuthenticated = true
		};

		response.Item = new AuthResult
		{
			AuthResponse = authResponse,
			RefreshToken = refreshTokenResult.Item.RefreshToken
		};

		response.IsSuccess = true;
		response.ResponseCode = 200;

		return response;
	}

    public async Task<DataResponse<AuthResult>> Refresh(string refreshToken)
    {
        var response = new DataResponse<AuthResult>
        {
            IsSuccess = false
        };

		var tokenHash = TokenService.HashRefreshToken(refreshToken);
		var oldRefreshToken = await _dbContext.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == tokenHash);
		if (oldRefreshToken is null)
		{
			response.Message = "RefreshToken 이 올바르지 않습니다.";
			response.ResponseCode = 400;

			return response;
		}
		else if (oldRefreshToken.ExpiresAt <= DateTime.UtcNow)
		{
			response.Message = "RefreshToken 이 만료되었습니다. 다시 로그인 해주세요.";
			response.ResponseCode = 401;

			return response;
		}

		var loginUser = await _dbContext.CompanyUsers.FirstOrDefaultAsync(x => x.CompanyUserId == oldRefreshToken.CompanyUserId);
		if (loginUser is null || !loginUser.IsActive)
		{
			response.Message = "존재하지 않거나 탈퇴된 회원입니다.";
			response.ResponseCode = 401;

			return response;
		}

        var accessToken = _tokenService.CreateAccessToken(loginUser);

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            response.Message = "Access Token 생성 중 오류가 발생했습니다.";
            response.ResponseCode = 500;
            return response;
        }

        var result = await _tokenService.SetRefreshToken(loginUser);

        if (!result.IsSuccess || result.Item is null)
        {
            response.Message = result.Message;
            response.ResponseCode = result.ResponseCode;
            return response;
        }

		var newRefreshToken = result.Item.RefreshToken;
		if (newRefreshToken is null)
		{
			response.Message = "RefreshToken 발급 중 오류가 발생했습니다.";
			response.ResponseCode = 500;
			return response;
		}

		// 기존 RefreshToken 업데이트
		oldRefreshToken.RevokedAt = DateTime.UtcNow;
		oldRefreshToken.ReplacedByTokenId = newRefreshToken.RefreshTokenId;

		await _dbContext.SaveChangesAsync();

		// 민감한 사용자 정보 응답 제외
		loginUser.PasswordHash = string.Empty;
        loginUser.PasswordOrigin = string.Empty;

        var authResponse = new AuthResponse
        {
            User = loginUser,
            AccessToken = accessToken,
            IsAuthenticated = true
        };

        response.Item = new AuthResult
        {
			AuthResponse = authResponse,
			RefreshToken = result.Item.RefreshToken
        };

        response.IsSuccess = true;
		response.ResponseCode = 200;

		return response;
    }
}
