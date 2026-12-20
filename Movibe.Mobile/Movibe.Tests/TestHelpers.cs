using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Movibe.Api;

namespace Movibe.Tests
{
    internal static class TestDbFactory //her test için birbirinden izole bellek içi AppDbContext üretir
    {
        public static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"MovibeTestDb_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        public static User CreateUser(string username, string? fullName = null, string? avatar = null)
        {
            var normalized = username.Trim().ToLowerInvariant();
            return new User
            {
                UserId = Guid.NewGuid(),
                Username = normalized,
                FullName = fullName ?? $"{username} Test",
                Email = $"{normalized}@movibe.test",
                Age = 24,
                PasswordHash = "test-hash",
                ProfilePhotoUrl = avatar,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
        }
    }

    internal sealed class FakeTmdbHttpMessageHandler : HttpMessageHandler //gerçek TMDB ağına çıkmadan sahte HTTP yanıtı döndürür
    {
        private readonly Dictionary<int, (HttpStatusCode StatusCode, string Body)> _responses = new();
        public List<string> RequestedUrls { get; } = [];

        public void AddMovie(int tmdbId, string title, string? posterPath = "/poster.jpg", string? releaseDate = "2024-05-10", int[]? genreIds = null)
        {
            var genresJson = string.Join(",", (genreIds ?? [28, 12]).Select(id => $"{{\"id\":{id},\"name\":\"Tur{id}\"}}"));
            var posterJson = posterPath is null ? "null" : $"\"{posterPath}\"";
            var releaseJson = releaseDate is null ? "null" : $"\"{releaseDate}\"";

            var body = $$"""
                {
                  "id": {{tmdbId}},
                  "title": "{{title}}",
                  "overview": "Test ozet",
                  "runtime": 120,
                  "poster_path": {{posterJson}},
                  "release_date": {{releaseJson}},
                  "genres": [{{genresJson}}]
                }
                """;

            _responses[tmdbId] = (HttpStatusCode.OK, body);
        }

        public void AddError(int tmdbId, HttpStatusCode statusCode)
        {
            _responses[tmdbId] = (statusCode, "{}");
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.PathAndQuery ?? string.Empty;
            RequestedUrls.Add(path);

            foreach (var kvp in _responses)
            {
                if (path.Contains($"/movie/{kvp.Key}?", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(new HttpResponseMessage(kvp.Value.StatusCode)
                    {
                        Content = new StringContent(kvp.Value.Body, Encoding.UTF8, "application/json")
                    });
                }
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        public TmdbService CreateTmdbService()
        {
            var client = new HttpClient(this)
            {
                BaseAddress = new Uri("https://api.themoviedb.org/3/")
            };
            return new TmdbService(client);
        }
    }
}
