namespace Movibe.Shared
{
    public class MovieSuggestionDto //gelen veya gönderilen tavsiyeler listesindeki tek bir tavsiye kartını taşır
    {
        public Guid Id { get; set; } //silme işleminde kullanılan tavsiye kimliği

        public MovieDto Movie { get; set; } = new(); //afiş, başlık, yıl gibi film kartı bilgileri

        public Guid SenderUserId { get; set; }

        public string SenderUsername { get; set; } = string.Empty;

        public Guid RecipientUserId { get; set; }

        public string RecipientUsername { get; set; } = string.Empty;

        public string? Message { get; set; } //isteğe bağlı kısa not

        public DateTimeOffset CreatedAt { get; set; }
    }
}
