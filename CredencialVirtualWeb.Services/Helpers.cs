using System.Globalization;

namespace CredencialVirtualWeb.Services
{
    public static class Helpers
    {
        public static DateTime FechaNula()
        {
            return new DateTime(1900, 1, 1, 0, 0, 0);
        }

        public static DateTime StoD(string sFecha)
        {
            if(sFecha == string.Empty)
            {
                return FechaNula();
            }

            try
            {
                return DateTime.ParseExact(sFecha, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            }
            catch
            {
                return FechaNula();
            }
            // DateTime X;
            // DateTime.TryParseExact(socio.Nacimiento, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out X);

        }

        public static string DtoS(DateTime Fecha)
        {
            if (Fecha == FechaNula())
                return string.Empty;
            
            return Fecha.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
