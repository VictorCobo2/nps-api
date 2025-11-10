using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services;
using Services.Interfaces;

[ApiController]
[Route("[controller]")]
[Authorize(Roles = "2")] 
public class SurveyController : ControllerBaseService
{
    private readonly ISurveyService _survey;

    public SurveyController(ISurveyService survey)
    {
        _survey = survey;
    }

    [HttpGet]
    public async Task<ActionResult<Survey>> Summary()
    {
        var response = await _survey.GetSurvey();
        return SendResponse(response);
    }
}