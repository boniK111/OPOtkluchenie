using opotkluchenieBot.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace OutageBot
{
    public interface IOutageParser
    {
        Task<List<Outage>> ParseSourcesAsync();
    }

    public class OutageParser : IOutageParser
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<OutageParser> _logger;
        private const string OutagesFile = "outages.json";

        public OutageParser(IHttpClientFactory httpClientFactory, ILogger<OutageParser> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<List<Outage>> ParseSourcesAsync()
        {
            var newOutages = new List<Outage>();

            // Демо-данные (в реальном проекте здесь будет парсинг сайтов)
            newOutages.AddRange(GenerateDemoOutages());

            // Сохраняем новые отключения
            if (newOutages.Any())
            {
                await SaveOutagesAsync(newOutages);
            }

            return newOutages;
        }

        private List<Outage> GenerateDemoOutages()
        {
            var outages = new List<Outage>();
            var now = DateTime.Now;

            // Аварийное отключение
            outages.Add(new Outage
            {
                Type = "electricity",
                Title = "Аварийное отключение электроэнергии",
                Description = "Авария на трансформаторной подстанции",
                AffectedStreets = new List<string> { "Ленина", "Советская" },
                StartDate = now.AddHours(-1),
                EndDate = now.AddHours(4),
                IsEmergency = true,
                SourceUrl = "https://example.com/news/1",
                SourceName = "Энергосбыт"
            });

            // Плановое отключение на завтра
            outages.Add(new Outage
            {
                Type = "water",
                Title = "Плановое отключение водоснабжения",
                Description = "Профилактические работы на водоводе",
                AffectedStreets = new List<string> { "Центральная", "Мира" },
                StartDate = now.Date.AddDays(1).AddHours(9),
                EndDate = now.Date.AddDays(1).AddHours(13),
                IsEmergency = false,
                SourceUrl = "https://example.com/news/2",
                SourceName = "Водоканал"
            });

            return outages;
        }

        private async Task SaveOutagesAsync(List<Outage> outages)
        {
            try
            {
                var existingOutages = await LoadOutagesAsync();
                var allOutages = existingOutages.Concat(outages).ToList();

                var json = JsonSerializer.Serialize(allOutages,
                    new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(OutagesFile, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка сохранения отключений");
            }
        }

        private async Task<List<Outage>> LoadOutagesAsync()
        {
            try
            {
                if (File.Exists(OutagesFile))
                {
                    var json = await File.ReadAllTextAsync(OutagesFile);
                    return JsonSerializer.Deserialize<List<Outage>>(json) ?? new List<Outage>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка загрузки отключений");
            }
            return new List<Outage>();
        }
    }
}