using Microsoft.Extensions.Logging;

namespace Movibe.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<ApiService>(_ =>
            {
                var httpClient = new HttpClient
                {
                    BaseAddress = new Uri("http://10.0.2.2:5103/")
                };

                return new ApiService(httpClient);
            });

            builder.Services.AddTransient<MovieDetailPage>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<RecommendationsPage>();
            builder.Services.AddTransient<MovieSearchPage>();
            builder.Services.AddTransient<WatchlistsPage>();
            return builder.Build();
        }
    }
}
