using Movibe.Shared;

namespace Movibe.Mobile;

public partial class WatchlistsPage : ContentPage
{
    private readonly ApiService _apiService;
    private int _selectionVersion;

    private sealed record MovieRow(int TmdbId, string Title, WatchStatus Status)
    {
        public string StatusText =>
            Status == WatchStatus.Watched ? "İzledim" : "İzleyeceğim";

        public string StatusButtonText =>
            Status == WatchStatus.Watched
                ? "İzleyeceğim olarak işaretle"
                : "İzledim olarak işaretle";
    }

    public WatchlistsPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        WatchlistPicker.ItemsSource = null;
        WatchlistMovies.ItemsSource = null;
        WatchlistMovies.EmptyView = "Listeler yükleniyor…";

        try
        {
            var lists = await _apiService.GetMyWatchlistsAsync();
            WatchlistPicker.ItemsSource = lists;

            if (lists.Count == 0)
            {
                WatchlistMovies.EmptyView = "Henüz bir izleme listen yok.";
                return;
            }

            WatchlistPicker.SelectedIndex = 0;
        }
        catch (HttpRequestException ex)
        {
            WatchlistMovies.EmptyView =
                ex.StatusCode == System.Net.HttpStatusCode.Unauthorized
                    ? "Listelerini görmek için giriş yapmalısın."
                    : "İzleme listeleri yüklenemedi.";
        }
        catch (TaskCanceledException)
        {
            WatchlistMovies.EmptyView = "Listeler yüklenirken istek zaman aşımına uğradı.";
        }
    }

    private async void OnWatchlistChanged(object sender, EventArgs e)
    {
        var version = ++_selectionVersion;

        if (WatchlistPicker.SelectedItem is not WatchlistDto list)
            return;

        WatchlistMovies.ItemsSource = null;
        WatchlistMovies.EmptyView = "Filmler yükleniyor…";

        try
        {
            var items = await _apiService.GetWatchlistItemsAsync(list.WatchlistId);
            var rows = new System.Collections.ObjectModel.ObservableCollection<MovieRow>();

            foreach (var item in items)
            {
                if (version != _selectionVersion)
                    return;

                var movie = await _apiService.GetMovieDetailsAsync(item.TmdbId);
                rows.Add(new MovieRow(item.TmdbId,movie?.Title ?? $"Film #{item.TmdbId}",item.Status));
            }

            if (version == _selectionVersion)
            {
                WatchlistMovies.EmptyView = "Bu listede henüz film yok.";
                WatchlistMovies.ItemsSource = rows;
            }
        }
        catch (HttpRequestException)
        {
            if (version == _selectionVersion)
                WatchlistMovies.EmptyView = "Listedeki filmler yüklenemedi.";
        }
        catch (TaskCanceledException)
        {
            if (version == _selectionVersion)
                WatchlistMovies.EmptyView = "Filmler yüklenirken istek zaman aşımına uğradı.";
        }
    }


    private async void OnRemoveMovieClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not MovieRow movie ||
            WatchlistPicker.SelectedItem is not WatchlistDto list ||
            WatchlistMovies.ItemsSource is not
                System.Collections.ObjectModel.ObservableCollection<MovieRow> rows)
        {
            return;
        }

        button.IsEnabled = false;

        try
        {
            bool confirmed = await DisplayAlertAsync(
                "Listeden çıkar",
                $"“{movie.Title}” filmi “{list.Name}” listesinden çıkarılsın mı?",
                "Çıkar", "Vazgeç");

            if (!confirmed)
                return;

            await _apiService.RemoveMovieFromWatchlistAsync(list.WatchlistId, movie.TmdbId);
            rows.Remove(movie);
        }
        catch (HttpRequestException)
        {
            await DisplayAlertAsync("İşlem tamamlanamadı",
                "Film listeden çıkarılamadı.", "Tamam");
        }
        catch (TaskCanceledException)
        {
            await DisplayAlertAsync("İstek zaman aşımına uğradı",
                "Listeni yenileyip tekrar kontrol et.", "Tamam");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async void OnChangeStatusClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not MovieRow movie ||
            WatchlistPicker.SelectedItem is not WatchlistDto list ||
            WatchlistMovies.ItemsSource is not
                System.Collections.ObjectModel.ObservableCollection<MovieRow> rows)
        {
            return;
        }

        var newStatus = movie.Status == WatchStatus.Watched
            ? WatchStatus.ToWatch
            : WatchStatus.Watched;

        button.IsEnabled = false;

        try
        {
            await _apiService.UpdateWatchStatusAsync(
                list.WatchlistId, movie.TmdbId, newStatus);

            var index = rows.IndexOf(movie);
            if (index >= 0)
                rows[index] = movie with { Status = newStatus };
        }
        catch (HttpRequestException)
        {
            await DisplayAlertAsync("İşlem tamamlanamadı",
                "İzleme durumu güncellenemedi.", "Tamam");
        }
        catch (TaskCanceledException)
        {
            await DisplayAlertAsync("İstek zaman aşımına uğradı",
                "Güncel durumu görmek için listeyi yeniden aç.", "Tamam");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async void OnMovieTitleTapped(object sender, TappedEventArgs e)
    {
        if (sender is not Label label || label.BindingContext is not MovieRow movie)
            return;

        await Shell.Current.GoToAsync("movie-detail", new ShellNavigationQueryParameters
    {
        { "tmdbId", movie.TmdbId }
    });
    }
}