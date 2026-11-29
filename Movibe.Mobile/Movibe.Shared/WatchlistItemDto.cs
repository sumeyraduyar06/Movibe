namespace Movibe.Shared
{
    public class WatchlistItemDto //listedeki tek bir filmi ve izlenme durumunu taşıyor
    {
        public int TmdbId { get; set; }
        public WatchStatus Status { get; set; } = WatchStatus.ToWatch;
    }
}