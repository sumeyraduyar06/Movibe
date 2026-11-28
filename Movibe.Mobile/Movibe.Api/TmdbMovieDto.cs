using System.Text.Json.Serialization;

namespace Movibe.Api
{
    internal class TmdbMovieDto
    {
        [JsonPropertyName("id")]
        public int TmdbId { get; set; }

        [JsonPropertyName ("title")] 
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("poster_path")]
        public string? PosterPath { get; set; }

        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; }

        [JsonPropertyName("genre_ids")]
        public int[] GenreIds { get; set; } = [];
    }
}
