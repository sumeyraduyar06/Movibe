using Microsoft.EntityFrameworkCore;
using Movibe.Shared;

namespace Movibe.Api
{
    public class UserService
    {
        private static readonly HashSet<string> AllowedAvatars = new(StringComparer.OrdinalIgnoreCase)
        {
            "avatar1.png",
            "avatar2.png",
            "avatar3.png",
            "avatar4.png",
            "avatar5.png"
        };

        private readonly AppDbContext _dbContext;

        public UserService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<UserProfileDto?> GetProfileAsync(Guid userId)
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return null;
            }

            return MapToUserProfileDto(user);
        }

        public async Task<UserProfileDto?> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.FullName) || dto.Age <= 0)
            {
                throw new ArgumentException("Ad soyad ve geçerli yaş bilgisi zorunludur.");
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return null;
            }

            user.FullName = dto.FullName.Trim();
            user.Age = dto.Age;

            if (!string.IsNullOrWhiteSpace(dto.ProfilePhotoUrl))
            {
                var avatarFileName = dto.ProfilePhotoUrl.Trim().ToLowerInvariant();
                if (!AllowedAvatars.Contains(avatarFileName))
                {
                    throw new ArgumentException("Geçersiz avatar seçimi. Sadece avatar1.png - avatar5.png seçilebilir.");
                }

                user.ProfilePhotoUrl = avatarFileName;
            }

            user.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync();

            return MapToUserProfileDto(user);
        }

        public async Task<int[]> GetPreferencesAsync(Guid userId)
        {
            return await _dbContext.UserPreferences
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.GenreId)
                .Select(p => p.GenreId)
                .ToArrayAsync();
        }

        public async Task<int[]> UpdatePreferencesAsync(Guid userId, UpdatePreferencesDto dto)
        {
            var userExists = await _dbContext.Users
                .AnyAsync(u => u.UserId == userId);

            if (!userExists)
            {
                throw new KeyNotFoundException("Kullanıcı bulunamadı.");
            }

            var distinctGenreIds = (dto.GenreIds ?? Array.Empty<int>())
                .Where(id => id > 0)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            var existingPreferences = await _dbContext.UserPreferences
                .Where(p => p.UserId == userId)
                .ToListAsync();

            if (existingPreferences.Count > 0)
            {
                _dbContext.UserPreferences.RemoveRange(existingPreferences);
            }

            var newPreferences = distinctGenreIds.Select(genreId => new UserPreference
            {
                UserId = userId,
                GenreId = genreId
            });

            await _dbContext.UserPreferences.AddRangeAsync(newPreferences);
            await _dbContext.SaveChangesAsync();

            return distinctGenreIds;
        }

        private static UserProfileDto MapToUserProfileDto(User user)
        {
            return new UserProfileDto
            {
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                Age = user.Age,
                ProfilePhotoUrl = user.ProfilePhotoUrl
            };
        }
    }
}
