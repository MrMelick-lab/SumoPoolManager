using SumoPoolManager.Models;

namespace SumoPoolManager.Services
{
    public interface ISumoResultService
    {
        Task<List<BashoDayResults>> GetBashoResults(string bashoId, short day);
    }
}