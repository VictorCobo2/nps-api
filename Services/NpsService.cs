using Dapper;
using DTOs;
using Models;
using System.Data;

namespace Services
{
    public class NpsService : ResponseService, INpsService
    {
        private readonly IDbConnection _db;

        public NpsService(IDbConnection db)
        {
            _db = db;
        }

        public async Task<Response<MyVoteDto>> VoteAsync(int userId, VoteRequestDto dto)
        {
            if (dto.Score < 0 || dto.Score > 10)
                return InfoResponse<MyVoteDto>("El puntaje debe estar entre 0 y 10.");

            var surveyId = dto.SurveyId;
            if (surveyId == 0)
                surveyId = await _db.ExecuteScalarAsync<int?>(
                    "SELECT TOP 1 Id FROM dbo.Survey WHERE IsActive = 1 ORDER BY Id DESC"
                ) ?? 0;

            if (surveyId == 0)
                return InfoResponse<MyVoteDto>(MessageConst.SurveyInactive);

            var alreadyVoted = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM dbo.Vote WHERE SurveyId = @s AND UserId = @u",
                new { s = surveyId, u = userId });
            if (alreadyVoted > 0)
                return InfoResponse<MyVoteDto>(MessageConst.VoteAlreadyExists);

            const string insertSql = @"
                INSERT INTO dbo.Vote (SurveyId, UserId, Score, CreatedAt)
                OUTPUT INSERTED.SurveyId, INSERTED.Score, INSERTED.CreatedAt
                VALUES (@SurveyId, @UserId, @Score, SYSDATETIME());";

            try
            {
                var vote = await _db.QuerySingleAsync<MyVoteDto>(insertSql,
                    new { SurveyId = surveyId, UserId = userId, Score = dto.Score });

                return SuccessResponse(vote, MessageConst.VoteSuccess);
            }
            catch (Exception ex)
            {
                return ErrorResponse<MyVoteDto>($"Error al registrar el voto: {ex.Message}");
            }
        }

        public async Task<Response<MyVoteDto>> GetMyVoteAsync(int userId)
        {
            const string sql = @"
                SELECT TOP 1 SurveyId, Score, CreatedAt
                FROM dbo.Vote
                WHERE UserId = @UserId
                ORDER BY CreatedAt DESC;";

            var result = await _db.QueryFirstOrDefaultAsync<MyVoteDto>(sql, new { UserId = userId });
            if (result is null)
                return InfoSuccessResponse<MyVoteDto>("No has votado aún.");

            return SuccessResponse(result);
        }

        public async Task<Response<NpsSummaryDto>> GetSummaryAsync()
        {
            const string sql = @"
                SELECT 
                    s.Id AS SurveyId,
                    s.Description,
                    COUNT(v.Id) AS TotalVotes,
                    SUM(CASE WHEN v.Score >= 9 THEN 1 ELSE 0 END) AS Promoters,
                    SUM(CASE WHEN v.Score BETWEEN 7 AND 8 THEN 1 ELSE 0 END) AS Passives,
                    SUM(CASE WHEN v.Score <= 6 THEN 1 ELSE 0 END) AS Detractors,
                    CASE WHEN COUNT(v.Id) = 0 THEN 0
                         ELSE (CAST(SUM(CASE WHEN v.Score >= 9 THEN 1 ELSE 0 END) AS DECIMAL(10,2)) -
                               CAST(SUM(CASE WHEN v.Score <= 6 THEN 1 ELSE 0 END) AS DECIMAL(10,2)))
                              / COUNT(v.Id) * 100
                    END AS Nps
                FROM dbo.Survey s
                LEFT JOIN dbo.Vote v ON v.SurveyId = s.Id
                WHERE s.IsActive = 1
                GROUP BY s.Id, s.Description;";

            var summary = await _db.QueryFirstOrDefaultAsync<NpsSummaryDto>(sql);
            if (summary is null)
                return InfoSuccessResponse<NpsSummaryDto>("No hay datos de encuestas activas.");

            return SuccessResponse(summary);
        }
    }
}
