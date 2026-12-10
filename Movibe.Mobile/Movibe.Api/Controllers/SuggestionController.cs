using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

namespace Movibe.Api.Controllers
{
    [ApiController]
    [Route("api/suggestions")]
    [Authorize]
    public class SuggestionController : ControllerBase
    {
        private readonly SuggestionService _suggestionService;

        public SuggestionController(SuggestionService suggestionService)
        {
            _suggestionService = suggestionService;
        }

        [HttpPost]
        public async Task<ActionResult<MovieSuggestionDto>> CreateSuggestion(
            [FromBody] CreateMovieSuggestionDto dto,
            CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                var created = await _suggestionService.CreateSuggestionAsync(currentUserId, dto, cancellationToken);
                return StatusCode(StatusCodes.Status201Created, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet("received")]
        public async Task<ActionResult<List<MovieSuggestionDto>>> GetReceivedSuggestions(CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            var suggestions = await _suggestionService.GetReceivedSuggestionsAsync(currentUserId, cancellationToken);
            return Ok(suggestions);
        }

        [HttpGet("sent")]
        public async Task<ActionResult<List<MovieSuggestionDto>>> GetSentSuggestions(CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            var suggestions = await _suggestionService.GetSentSuggestionsAsync(currentUserId, cancellationToken);
            return Ok(suggestions);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteSuggestion(Guid id, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                await _suggestionService.DeleteSuggestionAsync(currentUserId, id, cancellationToken);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        private bool TryGetCurrentUserId(out Guid userId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return Guid.TryParse(userIdClaim, out userId) && userId != Guid.Empty;
        }
    }
}
