namespace Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = default!;
        public byte[] PasswordHash { get; set; } = default!;
        public byte[] PasswordSalt { get; set; } = default!;
        public int RoleId { get; set; }
        public bool IsActive { get; set; } = true;
        public int FailedLoginCount { get; set; }
        public DateTime? BlockedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdateAt { get; set; }
    }
}
