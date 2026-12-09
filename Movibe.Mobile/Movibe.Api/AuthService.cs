using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Movibe.Shared;

namespace Movibe.Api
{
    public class AuthService
    {
        private readonly AppDbContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public AuthService(AppDbContext dbContext, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _configuration = configuration;
        }

        public string HashPassword(string password)
        {
            return _passwordHasher.HashPassword(null!, password);
        }

        public bool VerifyPassword(string password, string passwordHash)
        {
            var result = _passwordHasher.VerifyHashedPassword(null!, passwordHash, password);
            return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
        }

        public string GenerateJwtToken(User user)
        {
            var key = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT anahtarı bulunamadı. Movibe.Api için kullanıcı gizli dizilerini kontrol et.");

            var issuer = _configuration["Jwt:Issuer"] ?? "Movibe.Api";
            var audience = _configuration["Jwt:Audience"] ?? "Movibe.Mobile";

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) ||
                string.IsNullOrWhiteSpace(dto.FullName) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Password) ||
                dto.Age <= 0)
            {
                throw new ArgumentException("Tüm kayıt alanları zorunludur.");
            }

            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var normalizedUsername = dto.Username.Trim().ToLowerInvariant();

            var emailExists = await _dbContext.Users
                .AnyAsync(u => u.Email == normalizedEmail);

            if (emailExists)
            {
                throw new InvalidOperationException("Bu e-posta adresi zaten kayıtlı.");
            }

            var usernameExists = await _dbContext.Users
                .AnyAsync(u => u.Username == normalizedUsername);

            if (usernameExists)
            {
                throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");
            }

            var now = DateTimeOffset.UtcNow;

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Username = normalizedUsername,
                FullName = dto.FullName.Trim(),
                Email = normalizedEmail,
                Age = dto.Age,
                PasswordHash = HashPassword(dto.Password),
                ProfilePhotoUrl = null,
                CreatedAt = now,
                UpdatedAt = now
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            var accessToken = GenerateJwtToken(user);

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                User = MapToUserProfileDto(user)
            };
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return null;
            }

            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user is null)
            {
                return null;
            }

            if (!VerifyPassword(dto.Password, user.PasswordHash))
            {
                return null;
            }

            var accessToken = GenerateJwtToken(user);

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                User = MapToUserProfileDto(user)
            };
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
