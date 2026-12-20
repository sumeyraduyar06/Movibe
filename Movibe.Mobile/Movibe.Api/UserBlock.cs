namespace Movibe.Api
{
    public class UserBlock //hangi kullanıcının hangi kullanıcıyı engellediğini tutar
    {
        public Guid BlockerUserId { get; set; } //engelleyen kullanıcı

        public Guid BlockedUserId { get; set; } //engellenen kullanıcı

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}

