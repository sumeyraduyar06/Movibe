namespace Movibe.Api
{
    public class MovieSuggestion //bir kullanıcının arkadaşına gönderdiği film tavsiyesini tutar
    {
        public Guid Id { get; set; } = Guid.NewGuid(); //tavsiyenin kimliği (silme işleminde kullanılır)

        public Guid SenderUserId { get; set; } //tavsiyeyi gönderen kullanıcı

        public Guid RecipientUserId { get; set; } //tavsiyeyi alan kullanıcı

        public int TmdbId { get; set; } //tavsiye edilen film

        public string? Message { get; set; } //isteğe bağlı kısa not (en fazla 250 karakter)

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}

