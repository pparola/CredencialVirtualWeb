using System.Diagnostics.Tracing;

namespace CredencialVirtualWeb.Services
{
    public interface ITokenServicio
    {
        public string CalculatToken();
    }

    public class TokenServicio: ITokenServicio
    {

        public string CalculatToken()
        {
            int Dia = DateTime.Now.Day;
            int Mes = DateTime.Now.Month;
            int Calculo;
            string respuesta = "";

            Calculo = (((Dia * 2) - 2) % 99); if (Calculo < 0) Calculo += 80;
            respuesta += Calculo.ToString("00");
            Calculo = (((Mes * 3) - 3) % 99); if (Calculo < 0) Calculo += 70;
            respuesta += Calculo.ToString("00");
            return respuesta;
        }

    }
}
