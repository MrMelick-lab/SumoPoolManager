using System.Text.Json.Serialization;

namespace SumoPoolManager.Models
{
    public sealed class TorikumiResponse
    {
        [JsonPropertyName("torikumi")]
        public List<TorikumiMatch>? Torikumi { get; set; }
    }
}
