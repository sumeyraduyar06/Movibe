using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

namespace Movibe.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/watchlist")]
    public class WatchlistController : ControllerBase
    {
        private readonly WatchlistService _watchlistService;

        public WatchlistController(WatchlistService watchlistService)
        {
            _watchlistService = watchlistService;
        }


        [HttpPost]
        public async Task<ActionResult<WatchlistDto>> CreateWatchlist([FromBody] CreateWatchlistDto request,CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            var watchlist = await _watchlistService.CreateWatchlistAsync(userId, request.Name, cancellationToken);

            return StatusCode(201, watchlist);
        }



        [HttpGet("{watchlistId:guid}/items")]
        public async Task<ActionResult<List<WatchlistItemDto>>> GetWatchlistItems(Guid watchlistId,CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            var items = await _watchlistService.GetWatchlistItemsAsync(userId, watchlistId, cancellationToken);

            if (items is null)
            {
                return NotFound();
            }

            return Ok(items);
        }



        [HttpPut("{watchlistId:guid}/items/{tmdbId:int:min(1)}")]
        public async Task<IActionResult> AddMovie(Guid watchlistId, int tmdbId, CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            bool added = await _watchlistService.AddMovieAsync(userId, watchlistId, tmdbId, cancellationToken);

            if (!added)
            {
                var items = await _watchlistService.GetWatchlistItemsAsync(userId, watchlistId, cancellationToken);

                if (items is null)
                {
                    return NotFound();
                }
            }

            return NoContent();
        }



        [HttpPut("{watchlistId:guid}/items/{tmdbId:int:min(1)}/status")]
        public async Task<IActionResult> UpdateWatchStatus
            ( Guid watchlistId,int tmdbId,[FromBody] WatchStatus status,CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            if (!Enum.IsDefined(status))
            {
                return BadRequest("Geçersiz izleme durumu.");
            }

            bool updated = await _watchlistService.UpdateWatchStatusAsync(userId, watchlistId, tmdbId, status, cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            return NoContent();
        }



        [HttpDelete("{watchlistId:guid}/items/{tmdbId:int:min(1)}")]
        public async Task<IActionResult> RemoveMovie(Guid watchlistId,int tmdbId,CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            bool removed = await _watchlistService.RemoveMovieAsync(userId, watchlistId, tmdbId, cancellationToken);

            if (!removed)
            {
                return NotFound();
            }

            return NoContent();
        }


        [HttpGet("my")]
        public async Task<ActionResult<List<WatchlistDto>>> GetMyWatchlists(CancellationToken cancellationToken)
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdText, out var userId))
            {
                return Unauthorized();
            }

            var lists = await _watchlistService.GetUserWatchlistsAsync(userId, cancellationToken);

            return Ok(lists);
        }
    }
}
