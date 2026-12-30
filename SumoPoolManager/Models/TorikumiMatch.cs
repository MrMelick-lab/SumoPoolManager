using System.Text.Json.Serialization;

namespace SumoPoolManager.Models
{
    public sealed class TorikumiMatch
    {
        [JsonPropertyName("eastShikona")]
        public string? EastShikona { get; set; }

        [JsonPropertyName("westShikona")]
        public string? WestShikona { get; set; }

        [JsonPropertyName("winnerEn")]
        public string? WinnerEn { get; set; }
    }
}
