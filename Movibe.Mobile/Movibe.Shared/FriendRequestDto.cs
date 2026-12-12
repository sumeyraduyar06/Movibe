namespace Movibe.Shared
{
    public class FriendRequestDto //oturumdaki kullanıcıya gelen tek bir arkadaşlık isteğini, isteği gönderen kişinin bilgileriyle taşır
    {
        public Guid FriendshipId { get; set; } //kabul / ret işlemlerinde kullanılan istek kimliği

        public Guid UserId { get; set; } //isteği gönderen kullanıcının kimliği

        public string Username { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string? ProfilePhotoUrl { get; set; } //boşsa baş harfli avatar gösterilir

        public DateTimeOffset CreatedAt { get; set; }
    }
}
