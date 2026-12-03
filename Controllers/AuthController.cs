using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Authentication;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private IAuthenticationService _authenticationService;
        
    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] CompanyUser_Req user)
    {
        var result = await _authenticationService.SetAutentication(user);           
        if (result.Item is null || !result.IsSuccess)
        {
            return result.ResponseCode switch
            {
                401 => Unauthorized(result.Message),
                403 => StatusCode(StatusCodes.Status403Forbidden, result.Message),
                404 => NotFound(result.Message),
                500 => StatusCode(StatusCodes.Status500InternalServerError, new { result.Message }),
                _ => StatusCode(StatusCodes.Status400BadRequest)
            };
        }

        var authentication = result.Item;
        if (string.IsNullOrWhiteSpace(authentication.RefreshToken))
        {
            return StatusCode(result.ResponseCode, new { message = result.Message });
        }

        Response.Cookies.Append("refreshToken", authentication.RefreshToken, new CookieOptions
        {
            HttpOnly = true,                                // JS 에서 쿠키에 접근 제한
            Secure = true,                                  //  HTTPS 연결에서만 쿠키 전송
            SameSite = SameSiteMode.Lax,                    // 다른 사이트에서 발생한 요청에 쿠키를 보낼지 제어
            Expires = authentication.RefreshTokenExpiresAt, // 쿠키 만료일
            Path = "api/auth"                               // 쿠키를 전송할 URL 경로 범위
        });

        return Ok(new DataResponse<AuthResponse>
        {
            Item = authentication.AuthResponse,
            IsSuccess = true,
        });
    }
}
