using CredencialVirtualWeb.Shared;
using Firebase.Database;
using Firebase.Database.Query;

namespace CredencialVirtualWeb.Services
{
    public interface IActividadesServicio
    {
        public Task<Actividad?> Leer(string Codigo);
        public Task<string> Agregar(Actividad actividad);
        public Task verificarActividades();
        public Task<List<Actividad>> Listar();
        public Task<string> Eliminar(string Codigo);
        public Task<string> Modificar(Actividad actividad);

    }

    public class ActividadesServicio : IActividadesServicio
    {
        private readonly Seteos _seteos;
        private FirebaseClient _firebase;

        private readonly string Tabla = "Actividades";
        private readonly string ClavePrimaria = "Codigo";

        public ActividadesServicio(Seteos seteos)
        {
            _seteos = seteos;
            _firebase = new FirebaseClient(_seteos.Base, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(_seteos.Auth) });
        }

        public async Task<Actividad?> Leer(string Codigo)
        {
            Actividad? actividad = null;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo).OnceAsync<Actividad>();
            var xRegistro = registro.FirstOrDefault();

            if (xRegistro != null)
            {
                actividad = xRegistro.Object;
            }
            return actividad;
        }

        public async Task<string> Agregar(Actividad actividad)
        {
            actividad.Codigo = actividad.Codigo.ToUpper();
            actividad.Nombre = actividad.Nombre.ToUpper();
            var registro = await _firebase.Child(Tabla).PostAsync(actividad);
            return registro.Key;
        }

        public async Task verificarActividades()
        {
            Actividad actividad = new Actividad()
            {
                Codigo = "NINGUNA",
                Nombre = "NINGUNA ACTIVIDAD"
            };
            var registro = await Leer(actividad.Codigo);
            if (registro == null) await Agregar(actividad);

        }

        public async Task<List<Actividad>> Listar()
        {
            List<Actividad> respuesta = new List<Actividad>();

            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).OnceAsync<Actividad>();

            foreach (var registro in registros)
            {
                respuesta.Add(registro.Object);
            }
            return respuesta;
        }

        public async Task<string> Eliminar(string Codigo)
        {
            string respuesta = string.Empty;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo).OnceAsync<Actividad>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                string clave = xRegistro.Key;
                await _firebase.Child(Tabla).Child(clave).DeleteAsync();
                respuesta = clave;
            }
            return respuesta;
        }

        public async Task<string> Modificar(Actividad actividad)
        {
            actividad.Nombre = actividad.Nombre.ToUpper();
            string respuesta = string.Empty;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(actividad.Codigo).OnceAsync<Actividad>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                await _firebase.Child(Tabla).Child(xRegistro.Key).PutAsync(actividad);
                respuesta = xRegistro.Key;
            }
            return respuesta;
        }
    }
}
