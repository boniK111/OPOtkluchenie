namespace opotkluchenieBot.Models
{
    // Пользователь
    public class User
    {
        public long ChatId { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Username { get; set; }
        public string Street { get; set; } = string.Empty;
        public DateTime RegisteredAt { get; set; } = DateTime.Now;
        public DateTime LastActivity { get; set; } = DateTime.Now;
        public bool NotificationsEnabled { get; set; } = true;
        public bool TrackElectricity { get; set; } = true;
        public bool TrackWater { get; set; } = true;
        public bool TrackGas { get; set; } = true;
        public bool TrackHeating { get; set; } = true;
        public string State { get; set; } = string.Empty; // "waiting_for_street"
    }

    // Отключение
    public class Outage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Type { get; set; } = string.Empty; // electricity, water, gas, heating
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> AffectedStreets { get; set; } = new();
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsEmergency { get; set; }
        public string SourceUrl { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
        public DateTime PublishedAt { get; set; } = DateTime.Now;
        public DateTime ParsedAt { get; set; } = DateTime.Now;
    }

    // Уведомление
    public class Notification
    {
        public long ChatId { get; set; }
        public string OutageId { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // immediate, reminder, daily
        public DateTime SentAt { get; set; }
        public bool IsRead { get; set; }
    }
}