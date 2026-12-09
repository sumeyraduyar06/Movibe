using System.ComponentModel.DataAnnotations;

namespace Movibe.Shared
{
    public class UpdatePreferencesDto
    {
        [Required(ErrorMessage = "Tür listesi boş olamaz.")]
        public int[] GenreIds { get; set; } = Array.Empty<int>();
    }
}
