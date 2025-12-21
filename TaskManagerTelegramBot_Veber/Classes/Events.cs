using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Telegram.Bot.Types;

namespace TaskManagerTelegramBot_Veber.Classes
{
    public class Events
    {


        
            public int Id { get; set; }
            public DateTime Time { get; set; }
            public string Message { get; set; }

            public long UserId { get; set; }

            public Events(DateTime time, string message, long userId)
            {
                Time = time;
                Message = message;
                UserId = userId;
            }

            public Events() { }
        }
    }
