namespace Movibe.Mobile
{
    public partial class GenrePreferencesPage : ContentPage
    {
        private readonly GenrePreferencesViewModel _viewModel;

        public GenrePreferencesPage(GenrePreferencesViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadGenresAsync();
        }
    }
}
