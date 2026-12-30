using Microsoft.Extensions.Logging;
using SumoPoolManager.Models;

namespace SumoPoolManager.Services
{
    /// <summary>
    /// Service class used to calcute the score using a list of particiants and the results obtained from the injected WebScrapper
    /// </summary>
    public class ScoreCalculator : IScoreCalculator
    {
        private readonly IWebScrapper _webScrapper;
        private readonly ILogger<ScoreCalculator> _logger;

        public ScoreCalculator(IWebScrapper webScrapper, ILogger<ScoreCalculator> logger)
        {
            _webScrapper = webScrapper;
            _logger = logger;
        }

        /// <summary>
        /// Calculates participant scores using results through the specified tournament day.
        /// </summary>
        /// <param name="participantsWithoutScore">The pool participants to score.</param>
        /// <param name="bashoId">The tournament identifier in YYYYMM format.</param>
        /// <param name="day">The last tournament day to calculate, from 1 to 15.</param>
        /// <returns>The participants with their scores updated through the selected day.</returns>
        public async Task<List<Participant>> CalculateScoreForPoolUntilSelectedDay(List<Participant> participantsWithoutScore, string bashoId, short day)
        {
            var scoreParticipant = new List<Participant>();
            if (participantsWithoutScore?.Any() != true || string.IsNullOrWhiteSpace(bashoId) || day < 1 || day > 15)
                return scoreParticipant;

            var results = await _webScrapper.GetBashoResults(bashoId, day);

            if (!results.Any())
                return scoreParticipant;

            scoreParticipant = participantsWithoutScore;

            for (short currentDay = 1; currentDay <= day; currentDay++)
            {
                _logger.LogInformation("Day: {Day}", currentDay);
                foreach (var participant in scoreParticipant)
                {
                    participant.Score += GetScoreForTheDayForParticipant(results, currentDay, participant);
                    _logger.LogInformation("Participant {ParticipantName}'s score is {Score} so far on day {Day}", participant.Name, participant.Score, currentDay);
                }
                _logger.LogInformation("End of day: {Day}", currentDay);
            }

            return scoreParticipant;
        }

        private static short GetScoreForTheDayForParticipant(List<WinnerOnDay> results, short i, Participant participant)
        {
            short scoreForTheDay = 0;
            foreach (var rikishi in participant.Rikishis)
            {
                if (rikishi.DayOfEntry > i)
                    continue;

                if (results.Any(r => string.Equals(r.Name.Trim(), rikishi.Name.Trim(), StringComparison.InvariantCultureIgnoreCase) && r.Day == i))
                {
                    scoreForTheDay++;
                    rikishi.Score++;
                }
            }

            return scoreForTheDay;
        }
    }
}
