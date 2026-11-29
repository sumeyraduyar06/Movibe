using System.ComponentModel.DataAnnotations;

namespace Movibe.Shared
{
    public class CreateWatchlistDto
    {
        [Required(ErrorMessage = "Liste adı boş olamaz.")]
        public string Name { get; set; } = string.Empty;
    }
}