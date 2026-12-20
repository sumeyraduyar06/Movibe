using Microsoft.ML;

namespace Movibe.Api
{
    internal class MlPredictionService
    {
        private readonly MLContext _mlContext = new MLContext();

        public float PredictRating(
            ITransformer model, //önceden eğittiğimiz model
            Guid userId,    
            int tmdbId)
        {

            using var predictionEngine = _mlContext.Model
                .CreatePredictionEngine<MovieRatingData, MovieRatingPrediction>(model);

            var input = new MovieRatingData
            {
                UserId = userId.ToString(),
                TmdbId = tmdbId
            };

            var prediction = predictionEngine.Predict(input);

            return prediction.Score;
        }
        public ITransformer LoadModel(string modelPath)
        {
            return _mlContext.Model.Load(modelPath, out _);
        }
    }
}