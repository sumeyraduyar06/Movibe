using System.ComponentModel.DataAnnotations;

namespace Movibe.Shared
{
    public class RatingDto
    {
        [Range(1, int.MaxValue)]
        public int TmdbId { get; set; }

        [Range(1,5)]
        public int Score { get; set; }
    }
}
