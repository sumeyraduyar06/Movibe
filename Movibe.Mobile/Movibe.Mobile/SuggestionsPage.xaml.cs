using System.Collections.ObjectModel;
using System.Globalization;

namespace Movibe.Mobile
{
    public sealed class SuggestionRow //SuggestionsPage tavsiye kartı satırı (Code-Behind)
    {
        public Guid SuggestionId { get; init; }

        public int TmdbId { get; init; }

        public string MovieTitle { get; init; } = string.Empty;

        public string ReleaseYearDisplay { get; init; } = string.Empty;

        public bool HasReleaseYear => !string.IsNullOrWhiteSpace(ReleaseYearDisplay);

        public string? PosterUrl { get; init; }

        public bool HasPoster => !string.IsNullOrWhiteSpace(PosterUrl);

        public bool ShowPosterPlaceholder => !HasPoster;

        public string CounterpartyText { get; init; } = string.Empty;

        public string? Message { get; init; }

        public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

        public string CreatedAtDisplay { get; init; } = string.Empty;
    }

    public partial class SuggestionsPage : ContentPage
    {
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
        private readonly SocialApiService _socialApiService;
        private readonly ObservableCollection<SuggestionRow> _suggestions = [];
        private bool _showingReceived = true;
        private bool _isLoading;

        public SuggestionsPage()
            : this(new SocialApiService())
        {
        }

        public SuggestionsPage(SocialApiService socialApiService)
        {
            InitializeComponent();
            _socialApiService = socialApiService ?? throw new ArgumentNullException(nameof(socialApiService));
            SuggestionsCollectionView.ItemsSource = _suggestions;
            UpdateTabVisuals();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadSuggestionsAsync();
        }

        private async void OnReceivedTabClicked(object? sender, EventArgs e)
        {
            if (_showingReceived)
            {
                return;
            }

            _showingReceived = true;
            UpdateTabVisuals();
            await LoadSuggestionsAsync();
        }

        private async void OnSentTabClicked(object? sender, EventArgs e)
        {
            if (!_showingReceived)
            {
                return;
            }

            _showingReceived = false;
            UpdateTabVisuals();
            await LoadSuggestionsAsync();
        }

        private async void OnRefreshClicked(object? sender, EventArgs e)
        {
            await LoadSuggestionsAsync();
        }

        private void UpdateTabVisuals()
        {
            ReceivedTabButton.BackgroundColor = _showingReceived
                ? Color.FromArgb("#C797FF")
                : Color.FromArgb("#211C28");
            ReceivedTabButton.TextColor = _showingReceived
                ? Color.FromArgb("#100E14")
                : Color.FromArgb("#AAA3B5");

            SentTabButton.BackgroundColor = !_showingReceived
                ? Color.FromArgb("#C797FF")
                : Color.FromArgb("#211C28");
            SentTabButton.TextColor = !_showingReceived
                ? Color.FromArgb("#100E14")
                : Color.FromArgb("#AAA3B5");

            EmptyStateLabel.Text = _showingReceived
                ? "Henüz gelen film tavsiyesi bulunmuyor."
                : "Henüz gönderdiğiniz film tavsiyesi bulunmuyor.";
        }

        private async Task LoadSuggestionsAsync()
        {
            if (_isLoading)
            {
                return;
            }

            _isLoading = true;
            SetLoading(true);

            try
            {
                var result = _showingReceived
                    ? await _socialApiService.GetReceivedSuggestionsAsync()
                    : await _socialApiService.GetSentSuggestionsAsync();

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "Yükleme Hatası", "Film tavsiyeleri yüklenemedi.");
                    return;
                }

                _suggestions.Clear();

                foreach (var item in result.Data ?? [])
                {
                    var movie = item.Movie ?? new Movibe.Shared.MovieDto();

                    _suggestions.Add(new SuggestionRow
                    {
                        SuggestionId = item.Id,
                        TmdbId = movie.TmdbId,
                        MovieTitle = string.IsNullOrWhiteSpace(movie.Title) ? $"Film #{movie.TmdbId}" : movie.Title,
                        ReleaseYearDisplay = movie.ReleaseYear.HasValue ? movie.ReleaseYear.Value.ToString(TurkishCulture) : string.Empty,
                        PosterUrl = movie.PosterUrl,
                        CounterpartyText = _showingReceived
                            ? $"Öneren: @{item.SenderUsername}"
                            : $"Alıcı: @{item.RecipientUsername}",
                        Message = item.Message,
                        CreatedAtDisplay = item.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm", TurkishCulture)
                    });
                }
            }
            finally
            {
                SetLoading(false);
                _isLoading = false;
            }
        }

        private async void OnMovieDetailClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not SuggestionRow row)
            {
                return;
            }

            if (row.TmdbId <= 0)
            {
                await DisplayAlertAsync("Bilgi", "Bu tavsiye için geçerli film kimliği bulunamadı.", "Tamam");
                return;
            }

            try
            {
                if (Shell.Current is null)
                {
                    await DisplayAlertAsync("Bilgi", "Film detay sayfası ekip entegrasyonu sonrası aktif olacaktır.", "Tamam");
                    return;
                }

                await Shell.Current.GoToAsync(
                    "movie-detail",
                    new ShellNavigationQueryParameters
                    {
                        { "tmdbId", row.TmdbId }
                    });
            }
            catch (Exception)
            {
                await DisplayAlertAsync("Bilgi", "Film detay sayfası ekip entegrasyonu sonrası aktif olacaktır.", "Tamam");
            }
        }

        private async void OnDeleteSuggestionClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not SuggestionRow row)
            {
                return;
            }

            var confirmed = await DisplayAlertAsync(
                "Tavsiyeyi Sil",
                $"\"{row.MovieTitle}\" film tavsiyesini silmek istiyor musunuz?",
                "Sil",
                "Vazgeç");

            if (!confirmed)
            {
                return;
            }

            button.IsEnabled = false;

            try
            {
                var result = await _socialApiService.DeleteSuggestionAsync(row.SuggestionId);

                if (!result.IsSuccess)
                {
                    await HandleApiFailureAsync(result, "İşlem Başarısız", "Film tavsiyesi silinemedi.");
                    return;
                }

                _suggestions.Remove(row);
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
