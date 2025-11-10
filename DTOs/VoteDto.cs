namespace DTOs
{
    public class VoteRequestDto
    {
        public int SurveyId { get; set; }
        public byte Score { get; set; }
    }

    public class MyVoteDto
    {
        public int SurveyId { get; set; }
        public byte Score { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class NpsSummaryDto
    {
        public int SurveyId { get; set; }
        public string Description { get; set; } = default!;
        public int TotalVotes { get; set; }
        public int Promoters { get; set; }
        public int Passives { get; set; }
        public int Detractors { get; set; }
        public decimal Nps { get; set; }
    }
}
