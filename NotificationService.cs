using opotkluchenieBot;
using opotkluchenieBot.Models;
using System.Text.Json;

namespace OutageBot
{
    public interface INotificationService
    {
        Task SendOutageNotificationAsync(Outage outage);
        Task SendDailyRemindersAsync();
    }

    public class NotificationService : INotificationService
    {
        private readonly IBotService _botService;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            IBotService botService,
            IUserRepository userRepository,
            ILogger<NotificationService> logger)
        {
            _botService = botService;
            _userRepository = userRepository;
            _logger = logger;
        }

        public async Task SendOutageNotificationAsync(Outage outage)
        {
            try
            {
                foreach (var street in outage.AffectedStreets)
                {
                    var users = await _userRepository.GetUsersByStreetAsync(street);

                    foreach (var user in users)
                    {
                        if (!ShouldNotifyUser(user, outage.Type)) continue;

                        var message = FormatOutageMessage(outage, user);
                        await _botService.SendMessageAsync(user.ChatId, message);

                        _logger.LogInformation("Уведомление отправлено пользователю {ChatId}", user.ChatId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки уведомлений об отключении");
            }
        }

        public async Task SendDailyRemindersAsync()
        {
            try
            {
                var tomorrow = DateTime.Today.AddDays(1);
                var outages = await LoadOutagesAsync();

                var tomorrowOutages = outages
                    .Where(o => !o.IsEmergency &&
                               o.StartDate?.Date == tomorrow.Date)
                    .ToList();

                if (!tomorrowOutages.Any())
                {
                    _logger.LogInformation("Нет плановых отключений на завтра");
                    return;
                }

                foreach (var outage in tomorrowOutages)
                {
                    await SendOutageNotificationAsync(outage);
                }

                _logger.LogInformation("Напоминания отправлены");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки напоминаний");
            }
        }

        private bool ShouldNotifyUser(User user, string outageType)
        {
            if (!user.NotificationsEnabled) return false;

            return outageType switch
            {
                "electricity" => user.TrackElectricity,
                "water" => user.TrackWater,
                "gas" => user.TrackGas,
                "heating" => user.TrackHeating,
                _ => true
            };
        }

        private string FormatOutageMessage(Outage outage, User user)
        {
            var emoji = outage.IsEmergency ? "⚠️" :
                       outage.StartDate?.Date == DateTime.Today.AddDays(1) ? "📅" : "🔔";

            var typeEmoji = outage.Type switch
            {
                "electricity" => "⚡",
                "water" => "💧",
                "gas" => "🔥",
                "heating" => "🌡️",
                _ => "🔧"
            };

            var typeText = outage.Type switch
            {
                "electricity" => "Электричество",
                "water" => "Водоснабжение",
                "gas" => "Газоснабжение",
                "heating" => "Отопление",
                _ => "Коммунальные услуги"
            };

            var timeInfo = outage.StartDate.HasValue && outage.EndDate.HasValue
                ? $"🕒 <b>Время:</b> {outage.StartDate:dd.MM HH:mm} - {outage.EndDate:HH:mm}"
                : "";

            var message = $"{emoji} <b>{typeEmoji} Отключение {typeText}</b>\n\n";

            if (!string.IsNullOrEmpty(outage.Title))
                message += $"📝 {outage.Title}\n";

            message += $"📍 <b>Улицы:</b> {string.Join(", ", outage.AffectedStreets)}\n";

            if (!string.IsNullOrEmpty(timeInfo))
                message += $"{timeInfo}\n";

            if (!string.IsNullOrEmpty(outage.Description))
                message += $"📋 <b>Причина:</b> {outage.Description}\n";

            message += $"\n🔗 <a href=\"{outage.SourceUrl}\">Подробнее на сайте</a>\n\n";
            message += "Для управления уведомлениями: /settings";

            return message;
        }

        private async Task<List<Outage>> LoadOutagesAsync()
        {
            try
            {
                if (File.Exists("outages.json"))
                {
                    var json = await File.ReadAllTextAsync("outages.json");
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