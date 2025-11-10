using Dapper;
using DTOs;
using Models;
using Services.Interfaces;
using System.Data;

namespace Services
{
    public class SurveyService : ResponseService, ISurveyService
    {
        private readonly IDbConnection _db;

        public SurveyService(IDbConnection db)
        {
            _db = db;
        }
        public async Task<Response<Survey>> GetSurvey()
        {
            const string sql = @"SELECT id, Description, IsActive, CreatedAt FROM dbo.Survey;";

            var summary = await _db.QueryFirstOrDefaultAsync<Survey>(sql);
            if (summary is null)
                return InfoSuccessResponse<Survey>(MessageConst.SurveyInactive);

            return SuccessResponse(summary);
        }
    }
}
