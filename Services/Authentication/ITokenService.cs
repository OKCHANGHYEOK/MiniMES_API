using MiniMES_API.DTOs;
using MiniMES_API.Entities;

namespace MiniMES_API.Services.Authentication;

public interface ITokenService
{
    string CreateAccessToken(CompanyUser companyUser);
    Task<DataResponse<AuthResult>> SetRefreshToken(CompanyUser companyUser);
    Task DiscardRefreshToken(string refreshToken);
}
