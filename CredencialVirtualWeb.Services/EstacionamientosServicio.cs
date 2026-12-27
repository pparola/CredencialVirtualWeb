using CredencialVirtualWeb.Shared;
using Firebase.Database;
using Firebase.Database.Query;

namespace CredencialVirtualWeb.Services
{

    public interface IEstacionamientosServicio
    {
        public Task<Estacionamiento?> LeerVigente(Socio socio);
        public Task<string?> AgregarVigente(Socio socio);
        public Task<string?> EliminarVigente(Socio socio);
        public Task<string?> Limpiar(Socio socio);
    }

    public class EstacionamientosServicio : IEstacionamientosServicio
    {
        
        private readonly Seteos _seteos;
        private FirebaseClient _firebase;

        private readonly string Tabla = "Estacionamientos";
        private readonly string ClavePrimaria = "Codigo";

        public EstacionamientosServicio(Seteos seteos)
        {
            _seteos = seteos;
            _firebase = new FirebaseClient(_seteos.Base, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(_seteos.Auth) });
        }

        public async Task<Estacionamiento?> LeerVigente(Socio socio)
        {
            Estacionamiento? respuesta = null;
            DateTime hoy = DateTime.Now.Date;

            if(hoy.Month == 1) // || hoy.Month==2) 
            {
                return null;
            }


            if (socio.Categoria == "ENTRENADORES")
            {
                respuesta = new Estacionamiento()
                {
                    Codigo = socio.Codigo,
                    Desde = Helpers.DtoS(DesdeVigencia()),
                    Hasta = Helpers.DtoS(FechaVigencia()),
                    Usuario = ""
                };
                return respuesta;
            }

            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(socio.Codigo).OnceAsync<Estacionamiento>();

            foreach (var registro in registros)
            {
                if(Helpers.StoD(registro.Object.Desde) <= hoy && Helpers.StoD(registro.Object.Hasta) >= hoy)
                {
                    respuesta = registro.Object;
                }
            }
            return respuesta;

        }

        public async Task<string?> AgregarVigente(Socio socio)
        {

            if (socio.Categoria == "ENTRENADOR") return "";

            Estacionamiento estacionamiento = new Estacionamiento() 
            { 
                Codigo = socio.Codigo,
                
                Desde = Helpers.DtoS(DesdeVigencia()),
                Hasta = Helpers.DtoS(FechaVigencia()),
                Usuario = _seteos.Usuario
            };

            var registro = await _firebase.Child(Tabla).PostAsync(estacionamiento);
            return registro.Key;
        }

        public async Task<string?> EliminarVigente(Socio socio)
        {

            string clave = "";

            if (socio.Categoria == "ENTRENADOR") return clave;

            DateTime hoy = DateTime.Now.Date;

            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(socio.Codigo).OnceAsync<Estacionamiento>();

            foreach (var registro in registros)
            {
                if (Helpers.StoD(registro.Object.Desde) <= hoy && Helpers.StoD(registro.Object.Hasta) >= hoy)
                {
                    clave = registro.Key;
                    await _firebase.Child(Tabla).Child(clave).DeleteAsync();
                }
            }
            return clave;
        }

        public async Task<string?> Limpiar(Socio socio)
        {

            string clave = "";

            if(socio.Categoria == "ENTRENADOR") return clave;

            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(socio.Codigo).OnceAsync<Estacionamiento>();

            foreach (var registro in registros)
            {
                clave = registro.Key;
                await _firebase.Child(Tabla).Child(clave).DeleteAsync();
            }
            return clave;
        }

        private DateTime FechaVigencia()
        {
            int Mes = DateTime.Now.Month;
            int Anio = DateTime.Now.Year;
            return new DateTime(Anio, Mes, 10).AddMonths(1);
        }

        private DateTime DesdeVigencia()
        {
            int Mes = DateTime.Now.Month;
            int Anio = DateTime.Now.Year;
            return new DateTime(Anio, Mes, 1);
        }
    }
}
