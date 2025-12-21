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

        "Укажите дату и время напоминания в следующем формате:" +
        "\n<i><b>12:51 26.04.2025</b>" +
        "\nНапомни о том что я хотел сходить в магазин.</i>",

        "Кажется, что-то не получилось." +
        "\nУкажите дату и время напоминания в следующем формате:" +
        "\n<i><b>12:51 26.04.2025</b>" +
        "\nНапомни о том что я хотел сходить в магазин.</i>",
        "",
        "Задачи пользователя не найдены.",
        "Событие удалено.",
        "Все события удалены."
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
            keyboardButtons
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

            if (command.ToLower() == "/start") SendMessage(chatId, 0);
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
                        await TelegramBotClient.SendMessage(
                            chatId,
                            $"Уведомить пользователя: {Event.Time.ToString("HH:mm dd:MM:yyyy")}" +
                            $"\nСообщение: {Event.Message}",
                            replyMarkup: DeleteEvent(Event.Message)
                        );
                    }
                }
            }
        }

        private async Task GetMessages(Message message)
        {
            Console.WriteLine("Получено сообщение: " + message.Text + " от пользователя: " + message.Chat.Username);

            long idUser = message.Chat.Id;
            string messageUser = message.Text;

            await SaveToDatabaseAsync(idUser, messageUser, message.Chat.Username);
               if (message.Text.Contains("/")) Command(message.Chat.Id, message.Text);
            else if (message.Text.Equals("Удалить все задачи"))
            {

                Users User = Users.Find(x => x.IdUser == message.Chat.Id);

                if (User == null) SendMessage(message.Chat.Id, 4);

                else if (User.Events.Count == 0) SendMessage(User.IdUser, 4);

                else
                {

                    User.Events = new List<Events>();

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


                string[] Info = message.Text.Split('\n');

                if (Info.Length < 2)
                {
                    SendMessage(message.Chat.Id, 2);
                    return;
                }

                DateTime Time;
                if (CheckFormatDateTime(Info[0], out Time) == false)
                {
                    SendMessage(message.Chat.Id, 2);
                    return;
                }

                if (Time < DateTime.Now) SendMessage(message.Chat.Id, 3);


                User.Events.Add(new Events(
                Time,
                message.Text.Replace(Time.ToString("HH:mm dd.MM.yyyy") + "\n", ""),
                message.Chat.Id
            ));
            }
        }
        private async Task HandleUpdateAsync(
        ITelegramBotClient client,
        Update update,
        CancellationToken cancellationToken)
        {

            if (update.Type == UpdateType.Message)
                GetMessages(update.Message);


            else if (update.Type == UpdateType.CallbackQuery)
            {

                CallbackQuery query = update.CallbackQuery;
                Users User = Users.Find(x => x.IdUser == query.Message.Chat.Id);
                Events Event = User.Events.Find(x => x.Message == query.Data);
                User.Events.Remove(Event);
                SendMessage(query.Message.Chat.Id, 5);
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
            string TimeNow = DateTime.Now.ToString("HH:mm dd.MM.yyyy");
            foreach (Users User in Users)
            {
                for (int i = 0; i < User.Events.Count; i++)
                {
                    if (User.Events[i].Time.ToString("HH:mm dd.MM.yyyy") != TimeNow) continue;

                    await TelegramBotClient.SendMessage(
                        User.IdUser,
                        "Напоминание: " + User.Events[i].Message
                    );


                    User.Events.Remove(User.Events[i]);
                }
            }
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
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
        private async Task SaveToDatabaseAsync(long userId, string message, string username)
        {
            string trimmedMessage = message.Trim().ToLower();

            // Список команд, которые не нужно сохранять
            List<string> commandsToIgnore = new List<string>
        {
            "/start",
            "/creat_task",
            "/list_tasks",
         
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

                Console.WriteLine(ex.StackTrace);
            }

        }

    }
}

