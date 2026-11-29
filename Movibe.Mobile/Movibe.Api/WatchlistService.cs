using Microsoft.EntityFrameworkCore;
using Movibe.Shared;

namespace Movibe.Api
{
    public class WatchlistService
    {
        private readonly AppDbContext _db;

        public WatchlistService(AppDbContext db)
        {
            _db = db;
        }


        public async Task<List<WatchlistItemDto>?> //listeye dokunnudğunda o listedeki filmleri getirir
            GetWatchlistItemsAsync(Guid userId,Guid watchlistId,CancellationToken cancellationToken = default)
        {
            return await _db.Watchlists
                .Where(list => list.WatchlistId == watchlistId && list.UserId == userId)  //açılacak liste kullanıcya mı ait koontrolü
                .Select(list => _db.WatchlistItems
                    .Where(item => item.WatchlistId == list.WatchlistId) //yalnızca o listemin filmlerini seçer
                    .OrderBy(item => item.TmdbId)
                    .Select(item => new WatchlistItemDto
                    {
                        TmdbId = item.TmdbId,
                        Status = item.Status
                    })
                    .ToList())
               .SingleOrDefaultAsync(cancellationToken);
        }



        public async Task<bool> UpdateWatchStatusAsync //filmlerin izleme durumuhun güncellenmesi
            (Guid userId, Guid watchlistId, int tmdbId,WatchStatus status,CancellationToken cancellationToken = default)
        {
            if (!Enum.IsDefined(status))
            {
                throw new ArgumentOutOfRangeException(nameof(status));
            }

            int updatedCount = await _db.WatchlistItems
                .Where(item => item.WatchlistId == watchlistId && item.TmdbId == tmdbId)
                .Where(item => _db.Watchlists.Any(list =>
                    list.WatchlistId == item.WatchlistId && list.UserId == userId))
                .ExecuteUpdateAsync(update => update //postresqle yazar
                    .SetProperty(item => item.Status, status), cancellationToken); //status alanaını günceller

            return updatedCount == 1;
        }

        public async Task<bool> RemoveMovieAsync //listeden film çıkarır
            (Guid userId,Guid watchlistId,int tmdbId,CancellationToken cancellationToken = default)
        {
            int deletedCount = await _db.WatchlistItems
                .Where(item => item.WatchlistId == watchlistId && item.TmdbId == tmdbId)
                .Where(item => _db.Watchlists.Any(list =>
                    list.WatchlistId == item.WatchlistId && list.UserId == userId))
                .ExecuteDeleteAsync(cancellationToken);

            return deletedCount == 1;
        }




        public async Task<bool> AddMovieAsync
            (Guid userId,Guid watchlistId,int tmdbId,CancellationToken cancellationToken = default)//kullancının listeye film eklemesini sağlar
        {
            //insert listeye yeni film ekle
            //onflicr zaten listede tekrar ekleme
            int addedCount = await _db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "WatchlistItems" ("WatchlistId", "TmdbId", "Status")
                SELECT "WatchlistId", {tmdbId}, {(int)WatchStatus.ToWatch}
                FROM "Watchlists"
                WHERE "WatchlistId" = {watchlistId} AND "UserId" = {userId}
                ON CONFLICT ("WatchlistId", "TmdbId") DO NOTHING
                """, cancellationToken);

            return addedCount == 1;
        }


        public async Task<List<WatchlistDto>> GetUserWatchlistsAsync
            (Guid userId,CancellationToken cancellationToken = default) //kulanıcının listelerini getirir
        {
            return await _db.Watchlists
                .Where(list => list.UserId == userId)  //yalnızca bu kullanıcı içiin olankarı getir
                .OrderBy(list => list.Name)
                .ThenBy(list => list.WatchlistId)
                .Select(list => new WatchlistDto
                {
                    WatchlistId = list.WatchlistId,
                    Name = list.Name
                })
                .ToListAsync(cancellationToken);
        }


        public async Task<WatchlistDto> CreateWatchlistAsync( Guid userId, string name,CancellationToken cancellationToken = default)  //yeni liste oluştur
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Liste adı boş olamaz.", nameof(name));
            }

            var watchlist = new Watchlist
            {
                UserId = userId,
                Name = name.Trim()
            };

            _db.Watchlists.Add(watchlist);
            await _db.SaveChangesAsync(cancellationToken); //save veritabanına yazar

            return new WatchlistDto
            {
                WatchlistId = watchlist.WatchlistId,
                Name = watchlist.Name
            };
        }
    }
}
