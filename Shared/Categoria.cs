using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CredencialVirtualWeb.Shared
{
    public class Categoria
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public bool PuedeEstacionar { get; set; }
        public Categoria()
        {
            Codigo = string.Empty;
            Nombre = string.Empty;
            PuedeEstacionar = false;
        }

    }
}
