using System;

namespace CredencialVirtualWeb.Shared
{
    public class Seteos
    {
        public string ClubNombre { get; set; }
        public string Base { get; set; }
        public string Auth { get; set; }
        public string PublicUrl { get; set; }
        public string MailApiDirectUrl { get; set; }
        public string StorageApiKey { get; set; }
        public string StorageBucket { get; set; }
        public string StorageEmail { get; set; }
        public string StoragePassword { get; set; }
        public string AdminSeedEmail { get; set; }
        public string AdminSeedPassword { get; set; }

        public string Usuario { get; set; }
        public string Perfil { get; set; }
        public string AdminPassword { get; set; }

        public bool EsAdmin =>
            !string.IsNullOrWhiteSpace(Usuario)
            && !string.Equals(Usuario, "Anonimo", StringComparison.OrdinalIgnoreCase)
            && (string.Equals(Perfil, "9", StringComparison.Ordinal)
                || string.Equals(Perfil, "8", StringComparison.Ordinal));

        public Seteos()
        {
            ClubNombre = "Mi Club";
            Base = string.Empty;
            Auth = string.Empty;
            PublicUrl = string.Empty;
            MailApiDirectUrl = string.Empty;
            StorageApiKey = string.Empty;
            StorageBucket = string.Empty;
            StorageEmail = string.Empty;
            StoragePassword = string.Empty;
            AdminSeedEmail = string.Empty;
            AdminSeedPassword = string.Empty;
            Usuario = "Anonimo";
            Perfil = "0";
            AdminPassword = string.Empty;
        }
    }
}
