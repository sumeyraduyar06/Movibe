using System.Text.Json.Serialization;

namespace Movibe.Api
{
    internal class TmdbCreditDto //film oyuncu  listesi //internal olma sebebi apıin kendi içinde kullandığı bir ayrıntı
    {
        [JsonPropertyName("cast")]
        public List<TmdbCastMemberDto> Cast { get; set; } = [];
    }

    internal class TmdbCastMemberDto //tek oyuncu
    {
        [JsonPropertyName("id")]
        public int PersonId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("character")]
        public string characterName { get; set; } = string.Empty;

        [JsonPropertyName("profile_path")]
        public string? ProfilePath { get; set; }
    }
}
