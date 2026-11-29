using System.Collections.Generic;
using System.Linq;

namespace Movibe.Api
{
    internal static class RecommendationService
    {
        public static List<TmdbMovieDto> GetRecommendationsByGenre(
            IEnumerable<TmdbMovieDto> movies,
            IEnumerable<int> preferredGenreIds)
        {
            var preferredGenres = preferredGenreIds.ToHashSet();

            return movies
                .Where(movie => movie.GenreIds.Any(genreId => preferredGenres.Contains(genreId)))
                .ToList();
        }
    }
}