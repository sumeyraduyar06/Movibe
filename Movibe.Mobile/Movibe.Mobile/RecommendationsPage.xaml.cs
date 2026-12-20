
using Movibe.Shared;
using System.Net;

namespace Movibe.Mobile
{
    public partial class RecommendationsPage : ContentPage
    {
        private readonly ApiService _apiService;

        private bool _isLoading;
        private bool _openingMovie;

        public RecommendationsPage(ApiService apiService)
        {
            InitializeComponent();
            _apiService = apiService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            await LoadRecommendationsAsync();
        }

        private async Task LoadRecommendationsAsync()
        {
            if (_isLoading)
                return;

            _isLoading = true;

            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            StatusLabel.Text = string.Empty;
            RecommendationsList.ItemsSource = null;

            try
            {
                var recommendations =
                    await _apiService.GetRecommendationsAsync(20);

                RecommendationsList.ItemsSource = recommendations;

                if (recommendations.Count == 0)
                {
                    StatusLabel.Text = "Henüz öneri bulunamadı.";
                }
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                StatusLabel.Text =
                    "Önerileri görmek için ana sayfadan giriş yap.";
            }
            catch (Exception ex)
            {
                StatusLabel.Text =
                    $"Öneriler yüklenemedi: {ex.Message}";
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
                _isLoading = false;
            }
        }

        private async void OnRefreshClicked(
            object? sender, EventArgs e)
        {
            await LoadRecommendationsAsync();
        }

        private async void OnMovieSelected(
            object? sender, SelectionChangedEventArgs e)
        {
            var recommendation =
                e.CurrentSelection.FirstOrDefault()
                as RecommendationDto;

            if (recommendation is null || _openingMovie)
                return;

            RecommendationsList.SelectedItem = null;
            _openingMovie = true;

            try
            {
                await Shell.Current.GoToAsync(
                    "movie-detail",
                    new ShellNavigationQueryParameters
                    {
                        { "tmdbId", recommendation.Movie.TmdbId }
                    });
            }
            catch (Exception ex)
            {
                StatusLabel.Text =
                    $"Film detayı açılamadı: {ex.Message}";
            }
            finally
            {
                _openingMovie = false;
            }
        }
    }
}
