using System.ComponentModel.DataAnnotations;

namespace Movibe.Shared
{
    public class SendFriendRequestDto //arkadaşlık isteği gönderirken mobilden API'ye giden paket
    {
        [Required(ErrorMessage = "Alıcı kullanıcı zorunludur.")]
        public Guid RecipientUserId { get; set; }
    }
}
