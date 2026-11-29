using Movibe.Shared;

namespace Movibe.Api
{
    public class WatchlistItem //izleme listesi oluşturma
    {
        public Guid WatchlistId { get; set; } //hangi liste olduğu
        public int TmdbId { get; set; } //hangi film
        public WatchStatus Status { get; set; } = WatchStatus.ToWatch; //yeni eklenen film varsayılan oalrak izleyeceğime eklenecek
    }
}
