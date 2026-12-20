using Movibe.Shared;

namespace Movibe.Api
{
    public class Friendship //iki kullanıcı arasındaki arkadaşlık isteğini ve durumunu tutar
    {
        public Guid Id { get; set; } = Guid.NewGuid(); //isteğin kimliği (kabul / ret işlemlerinde kullanılır)

        public Guid SenderUserId { get; set; } //isteği gönderen kullanıcı

        public Guid RecipientUserId { get; set; } //isteği alan kullanıcı

        public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending; //yeni istek varsayılan olarak bekliyor

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset? UpdatedAt { get; set; } //kabul, ret veya yeniden gönderimde güncellenir
    }
}

