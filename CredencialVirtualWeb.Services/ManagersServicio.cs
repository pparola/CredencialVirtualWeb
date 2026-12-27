using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CredencialVirtualWeb.Shared;
using Firebase.Database;
using Firebase.Database.Query;

namespace CredencialVirtualWeb.Services
{
    public interface IManagersServicio
    {
        public Task<Manager?> Leer(string Email);
        public Task<List<Manager>> Listar();
        public Task<string> Agregar(Manager manager);
        public Task<string> Eliminar(string Email);
        public Task<string> Modificar(Manager manager);

        public Task verificarManagerAdmin();

    }

    public class ManagersServicio : IManagersServicio
    {

        private readonly Seteos _seteos;
        private FirebaseClient _firebase;

        private readonly string Tabla = "Managers";
        private readonly string ClavePrimaria = "Mail";

        public ManagersServicio(Seteos seteos)
        {
            _seteos = seteos;
            _firebase = new FirebaseClient(_seteos.Base, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(_seteos.Auth) });
        }


        public async Task verificarManagerAdmin()
        {
            if (string.IsNullOrWhiteSpace(_seteos.AdminSeedEmail) || string.IsNullOrWhiteSpace(_seteos.AdminSeedPassword))
            {
                return;
            }

            Manager manager = new Manager()
            {
                Mail = _seteos.AdminSeedEmail.Trim(),
                Nombre = "ADMINISTRADOR",
                Password = _seteos.AdminSeedPassword,
            };

            var registro = await Leer(manager.Mail);
            if (registro == null)
            {
                await Agregar(manager);
            }
        }


        public async Task<List<Manager>> Listar()
        {
            List<Manager> managers = new List<Manager>();
            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).OnceAsync<Manager>();
            foreach (var registro in registros)
            {
                managers.Add(registro.Object);
            }
            return managers;
        }


        public async Task<Manager?> Leer(string Email)
        {
            Manager? manager = null;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Email).OnceAsync<Manager>();
            var xRegistro = registro.FirstOrDefault();

            if (xRegistro != null)
            {
                manager = xRegistro.Object;
            }
            return manager;
        }



        public async Task<string> Agregar(Manager manager)
        {
            manager.Mail = manager.Mail.ToLower(); 
            manager.Nombre = manager.Nombre.ToUpper();
            var registro = await _firebase.Child(Tabla).PostAsync(manager);
            return registro.Key;
        }

        public async Task<string> Eliminar(string Email)
        {
            string respuesta = string.Empty;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Email).OnceAsync<Manager>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                string clave = xRegistro.Key;
                await _firebase.Child(Tabla).Child(clave).DeleteAsync();
                respuesta = clave;
            }
            return respuesta;
        }

        public async Task<string> Modificar(Manager manager)
        {
            manager.Mail = manager.Mail.ToLower();
            manager.Nombre = manager.Nombre.ToUpper();
            string respuesta = string.Empty;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(manager.Mail).OnceAsync<Manager>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro != null)
            {
                await _firebase.Child(Tabla).Child(xRegistro.Key).PutAsync(manager);
                respuesta = xRegistro.Key;
            }
            return respuesta;
        }
    }
}
