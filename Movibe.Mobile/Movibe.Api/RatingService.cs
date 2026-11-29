using Microsoft.EntityFrameworkCore;
using Movibe.Shared;

namespace Movibe.Api
{
    public class RatingService
    {
        private readonly AppDbContext _db;

        public RatingService(AppDbContext db) { _db = db; }



        public async Task<bool> DeleteRatingAsync(Guid userId, int tmdbId, CancellationToken cancellationToken = default) //puan silme işlemi
        {
            int deletedCount = await _db.Ratings
                .Where(rating => rating.UserId == userId && rating.TmdbId == tmdbId)
                .ExecuteDeleteAsync(cancellationToken); //eşleşen kaydı postresqlden siler ve kaç satır sildiğini bildirir

            return deletedCount > 0;
        }



        public async Task<List<RatingDto>> GetUserRatingAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await _db.Ratings
                .Where(rating => rating.UserId ==userId) //ratings tablosundan yalnızca bu kullanıcıya ait satırları seçer
                .Select(rating => new RatingDto //her ssatırdan film kimliğini ve verilen puanı alır
            {
                TmdbId=rating.TmdbId,
                Score=rating.Score
            })
                .ToListAsync(cancellationToken);// sorguyu postresqlde çalıştırır ve sonuçalrı lsite oalrak getirir
        }



        public async Task AddOrUpdateRatingAsync( //puanı ekle veya güncelle
            Guid userId, //kullanıcı
            RatingDto rating,
            CancellationToken cancellationToken = default)
        { 

            //burda await veiratbanı işlemi bitince devam et diyor
            //insert puan ekle
            //on flict zaten puanlamışssa güncelle
            await _db.Database.ExecuteSqlInterpolatedAsync($""" 
                INSERT INTO "Ratings" ("UserId", "TmdbId", "Score") 
                VALUES({ userId}, { rating.TmdbId}, { rating.Score})   

                ON CONFLICT("UserId", "TmdbId")          
                DO UPDATE SET "Score" = EXCLUDED."Score"
                """, cancellationToken);
        }
    }
}
