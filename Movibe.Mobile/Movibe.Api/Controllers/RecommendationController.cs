using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Movibe.Api.Controllers
{
    //istek gelecek adresler
    [ApiController]
    [Route("api/recommendations")]
    public class RecommendationController : ControllerBase
    {
        //nesne oluşturduk
        private readonly TmdbService _tmdbService;

        //RecommendationController sınıfının constructorı
        public RecommendationController(TmdbService tmdbService)
        {
            _tmdbService = tmdbService;
        }

        //Tür bazlı film önerileri
        [HttpGet]
        public async Task<ActionResult<List<MovieDto>>> GetRecommendations(
            [FromQuery] int genreId,
            CancellationToken cancellationToken)
        {
            if (genreId <= 0)
            {
                return BadRequest("Pozitif bir tür kimliği girin.");
            }

            var movies = await _tmdbService
                .GetPopularMoviesAsync(cancellationToken);

            var recommendations = RecommendationService
                .GetRecommendationsByGenre(movies, [genreId]);

            return Ok(recommendations);
        }

        //Kişiselleştirilmiş film önerileri
        [Authorize]
        [HttpGet("personalized")]
        public async Task<ActionResult<List<RecommendationDto>>> GetPersonalized(
            [FromServices] AppDbContext dbContext,
            CancellationToken cancellationToken,
            [FromQuery] int limit = 20)
        {
            //Giriş yapan kullanıcının kimliğini JWT jetonundan al
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (!Guid.TryParse(claim, out Guid currentUserId) ||
                currentUserId == Guid.Empty)
            {
                return Unauthorized();
            }

            //Kullanıcının tür tercihlerini veritabanından al
            var genreIds = await dbContext.Set<UserPreference>()
                .AsNoTracking()
                .Where(p => p.UserId == currentUserId)
                .Select(p => p.GenreId)
                .ToArrayAsync(cancellationToken);

            if (genreIds.Any(id => id <= 0) || limit <= 0 || limit > 100)
            {
                return BadRequest("Geçersiz tür kimliği veya limit.");
            }

            var trainer = new MlModelTrainer();

            //Model eğitimi için puanlama kayıtlarını al
            var ratings = await trainer.LoadTrainingDataAsync(
                dbContext, cancellationToken);

            //Kullanıcının daha önce izlediği filmleri al
            var watchedMovieIds = await (
                from item in dbContext.WatchlistItems
                join watchlist in dbContext.Watchlists
                    on item.WatchlistId equals watchlist.WatchlistId
                where watchlist.UserId == currentUserId &&
                      item.Status == WatchStatus.Watched
                select item.TmdbId
            ).Distinct().ToListAsync(cancellationToken);

            //Popüler filmleri TMDB'den al
            var movies = await _tmdbService
                .GetPopularMoviesAsync(cancellationToken);

            //Kullanıcının sevdiği türlerdeki filmleri adaylara ekle
            foreach (int genreId in genreIds.Distinct())
            {
                movies.AddRange(await _tmdbService
                    .GetMoviesByGenreAsync(genreId, cancellationToken));
            }

            ITransformer? model = null;

            //Yeterli puanlama geçmişi varsa modeli eğit
            if (ratings.Select(r => r.UserId).Distinct().Count() >= 2 &&
                ratings.Select(r => r.TmdbId).Distinct().Count() >= 2 &&
                ratings.Any(r => r.UserId == currentUserId))
            {
                model = trainer.TrainModel(ratings);
            }

            //Makine öğrenmesi ve tür bazlı önerileri birleştir
            var recommendations = RecommendationService
                .GetPersonalizedRecommendations(
                    movies,
                    ratings,
                    currentUserId,
                    genreIds,
                    model,
                    watchedMovieIds,
                    limit);

            return Ok(recommendations);
        }
    }
}