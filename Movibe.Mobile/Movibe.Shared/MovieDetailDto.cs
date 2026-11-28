namespace Movibe.Shared
{
    public class MovieDetailDto : MovieDto //inheritance
    {
        public string? Overview { get; set; } //filmin konusu
        public int? RuntimeMinutes { get; set; } //filmin dakikası
        public List<CastMemberDto> Cast { get; set; } = []; //oyuncu listesi
    }
}
