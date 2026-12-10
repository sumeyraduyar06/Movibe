using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movibe.Shared;

namespace Movibe.Api.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly UserService _userService;

        public UserController(UserService userService)
        {
            _userService = userService;
        }

        [HttpGet("me")]
        public async Task<ActionResult<UserProfileDto>> GetMyProfile()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Unauthorized();
            }

            var profile = await _userService.GetProfileAsync(userId);
            if (profile is null)
            {
                return NotFound(new { message = "Kullanıcı bulunamadı." });
            }

            return Ok(profile);
        }

        [HttpPut("me")]
        public async Task<ActionResult<UserProfileDto>> UpdateMyProfile([FromBody] UpdateProfileDto dto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Unauthorized();
            }

            try
            {
                var updatedProfile = await _userService.UpdateProfileAsync(userId, dto);
                if (updatedProfile is null)
                {
                    return NotFound(new { message = "Kullanıcı bulunamadı." });
                }

                return Ok(updatedProfile);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("me/preferences")]
        public async Task<ActionResult<int[]>> GetMyPreferences()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Unauthorized();
            }

            var genreIds = await _userService.GetPreferencesAsync(userId);
            return Ok(genreIds);
        }

        [HttpPut("me/preferences")]
        public async Task<ActionResult<int[]>> UpdateMyPreferences([FromBody] UpdatePreferencesDto dto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Unauthorized();
            }

            try
            {
                var updatedGenreIds = await _userService.UpdatePreferencesAsync(userId, dto);
                return Ok(updatedGenreIds);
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

            return Guid.TryParse(userIdClaim, out userId);
        }
    }
}
