using opotkluchenieBot.Models;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace opotkluchenieBot
{
    public interface IBotService
    {
        Task StartReceivingAsync(CancellationToken cancellationToken);
        Task SendMessageAsync(long chatId, string text, IReplyMarkup? replyMarkup = null);
    }

    public class BotService : IBotService, IUpdateHandler
    {
        private readonly ITelegramBotClient _botClient;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<BotService> _logger;
        private readonly IServiceProvider _serviceProvider;

        public BotService(
            ITelegramBotClient botClient,
            IUserRepository userRepository,
            ILogger<BotService> logger,
            IServiceProvider serviceProvider)
        {
            _botClient = botClient;
            _userRepository = userRepository;
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public async Task StartReceivingAsync(CancellationToken cancellationToken)
        {
            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>(),
                DropPendingUpdates = true,
            };

            await _botClient.ReceiveAsync(
                updateHandler: this,
                receiverOptions: receiverOptions,
                cancellationToken: cancellationToken
            );
        }

        public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            try
            {
                switch (update.Type)
                {
                    case UpdateType.Message:
                        await HandleMessageAsync(update.Message!, cancellationToken);
                        break;

                    case UpdateType.CallbackQuery:
                        await HandleCallbackQueryAsync(update.CallbackQuery!, cancellationToken);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки обновления");
            }
        }

        public Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "Ошибка polling");
            return Task.CompletedTask;
        }

        private async Task HandleMessageAsync(Message message, CancellationToken ct)
        {
            if (message.Text == null) return;

            var chatId = message.Chat.Id;
            var user = await _userRepository.GetUserAsync(chatId);

            if (user == null)
            {
                user = new User
                {
                    ChatId = chatId,
                    FirstName = message.From?.FirstName,
                    LastName = message.From?.LastName,
                    Username = message.From?.Username
                };
                await _userRepository.SaveUserAsync(user);
            }

            // Обработка команд
            if (message.Text.StartsWith('/'))
            {
                await HandleCommandAsync(user, message.Text, ct);
            }
            else
            {
                // Обработка обычного текста (например, ввод улицы)
                await HandleTextMessageAsync(user, message.Text, ct);
            }
        }

        private async Task HandleCommandAsync(User user, string command, CancellationToken ct)
        {
            switch (command.ToLower())
            {
                case "/start":
                    await HandleStartCommandAsync(user, ct);
                    break;

                case "/setstreet":
                    await HandleSetStreetCommandAsync(user, ct);
                    break;

                case "/settings":
                    await HandleSettingsCommandAsync(user, ct);
                    break;

                case "/pause":
                    await HandlePauseCommandAsync(user, ct);
                    break;

                case "/help":
                    await HandleHelpCommandAsync(user, ct);
                    break;

                default:
                    await SendMessageAsync(user.ChatId, "Неизвестная команда. Используйте /help", cancellationToken: ct);
                    break;
            }
        }

        private async Task HandleTextMessageAsync(User user, string text, CancellationToken ct)
        {
            if (user.State == "waiting_for_street")
            {
                user.Street = text.Trim();
                user.State = "";
                await _userRepository.SaveUserAsync(user);

                await SendMessageAsync(
                    user.ChatId,
                    $"✅ Улица \"{text}\" сохранена!\n\nТеперь настройте отслеживание в /settings",
                    cancellationToken: ct
                );
            }
            else
            {
                await SendMessageAsync(
                    user.ChatId,
                    "Я понимаю только команды. Используйте /help для справки",
                    cancellationToken: ct
                );
            }
        }

        private async Task HandleStartCommandAsync(User user, CancellationToken ct)
        {
            var message = @"👋 <b>Добро пожаловать в бот ОПОтключение!</b>

Я помогаю получать информацию об отключениях:
⚡ Электричества
💧 Водоснабжения
🔥 Газоснабжения
🌡️ Отопления

<b>Как начать:</b>
1. Укажите улицу проживания (/setstreet)
2. Настройте отслеживание (/settings)
3. Получайте уведомления

<b>Основные команды:</b>
/setstreet - указать улицу
/settings - настройки отслеживания
/pause - приостановить уведомления
/help - справка

⚠️ <i>Для вашей безопасности не указывайте номер дома!</i>";

            var keyboard = new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("📍 Указать улицу", "set_street"),
                    InlineKeyboardButton.WithCallbackData("⚙️ Настройки", "open_settings")
                }
            });

            await SendMessageAsync(user.ChatId, message, keyboard, ct);
        }

        private async Task HandleSetStreetCommandAsync(User user, CancellationToken ct)
        {
            user.State = "waiting_for_street";
            await _userRepository.SaveUserAsync(user);

            await SendMessageAsync(
                user.ChatId,
                "📍 <b>Введите название вашей улицы:</b>\n\nПример: Ленина, Центральная, Советская\n\n⚠️ <b>Без номера дома!</b>",
                cancellationToken: ct
            );
        }

        private async Task HandleSettingsCommandAsync(User user, CancellationToken ct)
        {
            var streetStatus = string.IsNullOrEmpty(user.Street)
                ? "❌ Не указана"
                : $"✅ {user.Street}";

            var notificationStatus = user.NotificationsEnabled ? "✅ Включены" : "❌ Отключены";

            var message = $@"⚙️ <b>Настройки отслеживания</b>

📍 <b>Улица:</b> {streetStatus}
🔔 <b>Уведомления:</b> {notificationStatus}

<b>Отслеживаемые ресурсы:</b>
{(user.TrackElectricity ? "✅" : "❌")} Электричество
{(user.TrackWater ? "✅" : "❌")} Водоснабжение
{(user.TrackGas ? "✅" : "❌")} Газоснабжение
{(user.TrackHeating ? "✅" : "❌")} Отопление";

            var keyboard = new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("📍 Изменить улицу", "set_street"),
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("⚡ Электричество", "toggle_electricity"),
                    InlineKeyboardButton.WithCallbackData("💧 Вода", "toggle_water")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("🔥 Газ", "toggle_gas"),
                    InlineKeyboardButton.WithCallbackData("🌡️ Отопление", "toggle_heating")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData(user.NotificationsEnabled ? "⏸ Приостановить" : "▶️ Включить", "toggle_notifications")
                }
            });

            await SendMessageAsync(user.ChatId, message, keyboard, ct);
        }

        private async Task HandlePauseCommandAsync(User user, CancellationToken ct)
        {
            user.NotificationsEnabled = !user.NotificationsEnabled;
            await _userRepository.SaveUserAsync(user);

            var status = user.NotificationsEnabled ? "включены" : "приостановлены";
            await SendMessageAsync(user.ChatId, $"🔔 Уведомления {status}", cancellationToken: ct);
        }

        private async Task HandleHelpCommandAsync(User user, CancellationToken ct)
        {
            var message = @"ℹ️ <b>Справка</b>

<b>Команды:</b>
/start - начало работы
/setstreet - указать улицу проживания
/settings - настройки отслеживания
/pause - приостановить/возобновить уведомления
/help - эта справка

<b>Как это работает:</b>
1. Вы указываете улицу
2. Выбираете, какие ресурсы отслеживать
3. Бот проверяет официальные источники
4. При обнаружении отключения на вашей улице - вы получаете уведомление

<b>Типы уведомлений:</b>
• ⚠️ Аварийные - отправляются немедленно
• 📅 Плановые - напоминание за день до
• 🔔 Текущие - информация о начавшихся отключениях

<b>Безопасность:</b>
• Мы не храним полные адреса
• Только публичная информация";

            await SendMessageAsync(user.ChatId, message, cancellationToken: ct);
        }

        private async Task HandleCallbackQueryAsync(CallbackQuery callbackQuery, CancellationToken ct)
        {
            var chatId = callbackQuery.Message!.Chat.Id;
            var data = callbackQuery.Data;

            var user = await _userRepository.GetUserAsync(chatId);
            if (user == null) return;

            switch (data)
            {
                case "set_street":
                    await HandleSetStreetCommandAsync(user, ct);
                    break;

                case "open_settings":
                    await HandleSettingsCommandAsync(user, ct);
                    break;

                case "toggle_electricity":
                    user.TrackElectricity = !user.TrackElectricity;
                    await _userRepository.SaveUserAsync(user);
                    await HandleSettingsCommandAsync(user, ct);
                    break;

                case "toggle_water":
                    user.TrackWater = !user.TrackWater;
                    await _userRepository.SaveUserAsync(user);
                    await HandleSettingsCommandAsync(user, ct);
                    break;

                case "toggle_gas":
                    user.TrackGas = !user.TrackGas;
                    await _userRepository.SaveUserAsync(user);
                    await HandleSettingsCommandAsync(user, ct);
                    break;

                case "toggle_heating":
                    user.TrackHeating = !user.TrackHeating;
                    await _userRepository.SaveUserAsync(user);
                    await HandleSettingsCommandAsync(user, ct);
                    break;

                case "toggle_notifications":
                    user.NotificationsEnabled = !user.NotificationsEnabled;
                    await _userRepository.SaveUserAsync(user);
                    await HandleSettingsCommandAsync(user, ct);
                    break;
            }

            await _botClient.AnswerCallbackQueryAsync(callbackQuery.Id, cancellationToken: ct);
        }

        public async Task SendMessageAsync(long chatId, string text, IReplyMarkup? replyMarkup = null, CancellationToken cancellationToken = default)
        {
            try
            {
                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: text,
                    parseMode: ParseMode.Html,
                    disableWebPagePreview: true,
                    replyMarkup: replyMarkup,
                    cancellationToken: cancellationToken
                );
            }
            catch (ApiRequestException ex) when (ex.ErrorCode == 403)
            {
                _logger.LogWarning("Пользователь {ChatId} заблокировал бота", chatId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки сообщения пользователю {ChatId}", chatId);
            }
        }
    }
}