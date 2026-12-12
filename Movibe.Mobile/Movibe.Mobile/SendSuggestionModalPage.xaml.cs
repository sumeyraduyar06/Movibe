using System.Collections.ObjectModel;
using Movibe.Shared;

namespace Movibe.Mobile
{
    public sealed class SelectableFriendRow //SendSuggestionModalPage seçilebilir arkadaş satırı (Code-Behind)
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

        public bool IsSelected { get; init; }

        public Color CardBorderColor => IsSelected
            ? Color.FromArgb("#C797FF")
            : Color.FromArgb("#2E2738");

        public double CardBorderThickness => IsSelected ? 2 : 1;
    }

    public partial class SendSuggestionModalPage : ContentPage
    {
        private readonly int _tmdbId;
        private readonly SocialApiService _socialApiService;
        private readonly ObservableCollection<SelectableFriendRow> _friends = [];
        private Guid? _selectedFriendUserId;
        private bool _isLoading;
        private bool _isSending;

        // Sümeyra'nın MovieDetailPage entegrasyonu için kesinleşmiş bağımsız sözleşme (Karar 5)
        public SendSuggestionModalPage(int tmdbId, string? movieTitle = null)
            : this(tmdbId, movieTitle, new SocialApiService())
        {
        }

        public SendSuggestionModalPage(int tmdbId, string? movieTitle, SocialApiService socialApiService)
        {
            InitializeComponent();
            _tmdbId = tmdbId;
            _socialApiService = socialApiService ?? throw new ArgumentNullException(nameof(socialApiService));

            MovieTitleLabel.Text = string.IsNullOrWhiteSpace(movieTitle)
                ? "Film Tavsiye Et"
                : movieTitle.Trim();

            BindableLayout.SetItemsSource(FriendsSelectionList, _friends);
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
                _selectedFriendUserId = null;

                foreach (var friend in result.Data ?? [])
                {
                    var hasAvatar = await SocialAvatarHelper.HasBundledAvatarAsync(friend.ProfilePhotoUrl);

                    _friends.Add(new SelectableFriendRow
                    {
                        UserId = friend.UserId,
                        FullName = string.IsNullOrWhiteSpace(friend.FullName) ? friend.Username : friend.FullName,
                        Username = friend.Username,
                        Initials = SocialAvatarHelper.GetInitials(friend.FullName, friend.Username),
                        AvatarBackgroundColor = SocialAvatarHelper.GetAvatarColor(friend.Username),
                        AvatarSource = hasAvatar ? friend.ProfilePhotoUrl : null,
                        HasAvatarImage = hasAvatar,
                        IsSelected = false
                    });
                }

                EmptyFriendsLabel.IsVisible = _friends.Count == 0;
                UpdateSendButtonState();
            }
            finally
            {
                SetLoading(false);
                _isLoading = false;
            }
        }

        private void OnFriendTapped(object? sender, TappedEventArgs e)
        {
            if (_isSending || e.Parameter is not SelectableFriendRow tappedRow)
            {
                return;
            }

            _selectedFriendUserId = tappedRow.UserId;

            for (var i = 0; i < _friends.Count; i++)
            {
                var current = _friends[i];
                var shouldBeSelected = current.UserId == _selectedFriendUserId;

                if (current.IsSelected != shouldBeSelected)
                {
                    _friends[i] = new SelectableFriendRow
                    {
                        UserId = current.UserId,
                        FullName = current.FullName,
                        Username = current.Username,
                        Initials = current.Initials,
                        AvatarBackgroundColor = current.AvatarBackgroundColor,
                        AvatarSource = current.AvatarSource,
                        HasAvatarImage = current.HasAvatarImage,
                        IsSelected = shouldBeSelected
                    };
                }
            }

            UpdateSendButtonState();
        }

        private void OnNoteTextChanged(object? sender, TextChangedEventArgs e)
        {
            var length = e.NewTextValue?.Length ?? 0;
            CharCountLabel.Text = $"{length} / 250";
        }

        private async void OnSendClicked(object? sender, EventArgs e)
        {
            if (_isSending)
            {
                return;
            }

            if (_tmdbId <= 0)
            {
                await DisplayAlertAsync("Geçersiz Film", "Geçerli bir film seçilmedi.", "Tamam");
                return;
            }

            if (!_selectedFriendUserId.HasValue || _selectedFriendUserId.Value == Guid.Empty)
            {
                await DisplayAlertAsync("Arkadaş Seçin", "Lütfen tavsiye göndermek istediğiniz arkadaşınızı seçin.", "Tamam");
                return;
            }

            _isSending = true;
            SetLoading(true);
            UpdateSendButtonState();

            try
            {
                var dto = new CreateMovieSuggestionDto
                {
                    RecipientUserId = _selectedFriendUserId.Value,
                    TmdbId = _tmdbId,
                    Message = string.IsNullOrWhiteSpace(NoteEditor.Text) ? null : NoteEditor.Text.Trim()
                };

                var result = await _socialApiService.CreateSuggestionAsync(dto);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "Tavsiye Gönderilemedi", "Film tavsiyesi gönderilemedi.");
                    return;
                }

                await DisplayAlertAsync("Tavsiye Gönderildi", "Film tavsiyeniz arkadaşınıza başarıyla gönderildi.", "Tamam");
                await CloseModalSafelyAsync();
            }
            finally
            {
                _isSending = false;
                SetLoading(false);
                UpdateSendButtonState();
            }
        }

        private async void OnCancelClicked(object? sender, EventArgs e)
        {
            await CloseModalSafelyAsync();
        }

        private async Task CloseModalSafelyAsync()
        {
            if (Navigation.ModalStack.Count > 0)
            {
                await Navigation.PopModalAsync();
            }
        }

        private void UpdateSendButtonState()
        {
            SendButton.IsEnabled = !_isSending
                && !_isLoading
                && _friends.Count > 0
                && _selectedFriendUserId.HasValue;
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
                await CloseModalSafelyAsync();

                try
                {
                    if (Shell.Current is not null)
                    {
                        await Shell.Current.GoToAsync("//LoginPage");
                    }
                }
                catch (Exception)
                {
                    // LoginPage rotası erişilemezse sessizce geçilir
                }
            }
        }
    }
}
