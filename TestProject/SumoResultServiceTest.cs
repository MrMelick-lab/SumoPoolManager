using Microsoft.Extensions.Logging;
using SumoPoolManager.Models;
using SumoPoolManager.Services;

namespace TestProject
{
    public class SumoResultServiceTest
    {
        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<SumoResultService> logger;
        private readonly SumoResultService webScrapper;

        public SumoResultServiceTest()
        {
            httpClientFactory = Substitute.For<IHttpClientFactory>();
            logger = Substitute.For<ILogger<SumoResultService>>();
            webScrapper = new SumoResultService(httpClientFactory, logger);
        }

        [Theory]
        [InlineData("", 1)]
        [InlineData("  ", 1)]
        [InlineData("2023", 0)]
        [InlineData("2023", 16)]
        public async Task GivenInvalidArguments_ShouldReturnEmptyList(string bashoId, short day)
        {
            var results = await webScrapper.GetBashoResults(bashoId, day);

            results.Should().BeEmpty();
            httpClientFactory.DidNotReceiveWithAnyArgs().CreateClient();
        }

        [Fact]
        public async Task GivenApiResponse_ShouldReturnWinnersAndPresentRikishisForEachDay()
        {
            var messageHandler = new MockHttpMessageHandler();
            messageHandler.When("https://www.sumo-api.com/api/basho/202301/torikumi/Makuuchi/1")
                .Respond("application/json", """{"torikumi":[{"eastShikona":"Takarafuji","westShikona":"Chiyomaru","winnerEn":"Takarafuji"},{"eastShikona":"Tamawashi","westShikona":"Shodai","winnerEn":"Chiyomaru"},{"eastShikona":"Nishikifuji","westShikona":"Ryuden","winnerEn":""},{"winnerEn":null}]}""");
            messageHandler.When("https://www.sumo-api.com/api/basho/202301/torikumi/Makuuchi/2")
                .Respond("application/json", """{"torikumi":[{"eastShikona":"Tsurugisho","westShikona":"Mitoryu","winnerEn":"Tsurugisho"}]}""");
            var httpClient = new HttpClient(messageHandler);
            httpClientFactory.CreateClient("SumoBasho").Returns(httpClient);

            var results = await webScrapper.GetBashoResults("202301", 2);

            results.Should().BeEquivalentTo(new List<BashoDayResults>
            {
                new()
                {
                    Day = 1,
                    HasSchedule = true,
                    Winners = ["Takarafuji", "Chiyomaru"],
                    RikishisPresent = ["Takarafuji", "Chiyomaru", "Tamawashi", "Shodai", "Nishikifuji", "Ryuden"]
                },
                new()
                {
                    Day = 2,
                    HasSchedule = true,
                    Winners = ["Tsurugisho"],
                    RikishisPresent = ["Tsurugisho", "Mitoryu"]
                }
            });
        }

        [Fact]
        public async Task GivenApiResponseWithoutMatches_ShouldReturnEmptyResults()
        {
            var messageHandler = new MockHttpMessageHandler();
            messageHandler.When("https://www.sumo-api.com/api/basho/202301/torikumi/Makuuchi/1")
                .Respond("application/json", """{"torikumi":[]}""");
            var httpClient = new HttpClient(messageHandler);
            httpClientFactory.CreateClient("SumoBasho").Returns(httpClient);

            var results = await webScrapper.GetBashoResults("202301", 1);

            results.Should().BeEmpty();
        }
    }
}