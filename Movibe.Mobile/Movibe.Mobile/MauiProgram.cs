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

            builder.Services.AddSingleton<ApiService>();
            builder.Services.AddTransient<RegisterViewModel>();
            builder.Services.AddTransient<RegisterPage>();
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<GenrePreferencesViewModel>();
            builder.Services.AddTransient<GenrePreferencesPage>();
            builder.Services.AddTransient<ProfileViewModel>();
            builder.Services.AddTransient<ProfilePage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<SocialApiService>();
            builder.Services.AddTransient<FriendsPage>();
            builder.Services.AddTransient<FriendRequestsPage>();
            builder.Services.AddTransient<SuggestionsPage>();
            builder.Services.AddTransient<BlockedUsersPage>();

            builder.Services.AddTransient<MovieDetailPage>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<RecommendationsPage>();
            builder.Services.AddTransient<MovieSearchPage>();
            builder.Services.AddTransient<WatchlistsPage>();
            return builder.Build();
        }
    }
}
