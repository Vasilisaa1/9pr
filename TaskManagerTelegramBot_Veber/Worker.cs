using Microsoft.EntityFrameworkCore;
using TaskManagerTelegramBot_Veber.Classes;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace TaskManagerTelegramBot_Veber
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
        }

        readonly string Token = "8568764160:AAEOwc3tOD3qQeIgUQL_-wlo-vOPZ2eSrN0";
        TelegramBotClient TelegramBotClient;
        List<Users> Users = new List<Users>();
        Timer Timer;

        List<string> Messages = new List<string>()
        {
            "📯 Здравствуйте! 📯\n" +
            "\nРады приветствовать вас в Telegram-боте «Напоминатор»! 🎯 " +
            "\nНаш бот создан для того, чтобы напоминать вам о важных событиях и мероприятиях. С ним вы точно не пропустите ничего важного! 🔔 " +
            "\nНе забудьте добавить бота в список своих контактов и настроить уведомления. Тогда вы всегда будете в курсе событий! 🎯",

            "Укажите дату и время напоминания в следующем формате:\n" +
            "<i><b>12:51 26.04.2025</b>\nНапомни о том что я хотел сходить в магазин.</i>",

            "Кажется, что-то не получилось.\n" +
            "Укажите дату и время напоминания в следующем формате:\n" +
            "<i><b>12:51 26.04.2025</b>\nНапомни о том что я хотел сходить в магазин.</i>",

            "",

            "Задачи пользователя не найдены.",
            "Событие удалено.",
            "Все события удалены.",

            "Укажите дни недели и время в формате:\n" +
            "<i>воскресенье, среда 21:00\nПолить цветы</i>"
        };

        public bool CheckFormatDateTime(string value, out DateTime time)
        {
            return DateTime.TryParse(value, out time);
        }

        private static ReplyKeyboardMarkup GetButtons()
        {
            List<KeyboardButton> keyboardButtons = new List<KeyboardButton>();
            keyboardButtons.Add(new KeyboardButton("Удалить все задачи"));

            return new ReplyKeyboardMarkup
            {
                Keyboard = new List<List<KeyboardButton>> {
                    new List<KeyboardButton> { keyboardButtons[0] }
                }
            };
        }

        public static InlineKeyboardMarkup DeleteEvent(string Message)
        {
            List<InlineKeyboardButton> inlineKeyboards = new List<InlineKeyboardButton>();
            inlineKeyboards.Add(new InlineKeyboardButton("Удалить", Message));
            return new InlineKeyboardMarkup(inlineKeyboards);
        }

        public async void SendMessage(long chatId, int typeMessage)
        {
            if (typeMessage != 3)
            {
                await TelegramBotClient.SendMessage(
                    chatId,
                    Messages[typeMessage],
                    ParseMode.Html,
                    replyMarkup: GetButtons());
            }
            else if (typeMessage == 3)
            {
                await TelegramBotClient.SendMessage(
                    chatId,
                    $"Указанное вами время и дата не могут быть установлены, " +
                    $"потому-что сейчас уже: {DateTime.Now.ToString("HH.mm dd.MM.yyyy")}");
            }
        }

        public async void Command(long chatId, string command)
        {
            if (command.ToLower() == "/start")
                SendMessage(chatId, 0);
            else if (command.ToLower() == "/creat_task")
                SendMessage(chatId, 1);
          
                else if (command.ToLower() == "/list_tasks")
                {
                   Users User = Users.Find(x => x.IdUser == chatId);
                    if (User == null) SendMessage(chatId, 4);
                    else if (User.Events.Count == 0) SendMessage(chatId, 4);
                    else
                    {
                        foreach (Events Event in User.Events)
                        {
                            await TelegramBotClient.SendMessage(chatId,
                                $"Уведомить пользователя: {Event.Time.ToString("HH:mm dd.MM.yyyy")}" +
                                $"\nСообщение: {Event.Message}",
                                replyMarkup: DeleteEvent(Event.Message));
                        }
                    }

                }
            
            else if (command.ToLower() == "/reminder")
                SendMessage(chatId, 7);
            else if (command.ToLower() == "/list_reminder")
            {
                Users User = Users.Find(x => x.IdUser == chatId);
                if (User == null || User.Repit.Count == 0)
                {
                    SendMessage(chatId, 4);
                }
                else
                {
                    foreach (var repeat in User.Repit)
                    {
                        string days = string.Join(", ", repeat.DaysList.Select(d => d.ToString()));
                        await TelegramBotClient.SendMessage(
                            chatId,
                            $"Повторяющееся напоминание: {repeat.Message}\n" +
                            $"Дни недели: {days}\n" +
                            $"Время: {repeat.Time:hh\\:mm}",
                            replyMarkup: DeleteRepit(repeat.Message)
                        );
                    }
                }
            }
        }

        public static InlineKeyboardMarkup DeleteRepit(string message)
        {
            var inlineKeyboards = new List<InlineKeyboardButton>
            {
                InlineKeyboardButton.WithCallbackData("Удалить", message)
            };
            return new InlineKeyboardMarkup(inlineKeyboards);
        }

        private async Task GetMessages(Message message)
        {
            Console.WriteLine($"Получено сообщение: {message.Text} от пользователя: {message.Chat.Username}");

            long idUser = message.Chat.Id;
            string messageUser = message.Text;

            // Сохраняем все сообщения в БД (кроме команд)
            await SaveToDatabaseAsync(idUser, messageUser, message.Chat.Username);

            if (message.Text.Contains("/"))
            {
                Command(message.Chat.Id, message.Text);
                return;
            }
            else if (message.Text.Equals("Удалить все задачи"))
            {
                Users User = Users.Find(x => x.IdUser == message.Chat.Id);
                if (User == null || User.Events.Count == 0)
                    SendMessage(message.Chat.Id, 4);
                else
                {
                    // Удаляем из БД
                    await DeleteAllEventsFromDatabaseAsync(idUser);
                    // Удаляем из памяти
                    User.Events.Clear();
                    SendMessage(User.IdUser, 6);
                }
            }
            else
            {
                Users User = Users.Find(x => x.IdUser == message.Chat.Id);
                if (User == null)
                {
                    User = new Users(message.Chat.Id);
                    Users.Add(User);
                }

                // Пробуем распарсить повторяющуюся задачу
                if (TryParseRepeatTask(messageUser, out List<DayOfWeek> days,
                        out TimeSpan repeatTime, out string repeatMessage))
                {
                    var repit = new Repit(days, repeatTime, repeatMessage)
                    {
                        UserId = idUser
                    };

                    User.Repit.Add(repit);
                    await SaveRepitToDatabaseAsync(repit);

                  
                    return;
                }

                // Обработка обычной задачи
                string[] Info = message.Text.Split('\n');
                if (Info.Length < 2)
                {
                    SendMessage(message.Chat.Id, 2);
                    return;
                }

                DateTime Time;
                if (!CheckFormatDateTime(Info[0], out Time))
                {
                    SendMessage(message.Chat.Id, 2);
                    return;
                }

                if (Time < DateTime.Now)
                {
                    SendMessage(message.Chat.Id, 3);
                    return;
                }

                // Создаем событие
                string eventMessage = message.Text.Replace(Time.ToString("HH:mm dd.MM.yyyy") + "\n", "");
                var ev = new Events(Time, eventMessage, message.Chat.Id);

                // Сохраняем в память
                User.Events.Add(ev);

                // Сохраняем в БД (уже делается в SaveToDatabaseAsync, но нужно сохранить и это событие)
                await SaveEventToDatabaseAsync(ev);
            }
        }

        private bool TryParseRepeatTask(string text, out List<DayOfWeek> days, out TimeSpan time, out string msg)
        {
            days = new List<DayOfWeek>();
            time = TimeSpan.Zero;
            msg = "";

            string[] lines = text.Split('\n');
            if (lines.Length < 2)
                return false;

            string header = lines[0].Trim();
            msg = lines[1].Trim();

            string[] parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!TimeSpan.TryParse(parts.Last(), out time))
                return false;

            string daysPart = header.Replace(parts.Last(), "").Trim();
            string[] dayNames = daysPart.Split(',', StringSplitOptions.RemoveEmptyEntries);

            foreach (string dn in dayNames)
            {
                if (TryParseRussianDay(dn.Trim(), out DayOfWeek d))
                    days.Add(d);
            }

            return days.Count > 0;
        }

        private bool TryParseRussianDay(string name, out DayOfWeek day)
        {
            day = default;
            name = name.ToLower();

            var culture = new System.Globalization.CultureInfo("ru-RU");
            for (int i = 0; i < 7; i++)
            {
                string full = culture.DateTimeFormat.GetDayName((DayOfWeek)i).ToLower();
                if (full.StartsWith(name.Substring(0, Math.Min(3, name.Length))))
                {
                    day = (DayOfWeek)i;
                    return true;
                }
            }
            return false;
        }

        private async Task HandleUpdateAsync(
            ITelegramBotClient client,
            Update update,
            CancellationToken cancellationToken)
        {
            if (update.Type == UpdateType.Message)
                await GetMessages(update.Message);
            else if (update.Type == UpdateType.CallbackQuery)
            {
                CallbackQuery query = update.CallbackQuery;
                Users User = Users.Find(x => x.IdUser == query.Message.Chat.Id);

                if (User == null) return;

                // Проверяем, это обычное событие или повторяющееся
                Events normalEvent = User.Events.Find(x => x.Message == query.Data);
                if (normalEvent != null)
                {
                    // Удаляем обычное событие
                    User.Events.Remove(normalEvent);
                    await DeleteEventFromDatabaseAsync(normalEvent.Id);
                    SendMessage(query.Message.Chat.Id, 5);
                    return;
                }

                // Проверяем повторяющееся напоминание
                var repeatEvent = User.Repit.Find(x => x.Message == query.Data);
                if (repeatEvent != null)
                {
                    User.Repit.Remove(repeatEvent);
                    await DeleteRepitFromDatabaseAsync(repeatEvent.Id);
                    await TelegramBotClient.SendMessage(query.Message.Chat.Id, "Повторяющееся напоминание удалено!");
                }
            }
        }

        private async Task HandleErrorAsync(
            ITelegramBotClient client,
            Exception exception,
            HandleErrorSource source,
            CancellationToken token)
        {
            Console.WriteLine("Ошибка: " + exception.Message);
        }

        public async void Tick(object obj)
        {
            // Проверка обычных событий
            string TimeNow = DateTime.Now.ToString("HH:mm dd.MM.yyyy");
            foreach (Users User in Users)
            {
                for (int i = User.Events.Count - 1; i >= 0; i--)
                {
                    if (User.Events[i].Time.ToString("HH:mm dd.MM.yyyy") != TimeNow)
                        continue;

                    await TelegramBotClient.SendMessage(
                        User.IdUser,
                        "Напоминание: " + User.Events[i].Message
                    );

                    // Удаляем из БД
                    await DeleteEventFromDatabaseAsync(User.Events[i].Id);

                    // Удаляем из памяти
                    User.Events.RemoveAt(i);
                }
            }

            // Проверка повторяющихся напоминаний
            DayOfWeek nowDay = DateTime.Now.DayOfWeek;
            int nowHour = DateTime.Now.Hour;
            int nowMinute = DateTime.Now.Minute;

            foreach (Users user in Users)
            {
                foreach (var repeat in user.Repit)
                {
                    if (repeat.DaysList.Contains(nowDay) &&
                        repeat.Time.Hours == nowHour &&
                        repeat.Time.Minutes == nowMinute)
                    {
                        await TelegramBotClient.SendMessage(
                            user.IdUser,
                            "Напоминание: " + repeat.Message
                        );
                    }
                }
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Загружаем данные из БД при старте
            await LoadDataFromDatabaseAsync();

            TelegramBotClient = new TelegramBotClient(Token);
            TelegramBotClient.StartReceiving(
                HandleUpdateAsync,
                HandleErrorAsync,
                null,
                new CancellationTokenSource().Token
            );

            TimerCallback TimerCallback = new TimerCallback(Tick);
            Timer = new Timer(TimerCallback, 0, 0, 60 * 1000);
        }

        // Методы для работы с БД

        private async Task LoadDataFromDatabaseAsync()
        {
            try
            {
                using (var db = new DBconection())
                {
                    // Загружаем все события
                    var eventsFromDb = await db.Events.ToListAsync();

                    // Загружаем все повторяющиеся напоминания
                    var repitsFromDb = await db.repit.ToListAsync();

                    // Группируем по пользователям
                    foreach (var userGroup in eventsFromDb.GroupBy(e => e.UserId))
                    {
                        var user = new Users(userGroup.Key);
                        user.Events = userGroup.ToList();
                        Users.Add(user);
                    }

                    // Добавляем повторяющиеся напоминания
                    foreach (var repit in repitsFromDb)
                    {
                        var user = Users.Find(u => u.IdUser == repit.UserId);
                        if (user == null)
                        {
                            user = new Users(repit.UserId);
                            Users.Add(user);
                        }

                        // Преобразуем строку дней обратно в список
                        var daysList = repit.DaysList;
                        var repitObj = new Repit(daysList, repit.Time, repit.Message)
                        {
                            Id = repit.Id,
                            UserId = repit.UserId
                        };

                        user.Repit.Add(repitObj);
                    }

                    //Console.WriteLine($"Загружено {eventsFromDb.Count} событий и {repitsFromDb.Count} повторяющихся напоминаний из БД");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка загрузки данных из БД: " + ex.Message);
            }
        }

        private async Task SaveToDatabaseAsync(long userId, string message, string username)
        {
            string trimmedMessage = message.Trim().ToLower();

            // Список команд, которые не нужно сохранять
            List<string> commandsToIgnore = new List<string>
            {
                "/start",
                "/creat_task",
                "/list_tasks",
                "/reminder",
                "/list_reminder",
                "удалить все задачи"
            };

            // Проверяем, является ли сообщение командой из списка игнорируемых
            bool isCommandToIgnore = false;
            foreach (var command in commandsToIgnore)
            {
                if (trimmedMessage == command.ToLower())
                {
                    isCommandToIgnore = true;
                    break;
                }
            }

            // Также игнорируем любые сообщения, начинающиеся с "/"
            if (trimmedMessage.StartsWith("/") || isCommandToIgnore)
            {
                Console.WriteLine($"Команда {message} пропущена при сохранении в БД");
                return;
            }

            try
            {
                using (var db = new DBconection())
                {
                    var ev = new Events
                    {
                        Time = DateTime.Now,
                        Message = message,
                        UserId = userId
                    };

                    await db.Events.AddAsync(ev);
                    await db.SaveChangesAsync();

                    Console.WriteLine($"Сохранено в БД: {message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка БД: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine("Внутренняя ошибка: " + ex.InnerException.Message);
            }
        }

        private async Task SaveEventToDatabaseAsync(Events ev)
        {
            try
            {
                using (var db = new DBconection())
                {
                    await db.Events.AddAsync(ev);
                    await db.SaveChangesAsync();
                    Console.WriteLine($"Событие сохранено в БД: {ev.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка сохранения события в БД: " + ex.Message);
            }
        }

        private async Task SaveRepitToDatabaseAsync(Repit repit)
        {
            try
            {
                // синхронизируем список с строкой
                repit.Days = string.Join(",", repit.DaysList.Select(d => (int)d));

                using (var db = new DBconection())
                {
                    await db.repit.AddAsync(repit);
                    await db.SaveChangesAsync();
                    Console.WriteLine($"Повторяющееся напоминание сохранено в БД: {repit.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка сохранения повторяющегося напоминания в БД: " + ex.Message);
            }
        }


        private async Task DeleteEventFromDatabaseAsync(int eventId)
        {
            try
            {
                using (var db = new DBconection())
                {
                    var ev = await db.Events.FindAsync(eventId);
                    if (ev != null)
                    {
                        db.Events.Remove(ev);
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Событие удалено из БД (ID: {eventId})");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка удаления события из БД: " + ex.Message);
            }
        }

        private async Task DeleteRepitFromDatabaseAsync(int repitId)
        {
            try
            {
                using (var db = new DBconection())
                {
                    var repit = await db.repit.FindAsync(repitId);
                    if (repit != null)
                    {
                        db.repit.Remove(repit);
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Повторяющееся напоминание удалено из БД (ID: {repitId})");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка удаления повторяющегося напоминания из БД: " + ex.Message);
            }
        }

        private async Task DeleteAllEventsFromDatabaseAsync(long userId)
        {
            try
            {
                using (var db = new DBconection())
                {
                    var events = await db.Events.Where(e => e.UserId == userId).ToListAsync();
                    if (events.Any())
                    {
                        db.Events.RemoveRange(events);
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Все события пользователя {userId} удалены из БД");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка удаления всех событий из БД: " + ex.Message);
            }
        }

        public static InlineKeyboardMarkup DeleteRepeatEvent(string message)
        {
            var inlineKeyboards = new List<InlineKeyboardButton>
            {
                InlineKeyboardButton.WithCallbackData("Удалить", message)
            };
            return new InlineKeyboardMarkup(inlineKeyboards);
        }
    }
}
