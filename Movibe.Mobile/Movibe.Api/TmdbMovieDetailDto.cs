using System.Text.Json.Serialization;

namespace Movibe.Api
{
    internal class TmdbMovieDetailDto : TmdbMovieDto
    {
        [JsonPropertyName("overview")]
        public string? Overview {  get; set; }

        [JsonPropertyName("runtime")]
        public int? RunTimeMinutes { get; set; }

        [JsonPropertyName("genres")]
        public List<TmdbGenreDto> Genres { get; set; } = [];
    }

    internal class TmdbGenreDto
    {
        [JsonPropertyName("id")]
        public int GenreId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    internal class TmdbGenreListDto
    {
        [JsonPropertyName("genres")]
        public List<TmdbGenreDto> Genres { get; set; } = [];
    }

}
