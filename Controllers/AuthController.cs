using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using MiniMES_API.DTOs;
using MiniMES_API.Services.Authentication;

namespace MiniMES_API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private IAuthenticationService _authenticationService;
    private ITokenService _tokenService;
    
    public AuthController(IAuthenticationService authenticationService, ITokenService tokenService)
    {
        _authenticationService = authenticationService;
        _tokenService = tokenService;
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
        if (authentication.RefreshToken is null || string.IsNullOrWhiteSpace(authentication.RefreshToken.Token))
        {
            return StatusCode(result.ResponseCode, new { message = result.Message });
        }

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,                                // JS 에서 쿠키에 접근 제한
            Secure = true,                                  //  HTTPS 연결에서만 쿠키 전송
            SameSite = SameSiteMode.Lax,                    // 다른 사이트에서 발생한 요청에 쿠키를 보낼지 제어
            Path = "/api/auth"                               // 쿠키를 전송할 URL 경로 범위
        };

        // 자동 로그인 여부에 따른 만료 설정
        if (authentication.RefreshToken.IsPersistent)
        {
            cookieOptions.Expires = authentication.RefreshToken.ExpiresAt; // 쿠키 만료일
        }

        Response.Cookies.Append("refreshToken", authentication.RefreshToken.Token, cookieOptions);

        return Ok(new DataResponse<AuthResponse>
        {
            Item = authentication.AuthResponse,
            IsSuccess = true,
        });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await _tokenService.DiscardRefreshToken(refreshToken);
        }

        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            HttpOnly = true,                                // JS 에서 쿠키에 접근 제한
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/api/auth"
        });

        return Ok();
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return BadRequest();
        }

        var refreshResult = await _authenticationService.Refresh(refreshToken);
        if (refreshResult is null || refreshResult.Item is null)
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        var authentication = refreshResult.Item;
        if (authentication.RefreshToken is null || string.IsNullOrWhiteSpace(authentication.RefreshToken.Token))
        {
            return StatusCode(refreshResult.ResponseCode, new { message = refreshResult.Message });
        }

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,                                // JS 에서 쿠키에 접근 제한
            Secure = true,                                  //  HTTPS 연결에서만 쿠키 전송
            SameSite = SameSiteMode.Lax,                    // 다른 사이트에서 발생한 요청에 쿠키를 보낼지 제어
            Path = "/api/auth"                               // 쿠키를 전송할 URL 경로 범위
        };

        if (authentication.RefreshToken.IsPersistent)
        {
            cookieOptions.Expires = authentication.RefreshToken.ExpiresAt; // 쿠키 만료일
        }

        Response.Cookies.Append("refreshToken", authentication.RefreshToken.Token, cookieOptions);

        return Ok(new DataResponse<AuthResponse>
        {
            Item = authentication.AuthResponse,
            IsSuccess = true,
        });
    }
}

