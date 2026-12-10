namespace Movibe.Shared
{
    public class UserSearchResultDto //kullanıcı adı aramasında bulunan tek bir kişiyi ve mevcut ilişki durumunu taşır
    {
        public Guid UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string? ProfilePhotoUrl { get; set; } //boşsa baş harfli avatar gösterilir

        public RelationshipStatus RelationshipStatus { get; set; } = RelationshipStatus.None;
    }
}
