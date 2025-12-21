using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace TaskManagerTelegramBot_Veber.Classes
{
    public class Users
    {

        public int Id { get; set; }
        public long IdUser { get; set; }
        public List<Events> Events { get; set; }
        public List<Repit> Repit { get; set; }
        public Users(long idUser)
        {
            IdUser = idUser;
            Events = new List<Events>();
            Repit = new List<Repit>();
        }
    }
}
