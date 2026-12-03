using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.DTOs;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;

namespace MiniMES_API.Services.Authentication;

public class AuthenticationService : IAuthenticationService
{
	private readonly AppDbContext _dbContext;
	private readonly TokenService _tokenService;
	private readonly IPasswordHasher<CompanyUser> _passwordHasher;
	private readonly IConfiguration _configuration;

	public AuthenticationService(
		AppDbContext dbContext,
		TokenService tokenService,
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

		var loginUser = await _dbContext.CompanyUsers
			.SingleOrDefaultAsync(c => c.LoginId == user.LoginId);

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

		var refreshTokenResult = await SetRefreshToken(loginUser);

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
			RefreshToken = refreshTokenResult.Item.RefreshToken,
			RefreshTokenExpiresAt = refreshTokenResult.Item.RefreshTokenExpiresAt
		};

		response.IsSuccess = true;
		response.ResponseCode = 200;

		return response;
	}

	private async Task<DataResponse<AuthResult>> SetRefreshToken(CompanyUser user)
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

		var refreshToken = _tokenService.CreateRefreshToken();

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
			TokenHash = _tokenService.HashRefreshToken(refreshToken),
			CreatedAt = now,
			ExpiresAt = now.AddDays(refreshTokenDays)
		};

		_dbContext.RefreshTokens.Add(refreshTokenEntity);

		await _dbContext.SaveChangesAsync();

		result.Item = new AuthResult
		{
			RefreshToken = refreshToken,
			RefreshTokenExpiresAt = refreshTokenEntity.ExpiresAt
		};
		result.IsSuccess = true;
		result.ResponseCode = 200;

		return result;
	}
}
