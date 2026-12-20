namespace Movibe.Shared
{
    public class FriendDto //arkadaş listesinde (ve engellenenler listesinde) tek bir kişiyi taşır
    {
        public Guid UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string? ProfilePhotoUrl { get; set; } //boşsa baş harfli avatar gösterilir
    }
}
