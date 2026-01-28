using opotkluchenieBot.Models;
using System.Text.Json;

namespace OutageBot
{
    public interface IUserRepository
    {
        Task<User?> GetUserAsync(long chatId);
        Task SaveUserAsync(User user);
        Task<List<User>> GetUsersByStreetAsync(string street);
        Task<List<User>> GetAllUsersAsync();
    }

    public class UserRepository : IUserRepository
    {
        private const string UsersFile = "users.json";
        private Dictionary<long, User> _users = new();
        private readonly object _lock = new();

        public UserRepository()
        {
            LoadUsers();
        }

        public Task<User?> GetUserAsync(long chatId)
        {
            lock (_lock)
            {
                _users.TryGetValue(chatId, out var user);
                return Task.FromResult(user);
            }
        }

        public Task SaveUserAsync(User user)
        {
            lock (_lock)
            {
                user.LastActivity = DateTime.Now;
                _users[user.ChatId] = user;
                SaveUsers();
            }
            return Task.CompletedTask;
        }

        public Task<List<User>> GetUsersByStreetAsync(string street)
        {
            lock (_lock)
            {
                var users = _users.Values
                    .Where(u => u.NotificationsEnabled &&
                               !string.IsNullOrEmpty(u.Street) &&
                               u.Street.Contains(street, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                return Task.FromResult(users);
            }
        }

        public Task<List<User>> GetAllUsersAsync()
        {
            lock (_lock)
            {
                return Task.FromResult(_users.Values.ToList());
            }
        }

        private void LoadUsers()
        {
            try
            {
                if (File.Exists(UsersFile))
                {
                    var json = File.ReadAllText(UsersFile);
                    var users = JsonSerializer.Deserialize<List<User>>(json);
                    if (users != null)
                    {
                        _users = users.ToDictionary(u => u.ChatId);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки пользователей: {ex.Message}");
            }
        }

        private void SaveUsers()
        {
            try
            {
                var json = JsonSerializer.Serialize(_users.Values.ToList(),
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(UsersFile, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения пользователей: {ex.Message}");
            }
        }
    }
}