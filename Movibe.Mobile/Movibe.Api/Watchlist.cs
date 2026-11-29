namespace Movibe.Api
{
    public class Watchlist
    {
        public Guid WatchlistId { get; set; } = Guid.NewGuid(); //listenin kendisi
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty; //listenin adı
    }
}