using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagerTelegramBot_Veber.Classes
{
    public class Repit
    {
        public int Id { get; set; }

        public long UserId { get; set; }
        public string Message { get; set; }
        public TimeSpan Time { get; set; }

        // В БД храним строку, например "0,2,5"
        public string Days { get; set; }

        // В памяти работаем со списком дней
        [NotMapped]
        public List<DayOfWeek> DaysList { get; set; } = new();

        public Repit() { }

        public Repit(List<DayOfWeek> days, TimeSpan time, string message)
        {
            DaysList = days;
            Time = time;
            Message = message;
            // при создании сразу заполняем строку для БД
            Days = string.Join(",", days.Select(d => (int)d));
        }
    }
}
