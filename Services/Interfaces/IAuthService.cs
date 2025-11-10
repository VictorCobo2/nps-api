using DTOs;
using Models;

namespace Services.Interfaces
{
    public interface IAuthService
    {
        Task<Response<LoginResultDto>> LoginAsync(string username, string password, string? ipAddress);
        Task<Response<UserCreatedDto>> RegisterAsync(RegisterUserDto dto);
        Task<Response<RefreshTokenResultDto>> RefreshAsync(RefreshTokenRequestDto dto, string? ipAddress, string? userAgent);
        Task<Response<bool>> RevokeAsync(RevokeRequestDto dto, string? ipAddress);
    }
}
