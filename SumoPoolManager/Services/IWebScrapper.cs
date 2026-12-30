using SumoPoolManager.Models;

namespace SumoPoolManager.Services
{
    public interface IWebScrapper
    {
        Task<List<BashoDayResults>> GetBashoResults(string bashoId, short day);
    }
}