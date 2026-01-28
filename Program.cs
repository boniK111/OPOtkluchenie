using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using System.Text.Json;

namespace OutageBot
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((context, services) =>
                {
                    // Конфигурация
                    services.Configure<BotConfig>(
                        context.Configuration.GetSection("BotConfiguration"));

                    // HTTP клиент
                    services.AddHttpClient("telegram_bot_client")
                        .AddTypedClient<ITelegramBotClient>((httpClient, sp) =>
                        {
                            var config = sp.GetRequiredService<BotConfig>();
                            return new TelegramBotClient(config.BotToken, httpClient);
                        });

                    // Регистрация сервисов
                    services.AddSingleton<IBotService, BotService>();
                    services.AddSingleton<IUserRepository, UserRepository>();
                    services.AddSingleton<IOutageParser, OutageParser>();
                    services.AddSingleton<INotificationService, NotificationService>();

                    // Фоновые сервисы
                    services.AddHostedService<ParserBackgroundService>();
                    services.AddHostedService<ReminderBackgroundService>();
                })
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddConsole();
                })
                .Build();

            await host.RunAsync();
        }
    }

    // Конфигурация
    public class BotConfig
    {
        public string BotToken { get; set; } = string.Empty;
        public long AdminChatId { get; set; }
    }

    public class ParserSettings
    {
        public int CheckIntervalMinutes { get; set; }
        public List<ParserSource> Sources { get; set; } = new();
    }

    public class ParserSource
    {
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
    }
}
