namespace Movibe.Shared
{
    public class RecommendationDto
    {
        public MovieDto Movie { get; set; } = new();
        public float? PredictedScore { get; set; }
    }
}