using Microsoft.Extensions.Logging;
using SumoPoolManager.Models;

namespace SumoPoolManager.Services
{
    /// <summary>
    /// Service class used to calcute the score using a list of particiants and the results obtained from the injected WebScrapper
    /// </summary>
    public class ScoreCalculator(IWebScrapper webScrapper, ILogger<ScoreCalculator> logger) : IScoreCalculator
    {
        private readonly IWebScrapper _webScrapper = webScrapper;
        private readonly ILogger<ScoreCalculator> _logger = logger;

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
            if (participantsWithoutScore is null || participantsWithoutScore.Count == 0 || string.IsNullOrWhiteSpace(bashoId) || day < 1 || day > 15)
                return scoreParticipant;

            var results = await _webScrapper.GetBashoResults(bashoId, day);

            if (!results.SelectMany(result => result.Winners).Any())
                return scoreParticipant;

            scoreParticipant = participantsWithoutScore;
            foreach (var participant in scoreParticipant)
            {
                participant.Score = 0;
                participant.SubstitutionDetails.Clear();
                foreach (var rikishi in participant.Rikishis)
                    rikishi.Score = 0;
            }

            for (short currentDay = 1; currentDay <= day; currentDay++)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("Day: {Day}", currentDay);
                var dayResults = results.FirstOrDefault(result => result.Day == currentDay);
                foreach (var participant in scoreParticipant)
                {
                    if (dayResults is not null)
                        GetScoreForTheDayForParticipant(dayResults, currentDay, participant);
                }
                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("End of day: {Day}", currentDay);
            }

            foreach (var participant in scoreParticipant)
            {
                ApplyReplacements(participant, results.FirstOrDefault(result => result.Day == day), day);
                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("Participant {ParticipantName}'s score is {Score} through day {Day}", participant.Name, participant.Score, day);
            }

            return scoreParticipant;
        }

        private static void GetScoreForTheDayForParticipant(BashoDayResults results, short day, Participant participant)
        {
            foreach (var rikishi in participant.Rikishis)
            {
                if (rikishi.DayOfEntry > day)
                    continue;

                if (results.Winners.Any(winner => string.Equals(winner.Trim(), rikishi.Name.Trim(), StringComparison.InvariantCultureIgnoreCase)))
                    rikishi.Score++;
            }
        }

        private void ApplyReplacements(Participant participant, BashoDayResults? selectedDayResults, short day)
        {
            var starters = participant.Rikishis.Where(rikishi => !rikishi.IsReplacement).ToList();
            var replacements = participant.Rikishis.Where(rikishi => rikishi.IsReplacement).Take(2).ToList();
            var starterNames = starters.Select(rikishi => rikishi.Name.Trim()).ToHashSet(StringComparer.InvariantCultureIgnoreCase);
            var usedReplacements = new HashSet<Rikishi>();

            if (selectedDayResults?.HasSchedule == true)
            {
                foreach (var starter in starters)
                {
                    if (starter.DayOfEntry > day || IsPresent(selectedDayResults, starter.Name))
                        continue;

                    var replacement = replacements.FirstOrDefault(candidate =>
                        !usedReplacements.Contains(candidate)
                        && candidate.DayOfEntry <= day
                        && !starterNames.Contains(candidate.Name.Trim()));
                    if (replacement is null)
                    {
                        participant.SubstitutionDetails.Add($"Aucun remplaçant disponible pour {starter.Name}");
                        if (_logger.IsEnabled(LogLevel.Information))
                            _logger.LogInformation("No replacement available for absent rikishi {InjuredRikishi} in participant {ParticipantName}'s pool", starter.Name, participant.Name);
                        continue;
                    }

                    starter.Score = 0;
                    usedReplacements.Add(replacement);
                    var substitution = $"Je remplace {starter.Name} par {replacement.Name}";
                    participant.SubstitutionDetails.Add(substitution);
                    if (_logger.IsEnabled(LogLevel.Information))
                        _logger.LogInformation("Je remplace {InjuredRikishi} par {ReplacementRikishi} pour le participant {ParticipantName}", starter.Name, replacement.Name, participant.Name);
                }
            }

            foreach (var replacement in replacements)
            {
                if (!usedReplacements.Contains(replacement))
                    replacement.Score = 0;
            }

            participant.Score = checked((short)(starters.Sum(rikishi => rikishi.Score)
                + usedReplacements.Sum(rikishi => rikishi.Score)));
        }

        private static bool IsPresent(BashoDayResults results, string rikishiName)
        {
            return results.RikishisPresent.Any(name => string.Equals(name.Trim(), rikishiName.Trim(), StringComparison.InvariantCultureIgnoreCase));
        }
    }
}
