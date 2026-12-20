using System.Collections.ObjectModel;
using System.Globalization;

namespace Movibe.Mobile
{
    public sealed class FriendRequestRow //FriendRequestsPage gelen istek satırı (Code-Behind)
    {
        public Guid FriendshipId { get; init; }

        public Guid UserId { get; init; }

        public string FullName { get; init; } = string.Empty;

        public string Username { get; init; } = string.Empty;

        public string UsernameDisplay => $"@{Username}";

        public string CreatedAtDisplay { get; init; } = string.Empty;

        public string Initials { get; init; } = "?";

        public Color AvatarBackgroundColor { get; init; } = Color.FromArgb("#6D4AFF");

        public string? AvatarSource { get; init; }

        public bool HasAvatarImage { get; init; }

        public bool ShowInitials => !HasAvatarImage;
    }

    public partial class FriendRequestsPage : ContentPage
    {
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
        private readonly SocialApiService _socialApiService;
        private readonly ObservableCollection<FriendRequestRow> _requests = [];
        private bool _isLoading;

        public FriendRequestsPage()
            : this(new SocialApiService())
        {
        }

        public FriendRequestsPage(SocialApiService socialApiService)
        {
            InitializeComponent();
            _socialApiService = socialApiService ?? throw new ArgumentNullException(nameof(socialApiService));
            RequestsCollectionView.ItemsSource = _requests;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadRequestsAsync();
        }

        private async void OnRefreshClicked(object? sender, EventArgs e)
        {
            await LoadRequestsAsync();
        }

        private async Task LoadRequestsAsync()
        {
            if (_isLoading)
            {
                return;
            }

            _isLoading = true;
            SetLoading(true);

            try
            {
                var result = await _socialApiService.GetReceivedRequestsAsync();

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "Yükleme Hatası", "Gelen istekler yüklenemedi.");
                    return;
                }

                _requests.Clear();

                foreach (var request in result.Data ?? [])
                {
                    var hasAvatar = await SocialAvatarHelper.HasBundledAvatarAsync(request.ProfilePhotoUrl);

                    _requests.Add(new FriendRequestRow
                    {
                        FriendshipId = request.FriendshipId,
                        UserId = request.UserId,
                        FullName = string.IsNullOrWhiteSpace(request.FullName) ? request.Username : request.FullName,
                        Username = request.Username,
                        CreatedAtDisplay = request.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm", TurkishCulture),
                        Initials = SocialAvatarHelper.GetInitials(request.FullName, request.Username),
                        AvatarBackgroundColor = SocialAvatarHelper.GetAvatarColor(request.Username),
                        AvatarSource = hasAvatar ? request.ProfilePhotoUrl : null,
                        HasAvatarImage = hasAvatar
                    });
                }
            }
            finally
            {
                SetLoading(false);
                _isLoading = false;
            }
        }

        private async void OnAcceptClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not FriendRequestRow row)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.AcceptRequestAsync(row.FriendshipId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "İstek kabul edilemedi.");
                    return;
                }

                _requests.Remove(row);
                await DisplayAlertAsync("İstek Kabul Edildi", $"@{row.Username} ile artık arkadaşsınız.", "Tamam");
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private async void OnRejectClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not FriendRequestRow row)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.RejectRequestAsync(row.FriendshipId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "İstek reddedilemedi.");
                    return;
                }

                _requests.Remove(row);
                await DisplayAlertAsync("İstek Reddedildi", $"@{row.Username} kullanıcısının isteği reddedildi.", "Tamam");
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private void SetLoading(bool isLoading)
        {
            LoadingIndicator.IsVisible = isLoading;
            LoadingIndicator.IsRunning = isLoading;
        }

        private async Task HandleApiFailureAsync(SocialApiResult result, string fallbackTitle, string fallbackMessage)
        {
            await DisplayAlertAsync(
                result.IsUnauthorized ? "Oturum Gerekli" : fallbackTitle,
                result.ErrorMessage ?? fallbackMessage,
                "Tamam");

            if (result.IsUnauthorized)
            {
                try
                {
                    if (Shell.Current is not null)
                    {
                        await Shell.Current.GoToAsync("//LoginPage");
                    }
                }
                catch (Exception)
                {
                    // LoginPage rotası erişilemezse sayfa mevcut durumunda kalır
                }
            }
        }
    }
}
