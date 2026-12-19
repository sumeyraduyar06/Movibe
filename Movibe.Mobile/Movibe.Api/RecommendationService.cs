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
    int limit = 20,
    IReadOnlyDictionary<int, int>? likedGenreWeights = null)
        {
            var excludedIds = ratings
                .Where(rating => rating.UserId == userId)
                .Select(rating => rating.TmdbId)
                .Concat(watchedMovieIds)
                .ToHashSet();

            var candidates = movies
                .Where(movie => !excludedIds.Contains(movie.TmdbId))
                .DistinctBy(movie => movie.TmdbId)
                .ToList();

            var recommendations = model is null
                ? new List<RecommendationDto>()
                : RankRecommendations(candidates, ratings, userId, model);

            var recommendedIds = recommendations
                .Select(recommendation => recommendation.Movie.TmdbId)
                .ToHashSet();

            var preferredGenres = preferredGenreIds.ToHashSet();
            var fallbackMovies = GetRecommendationsByGenre(candidates, preferredGenres);

            if (fallbackMovies.Count == 0)
            {
                fallbackMovies = candidates;
            }

            if (likedGenreWeights is { Count: > 0 } weights)
            {
                var rankedCandidates = candidates
                    .Where(movie => !recommendedIds.Contains(movie.TmdbId))
                    .OrderByDescending(movie => movie.GenreIds
                        .Distinct()
                        .Sum(genreId => weights.GetValueOrDefault(genreId)))
                    .ThenByDescending(movie => movie.GenreIds.Any(preferredGenres.Contains))
                    .ToList();

                var diversePicks = new List<MovieDto>();
                var pickedIds = new HashSet<int>();
                var coveredGenres = new HashSet<int>();

                foreach (int genreId in weights
                    .OrderByDescending(pair => pair.Value)
                    .ThenBy(pair => pair.Key)
                    .Select(pair => pair.Key))
                {
                    if (coveredGenres.Contains(genreId))
                        continue;

                    var pick = rankedCandidates.FirstOrDefault(movie =>
                        !pickedIds.Contains(movie.TmdbId) &&
                        movie.GenreIds.Contains(genreId));

                    if (pick is null)
                        continue;

                    diversePicks.Add(pick);
                    pickedIds.Add(pick.TmdbId);
                    coveredGenres.UnionWith(pick.GenreIds);
                }

                fallbackMovies = diversePicks
                    .Concat(rankedCandidates.Where(movie => !pickedIds.Contains(movie.TmdbId)))
                    .ToList();
            }

            recommendations.AddRange(fallbackMovies
                .Where(movie => !recommendedIds.Contains(movie.TmdbId))
                .Select(movie => new RecommendationDto
                {
                    Movie = movie,
                    PredictedScore = null
                }));

            return recommendations.Take(limit).ToList();
        }
    }
    }