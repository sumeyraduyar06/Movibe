using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

namespace Movibe.Api.Controllers
{
    [ApiController]
    [Route("api/friends")]
    [Authorize]
    public class FriendController : ControllerBase
    {
        private readonly FriendService _friendService;

        public FriendController(FriendService friendService)
        {
            _friendService = friendService;
        }

        [HttpGet("search")]
        public async Task<ActionResult<List<UserSearchResultDto>>> SearchUsers(
            [FromQuery] string? query,
            CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            var results = await _friendService.SearchUsersAsync(currentUserId, query, cancellationToken);
            return Ok(results);
        }

        [HttpPost("request")]
        public async Task<IActionResult> SendRequest(
            [FromBody] SendFriendRequestDto dto,
            CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                var status = await _friendService.SendRequestAsync(currentUserId, dto.RecipientUserId, cancellationToken);

                if (status == FriendshipStatus.Accepted)
                {
                    return Ok(new { status, message = "Karşılıklı istek bulunduğu için arkadaşlık otomatik olarak kabul edildi." });
                }

                return StatusCode(StatusCodes.Status201Created, new { status, message = "Arkadaşlık isteği gönderildi." });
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

        [HttpGet("requests/received")]
        public async Task<ActionResult<List<FriendRequestDto>>> GetReceivedRequests(CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            var requests = await _friendService.GetReceivedRequestsAsync(currentUserId, cancellationToken);
            return Ok(requests);
        }

        [HttpPut("requests/{id:guid}/accept")]
        public async Task<IActionResult> AcceptRequest(Guid id, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                await _friendService.AcceptRequestAsync(currentUserId, id, cancellationToken);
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

        [HttpPut("requests/{id:guid}/reject")]
        public async Task<IActionResult> RejectRequest(Guid id, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                await _friendService.RejectRequestAsync(currentUserId, id, cancellationToken);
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

        [HttpGet]
        public async Task<ActionResult<List<FriendDto>>> GetFriends(CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            var friends = await _friendService.GetFriendsAsync(currentUserId, cancellationToken);
            return Ok(friends);
        }

        [HttpDelete("{userId:guid}")]
        public async Task<IActionResult> RemoveFriend(Guid userId, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                await _friendService.RemoveFriendAsync(currentUserId, userId, cancellationToken);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("block/{userId:guid}")]
        public async Task<IActionResult> BlockUser(Guid userId, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                await _friendService.BlockUserAsync(currentUserId, userId, cancellationToken);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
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

        [HttpDelete("block/{userId:guid}")]
        public async Task<IActionResult> UnblockUser(Guid userId, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            try
            {
                await _friendService.UnblockUserAsync(currentUserId, userId, cancellationToken);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("blocked")]
        public async Task<ActionResult<List<FriendDto>>> GetBlockedUsers(CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized(new { message = "Geçersiz oturum." });
            }

            var blockedUsers = await _friendService.GetBlockedUsersAsync(currentUserId, cancellationToken);
            return Ok(blockedUsers);
        }

        private bool TryGetCurrentUserId(out Guid userId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return Guid.TryParse(userIdClaim, out userId) && userId != Guid.Empty;
        }
    }
}
