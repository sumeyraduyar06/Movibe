namespace Movibe.Mobile;

public partial class MovieSearchPage : ContentPage
{
    private readonly ApiService _apiService;

    public MovieSearchPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    private async void OnSearchButtonPressed(object sender, EventArgs e)
    {
        var query = MovieSearchBar.Text?.Trim();

        if (string.IsNullOrWhiteSpace(query))
        {
            MovieResults.ItemsSource = null;
            return;
        }

        try
        {
            var movies = await _apiService.SearchMoviesAsync(query);
            MovieResults.ItemsSource = movies;
            MovieResults.EmptyView = "Bu aramayla eşleşen film bulunamadı.";
        }
        catch (HttpRequestException)
        {
            MovieResults.ItemsSource = null;
            MovieResults.EmptyView = "Filmler yüklenemedi. Tekrar ara.";
        }
    }

    private async void OnMovieSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Movibe.Shared.MovieDto movie)
            return;

        MovieResults.SelectedItem = null;

        await Shell.Current.GoToAsync("movie-detail", new ShellNavigationQueryParameters
    {
        { "tmdbId", movie.TmdbId }
    });
    }

    private async void OnWatchlistsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("watchlists");
    }
}