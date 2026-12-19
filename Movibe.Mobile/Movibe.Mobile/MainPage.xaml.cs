
using Movibe.Shared;
using System.Net;

namespace Movibe.Mobile
{
    public partial class MainPage : ContentPage
    {
        private readonly ApiService _apiService;

        private bool _isLoading;
        private bool _openingMovie;

        public MainPage(ApiService apiService)
        {
            InitializeComponent();
            _apiService = apiService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadMoviesAsync();
        }

        private async Task LoadMoviesAsync()
        {
            if (_isLoading)
                return;

            _isLoading = true;
            RecommendationSection.IsVisible = true;
            PopularTitle.Text = "Popüler filmler";
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            StatusLabel.Text = string.Empty;

            try
            {
                PopularMovies.ItemsSource =
                    await _apiService.GetPopularMoviesAsync();

                PopularTitle.Text = "Popüler filmler";

                RecommendationList.ItemsSource =
                    await _apiService.GetRecommendationsAsync(10);
                LoginPanel.IsVisible = false;
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                RecommendationList.ItemsSource = null;
                LoginPanel.IsVisible = true;
                StatusLabel.Text =
                    "Kişisel öneriler için giriş yapmalısınız.";
            }
            catch (Exception ex)
            {
                StatusLabel.Text =
                    $"Filmler yüklenemedi: {ex.Message}";
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
                _isLoading = false;
            }
        }

        private async void OnLoginClicked(object? sender, EventArgs e)
        {
            string? email = LoginEmail.Text?.Trim();
            string? password = LoginPassword.Text;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                StatusLabel.Text = "E-posta ve şifre giriniz.";
                return;
            }

            LoginButton.IsEnabled = false;

            try
            {
                var session = await _apiService.LoginAsync(
                    new LoginDto
                    {
                        Email = email,
                        Password = password
                    });

                if (session is null)
                {
                    StatusLabel.Text = "E-posta veya şifre hatalı.";
                    return;
                }

                LoginPassword.Text = string.Empty;
                LoginPanel.IsVisible = false;

                await LoadMoviesAsync();
            }
            catch (Exception ex)
            {
                StatusLabel.Text = $"Giriş hatası: {ex.Message}";
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private async void OnSearchPressed(object? sender, EventArgs e)
        {
            if (_isLoading)
                return;

            string? query = MovieSearchBar.Text?.Trim();

            if (string.IsNullOrWhiteSpace(query))
            {
                await LoadMoviesAsync();
                return;
            }

            _isLoading = true;
            MovieSearchBar.Unfocus();
            RecommendationSection.IsVisible = false;
            PopularTitle.Text = "Arama sonuçları";
            PopularMovies.ItemsSource = null;
            StatusLabel.Text = string.Empty;
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            try
            {
                var results = await _apiService.SearchMoviesAsync(query);

                if (!string.IsNullOrWhiteSpace(MovieSearchBar.Text))
                {
                    PopularMovies.ItemsSource = results;

                    if (results.Count == 0)
                        StatusLabel.Text = "Bu aramaya uygun film bulunamadı.";
                }
            }
            catch (Exception ex)
            {
                StatusLabel.Text = $"Arama hatası: {ex.Message}";
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
                _isLoading = false;
            }

            if (string.IsNullOrWhiteSpace(MovieSearchBar.Text))
                await LoadMoviesAsync();
        }

        private async void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            if (!_isLoading &&
                !RecommendationSection.IsVisible &&
                string.IsNullOrWhiteSpace(e.NewTextValue))
            {
                await LoadMoviesAsync();
            }
        }


        private async void OnMovieSelected(
            object sender,
            SelectionChangedEventArgs e)
        {
            var selected = e.CurrentSelection.FirstOrDefault();

            MovieDto? movie = selected switch
            {
                RecommendationDto recommendation => recommendation.Movie,
                MovieDto popularMovie => popularMovie,
                _ => null
            };

            if (movie is null || _openingMovie)
                return;

            ((CollectionView)sender).SelectedItem = null;
            _openingMovie = true;

            try
            {
                await Shell.Current.GoToAsync(
                    "movie-detail",
                    new ShellNavigationQueryParameters
                    {
                        { "tmdbId", movie.TmdbId }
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
