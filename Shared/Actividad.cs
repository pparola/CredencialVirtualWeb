using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CredencialVirtualWeb.Shared
{
    public class Actividad
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public Actividad()
        {
            Codigo = string.Empty;
            Nombre = string.Empty;
        }
    }
}
