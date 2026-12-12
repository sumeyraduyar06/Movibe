namespace Movibe.Api
{
    internal class MovieRatingData
    {
        //Modelin tahmin yaparken kullanacağı veriler
        public string UserId { get; set; } = string.Empty; //kullanıcı kimliği
        public int TmdbId { get; set; } //film kimliği
        public float Label { get; set; } //puan
    }
}