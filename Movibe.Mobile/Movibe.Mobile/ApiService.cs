using Movibe.Shared;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Movibe.Mobile
{
    public class ApiService
    {
        private const string AccessTokenKey = "movibe_access_token";

#if ANDROID
        public static string BaseUrl { get; set; } = "http://10.0.2.2:5103";
#else
        public static string BaseUrl { get; set; } = "http://localhost:5103";
#endif

        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiService() : this(new HttpClient())
        {
        }

        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _httpClient.BaseAddress ??= new Uri(BaseUrl);
        }

        public async Task SaveTokenAsync(string token)
        {
            await SecureStorage.Default.SetAsync(AccessTokenKey, token);
        }

        public async Task<string?> GetTokenAsync()
        {
            return await SecureStorage.Default.GetAsync(AccessTokenKey);
        }

        public void ClearToken()
        {
            SecureStorage.Default.Remove(AccessTokenKey);
        }

        private async Task<HttpResponseMessage> SendAuthorizedAsync(
            HttpMethod method, string url, HttpContent? content = null,
            CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(method, url) { Content = content };
            var token = await GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            return await _httpClient.SendAsync(request, cancellationToken);
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            using var response = await _httpClient.PostAsJsonAsync("api/auth/register", dto);
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Kayıt işlemi başarısız oldu.");
                throw new InvalidOperationException(errorMessage);
            }

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponseDto>(_jsonOptions)
                ?? throw new InvalidOperationException("Sunucudan geçersiz kayıt yanıtı alındı.");

            await SaveTokenAsync(authResponse.AccessToken);
            return authResponse;
        }
        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            using var response = await _httpClient.PostAsJsonAsync("api/auth/login", dto);
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "E-posta veya şifre hatalı.");
                throw new InvalidOperationException(errorMessage);
            }

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponseDto>(_jsonOptions)
                ?? throw new InvalidOperationException("Sunucudan geçersiz giriş yanıtı alındı.");

            await SaveTokenAsync(authResponse.AccessToken);
            return authResponse;
        }

        public async Task<UserProfileDto?> GetMyProfileAsync()
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/users/me");
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Profil bilgileri alınamadı.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<UserProfileDto>(_jsonOptions);
        }

        public async Task<UserProfileDto> UpdateMyProfileAsync(UpdateProfileDto dto)
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Put, "api/users/me", JsonContent.Create(dto));
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Profil güncellenemedi.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<UserProfileDto>(_jsonOptions)
                ?? throw new InvalidOperationException("Sunucudan geçersiz profil yanıtı alındı.");
        }

        public async Task<int[]> GetMyPreferencesAsync()
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/users/me/preferences");
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Tür tercihleri alınamadı.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<int[]>(_jsonOptions) ?? Array.Empty<int>();
        }

        public async Task<int[]> UpdateMyPreferencesAsync(UpdatePreferencesDto dto)
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Put, "api/users/me/preferences", JsonContent.Create(dto));
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Tür tercihleri güncellenemedi.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<int[]>(_jsonOptions) ?? Array.Empty<int>();
        }

        public async Task<List<GenreDto>> GetGenresAsync()
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/movies/genres");
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Film türleri alınamadı.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<List<GenreDto>>(_jsonOptions) ?? new List<GenreDto>();
        }

        private static async Task<string> ExtractErrorMessageAsync(HttpResponseMessage response, string fallback)
        {
            try
            {
                var body = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(body))
                {
                    return fallback;
                }

                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("message", out var messageElement))
                {
                    var message = messageElement.GetString();
                    if (!string.IsNullOrWhiteSpace(message))
                    {
                        return message;
                    }
                }
            }
            catch
            {
                // JSON parse edilemezse varsayılan hata mesajı döner.
            }

            return fallback;
        }


        public async Task<MovieDetailDto?> GetMovieDetailsAsync(int tmdbId, CancellationToken cancellationToken = default)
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
            using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/watchlist/my", cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();
            var lists = await response.Content.ReadFromJsonAsync<List<WatchlistDto>>(cancellationToken: cancellationToken);

            return lists ?? [];
        }

        public async Task AddMovieToWatchlistAsync(Guid watchlistId, int tmdbId, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items/{tmdbId}";

            using var response = await SendAuthorizedAsync(HttpMethod.Put, url, null, cancellationToken);
            response.EnsureSuccessStatusCode();
        }


        public async Task<WatchlistDto?> CreateWatchlistAsync(CreateWatchlistDto request, CancellationToken cancellationToken = default)
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Post, "api/watchlist", JsonContent.Create(request), cancellationToken);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<WatchlistDto>(cancellationToken: cancellationToken);
        }


        public async Task<List<WatchlistItemDto>> GetWatchlistItemsAsync(Guid watchlistId, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items";

            using var response = await SendAuthorizedAsync(HttpMethod.Get, url, cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();
            var items = await response.Content.ReadFromJsonAsync<List<WatchlistItemDto>>(cancellationToken: cancellationToken);

            return items ?? [];
        }


        public async Task RemoveMovieFromWatchlistAsync(Guid watchlistId, int tmdbId, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items/{tmdbId}";

            using var response = await SendAuthorizedAsync(HttpMethod.Delete, url, cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();
        }


        public async Task UpdateWatchStatusAsync(Guid watchlistId, int tmdbId, WatchStatus status, CancellationToken cancellationToken = default)
        {
            var url = $"api/watchlist/{watchlistId}/items/{tmdbId}/status";

            using var response = await SendAuthorizedAsync(HttpMethod.Put, url, JsonContent.Create(status), cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task SaveRatingAsync(RatingDto rating, CancellationToken cancellationToken = default)
        {
            var url = $"api/ratings/{rating.TmdbId}";

            using var response = await SendAuthorizedAsync(HttpMethod.Put, url, JsonContent.Create(rating), cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task<List<RatingDto>> GetMyRatingsAsync(CancellationToken cancellationToken = default)
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/ratings/my", cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();
            var ratings = await response.Content.ReadFromJsonAsync<List<RatingDto>>(cancellationToken: cancellationToken);

            return ratings ?? [];
        }

        public async Task DeleteRatingAsync(int tmdbId, CancellationToken cancellationToken = default)
        {
            var url = $"api/ratings/{tmdbId}";

            using var response = await SendAuthorizedAsync(HttpMethod.Delete, url, cancellationToken: cancellationToken);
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
            var url = $"api/recommendations/personalized?limit={limit}";

            using var response = await SendAuthorizedAsync(
                HttpMethod.Get, url, cancellationToken: cancellationToken);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<RecommendationDto>>(
                cancellationToken: cancellationToken) ?? [];
        }

        public async Task<AuthResponseDto?> LoginAsync(
        LoginDto login,
        CancellationToken cancellationToken)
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
                await SaveTokenAsync(session.AccessToken);
            }

            return session;
        }

    }
}


