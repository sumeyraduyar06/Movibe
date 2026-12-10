using System.Collections.ObjectModel;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public sealed class FriendRow //FriendsPage arkadaş listesi satırı (Code-Behind)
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

    public sealed class SearchUserRow //FriendsPage arama sonucu satırı (Code-Behind)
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

        public RelationshipStatus RelationshipStatus { get; init; }

        public string ActionText => RelationshipStatus switch
        {
            RelationshipStatus.None => "Arkadaş Ekle",
            RelationshipStatus.PendingSent => "İstek Gönderildi",
            RelationshipStatus.PendingReceived => "İsteği Kabul Et",
            RelationshipStatus.Accepted => "Arkadaşsınız",
            _ => "Arkadaş Ekle"
        };

        public bool IsActionEnabled =>
            RelationshipStatus is RelationshipStatus.None or RelationshipStatus.PendingReceived;

        public Color ActionBackgroundColor => IsActionEnabled
            ? Color.FromArgb("#C797FF")
            : Color.FromArgb("#2E2738");

        public Color ActionTextColor => IsActionEnabled
            ? Color.FromArgb("#100E14")
            : Color.FromArgb("#AAA3B5");
    }

    public partial class FriendsPage : ContentPage
    {
        private readonly SocialApiService _socialApiService;
        private readonly ObservableCollection<FriendRow> _friends = [];
        private readonly ObservableCollection<SearchUserRow> _searchResults = [];
        private bool _isLoading;

        public FriendsPage()
            : this(new SocialApiService())
        {
        }

        public FriendsPage(SocialApiService socialApiService)
        {
            InitializeComponent();
            _socialApiService = socialApiService ?? throw new ArgumentNullException(nameof(socialApiService));
            BindableLayout.SetItemsSource(FriendsList, _friends);
            BindableLayout.SetItemsSource(SearchResultsList, _searchResults);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadFriendsAsync();
        }

        private async Task LoadFriendsAsync()
        {
            if (_isLoading)
            {
                return;
            }

            _isLoading = true;
            SetLoading(true);

            try
            {
                var result = await _socialApiService.GetFriendsAsync();

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "Yükleme Hatası", "Arkadaş listesi yüklenemedi.");
                    return;
                }

                _friends.Clear();

                foreach (var friend in result.Data ?? [])
                {
                    var hasAvatar = await SocialAvatarHelper.HasBundledAvatarAsync(friend.ProfilePhotoUrl);

                    _friends.Add(new FriendRow
                    {
                        UserId = friend.UserId,
                        FullName = string.IsNullOrWhiteSpace(friend.FullName) ? friend.Username : friend.FullName,
                        Username = friend.Username,
                        Initials = SocialAvatarHelper.GetInitials(friend.FullName, friend.Username),
                        AvatarBackgroundColor = SocialAvatarHelper.GetAvatarColor(friend.Username),
                        AvatarSource = hasAvatar ? friend.ProfilePhotoUrl : null,
                        HasAvatarImage = hasAvatar
                    });
                }

                FriendsEmptyLabel.IsVisible = _friends.Count == 0;
            }
            finally
            {
                SetLoading(false);
                _isLoading = false;
            }
        }

        private async void OnRefreshFriendsClicked(object? sender, EventArgs e)
        {
            await LoadFriendsAsync();
        }

        private async void OnSearchButtonPressed(object? sender, EventArgs e)
        {
            await ExecuteSearchAsync(UserSearchBar.Text);
        }

        private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            var hasText = !string.IsNullOrWhiteSpace(e.NewTextValue);
            ClearSearchButton.IsVisible = hasText;

            if (!hasText)
            {
                _searchResults.Clear();
                SearchResultsSection.IsVisible = false;
                SearchEmptyLabel.IsVisible = false;
            }
        }

        private void OnClearSearchClicked(object? sender, EventArgs e)
        {
            UserSearchBar.Text = string.Empty;
            _searchResults.Clear();
            SearchResultsSection.IsVisible = false;
            SearchEmptyLabel.IsVisible = false;
            ClearSearchButton.IsVisible = false;
        }

        private async Task ExecuteSearchAsync(string? query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                _searchResults.Clear();
                SearchResultsSection.IsVisible = false;
                SearchEmptyLabel.IsVisible = false;
                return;
            }

            SetLoading(true);

            try
            {
                var result = await _socialApiService.SearchUsersAsync(query);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "Arama Hatası", "Kullanıcı araması tamamlanamadı.");
                    return;
                }

                _searchResults.Clear();

                foreach (var user in result.Data ?? [])
                {
                    var hasAvatar = await SocialAvatarHelper.HasBundledAvatarAsync(user.ProfilePhotoUrl);

                    _searchResults.Add(new SearchUserRow
                    {
                        UserId = user.UserId,
                        FullName = string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName,
                        Username = user.Username,
                        Initials = SocialAvatarHelper.GetInitials(user.FullName, user.Username),
                        AvatarBackgroundColor = SocialAvatarHelper.GetAvatarColor(user.Username),
                        AvatarSource = hasAvatar ? user.ProfilePhotoUrl : null,
                        HasAvatarImage = hasAvatar,
                        RelationshipStatus = user.RelationshipStatus
                    });
                }

                SearchResultsSection.IsVisible = true;
                SearchEmptyLabel.IsVisible = _searchResults.Count == 0;
            }
            finally
            {
                SetLoading(false);
            }
        }

        private async void OnSearchActionClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not SearchUserRow row)
            {
                return;
            }

            if (!row.IsActionEnabled)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.SendFriendRequestAsync(row.UserId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "Arkadaşlık isteği gönderilemedi.");
                    return;
                }

                var isAccepted = result.Data?.Status == FriendshipStatus.Accepted;
                var newStatus = isAccepted ? RelationshipStatus.Accepted : RelationshipStatus.PendingSent;

                var index = _searchResults.IndexOf(row);
                if (index >= 0)
                {
                    _searchResults[index] = new SearchUserRow
                    {
                        UserId = row.UserId,
                        FullName = row.FullName,
                        Username = row.Username,
                        Initials = row.Initials,
                        AvatarBackgroundColor = row.AvatarBackgroundColor,
                        AvatarSource = row.AvatarSource,
                        HasAvatarImage = row.HasAvatarImage,
                        RelationshipStatus = newStatus
                    };
                }

                if (isAccepted)
                {
                    await DisplayAlertAsync(
                        "Arkadaş Eklendi",
                        $"@{row.Username} ile artık arkadaşsınız.",
                        "Tamam");
                    await LoadFriendsAsync();
                }
            }
            finally
            {
                button.IsEnabled = row.IsActionEnabled;
            }
        }

        private async void OnRemoveFriendClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not FriendRow row)
            {
                return;
            }

            var confirmed = await DisplayAlertAsync(
                "Arkadaşlıktan Çıkar",
                $"@{row.Username} kullanıcısını arkadaş listenizden çıkarmak istiyor musunuz?",
                "Çıkar",
                "Vazgeç");

            if (!confirmed)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.RemoveFriendAsync(row.UserId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "Arkadaşlıktan çıkarılamadı.");
                    return;
                }

                _friends.Remove(row);
                FriendsEmptyLabel.IsVisible = _friends.Count == 0;

                if (!string.IsNullOrWhiteSpace(UserSearchBar.Text))
                {
                    await ExecuteSearchAsync(UserSearchBar.Text);
                }
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private async void OnBlockFriendClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not FriendRow row)
            {
                return;
            }

            var confirmed = await DisplayAlertAsync(
                "Kullanıcıyı Engelle",
                $"@{row.Username} kullanıcısını engellemek istiyor musunuz? Mevcut arkadaşlığınız sonlandırılacaktır.",
                "Engelle",
                "Vazgeç");

            if (!confirmed)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.BlockUserAsync(row.UserId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "Kullanıcı engellenemedi.");
                    return;
                }

                _friends.Remove(row);
                FriendsEmptyLabel.IsVisible = _friends.Count == 0;

                if (!string.IsNullOrWhiteSpace(UserSearchBar.Text))
                {
                    await ExecuteSearchAsync(UserSearchBar.Text);
                }
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private async void OnFriendRequestsClicked(object? sender, EventArgs e)
        {
            await NavigateByShellRouteOrFallbackAsync(
                "friend-requests",
                () => new FriendRequestsPage(_socialApiService));
        }

        private async void OnSuggestionsClicked(object? sender, EventArgs e)
        {
            await NavigateByShellRouteOrFallbackAsync(
                "suggestions",
                () => new SuggestionsPage(_socialApiService));
        }

        private async void OnBlockedUsersClicked(object? sender, EventArgs e)
        {
            await Navigation.PushAsync(new BlockedUsersPage(_socialApiService));
        }

        private async Task NavigateByShellRouteOrFallbackAsync(string route, Func<Page> fallbackFactory)
        {
            try
            {
                if (Shell.Current is not null)
                {
                    await Shell.Current.GoToAsync(route);
                    return;
                }
            }
            catch (Exception)
            {
                // Rota AppShell'e henüz kayıtlı değilse doğrudan sayfa örneğiyle geçilir
            }

            await Navigation.PushAsync(fallbackFactory());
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
