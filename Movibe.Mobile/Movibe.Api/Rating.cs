namespace Movibe.Api
{
    public class Rating
    {
        public Guid UserId { get; set; } //puanı veren kullanıcının  kimliğini guidle tutuyor
        public int TmdbId { get; set; }
        public int Score { get; set; }
    }
}
