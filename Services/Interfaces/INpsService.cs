using DTOs;
using Models;

namespace Services
{
    public interface INpsService
    {
        Task<Response<MyVoteDto>> VoteAsync(int userId, VoteRequestDto dto);
        Task<Response<MyVoteDto>> GetMyVoteAsync(int userId);
        Task<Response<NpsSummaryDto>> GetSummaryAsync();
    }
}
