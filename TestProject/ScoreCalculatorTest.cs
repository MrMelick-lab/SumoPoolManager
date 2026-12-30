using Microsoft.Extensions.Logging;
using SumoPoolManager.Models;
using SumoPoolManager.Services;

namespace TestProject
{
    public class ScoreCalculatorTest
    {
        private readonly ScoreCalculator _scoreCalculator;
        private readonly ISumoResultService _webScrapper;
        private readonly Fixture _fixture;
        private readonly List<Participant> _participants = [];
        private readonly List<BashoDayResults> _results202303day1 = [];
        private readonly List<BashoDayResults> _results202303day15 = [];
        private readonly ILogger<ScoreCalculator> _logger;

        public ScoreCalculatorTest()
        {
            _webScrapper = Substitute.For<ISumoResultService>();
            _logger = Substitute.For<ILogger<ScoreCalculator>>();
            _scoreCalculator = new ScoreCalculator(_webScrapper, _logger);
            _fixture = new Fixture();
            _participants.Add(new Participant
            {
                Name = "MrMelick",
                Rikishis =
                [
                    new() {
                        Name = "Takakeisho"
                    },
                    new() {
                        Name = "Hoshoryu"
                    },
                    new() {
                        Name = "Wakamotoharu"
                    },
                    new() {
                        Name = "Kotonowaka"
                    },
                    new() {
                        Name = "Tamawashi"
                    },
                    new() {
                        Name = "Ryuden"
                    },
                    new() {
                        Name = "Daieisho"
                    },
                    new() {
                        Name = "Myogiryu",
                        DayOfEntry = 7
                    }
                ]
            });
            using var expectedResult202303day1Stream = File.OpenRead(Path.Combine(Environment.CurrentDirectory, "results202303day1.json"));
            _results202303day1 = ConvertLegacyResults(JsonSerializer.Deserialize<List<WinnerOnDay>>(expectedResult202303day1Stream) ?? []);
            using var expectedResult202303day15Stream = File.OpenRead(Path.Combine(Environment.CurrentDirectory, "results202303day15.json"));
            _results202303day15 = ConvertLegacyResults(JsonSerializer.Deserialize<List<WinnerOnDay>>(expectedResult202303day15Stream) ?? []);
        }

        public static TheoryData<bool, string, short> GetInvalidParameters() => new()
        {
            { false, "test", 1 },
            { true, " ", 1 },
            { true, "test", 0 },
            { true, "test", 16 }
        };

        [Theory]
        [MemberData(nameof(GetInvalidParameters))]
        public async Task GivenInvalidParameterReturnNull(bool hasParticipant, string bashoId, short day)
        {
            List<Participant> participantsSansScore = hasParticipant ? [new()] : [];
            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(participantsSansScore, bashoId, day);

            results.Should().BeEmpty();
           await _webScrapper.DidNotReceive().GetBashoResults(Arg.Any<string>(), Arg.Any<short>());
        }

