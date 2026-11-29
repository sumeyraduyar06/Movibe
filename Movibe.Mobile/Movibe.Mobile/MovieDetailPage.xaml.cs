using Movibe.Shared;

namespace Movibe.Mobile
{
    public partial class MovieDetailPage : ContentPage
    {
        public MovieDetailPage()
        {
            InitializeComponent();

            BindingContext = new MovieDetailDto
            {
                TmdbId = 603,
                Title = "Matrix",
                RuntimeMinutes = 136,
                Overview = "Neo, yaşadığı dünyanın gerçekliğini sorgulamaya başlar.",
                PosterUrl = "https://image.tmdb.org/t/p/w500/dXNAPwY7VrqMAo51EKhhCJfaGb5.jpg",
                Cast =
                [
                    new CastMemberDto
                    {
                        PersonId = 6384,
                        Name = "Keanu Reeves",
                        CharacterName = "Neo",
                        ProfileImageUrl = "https://image.tmdb.org/t/p/w185/8RZLOyYGsoRe9p44q3xin9QkMHv.jpg"
                    }
                ]
            };
        }
    }
}