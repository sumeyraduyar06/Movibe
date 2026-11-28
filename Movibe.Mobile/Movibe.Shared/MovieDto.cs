namespace Movibe.Shared

{
    public class MovieDto
    {
        public int TmdbId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public int? ReleaseYear { get; set; }
        public int[] GenreIds { get; set; } = [];

    }
}
