using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

namespace Movibe.Api.Controllers
{
    [ApiController]
    [Route("api/movies")]
    public class MovieController : ControllerBase //tarayıcıdan gelen isteği aldı
    {
        private readonly TmdbService _tmdbService;

        public MovieController(TmdbService tmdbService)
        {
            _tmdbService = tmdbService;
        }

        [HttpGet("popular")]
        public async Task<ActionResult<List<MovieDto>>> GetPopularMovies(CancellationToken cancellationToken)
        {
            var movies = await _tmdbService.GetPopularMoviesAsync(cancellationToken);
            return Ok(movies);
        }

        [HttpGet("genres/{genreId:int}/movies")]
        public async Task<ActionResult<List<MovieDto>>> GetMoviesByGenre(int genreId,CancellationToken cancellationToken)
        {
            var movies = await _tmdbService.GetMoviesByGenreAsync(genreId, cancellationToken);

            return Ok(movies);
        }

        [HttpGet("genres")]
        public async Task<ActionResult<List<GenreDto>>> GetGenres(CancellationToken cancellationToken)
        {
            var genres = await _tmdbService.GetGenresAsync(cancellationToken);
            return Ok(genres);
        }



        [HttpGet("search")] //seacrhmoviesasync metodunu çağırı ve eşleşen filmleri listeler
        public async Task<ActionResult<List<MovieDto>>> SearchMovies([FromQuery] string query, CancellationToken cancellationToken)
        {
            var movies = await _tmdbService.SearchMoviesAsync(query, cancellationToken);
            return Ok(movies);
        }

        [HttpGet("{tmdbId:int}")] //getmoviesdetailasync metodunu çağırır ve seçilne filmi oyuncuları ile birlikte getirir bulamazsa 404 döner
        public async Task<ActionResult<MovieDetailDto>> GetMovieDetails( int tmdbId, CancellationToken cancellationToken)
        {
            var movie = await _tmdbService.GetMovieDetailAsync(tmdbId, cancellationToken);

            if(movie is null)
            {
                return NotFound();
            }

            return Ok(movie);
        }
    }
}
