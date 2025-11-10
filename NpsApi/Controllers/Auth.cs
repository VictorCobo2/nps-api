using DTOs;
using Microsoft.AspNetCore.Mvc;
using Models;
using NpsApi.Services;
using Services;
using Services.Interfaces;

[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBaseService
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("login")]
    public async Task<ActionResult<LoginResultDto>> Login([FromBody] LoginRequestDto dto)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        Response<LoginResultDto> response = await _auth.LoginAsync(dto.Username, dto.Password, ip);
        return SendResponse(response);
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserCreatedDto>> Register([FromBody] RegisterUserDto dto)
    {
        Response<UserCreatedDto> response = await _auth.RegisterAsync(dto);
        return SendResponse(response);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<RefreshTokenResultDto>> Refresh([FromBody] RefreshTokenRequestDto dto)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers["User-Agent"].ToString();
        var response = await _auth.RefreshAsync(dto, ip, ua);
        return SendResponse(response);
    }

    [HttpPost("logout")]
    public async Task<ActionResult<Response<bool>>> Revoke([FromBody] RevokeRequestDto dto)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var response = await _auth.RevokeAsync(dto, ip);
        return SendResponse(response);
    }
}
