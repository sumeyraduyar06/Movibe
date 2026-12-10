namespace Movibe.Shared
{
    public enum FriendshipStatus //veritabanındaki arkadaşlık kaydının aşaması
    {
        Pending = 0, //istek gönderildi, cevap bekleniyor
        Accepted = 1, //istek kabul edildi, arkadaşlar
        Rejected = 2 //istek reddedildi, tekrar gönderilebilir
    }
}
