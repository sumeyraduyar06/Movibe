using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

namespace Movibe.Api.Controllers
{
    [ApiController]

    [Authorize]//puan vermek için girş apılmaısnı şart koşar
    [Route("api/ratings")]
    public class RatingController : ControllerBase
    {
        private readonly RatingService _ratingService;

        public RatingController(RatingService ratingService)
        {
            _ratingService = ratingService;
        }


        [HttpPut("{tmdbId:int}")]
        public async Task<IActionResult> UpdateRating( int tmdbId,[FromBody] RatingDto rating,CancellationToken cancellationToken)
        {
            if (tmdbId != rating.TmdbId)
            {
                return BadRequest("Adres ve puan kaydındaki film kimlikleri eşleşmeli.");
            }

            return await AddOrUpdateRating(rating, cancellationToken);
        }



        [HttpDelete("{tmdbId:int}")]
        public async Task<IActionResult> DeleteRating(int tmdbId, CancellationToken cancellationToken)
        {
            var userIdText =User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            bool deleted = await _ratingService.DeleteRatingAsync(userId, tmdbId, cancellationToken);

            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }


        [HttpGet("my")] //my benim puanlarım
        public async Task<ActionResult<List<RatingDto>>> GetMyRatings(CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if(!Guid.TryParse(userIdText,out var userId))
            {
                return Unauthorized();
            }

            var ratings = await _ratingService.GetUserRatingAsync(userId, cancellationToken);

            return Ok(ratings);

        }


        [HttpPost]
        public async Task<IActionResult> AddOrUpdateRating([FromBody] RatingDto rating, CancellationToken cancellationToken = default)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            await _ratingService.AddOrUpdateRatingAsync(userId, rating, cancellationToken);

            return NoContent();

        }
    }
}
