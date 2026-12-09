using System.Net.Http.Json;
using Movibe.Shared;
using System.Net.Http.Headers;

namespace Movibe.Mobile
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;

        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<MovieDetailDto?> GetMovieDetailsAsync(int tmdbId,CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.GetAsync($"api/movies/{tmdbId}", cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<MovieDetailDto>(cancellationToken: cancellationToken);
        }

        public async Task<List<MovieDto>> SearchMoviesAsync(string query, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
                return [];

            var searchText = Uri.EscapeDataString(query.Trim());
            var url = $"api/movies/search?query={searchText}";

            var movies = await _httpClient.GetFromJsonAsync<List<MovieDto>>(url, cancellationToken);

            return movies ?? [];
        }

        public async Task<List<WatchlistDto>> GetMyWatchlistsAsync(CancellationToken cancellationToken = default)
        {
            var lists = await _httpClient.GetFromJsonAsync<List<WatchlistDto>>("api/watchlist/my", cancellationToken);

            return lists ?? [];
        }

        public async Task AddMovieToWatchlistAsync(Guid watchlistId, int tmdbId, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items/{tmdbId}";

            using var response = await _httpClient.PutAsync(url, null, cancellationToken);
            response.EnsureSuccessStatusCode();
        }


        public async Task<WatchlistDto?> CreateWatchlistAsync(CreateWatchlistDto request, CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.PostAsJsonAsync("api/watchlist", request, cancellationToken);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<WatchlistDto>(cancellationToken: cancellationToken);
        }


        public async Task<List<WatchlistItemDto>> GetWatchlistItemsAsync( Guid watchlistId, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items";

            var items = await _httpClient.GetFromJsonAsync<List<WatchlistItemDto>>(url, cancellationToken);

            return items ?? [];
        }


        public async Task RemoveMovieFromWatchlistAsync( Guid watchlistId, int tmdbId, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items/{tmdbId}";

            using var response = await _httpClient.DeleteAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
        }


        public async Task UpdateWatchStatusAsync(Guid watchlistId, int tmdbId, WatchStatus status,CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items/{tmdbId}/status";

            using var response = await _httpClient.PutAsJsonAsync(url, status, cancellationToken);

            response.EnsureSuccessStatusCode();
        }


        public async Task SaveRatingAsync(RatingDto rating, CancellationToken cancellationToken = default)
        {
            var url = $"api/ratings/{rating.TmdbId}";

            using var response = await _httpClient.PutAsJsonAsync(url, rating, cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task<List<RatingDto>> GetMyRatingsAsync(CancellationToken cancellationToken = default)
        {
            var ratings = await _httpClient.GetFromJsonAsync<List<RatingDto>>("api/ratings/my", cancellationToken);

            return ratings ?? [];
        }

        public async Task DeleteRatingAsync(int tmdbId, CancellationToken cancellationToken = default)
        {
            var url = $"api/ratings/{tmdbId}";

            using var response = await _httpClient.DeleteAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
        }

        public async Task<List<MovieDto>> GetPopularMoviesAsync(
    CancellationToken cancellationToken = default)
        {
            return await _httpClient.GetFromJsonAsync<List<MovieDto>>(
                "api/movies/popular", cancellationToken) ?? [];
        }

        public async Task<List<RecommendationDto>> GetRecommendationsAsync(
            int limit = 20,
            CancellationToken cancellationToken = default)
        {
            return await _httpClient.GetFromJsonAsync<List<RecommendationDto>>(
                $"api/recommendations/personalized?limit={limit}",
                cancellationToken) ?? [];
        }

        public async Task<AuthResponseDto?> LoginAsync(
        LoginDto login,
        CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "api/auth/login", login, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var session = await response.Content
                .ReadFromJsonAsync<AuthResponseDto>(
                    cancellationToken: cancellationToken);

            if (session is not null)
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer", session.AccessToken);
            }

            return session;
        }

    }
}