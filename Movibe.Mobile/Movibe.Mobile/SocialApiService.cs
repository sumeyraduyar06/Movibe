using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public class SocialApiResult //sosyal API çağrılarının standart sonuç sarmalayıcısı
    {
        public bool IsSuccess { get; init; }

        public HttpStatusCode? StatusCode { get; init; }

        public string? ErrorMessage { get; init; }

        public string? Message { get; init; }

        public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;

        public static SocialApiResult Ok(HttpStatusCode statusCode = HttpStatusCode.OK, string? message = null) =>
            new() { IsSuccess = true, StatusCode = statusCode, Message = message };

        public static SocialApiResult Fail(string errorMessage, HttpStatusCode? statusCode = null) =>
            new() { IsSuccess = false, StatusCode = statusCode, ErrorMessage = errorMessage };
    }

    public class SocialApiResult<T> : SocialApiResult //veri döndüren sosyal API çağrılarının sonuç sarmalayıcısı
    {
        public T? Data { get; init; }

        public static SocialApiResult<T> Ok(T data, HttpStatusCode statusCode = HttpStatusCode.OK, string? message = null) =>
            new() { IsSuccess = true, Data = data, StatusCode = statusCode, Message = message };

        public new static SocialApiResult<T> Fail(string errorMessage, HttpStatusCode? statusCode = null) =>
            new() { IsSuccess = false, StatusCode = statusCode, ErrorMessage = errorMessage };
    }

    public sealed class SendFriendRequestResponse //POST /api/friends/request cevabını taşır (201 Pending veya 200 otomatik Accepted)
    {
        public FriendshipStatus Status { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    public class SocialApiService //Sosyal Sistem (arkadaşlık, engelleme, film tavsiyesi) API istemcisi
    {
        public const string JwtTokenStorageKey = "movibe_access_token"; //Özge'nin ApiService.cs (SecureStorage) anahtarıyla birebir uyumlu
        private const int ApiHttpPort = 5103;
        private const string SessionExpiredMessage = "Oturum süreniz doldu, lütfen tekrar giriş yapın.";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient _httpClient;

        public SocialApiService()
            : this(CreateDefaultHttpClient())
        {
        }

        public SocialApiService(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

            if (_httpClient.BaseAddress is null)
            {
                _httpClient.BaseAddress = GetDefaultBaseAddress();
            }
        }

        public static Uri GetDefaultBaseAddress()
        {
            var host = DeviceInfo.Current.Platform == DevicePlatform.Android
                ? "10.0.2.2"
                : "localhost";

            return new Uri($"http://{host}:{ApiHttpPort}/");
        }

        private static HttpClient CreateDefaultHttpClient()
        {
            return new HttpClient
            {
                BaseAddress = GetDefaultBaseAddress(),
                Timeout = TimeSpan.FromSeconds(20)
            };
        }

        // --- Arkadaşlık & Engelleme (10 Endpoint) ---

        public async Task<SocialApiResult<List<UserSearchResultDto>>> SearchUsersAsync(
            string? query,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return SocialApiResult<List<UserSearchResultDto>>.Ok([]);
            }

            var encoded = Uri.EscapeDataString(query.Trim());
            return await SendForDataAsync<List<UserSearchResultDto>>(
                HttpMethod.Get,
                $"api/friends/search?query={encoded}",
                body: null,
                defaultData: [],
                cancellationToken);
        }

        public Task<SocialApiResult<SendFriendRequestResponse>> SendFriendRequestAsync(
            Guid recipientUserId,
            CancellationToken cancellationToken = default)
        {
            var dto = new SendFriendRequestDto { RecipientUserId = recipientUserId };
            return SendForDataAsync<SendFriendRequestResponse>(
                HttpMethod.Post,
                "api/friends/request",
                body: dto,
                defaultData: new SendFriendRequestResponse { Status = FriendshipStatus.Pending, Message = "Arkadaşlık isteği gönderildi." },
                cancellationToken);
        }

        public Task<SocialApiResult<List<FriendRequestDto>>> GetReceivedRequestsAsync(
            CancellationToken cancellationToken = default)
        {
            return SendForDataAsync<List<FriendRequestDto>>(
                HttpMethod.Get,
                "api/friends/requests/received",
                body: null,
                defaultData: [],
                cancellationToken);
        }

        public Task<SocialApiResult> AcceptRequestAsync(
            Guid friendshipId,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(
                HttpMethod.Put,
                $"api/friends/requests/{friendshipId}/accept",
                body: null,
                cancellationToken);
        }

        public Task<SocialApiResult> RejectRequestAsync(
            Guid friendshipId,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(
                HttpMethod.Put,
                $"api/friends/requests/{friendshipId}/reject",
                body: null,
                cancellationToken);
        }

        public Task<SocialApiResult<List<FriendDto>>> GetFriendsAsync(
            CancellationToken cancellationToken = default)
        {
            return SendForDataAsync<List<FriendDto>>(
                HttpMethod.Get,
                "api/friends",
                body: null,
                defaultData: [],
                cancellationToken);
        }

        public Task<SocialApiResult> RemoveFriendAsync(
            Guid friendUserId,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(
                HttpMethod.Delete,
                $"api/friends/{friendUserId}",
                body: null,
                cancellationToken);
        }

        public Task<SocialApiResult> BlockUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(
                HttpMethod.Post,
                $"api/friends/block/{userId}",
                body: null,
                cancellationToken);
        }

        public Task<SocialApiResult> UnblockUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(
                HttpMethod.Delete,
                $"api/friends/block/{userId}",
                body: null,
                cancellationToken);
        }

        public Task<SocialApiResult<List<FriendDto>>> GetBlockedUsersAsync(
            CancellationToken cancellationToken = default)
        {
            return SendForDataAsync<List<FriendDto>>(
                HttpMethod.Get,
                "api/friends/blocked",
                body: null,
                defaultData: [],
                cancellationToken);
        }

        // --- Film Tavsiyeleri (4 Endpoint) ---

        public Task<SocialApiResult<MovieSuggestionDto>> CreateSuggestionAsync(
            CreateMovieSuggestionDto dto,
            CancellationToken cancellationToken = default)
        {
            return SendForDataAsync<MovieSuggestionDto>(
                HttpMethod.Post,
                "api/suggestions",
                body: dto,
                defaultData: new MovieSuggestionDto(),
                cancellationToken);
        }

        public Task<SocialApiResult<List<MovieSuggestionDto>>> GetReceivedSuggestionsAsync(
            CancellationToken cancellationToken = default)
        {
            return SendForDataAsync<List<MovieSuggestionDto>>(
                HttpMethod.Get,
                "api/suggestions/received",
                body: null,
                defaultData: [],
                cancellationToken);
        }

        public Task<SocialApiResult<List<MovieSuggestionDto>>> GetSentSuggestionsAsync(
            CancellationToken cancellationToken = default)
        {
            return SendForDataAsync<List<MovieSuggestionDto>>(
                HttpMethod.Get,
                "api/suggestions/sent",
                body: null,
                defaultData: [],
                cancellationToken);
        }

        public Task<SocialApiResult> DeleteSuggestionAsync(
            Guid suggestionId,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(
                HttpMethod.Delete,
                $"api/suggestions/{suggestionId}",
                body: null,
                cancellationToken);
        }

        // --- Ortak HTTP / Token / Hata Yardımcıları ---

        private async Task<SocialApiResult> SendAsync(
            HttpMethod method,
            string relativeUrl,
            object? body,
            CancellationToken cancellationToken)
        {
            var token = await ReadJwtTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return SocialApiResult.Fail(SessionExpiredMessage, HttpStatusCode.Unauthorized);
            }

            try
            {
                using var request = CreateAuthorizedRequest(method, relativeUrl, token, body);
                using var response = await _httpClient.SendAsync(request, cancellationToken);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return SocialApiResult.Fail(SessionExpiredMessage, HttpStatusCode.Unauthorized);
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = await ReadErrorMessageAsync(response, cancellationToken);
                    return SocialApiResult.Fail(error, response.StatusCode);
                }

                return SocialApiResult.Ok(response.StatusCode);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return SocialApiResult.Fail("İstek zaman aşımına uğradı. İnternet bağlantınızı kontrol edip tekrar deneyin.");
            }
            catch (HttpRequestException)
            {
                return SocialApiResult.Fail("Sunucuya bağlanılamadı. Bağlantınızı kontrol edip tekrar deneyin.");
            }
            catch (Exception)
            {
                return SocialApiResult.Fail("İşlem sırasında beklenmeyen bir hata oluştu.");
            }
        }

        private async Task<SocialApiResult<T>> SendForDataAsync<T>(
            HttpMethod method,
            string relativeUrl,
            object? body,
            T defaultData,
            CancellationToken cancellationToken)
        {
            var token = await ReadJwtTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return SocialApiResult<T>.Fail(SessionExpiredMessage, HttpStatusCode.Unauthorized);
            }

            try
            {
                using var request = CreateAuthorizedRequest(method, relativeUrl, token, body);
                using var response = await _httpClient.SendAsync(request, cancellationToken);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return SocialApiResult<T>.Fail(SessionExpiredMessage, HttpStatusCode.Unauthorized);
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = await ReadErrorMessageAsync(response, cancellationToken);
                    return SocialApiResult<T>.Fail(error, response.StatusCode);
                }

                if (response.StatusCode == HttpStatusCode.NoContent)
                {
                    return SocialApiResult<T>.Ok(defaultData, response.StatusCode);
                }

                var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
                return SocialApiResult<T>.Ok(data is null ? defaultData : data, response.StatusCode);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return SocialApiResult<T>.Fail("İstek zaman aşımına uğradı. İnternet bağlantınızı kontrol edip tekrar deneyin.");
            }
            catch (HttpRequestException)
            {
                return SocialApiResult<T>.Fail("Sunucuya bağlanılamadı. Bağlantınızı kontrol edip tekrar deneyin.");
            }
            catch (JsonException)
            {
                return SocialApiResult<T>.Fail("Sunucu yanıtı okunamadı. Lütfen tekrar deneyin.");
            }
            catch (Exception)
            {
                return SocialApiResult<T>.Fail("İşlem sırasında beklenmeyen bir hata oluştu.");
            }
        }

        private static HttpRequestMessage CreateAuthorizedRequest(
            HttpMethod method,
            string relativeUrl,
            string token,
            object? body)
        {
            var request = new HttpRequestMessage(method, relativeUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            return request;
        }

        private static async Task<string?> ReadJwtTokenAsync()
        {
            try
            {
                return await SecureStorage.Default.GetAsync(JwtTokenStorageKey);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static async Task<string> ReadErrorMessageAsync(
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            try
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(content))
                {
                    using var document = JsonDocument.Parse(content);

                    if (document.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        if (document.RootElement.TryGetProperty("message", out var messageElement)
                            && messageElement.ValueKind == JsonValueKind.String
                            && !string.IsNullOrWhiteSpace(messageElement.GetString()))
                        {
                            return messageElement.GetString()!;
                        }

                        if (document.RootElement.TryGetProperty("Message", out var pascalMessage)
                            && pascalMessage.ValueKind == JsonValueKind.String
                            && !string.IsNullOrWhiteSpace(pascalMessage.GetString()))
                        {
                            return pascalMessage.GetString()!;
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // JSON olmayan yanıtlar için durum koduna göre standart Türkçe mesaja düşülür
            }

            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest => "Geçersiz istek gönderildi.",
                HttpStatusCode.Forbidden => "Bu işlem için yetkiniz yok.",
                HttpStatusCode.NotFound => "İstenen kayıt bulunamadı.",
                HttpStatusCode.Conflict => "Bu işlem mevcut kayıtla çakışıyor.",
                _ => "Sunucu isteği tamamlayamadı. Lütfen tekrar deneyin."
            };
        }
    }
}
