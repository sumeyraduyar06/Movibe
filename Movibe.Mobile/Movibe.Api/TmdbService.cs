using Movibe.Shared;
using System.Net.Http.Json;
using System.Reflection.Metadata.Ecma335;
using System.Text.Json.Serialization;

namespace Movibe.Api
{
    public class TmdbService //tmdb ile konuşacak sınıf
    {
        private readonly HttpClient _httpClient;

        public TmdbService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<MovieDto>> SearchMoviesAsync(string query, CancellationToken cancellationToken = default) //film listesi
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return [];
            }

            string searchText= Uri.EscapeDataString(query.Trim()); //boşlukları at
            string url = $"search/movie?query={searchText}&language=tr-TR"; //metni internet aderesinde kullanılacak biçime çevirir

            var response = await
                _httpClient.GetFromJsonAsync<TmdbSearchResponse>( url, cancellationToken);

            return ToMovieList(response);
        }

        public async Task<List<CastMemberDto>> GetMovieCreditAsync( int tmdbId, CancellationToken cancellationToken = default) //oyuncu listesi
        {
            string url= $"movie/{tmdbId}/credits?language=tr-TR";

            var response = await _httpClient.GetFromJsonAsync < TmdbCreditDto>(url, cancellationToken);

            var cast= new List<CastMemberDto>();

            foreach(var person in response?.Cast ?? [])
            {
                cast.Add(new CastMemberDto
                {
                    PersonId = person.PersonId,
                    Name = person.Name,
                    CharacterName = person.characterName,
                    ProfileImageUrl = string.IsNullOrWhiteSpace(person.ProfilePath) ? null : $"https://image.tmdb.org/t/p/w185{person.ProfilePath}"
                });

            }
            return cast;
        }

        public async Task<MovieDetailDto?> GetMovieDetailAsync(int tmdbId, CancellationToken cancellationToken = default)
        {
            string url= $"movie/{tmdbId}?language=tr-TR";

            using var response=await _httpClient.GetAsync(url, cancellationToken);

            if(response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var film = await response.Content.ReadFromJsonAsync<TmdbMovieDetailDto>(cancellationToken: cancellationToken);

            if(film is null)
            {
                return null;
            }

            return new MovieDetailDto
            {
                TmdbId = tmdbId,
                Title = film.Title,
                Overview = film.Overview,
                RuntimeMinutes = film.RunTimeMinutes,
                GenreIds = film.Genres.Select(genre => genre.GenreId).ToArray(),
                PosterUrl = string.IsNullOrWhiteSpace(film.PosterPath) ? null : $"https://image.tmdb.org/t/p/w500{film.PosterPath}",
                ReleaseYear = DateOnly.TryParse(film.ReleaseDate, out var date) ? date.Year : null,
                Cast = await GetMovieCreditAsync(tmdbId, cancellationToken)
            };
        }


        public async Task<List<GenreDto>> GetGenresAsync(CancellationToken cancellationToken = default)//gösterilecek film türlerinin listesini getirir
        {
            var response = await _httpClient.GetFromJsonAsync<TmdbGenreListDto>("genre/movie/list?language=tr-TR", cancellationToken);

            var genres = new List<GenreDto>();

            foreach(var genre in response?.Genres ?? [])
            {
                genres.Add(new GenreDto
                {
                    GenreId = genre.GenreId,
                    Name =genre.Name
                });
            }
            return genres;
        }

        public async Task<List<MovieDto>> GetPopularMoviesAsync(
    CancellationToken cancellationToken = default)
        {
            var response = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(
                "movie/popular?language=tr-TR", cancellationToken);

            return ToMovieList(response);
        }


        public async Task<List<MovieDto>> GetMoviesByGenreAsync(int genreId,CancellationToken cancellationToken = default)
        {
            string url = $"discover/movie?with_genres={genreId}&language=tr-TR&sort_by=popularity.desc";

            var response = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(url, cancellationToken);

            return ToMovieList(response);
        }


        private static List<MovieDto> ToMovieList(TmdbSearchResponse? response)
        {
            var movies = new List<MovieDto>();

            foreach (var film in response?.Results ?? [])
            {
                movies.Add(new MovieDto
                {
                    TmdbId = film.TmdbId,
                    Title = film.Title,
                    GenreIds = film.GenreIds,
                    PosterUrl = string.IsNullOrWhiteSpace(film.PosterPath)
                        ? null
                        : $"https://image.tmdb.org/t/p/w500{film.PosterPath}",
                    ReleaseYear = DateOnly.TryParse(film.ReleaseDate, out var date)
                        ? date.Year
                        : null
                });
            }

            return movies;
        }


        private sealed class TmdbSearchResponse
        {
            [JsonPropertyName("results")]
            public List<TmdbMovieDto> Results { get; set; } = []; 
        }
    }
}