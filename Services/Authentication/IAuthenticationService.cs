using MiniMES_API.DTOs;
using MiniMES_API.Entities;

namespace MiniMES_API.Services.Authentication;

public interface IAuthenticationService
{
    Task<DataResponse<AuthResult>> SetAutentication(CompanyUser_Req user);
    Task<DataResponse<AuthResult>> Refresh(string refreshToken);
}
