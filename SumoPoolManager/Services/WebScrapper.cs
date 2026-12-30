using Microsoft.Extensions.Logging;
using SumoPoolManager.Models;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SumoPoolManager.Services
{
    /// <summary>
    /// Retrieves tournament results from the Sumo API.
    /// </summary>
    public class WebScrapper : IWebScrapper
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<WebScrapper> _logger;

        public WebScrapper(IHttpClientFactory httpClientFactory, ILogger<WebScrapper> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>
        /// Gets completed Makuuchi bout winners up to and including the specified day.
        /// </summary>
        /// <param name="bashoId">The tournament identifier in YYYYMM format.</param>
        /// <param name="day">The last tournament day to retrieve, from 1 to 15.</param>
        /// <returns>The winners for each requested day.</returns>
        public async Task<List<WinnerOnDay>> GetBashoResults(string bashoId, short day)
        {
            if (string.IsNullOrWhiteSpace(bashoId) || day < 1 || day > 15)
                return new List<WinnerOnDay>();

            var results = new List<WinnerOnDay>();
            var client = _httpClientFactory.CreateClient("SumoBasho");
            var encodedBashoId = Uri.EscapeDataString(bashoId);

            for (short currentDay = 1; currentDay <= day; currentDay++)
            {
                var url = $"https://www.sumo-api.com/api/basho/{encodedBashoId}/torikumi/Makuuchi/{currentDay}";
                var response = await client.GetFromJsonAsync<TorikumiResponse>(url);
                if (response?.Torikumi is null)
                {
                    _logger.LogWarning("The Sumo API returned no torikumi data for basho {BashoId}, day {Day}", bashoId, currentDay);
                    continue;
                }

                foreach (var match in response.Torikumi)
                {
                    if (!string.IsNullOrWhiteSpace(match.WinnerEn))
                        results.Add(new WinnerOnDay { Day = currentDay, Name = match.WinnerEn });
                }

                var winnersOfTheDay = string.Join(", ", results.Where(w => w.Day == currentDay).Select(w => w.Name));
                _logger.LogInformation("Winners of day {Day}: {Winners}", currentDay, winnersOfTheDay);
            }

            return results;
        }

        private sealed class TorikumiResponse
        {
            [JsonPropertyName("torikumi")]
            public List<TorikumiMatch>? Torikumi { get; set; }
        }

        private sealed class TorikumiMatch
        {
            [JsonPropertyName("winnerEn")]
            public string? WinnerEn { get; set; }
        }
    }
}
