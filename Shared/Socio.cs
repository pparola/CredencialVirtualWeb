using System;
using System.Text.Json.Serialization;

namespace CredencialVirtualWeb.Shared
{
    public class Socio
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; }
        public string Actividad { get; set; }
        public string Dni { get; set; }
        public string Nacimiento { get; set; }
        public string Mail { get; set; }
        public string Baja { get; set; }
        public string Foto { get; set; }
        public string FotoPendiente { get; set; }
        public string Usuario { get; set; }
        public string FAlta { get; set; }
        public string FModificacion { get; set; }
        public string Telefono { get; set; }
        public string PasswordHash { get; set; }
        public string ActivacionToken { get; set; }
        public string ActivacionTokenExpira { get; set; }

        [JsonIgnore]
        public string TieneFoto => !string.IsNullOrWhiteSpace(Foto) ? "Si" : "No";

        [JsonIgnore]
        public bool EstaPendiente => string.IsNullOrWhiteSpace(Codigo);

        [JsonIgnore]
        public bool TienePassword => !string.IsNullOrWhiteSpace(PasswordHash);

        [JsonIgnore]
        public bool TieneFotoPendiente => !string.IsNullOrWhiteSpace(FotoPendiente);

        public Socio()
        {
            Codigo = string.Empty;
            Nombre = string.Empty;
            Categoria = string.Empty;
            Actividad = string.Empty;
            Foto = string.Empty;
            FotoPendiente = string.Empty;
            Baja = string.Empty;
            Dni = string.Empty;
            Nacimiento = string.Empty;
            FAlta = string.Empty;
            FModificacion = string.Empty;
            Usuario = string.Empty;
            Mail = string.Empty;
            Telefono = string.Empty;
            PasswordHash = string.Empty;
            ActivacionToken = string.Empty;
            ActivacionTokenExpira = string.Empty;
        }
    }

    public class SocioConKey
    {
        public string Key { get; set; } = string.Empty;
        public Socio Socio { get; set; } = new Socio();
    }
}
