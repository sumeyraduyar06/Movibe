namespace Movibe.Shared
{
    public class UserProfileDto
    {
        public Guid UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int Age { get; set; }

        public string? ProfilePhotoUrl { get; set; }
    }
}
