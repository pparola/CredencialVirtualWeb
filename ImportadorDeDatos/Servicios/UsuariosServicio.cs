using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CredencialVirtualWeb.Shared;
using Firebase.Database;
using Firebase.Database.Query;

namespace ImportadorDeDatos.Servicios
{
    public interface IUsuariosServicio
    {
        public Task<Usuario?> Leer(string Email);
        public Task<List<Usuario>> Listar();
        public Task<string> Agregar(Usuario usuario);
        public Task<string> Eliminar(string Email);
        public Task<string> Modificar(Usuario usuario);
        public Task verificarUsuarioAdmin();
    }

    public class UsuariosServicio : IUsuariosServicio
    {
        private readonly Seteos _seteos;
        private FirebaseClient _firebase;

        private readonly string Tabla = "Usuarios";
        private readonly string ClavePrimaria = "Codigo";


        public UsuariosServicio(Seteos seteos)
        {
            _seteos = seteos;
            _firebase = new FirebaseClient(_seteos.Base, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(_seteos.Auth) });
        }


        public async Task verificarUsuarioAdmin()
        {
            if (string.IsNullOrWhiteSpace(_seteos.AdminSeedEmail) || string.IsNullOrWhiteSpace(_seteos.AdminSeedPassword))
            {
                return;
            }

            Usuario usuario = new Usuario()
            {
                Codigo = _seteos.AdminSeedEmail.Trim(),
                Nombre = "ADMINISTRADOR",
                Password = _seteos.AdminSeedPassword,
                Perfil = "9"
            };

            var registro = await Leer(usuario.Codigo);
            if (registro == null)
            {
                await Agregar(usuario);
            }
        }


        public async Task<string> Agregar(Usuario usuario)
        {
            var registro = await _firebase.Child(Tabla).PostAsync(usuario);
            return registro.Key;
        }

        public async Task<string> Modificar(Usuario usuario)
        {
            usuario.Nombre = usuario.Nombre.ToUpper();
            string respuesta = string.Empty;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(usuario.Codigo).OnceAsync<Usuario>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                await _firebase.Child(Tabla).Child(xRegistro.Key).PutAsync(usuario);
                respuesta = xRegistro.Key;
            }
            return respuesta;
        }



        public async Task<string> Eliminar(string Email)
        {
            string respuesta = string.Empty;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Email).OnceAsync<Usuario>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                string clave = xRegistro.Key;
                await _firebase.Child(Tabla).Child(clave).DeleteAsync();
                respuesta = clave;
            }
            return respuesta;
        }



        public async Task<Usuario?> Leer(string Email)
        {
            Usuario? usuario = null;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Email).OnceAsync<Usuario>();
            var xRegistro = registro.FirstOrDefault();

            if (xRegistro != null)
            {
                usuario = xRegistro.Object;
            }
            return usuario;
        }


        public async Task<List<Usuario>> Listar()
        {
            List<Usuario> usuarios = new List<Usuario>();

            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).OnceAsync<Usuario>();

            foreach (var registro in registros)
            {
                usuarios.Add(registro.Object);
            }
            return usuarios;
        }

    }



}
