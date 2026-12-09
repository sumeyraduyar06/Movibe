using System.ComponentModel.DataAnnotations;

namespace Movibe.Shared
{
    public class UpdateProfileDto
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yaş zorunludur.")]
        [Range(1, 120, ErrorMessage = "Geçerli bir yaş giriniz.")]
        public int Age { get; set; }

        public string? ProfilePhotoUrl { get; set; }
    }
}
