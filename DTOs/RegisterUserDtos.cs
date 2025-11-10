namespace DTOs
{
    public class RegisterUserDto
    {
        public string Username { get; set; } = default!;
        public string Password { get; set; } = default!;
    }

    public class UserCreatedDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public int RoleId { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
