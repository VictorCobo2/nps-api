using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models.Enums;
using Services;
using System.Security.Claims;

[ApiController]
[Route("[controller]")]
[Authorize(Roles = "1")] 
public class AdminController : ControllerBaseService
{
    private readonly INpsService _nps;

    public AdminController(INpsService nps)
    {
        _nps = nps;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<MyVoteDto>> Summary()
    {
        var response = await _nps.GetSummaryAsync();
        return SendResponse(response);
    }
}