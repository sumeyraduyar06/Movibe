using Movibe.Shared;

namespace Movibe.Mobile
{
    public partial class MovieDetailPage : ContentPage, IQueryAttributable
    {
        private readonly ApiService _apiService;
        private bool _isLoading;
        private int _tmdbId;

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("tmdbId", out var value) && value is int id)
            {
                _tmdbId = id;
            }
        }

        public MovieDetailPage(ApiService apiService)
        {
            InitializeComponent();
            _apiService = apiService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (_isLoading || BindingContext is Movibe.Shared.MovieDetailDto)
            {
                return;
            }

            _isLoading = true;

            try
            {
                var movie = await _apiService.GetMovieDetailsAsync(_tmdbId);

                if (movie is null)
                {
                    await DisplayAlertAsync("Film bulunamadı", "Seçtiğin film için kayıt bulunamadı.", "Tamam");
                    return;
                }

                BindingContext = movie;
                await LoadMyRatingAsync(movie.TmdbId);
            }
            catch (HttpRequestException ex)
            {
                await DisplayAlertAsync("Film yüklenemedi", ex.Message, "Tamam");
            }
            catch (TaskCanceledException)
            {
                await DisplayAlertAsync("İstek zaman aşımına uğradı","API bağlantısını kontrol edip tekrar dene.", "Tamam");
            }
            finally
            {
                _isLoading = false;
            }
        }

        private async Task LoadMyRatingAsync(int tmdbId)
        {
            RateMovieButton.IsEnabled = false;
            RateMovieButton.Text = "Rate movie";
            RemoveRatingButton.IsVisible = false;

            try
            {
                if (string.IsNullOrWhiteSpace(await _apiService.GetTokenAsync()))
                    return;

                var ratings = await _apiService.GetMyRatingsAsync();
                var rating = ratings.FirstOrDefault(item => item.TmdbId == tmdbId);

                if (rating is not null)
                {
                    RateMovieButton.Text = $"Your rating: {rating.Score}/5";
                    RemoveRatingButton.IsVisible = true;
                }
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await DisplayAlertAsync("Sign in required",
                    "Sign in again to see your rating.", "OK");
            }
            catch (HttpRequestException)
            {
                await DisplayAlertAsync("Couldn't load your rating",
                    "Reopen this movie to try again.", "OK");
            }
            catch (TaskCanceledException)
            {
                await DisplayAlertAsync("Request timed out",
                    "Reopen this movie to try again.", "OK");
            }
            finally
            {
                RateMovieButton.IsEnabled = true;
            }
        }

        private async void OnAddToWatchlistClicked(object sender, EventArgs e)
        {
            if (BindingContext is not MovieDetailDto movie)
                return;

            AddToWatchlistButton.IsEnabled = false;

            try
            {
                var lists = await _apiService.GetMyWatchlistsAsync();

                const string createOption = "Create new list";
                WatchlistDto list;

                var options = lists
                    .Select((item, index) => $"{index + 1}. {item.Name}")
                    .ToList();

                options.Add(createOption);

                var selected = await DisplayActionSheetAsync(
                    "Add to watchlist", "Cancel", null, options.ToArray());

                if (selected == createOption)
                {
                    var name = await DisplayPromptAsync(
                        "New watchlist",
                        "What would you like to call it?",
                        accept: "Create",
                        cancel: "Cancel",
                        placeholder: "Weekend movies");

                    if (string.IsNullOrWhiteSpace(name))
                        return;

                    var created = await _apiService.CreateWatchlistAsync(
                        new CreateWatchlistDto { Name = name.Trim() });

                    if (created is null)
                    {
                        await DisplayAlertAsync("Couldn't load watchlist",
                            "Reopen your lists to check whether it was created.", "OK");
                        return;
                    }

                    list = created;
                }
                else
                {
                    if (selected is null)
                        return;

                    var index = options.IndexOf(selected);
                    if (index < 0 || index >= lists.Count)
                        return;

                    list = lists[index];
                }
                await _apiService.AddMovieToWatchlistAsync(list.WatchlistId, movie.TmdbId);

                await DisplayAlertAsync("Added to watchlist",$"{movie.Title} is now in {list.Name}.", "OK");
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await DisplayAlertAsync("Giriş gerekli","İzleme listelerini kullanmak için giriş yapmalısın.", "Tamam");
            }
            catch (HttpRequestException ex)
            {
                var durum = ex.StatusCode.HasValue
                    ? $"HTTP {(int)ex.StatusCode.Value}"
                    : "HTTP yanıtı alınamadı";

                await DisplayAlertAsync("İşlem tamamlanamadı",$"{durum}\n{ex.Message}", "Tamam");
            }
            catch (TaskCanceledException)
            {
                await DisplayAlertAsync("İstek zaman aşımına uğradı","Bağlantını kontrol edip tekrar dene.", "Tamam");
            }
            finally
            {
                AddToWatchlistButton.IsEnabled = true;
            }
        }


        private async void OnRateMovieClicked(object sender, EventArgs e)
        {
            if (sender is not Button button || BindingContext is not MovieDetailDto movie)
                return;

            button.IsEnabled = false;

            try
            {
                var selected = await DisplayActionSheetAsync(
                    $"{movie.Title} için puanın", "Vazgeç", null,
                    "1", "2", "3", "4", "5");

                if (!int.TryParse(selected, out var score))
                    return;

                var rating = new RatingDto
                {
                    TmdbId = movie.TmdbId,
                    Score = score
                };

                await _apiService.SaveRatingAsync(rating);
                button.Text = $"Puanım: {score}/5";
                RemoveRatingButton.IsVisible = true;

            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await DisplayAlertAsync("Giriş gerekli","Puan vermek için giriş yapmalısın.", "Tamam");
            }
            catch (HttpRequestException)
            {
                await DisplayAlertAsync("Puan kaydedilemedi", "API isteği tamamlanamadı.", "Tamam");
            }
            catch (TaskCanceledException)
            {
                await DisplayAlertAsync("İstek zaman aşımına uğradı","Puanın kaydedildiği doğrulanamadı.", "Tamam");
            }
            finally
            {
                button.IsEnabled = true;
            }
        }


        private async void OnRemoveRatingClicked(object sender, EventArgs e)
        {
            if (BindingContext is not MovieDetailDto movie || !RateMovieButton.IsEnabled)
                return;

            RateMovieButton.IsEnabled = false;
            RemoveRatingButton.IsEnabled = false;

            try
            {
                var confirmed = await DisplayAlertAsync(
                    "Remove rating",
                    $"Remove your rating for {movie.Title}?",
                    "Remove", "Cancel");

                if (!confirmed)
                    return;

                await _apiService.DeleteRatingAsync(movie.TmdbId);

                RateMovieButton.Text = "Rate movie";
                RemoveRatingButton.IsVisible = false;
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                // The rating was already removed.
                RateMovieButton.Text = "Rate movie";
                RemoveRatingButton.IsVisible = false;
            }
            catch (HttpRequestException)
            {
                await DisplayAlertAsync("Couldn't remove rating", "Please try again.", "OK");
            }
            catch (TaskCanceledException)
            {
                await DisplayAlertAsync("Request timed out",
                    "We couldn't confirm whether your rating was removed.", "OK");
            }
            finally
            {
                RateMovieButton.IsEnabled = true;
                RemoveRatingButton.IsEnabled = true;
            }
        }

        private async void OnSuggestMovieClicked(object? sender, EventArgs e)
        {
            if (BindingContext is not MovieDetailDto movie || movie.TmdbId <= 0)
                return;

            await Navigation.PushModalAsync(new SendSuggestionModalPage(movie.TmdbId, movie.Title));
        }
    }
}