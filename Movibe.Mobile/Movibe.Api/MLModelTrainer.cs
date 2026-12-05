using Microsoft.ML;
using Microsoft.ML.Trainers;
using Microsoft.EntityFrameworkCore;

namespace Movibe.Api
{
    internal class MlModelTrainer
    {

        //ML net işlemleri için nesne oluşturur
        private readonly MLContext _mlContext = new MLContext(seed: 42);

        //rating nesnelerini movie rating nesnesine dönüştürür
        public ITransformer TrainModel(IEnumerable<Rating> ratings)
        {   
            //liste oluşturduk
            var trainingRows = ratings.Select(rating => new MovieRatingData
            {
                UserId = rating.UserId.ToString(),
                TmdbId = rating.TmdbId,
                Label = rating.Score
            }).ToList();

            //eğitim verisini ML.net e aktarır
            var trainingData = _mlContext.Data.LoadFromEnumerable(trainingRows);

            var pipeline = _mlContext.Transforms.Conversion
                .MapValueToKey("UserKey", nameof(MovieRatingData.UserId))
                .Append(_mlContext.Transforms.Conversion
                .MapValueToKey("MovieKey", nameof(MovieRatingData.TmdbId)))
                .Append(_mlContext.Recommendation().Trainers    //öğrenme algoritmasını tanımladık***
                .MatrixFactorization(new MatrixFactorizationTrainer.Options
                {
                    MatrixColumnIndexColumnName = "UserKey",
                    MatrixRowIndexColumnName = "MovieKey",
                    LabelColumnName = "Label",
                    NumberOfIterations = 30,
                    ApproximationRank = 8
                }));

            return pipeline.Fit(trainingData);
        }

        //tahmin edilen puanla gerçek değeri karşılaştırır, tahmin başarısı
        public double EvaluateModel(
        ITransformer model,
        IEnumerable<Rating> testRatings) //üzerinde dolaşacağımız test puanları koleksiyonu
        {
            //test verilerini tahmin verilerine dönüştürürüz
            var testRows = testRatings.Select(rating => new MovieRatingData
            {
                UserId = rating.UserId.ToString(),
                TmdbId = rating.TmdbId,
                Label = rating.Score
            }).ToList();

            //test verisini ML.net e aktardık
            var testData = _mlContext.Data.LoadFromEnumerable(testRows);
            //modelden tahmin alma
            var predictions = model.Transform(testData);

            //modelin sayısal değerlerle hata payının hesaplanması(kütüphanelerde bulunan metotlarla)
            var metrics = _mlContext.Regression.Evaluate(
                predictions,
                labelColumnName: "Label",
                scoreColumnName: "Score");

            //sonucu döndürür
            return metrics.RootMeanSquaredError;
        }

        //eğitilmiş modelimizi kaydediyoruz
        public void SaveModel(ITransformer model, string modelPath)
        {
            var schema = _mlContext.Data
                .LoadFromEnumerable(Array.Empty<MovieRatingData>())
                .Schema;

            _mlContext.Model.Save(model, schema, modelPath);
        }

        public async Task<List<Rating>> LoadTrainingDataAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken = default)
        {
            return await dbContext.Ratings
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }
    }
}