namespace SumoPoolManager.Models
{
    public class BashoDayResults
    {
        public short Day { get; set; }
        public bool HasSchedule { get; set; }
        public List<string> RikishisPresent { get; set; } = [];
        public List<string> Winners { get; set; } = [];
    }
}
