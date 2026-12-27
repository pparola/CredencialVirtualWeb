using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CredencialVirtualWeb.Shared
{
    public class Estacionamiento
    {
        public string Codigo { get; set; }
        public string Desde { get; set; }
        public string Hasta { get; set; }
        public string Usuario { get; set; }
        public Estacionamiento()
        {
            Codigo = string.Empty;
            Usuario = string.Empty;
            Desde = DateTime.Now.Date.ToString("yyyy-MM-dd");
            Hasta = DateTime.Now.Date.ToString("yyyy-MM-dd");
        }
    }
}
