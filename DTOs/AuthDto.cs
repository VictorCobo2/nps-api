namespace DTOs
{
    public class LoginRequestDto
    {
        public string Username { get; set; } = default!;
        public string Password { get; set; } = default!;
    }

    public class LoginResultDto
    {
        public string AccessToken { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; }
        public int RoleId { get; set; }
        public string RefreshToken { get; set; } = default!;
        public DateTime RefreshExpiresAt { get; set; }
    }

    public class RefreshTokenRequestDto
    {
        public string RefreshToken { get; set; } = default!;
    }

    public class RefreshTokenResultDto
    {
        public string AccessToken { get; set; } = default!;
        public DateTime ExpiresAt { get; set; }
        public string RefreshToken { get; set; } = default!;
        public DateTime RefreshExpiresAt { get; set; }
    }

    public class RevokeRequestDto
    {
        public string RefreshToken { get; set; } = default!;
    }
}
