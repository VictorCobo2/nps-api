using DTOs;
using Models;

namespace Services.Interfaces
{
    public interface ISurveyService
    {
        Task<Response<Survey>> GetSurvey();
    }
}
