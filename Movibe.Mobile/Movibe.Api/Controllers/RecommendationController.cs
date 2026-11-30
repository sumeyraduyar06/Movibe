using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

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
    }
}