        [Fact]
        public async Task GivenNullWebScrapperResult_ShouldReturnEmptyResults()
        {
            _webScrapper.GetBashoResults("test", 1).Returns([]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay([new()], "test", 1);

            results.Should().BeEmpty();
        }

        [Fact]
        public async Task GivenResultOfDay1_ShouldReturnExpectedResults()
        {
            _webScrapper.GetBashoResults("202303", 1).Returns(_results202303day1);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(_participants, "202303", 1);

            results.Should().HaveCount(1);
            results[0].Name.Should().Be("MrMelick");
            results[0].Score.Should().Be(4);
        }

        [Fact]
        public async Task GivenResultOfDay15_ShouldReturnExpectedResults()
        {
            _webScrapper.GetBashoResults("202303", 15).Returns(_results202303day15);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(_participants, "202303", 15);

            results.Should().HaveCount(1);
            results[0].Name.Should().Be("MrMelick");
            results[0].Score.Should().Be(52);
        }

        [Fact]
        public async Task GivenAbsentStarter_ShouldReplaceItsEntireScoreWithFirstAvailableReplacement()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Injured" },
                    new() { Name = "Healthy" },
                    new() { Name = "FirstReplacement", IsReplacement = true },
                    new() { Name = "SecondReplacement", IsReplacement = true }
                ]
            };
            _webScrapper.GetBashoResults("202301", 2).Returns(
            [
                new() { Day = 1, Winners = ["Injured", "FirstReplacement"] },
                new()
                {
                    Day = 2,
                    HasSchedule = true,
                    Winners = ["FirstReplacement"],
                    RikishisPresent = ["Healthy", "FirstReplacement", "SecondReplacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 2, ["Injured"]);

            results[0].Score.Should().Be(2);
            participant.Rikishis[0].Score.Should().Be(0);
            participant.Rikishis[2].Score.Should().Be(2);
            participant.Rikishis[3].Score.Should().Be(0);
        }

        [Fact]
        public async Task GivenThreeAbsentStarters_ShouldUseEachReplacementOnceAndLeaveThirdUnchanged()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Injured1" },
                    new() { Name = "Injured2" },
                    new() { Name = "Injured3" },
                    new() { Name = "Healthy" },
                    new() { Name = "FirstReplacement", IsReplacement = true },
                    new() { Name = "SecondReplacement", IsReplacement = true }
                ]
            };
            _logger.IsEnabled(LogLevel.Information).Returns(true);
            _webScrapper.GetBashoResults("202301", 2).Returns(
            [
                new() { Day = 1, Winners = ["Injured1", "Injured2", "Injured3", "FirstReplacement", "SecondReplacement"] },
                new()
                {
                    Day = 2,
                    HasSchedule = true,
                    Winners = ["FirstReplacement"],
                    RikishisPresent = ["Healthy", "FirstReplacement", "SecondReplacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 2, ["Injured2", "Injured1", "Injured3"]);

            results[0].Score.Should().Be(4);
            participant.Rikishis[0].Score.Should().Be(0);
            participant.Rikishis[1].Score.Should().Be(0);
            participant.Rikishis[2].Score.Should().Be(1);
            participant.Rikishis[4].Score.Should().Be(2);
            participant.Rikishis[5].Score.Should().Be(1);
            participant.SubstitutionDetails.Should().Contain(detail => detail.Contains("SecondReplacement : son total de 1 point est compté", StringComparison.Ordinal));
            participant.SubstitutionDetails.Should().Equal(
                "Je remplace Injured2 par FirstReplacement : son total de 2 points est compté",
                "Je remplace Injured1 par SecondReplacement : son total de 1 point est compté",
                "Aucun remplaçant disponible pour Injured3");
            _logger.ReceivedCalls().Any(call =>
                call.GetMethodInfo().Name == "Log"
                && call.GetArguments()[2]?.ToString()?.Contains("SecondReplacement", StringComparison.Ordinal) == true
                && call.GetArguments()[2]?.ToString()?.Contains("1 points is counted", StringComparison.Ordinal) == true)
                .Should().BeTrue();
        }

        [Fact]
        public async Task GivenReplacementIsMaegashira12To17Selection_ShouldUseSecondReplacement()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Injured" },
                    new() { Name = "Maegashira12To17" },
                    new() { Name = "Maegashira12To17", IsReplacement = true },
                    new() { Name = "NextReplacement", IsReplacement = true }
                ]
            };
            _webScrapper.GetBashoResults("202301", 1).Returns(
            [
                new()
                {
                    Day = 1,
                    HasSchedule = true,
                    Winners = ["NextReplacement"],
                    RikishisPresent = ["Maegashira12To17", "NextReplacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 1, ["Injured"]);

            results[0].Score.Should().Be(1);
            participant.Rikishis[0].Score.Should().Be(0);
            participant.Rikishis[2].Score.Should().Be(0);
            participant.Rikishis[3].Score.Should().Be(1);
            participant.SubstitutionDetails.Should().Equal(
                "Remplaçant Maegashira12To17 écarté : il figure déjà dans les choix principaux",
                "Je remplace Injured par NextReplacement : son total de 1 point est compté");
        }

        [Fact]
        public async Task GivenReplacementWasChosenTwice_ShouldDiscardBothDuplicateEntries()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Injured" },
                    new() { Name = "RepeatedReplacement", IsReplacement = true },
                    new() { Name = " repeatedreplacement ", IsReplacement = true }
                ]
            };
            _webScrapper.GetBashoResults("202301", 1).Returns(
            [
                new()
                {
                    Day = 1,
                    HasSchedule = true,
                    Winners = ["RepeatedReplacement"],
                    RikishisPresent = ["RepeatedReplacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 1, ["Injured"]);

            results[0].Score.Should().Be(0);
            participant.Rikishis[0].Score.Should().Be(0);
            participant.Rikishis[1].Score.Should().Be(0);
            participant.Rikishis[2].Score.Should().Be(0);
            participant.SubstitutionDetails.Should().Equal(
                "Remplaçant RepeatedReplacement écarté : il a été choisi deux fois",
                "Aucun remplaçant disponible pour Injured");
        }

        [Fact]
        public async Task GivenFirstReplacementIsInjured_ShouldUseSecondReplacement()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Injured" },
                    new() { Name = "Healthy" },
                    new() { Name = "FirstReplacement", IsReplacement = true },
                    new() { Name = "SecondReplacement", IsReplacement = true }
                ]
            };
            _webScrapper.GetBashoResults("202301", 2).Returns(
            [
                new() { Day = 1, Winners = ["Injured", "SecondReplacement"] },
                new()
                {
                    Day = 2,
                    HasSchedule = true,
                    Winners = ["SecondReplacement"],
                    RikishisPresent = ["Healthy", "FirstReplacement", "SecondReplacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 2, ["Injured", "FirstReplacement"]);

            results[0].Score.Should().Be(2);
            participant.Rikishis[0].Score.Should().Be(0);
            participant.Rikishis[2].Score.Should().Be(0);
            participant.Rikishis[3].Score.Should().Be(2);
            participant.SubstitutionDetails.Should().Equal(
                "Remplaçant FirstReplacement écarté : il est blessé",
                "Je remplace Injured par SecondReplacement : son total de 2 points est compté");
        }

        [Fact]
        public async Task GivenReturnedStarterIsRemovedFromManualInjuryList_ShouldCountItsOwnScore()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Starter" },
                    new() { Name = "Replacement", IsReplacement = true }
                ]
            };
            _logger.IsEnabled(LogLevel.Information).Returns(true);
            _webScrapper.GetBashoResults("202301", 3).Returns(
            [
                new() { Day = 1, Winners = ["Starter", "Replacement"] },
                new()
                {
                    Day = 2,
                    HasSchedule = true,
                    Winners = ["Replacement"],
                    RikishisPresent = ["Replacement"]
                },
                new()
                {
                    Day = 3,
                    HasSchedule = true,
                    Winners = ["Starter", "Replacement"],
                    RikishisPresent = ["Starter", "Replacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 3, []);

            results[0].Score.Should().Be(2);
            participant.Rikishis[0].Score.Should().Be(2);
            participant.Rikishis[1].Score.Should().Be(0);
            participant.SubstitutionDetails.Should().BeEmpty();
        }

        [Fact]
        public async Task GivenReplacementAlreadyUsed_ShouldNotReuseItForAnotherAbsentStarter()
        {
            var participant = new Participant
            {
                Name = "Participant",
                Rikishis =
                [
                    new() { Name = "Injured1" },
                    new() { Name = "Injured2" },
                    new() { Name = "Replacement", IsReplacement = true }
                ]
            };
            _webScrapper.GetBashoResults("202301", 2).Returns(
            [
                new() { Day = 1, Winners = ["Injured1", "Injured2", "Replacement"] },
                new()
                {
                    Day = 2,
                    HasSchedule = true,
                    Winners = ["Replacement"],
                    RikishisPresent = ["Replacement"]
                }
            ]);

            var results = await _scoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                [participant], "202301", 2, ["Injured1", "Injured2"]);

            results[0].Score.Should().Be(3);
            participant.Rikishis[0].Score.Should().Be(0);
            participant.Rikishis[1].Score.Should().Be(1);
            participant.Rikishis[2].Score.Should().Be(2);
            participant.SubstitutionDetails.Should().Equal(
                "Je remplace Injured1 par Replacement : son total de 2 points est compté",
                "Aucun remplaçant disponible pour Injured2");
        }

        private static List<BashoDayResults> ConvertLegacyResults(List<WinnerOnDay> results)
        {
            return [.. results.GroupBy(result => result.Day)
                .Select(group => new BashoDayResults
                {
                    Day = group.Key,
                    Winners = [.. group.Select(result => result.Name)]
                })];
        }
    }
}
