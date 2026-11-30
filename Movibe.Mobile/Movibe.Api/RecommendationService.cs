using Movibe.Shared;
using System.Collections.Generic;
using System.Linq;

namespace Movibe.Api
{
    internal static class RecommendationService
    {
        public static List<MovieDto> GetRecommendationsByGenre(
            IEnumerable<MovieDto> movies,
            IEnumerable<int> preferredGenreIds)
        {
            var preferredGenres = preferredGenreIds.ToHashSet();

            return movies
                .Where(movie => movie.GenreIds.Any(genreId => preferredGenres.Contains(genreId)))
                .ToList();
        }
    }
}