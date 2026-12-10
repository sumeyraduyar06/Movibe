using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Movibe.Shared;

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

        public ApiService()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl)
            };
        }

        public async Task SaveTokenAsync(string token)
        {
            await SecureStorage.Default.SetAsync(AccessTokenKey, token);
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<string?> GetTokenAsync()
        {
            return await SecureStorage.Default.GetAsync(AccessTokenKey);
        }

        public void ClearToken()
        {
            SecureStorage.Default.Remove(AccessTokenKey);
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        private async Task ApplyAuthorizationHeaderAsync()
        {
            var token = await GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/register", dto);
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
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", dto);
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
            await ApplyAuthorizationHeaderAsync();
            var response = await _httpClient.GetAsync("api/users/me");
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Profil bilgileri alınamadı.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<UserProfileDto>(_jsonOptions);
        }

        public async Task<UserProfileDto> UpdateMyProfileAsync(UpdateProfileDto dto)
        {
            await ApplyAuthorizationHeaderAsync();
            var response = await _httpClient.PutAsJsonAsync("api/users/me", dto);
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
            await ApplyAuthorizationHeaderAsync();
            var response = await _httpClient.GetAsync("api/users/me/preferences");
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Tür tercihleri alınamadı.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<int[]>(_jsonOptions) ?? Array.Empty<int>();
        }

        public async Task<int[]> UpdateMyPreferencesAsync(UpdatePreferencesDto dto)
        {
            await ApplyAuthorizationHeaderAsync();
            var response = await _httpClient.PutAsJsonAsync("api/users/me/preferences", dto);
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ExtractErrorMessageAsync(response, "Tür tercihleri güncellenemedi.");
                throw new InvalidOperationException(errorMessage);
            }

            return await response.Content.ReadFromJsonAsync<int[]>(_jsonOptions) ?? Array.Empty<int>();
        }

        public async Task<List<GenreDto>> GetGenresAsync()
        {
            await ApplyAuthorizationHeaderAsync();
            var response = await _httpClient.GetAsync("api/movies/genres");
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
    }
}
