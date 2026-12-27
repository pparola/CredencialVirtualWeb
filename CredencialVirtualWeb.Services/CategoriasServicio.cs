using CredencialVirtualWeb.Shared;
using Firebase.Database;
using Firebase.Database.Query;

namespace CredencialVirtualWeb.Services
{
    public interface ICategoriasServicio
    {
        public Task<Categoria?> Leer(string Codigo);
        public Task verificarCategorias();
        public Task<List<Categoria>> Listar();
        public Task<string> Agregar(Categoria categoria);
        public Task<string> Eliminar(string Codigo);
        public Task<string> Modificar(Categoria categoria);

    }

    public class CategoriasServicio : ICategoriasServicio
    {
        private readonly Seteos _seteos;
        private FirebaseClient _firebase;

        private readonly string Tabla = "Categorias";
        private readonly string ClavePrimaria = "Codigo";

        public CategoriasServicio(Seteos seteos)
        {
            _seteos = seteos;
            _firebase = new FirebaseClient(_seteos.Base, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(_seteos.Auth) });
        }

        public async Task<Categoria?> Leer(string Codigo)
        {
            Categoria? categoria = null;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo).OnceAsync<Categoria>();
            var xRegistro = registro.FirstOrDefault();

            if (xRegistro != null)
            {
                categoria = xRegistro.Object;
            }
            return categoria;
        }

        public async Task<string> Agregar(Categoria categoria)
        {
            categoria.Nombre = categoria.Nombre.ToUpper();
            var registro = await _firebase.Child(Tabla).PostAsync(categoria);
            return registro.Key;
        }

        public async Task verificarCategorias()
        {
            Categoria categoria = new Categoria()
            {
                Codigo = "ACTIVO",
                Nombre = "SOCIO ACTIVO",
                PuedeEstacionar = true
            };
            var registro = await Leer(categoria.Codigo);
            if (registro == null) await Agregar(categoria);

        }

        public async Task<List<Categoria>> Listar()
        {
            List<Categoria> respuesta = new List<Categoria>();

            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).OnceAsync<Categoria>();

            foreach (var registro in registros)
            {
                respuesta.Add(registro.Object);
            }
            return respuesta;
        }

        public async Task<string> Eliminar(string Codigo)
        {
            string respuesta = string.Empty;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo).OnceAsync<Categoria>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                string clave = xRegistro.Key;
                await _firebase.Child(Tabla).Child(clave).DeleteAsync();
                respuesta = clave;
            }
            return respuesta;
        }

        public async Task<string> Modificar(Categoria categoria)
        {
            categoria.Nombre = categoria.Nombre.ToUpper();
            string respuesta = string.Empty;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(categoria.Codigo).OnceAsync<Categoria>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                await _firebase.Child(Tabla).Child(xRegistro.Key).PutAsync(categoria);
                respuesta = xRegistro.Key;
            }
            return respuesta;
        }
    }
}
