using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models.Enums;
using Services;
using System.Security.Claims;

[ApiController]
[Route("[controller]")]
[Authorize(Roles = "2")] 
public class VoterController : ControllerBaseService
{
    private readonly INpsService _nps;

    public VoterController(INpsService nps)
    {
        _nps = nps;
    }

    [HttpPost("vote")]
    public async Task<ActionResult<MyVoteDto>> Vote([FromBody] VoteRequestDto dto)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var response = await _nps.VoteAsync(userId, dto);
        return SendResponse(response);
    }

    [HttpGet("myvote")]
    public async Task<ActionResult<MyVoteDto>> MyVote()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var response = await _nps.GetMyVoteAsync(userId);
        return SendResponse(response);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<MyVoteDto>> Summary()
    {
        var response = await _nps.GetSummaryAsync();
        return SendResponse(response);
    }
}