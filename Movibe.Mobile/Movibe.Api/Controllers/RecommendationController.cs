using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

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
            [FromServices] IMemoryCache genreCache,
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

            var candidateGenres = movies
    .DistinctBy(movie => movie.TmdbId)
    .ToDictionary(movie => movie.TmdbId, movie => movie.GenreIds);

            var likedRatings = ratings
                .Where(rating => rating.UserId == currentUserId && rating.Score >= 4)
                .OrderByDescending(rating => rating.Score)
                .ThenBy(rating => rating.TmdbId)
                .Take(8)
                .ToList();

            var likedMovies = await Task.WhenAll(likedRatings.Select(async rating =>
            {
                if (candidateGenres.TryGetValue(rating.TmdbId, out var knownGenres))
                    return (rating.Score, Genres: knownGenres);

                string cacheKey = $"recommendation:genres:{rating.TmdbId}";

                if (genreCache.TryGetValue<int[]>(cacheKey, out var cachedGenres) &&
                    cachedGenres is not null)
                {
                    return (rating.Score, Genres: cachedGenres);
                }

                try
                {
                    var genres = await _tmdbService.GetMovieGenreIdsAsync(
                        rating.TmdbId, cancellationToken);

                    if (genres.Length > 0)
                        genreCache.Set(cacheKey, genres, TimeSpan.FromHours(6));

                    return (rating.Score, Genres: genres);
                }
                catch (HttpRequestException)
                {
                    return (rating.Score, Genres: Array.Empty<int>());
                }
            }));

            var likedGenreWeights = new Dictionary<int, int>();

            foreach (var (score, genres) in likedMovies)
            {
                foreach (int genreId in genres.Distinct())
                {
                    likedGenreWeights[genreId] =
                        likedGenreWeights.GetValueOrDefault(genreId) + (score - 3);
                }
            }

            var excludedFromDiscovery = ratings
    .Where(rating => rating.UserId == currentUserId)
    .Select(rating => rating.TmdbId)
    .Concat(watchedMovieIds)
    .ToHashSet();

            var candidateCountsByGenre = movies
                .Where(movie => !excludedFromDiscovery.Contains(movie.TmdbId))
                .DistinctBy(movie => movie.TmdbId)
                .SelectMany(movie => movie.GenreIds.Distinct())
                .GroupBy(genreId => genreId)
                .ToDictionary(group => group.Key, group => group.Count());

            var genresToExpand = likedGenreWeights
                .Where(pair => !genreIds.Contains(pair.Key) &&
                               candidateCountsByGenre.GetValueOrDefault(pair.Key) < 5)
                .OrderBy(pair => candidateCountsByGenre.GetValueOrDefault(pair.Key))
                .ThenByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key)
                .Take(4)
                .Select(pair => pair.Key);

            var extraLists = await Task.WhenAll(genresToExpand.Select(async genreId =>
            {
                try
                {
                    return await genreCache.GetOrCreateAsync(
                        $"recommendation:discover:{genreId}",
                        entry =>
                        {
                            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15);
                            return _tmdbService.GetMoviesByGenreAsync(genreId, cancellationToken);
                        }) ?? new List<MovieDto>();
                }
                catch (HttpRequestException)
                {
                    return new List<MovieDto>();
                }
            }));

            foreach (var extraMovies in extraLists)
            {
                movies.AddRange(extraMovies);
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
                    limit,
                    likedGenreWeights: likedGenreWeights);

            return Ok(recommendations);
        }
    }
}