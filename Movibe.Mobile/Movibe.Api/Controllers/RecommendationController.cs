using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using System.Security.Claims;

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
        public RecommendationController(TmdbService tmdbService) //parametre olarak dışarıdan nesne giriyoruz
        {
            _tmdbService = tmdbService; //ikisi de aynı değeri kullanıyor
        }

        //baştaki adrese get isteği alınınca bu metot çağırılıyor
        [HttpGet]
        //GetRecommendation başarılı olduğunda birden fazla movieDto nesnesi(film listesi) dönecek asenkron bir metot
        public async Task<ActionResult<List<MovieDto>>> GetRecommendations(
            [FromQuery] int genreId,
            CancellationToken cancellationToken)
        {
            //hatalı bir genreID girilirse HTTP 400 döner ve metot return eder
            if (genreId <= 0)
            {
                return BadRequest("Pozitif bir tür kimliği girin.");
            }

            var movies = await _tmdbService.GetPopularMoviesAsync(cancellationToken);
            var recommendations = RecommendationService
                .GetRecommendationsByGenre(movies, [genreId]);
            //sonuç olumluysa Ok HTTP 200 gönderir
            return Ok(recommendations);
        }

        [HttpGet("personalized")]
        public async Task<ActionResult<List<RecommendationDto>>> GetPersonalized(
    [FromServices] AppDbContext dbContext,
    [FromServices] IWebHostEnvironment environment,
    [FromQuery] Guid? userId,
    [FromQuery] int[] genreIds,
    CancellationToken cancellationToken,
    [FromQuery] int limit = 20)
        {
            Guid currentUserId;

            if (User.Identity?.IsAuthenticated == true)
            {
                var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value;

                if (!Guid.TryParse(claim, out currentUserId) ||
                    currentUserId == Guid.Empty)
                {
                    return Unauthorized();
                }
            }
            else if (environment.IsDevelopment() &&
                     userId.HasValue && userId.Value != Guid.Empty)
            {
                currentUserId = userId.Value;
            }
            else
            {
                return Unauthorized();
            }

            if (genreIds.Any(id => id <= 0) || limit <= 0 || limit > 100)
            {
                return BadRequest("Gecersiz tur kimligi veya limit.");
            }

            var trainer = new MlModelTrainer();

            var ratings = await trainer.LoadTrainingDataAsync(
                dbContext, cancellationToken);

            var watchedMovieIds = await (
                from item in dbContext.WatchlistItems
                join watchlist in dbContext.Watchlists
                    on item.WatchlistId equals watchlist.WatchlistId
                where watchlist.UserId == currentUserId &&
                      item.Status == WatchStatus.Watched
                select item.TmdbId
            ).Distinct().ToListAsync(cancellationToken);

            var movies = await _tmdbService
                .GetPopularMoviesAsync(cancellationToken);

            foreach (int genreId in genreIds.Distinct())
            {
                movies.AddRange(await _tmdbService
                    .GetMoviesByGenreAsync(genreId, cancellationToken));
            }

            ITransformer? model = null;

            if (ratings.Select(r => r.UserId).Distinct().Count() >= 2 &&
                ratings.Select(r => r.TmdbId).Distinct().Count() >= 2 &&
                ratings.Any(r => r.UserId == currentUserId))
            {
                model = trainer.TrainModel(ratings);
            }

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