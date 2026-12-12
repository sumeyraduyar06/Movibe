using System.ComponentModel.DataAnnotations;

namespace Movibe.Shared
{
    public class CreateMovieSuggestionDto //"Tavsiye Et" penceresinden API'ye giden film tavsiyesi paketi
    {
        [Required(ErrorMessage = "Alıcı kullanıcı zorunludur.")]
        public Guid RecipientUserId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir film seçiniz.")]
        public int TmdbId { get; set; }

        [MaxLength(250, ErrorMessage = "Tavsiye notu en fazla 250 karakter olabilir.")]
        public string? Message { get; set; } //isteğe bağlı kısa not
    }
}
