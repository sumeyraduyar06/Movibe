using Movibe.Shared;
using System.Collections.Generic;
using System.Linq;
using Microsoft.ML;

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

        public static List<RecommendationDto> RankRecommendations(
    IEnumerable<MovieDto> movies,
    IReadOnlyList<Rating> trainingRatings,
    Guid userId,
    ITransformer model)
        {
            var recommendations = new List<RecommendationDto>();

            var ratedMovieIds = trainingRatings
                .Where(r => r.UserId == userId)
                .Select(r => r.TmdbId)
                .ToHashSet();

            var knownMovieIds = trainingRatings
                .Select(r => r.TmdbId)
                .ToHashSet();

            if (ratedMovieIds.Count == 0)
            {
                return recommendations;
            }

            var predictionService = new MlPredictionService();

            foreach (var movie in movies.DistinctBy(m => m.TmdbId))
            {
                if (ratedMovieIds.Contains(movie.TmdbId) ||
                    !knownMovieIds.Contains(movie.TmdbId))
                {
                    continue;
                }

                float score = predictionService.PredictRating(
                    model, userId, movie.TmdbId);

                if (float.IsFinite(score))
                {
                    recommendations.Add(new RecommendationDto
                    {
                        Movie = movie,
                        PredictedScore = Math.Clamp(score, 1f, 5f)
                    });
                }
            }

            return recommendations
                .OrderByDescending(r => r.PredictedScore)
                .ToList();
        }

        public static List<RecommendationDto> GetPersonalizedRecommendations(
    IEnumerable<MovieDto> movies,
    IReadOnlyList<Rating> ratings,
    Guid userId,
    IEnumerable<int> preferredGenreIds,
    ITransformer? model,
    IEnumerable<int> watchedMovieIds,
    int limit = 20)
        {
            var excludedIds = ratings
                .Where(r => r.UserId == userId)
                .Select(r => r.TmdbId)
                .Concat(watchedMovieIds)
                .ToHashSet();

            var candidates = movies
                .Where(m => !excludedIds.Contains(m.TmdbId))
                .DistinctBy(m => m.TmdbId)
                .ToList();

            var recommendations = model is null
                ? new List<RecommendationDto>()
                : RankRecommendations(candidates, ratings, userId, model);

            var recommendedIds = recommendations
                .Select(r => r.Movie.TmdbId)
                .ToHashSet();

            var fallbackMovies = GetRecommendationsByGenre(
                candidates, preferredGenreIds);

            if (fallbackMovies.Count == 0)
            {
                fallbackMovies = candidates;
            }

            recommendations.AddRange(fallbackMovies
                .Where(m => !recommendedIds.Contains(m.TmdbId))
                .Select(m => new RecommendationDto
                {
                    Movie = m,
                    PredictedScore = null
                }));

            return recommendations.Take(limit).ToList();
        }
    }
}