namespace Movibe.Mobile
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("movie-detail", typeof(MovieDetailPage));
            Routing.RegisterRoute("watchlists", typeof(WatchlistsPage));
        }
    }
}
