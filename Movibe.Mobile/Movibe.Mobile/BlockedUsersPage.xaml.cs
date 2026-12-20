using System.Collections.ObjectModel;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public sealed class BlockedUserRow //BlockedUsersPage satır görünümü (Code-Behind)
    {
        public Guid UserId { get; init; }

        public string FullName { get; init; } = string.Empty;

        public string Username { get; init; } = string.Empty;

        public string UsernameDisplay => $"@{Username}";

        public string Initials { get; init; } = "?";

        public Color AvatarBackgroundColor { get; init; } = Color.FromArgb("#6D4AFF");

        public string? AvatarSource { get; init; }

        public bool HasAvatarImage { get; init; }

        public bool ShowInitials => !HasAvatarImage;
    }

    public partial class BlockedUsersPage : ContentPage
    {
        private readonly SocialApiService _socialApiService;
        private readonly ObservableCollection<BlockedUserRow> _blockedUsers = [];
        private bool _isLoading;

        public BlockedUsersPage()
            : this(new SocialApiService())
        {
        }

        public BlockedUsersPage(SocialApiService socialApiService)
        {
            InitializeComponent();
            _socialApiService = socialApiService ?? throw new ArgumentNullException(nameof(socialApiService));
            BlockedUsersCollectionView.ItemsSource = _blockedUsers;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadBlockedUsersAsync();
        }

        private async Task LoadBlockedUsersAsync()
        {
            if (_isLoading)
            {
                return;
            }

            _isLoading = true;
            SetLoading(true);

            try
            {
                var result = await _socialApiService.GetBlockedUsersAsync();

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "Yükleme Hatası", "Engellenen kullanıcılar yüklenemedi.");
                    return;
                }

                _blockedUsers.Clear();

                foreach (var user in result.Data ?? [])
                {
                    var hasAvatar = await SocialAvatarHelper.HasBundledAvatarAsync(user.ProfilePhotoUrl);

                    _blockedUsers.Add(new BlockedUserRow
                    {
                        UserId = user.UserId,
                        FullName = string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName,
                        Username = user.Username,
                        Initials = SocialAvatarHelper.GetInitials(user.FullName, user.Username),
                        AvatarBackgroundColor = SocialAvatarHelper.GetAvatarColor(user.Username),
                        AvatarSource = hasAvatar ? user.ProfilePhotoUrl : null,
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

        private async void OnUnblockClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not BlockedUserRow row)
            {
                return;
            }

            var confirmed = await DisplayAlertAsync(
                "Engeli Kaldır",
                $"@{row.Username} kullanıcısının engelini kaldırmak istiyor musunuz?",
                "Engeli Kaldır",
                "Vazgeç");

            if (!confirmed)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.UnblockUserAsync(row.UserId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "Engel kaldırılamadı.");
                    return;
                }

                _blockedUsers.Remove(row);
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
