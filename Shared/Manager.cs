using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CredencialVirtualWeb.Shared
{
    public class Manager
    {
        public string Mail { get; set; }
        public string Nombre { get; set; }
        public List<string> Categorias { get; set; }
        public string Password { get; set; }


        public Manager() {

            Mail = string.Empty;
            Nombre = string.Empty;
            Categorias = new List<string>();
            Password = string.Empty;
        }

    }
}
