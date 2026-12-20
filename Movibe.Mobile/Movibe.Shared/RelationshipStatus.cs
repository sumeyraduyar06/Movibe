namespace Movibe.Shared
{
    public enum RelationshipStatus //arama sonucunda oturumdaki kullanıcı ile bulunan kişi arasındaki ilişki
    {
        None = 0, //aralarında ilişki yok, istek gönderilebilir
        PendingSent = 1, //oturumdaki kullanıcı istek göndermiş, cevap bekleniyor
        PendingReceived = 2, //karşı taraf istek göndermiş, oturumdaki kullanıcı cevap verebilir
        Accepted = 3 //zaten arkadaşlar
    }
}
