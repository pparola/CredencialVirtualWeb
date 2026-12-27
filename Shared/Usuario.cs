using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CredencialVirtualWeb.Shared
{
    public class Usuario
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Password { get; set; }
        public string Perfil { get; set; }

        public Usuario()
        {
            Codigo = "";
            Nombre = "";
            Password = "";
            Perfil = "0";

            // perfil 0 -> Usuario solo de Credencial

        }
    }
}
