namespace Movibe.Mobile
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute("RegisterPage", typeof(RegisterPage));
            Routing.RegisterRoute("GenrePreferencesPage", typeof(GenrePreferencesPage));
        }
    }
}
