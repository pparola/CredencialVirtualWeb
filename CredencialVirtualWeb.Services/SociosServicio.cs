using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CredencialVirtualWeb.Shared;
using Firebase.Database;
using Firebase.Database.Query;

namespace CredencialVirtualWeb.Services
{
    public interface ISociosServicio
    {
        Task<List<Socio>> Listar();
        Task<List<SocioConKey>> ListarConKey();
        Task<Socio?> LeerXKey(string Id);
        Task<SocioConKey?> LeerConKeyXKey(string Id);
        Task<Socio?> Leer(string Codigo);
        Task<SocioConKey?> LeerConKeyXCodigo(string Codigo);
        Task<Socio?> LeerXDni(string Dni);
        Task<SocioConKey?> LeerConKeyXDni(string Dni);
        Task<string> Eliminar(string Codigo);
        Task<string> EliminarPorKey(string Key);
        Task<string> Agregar(Socio socio);
        Task<string> Modificar(Socio socio);
        Task<string> ModificarPorKey(string Key, Socio socio);
        Task verificarSocios();
        Task<string> OntenerId(string Codigo);
    }

    public class SociosServicio : ISociosServicio
    {
        private readonly Seteos _seteos;
        private readonly FirebaseClient _firebase;
        private readonly string Tabla = "Socios";
        private readonly string ClavePrimaria = "Codigo";
        private readonly string ClaveDni = "Dni";

        public SociosServicio(Seteos seteos)
        {
            _seteos = seteos;
            _firebase = new FirebaseClient(_seteos.Base, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(_seteos.Auth) });
        }

        private static void NormalizarCampos(Socio socio)
        {
            socio.Codigo = (socio.Codigo ?? string.Empty).Trim();
            socio.Nombre = (socio.Nombre ?? string.Empty).Trim().ToUpper();
            socio.Categoria = (socio.Categoria ?? string.Empty).Trim().ToUpper();
            socio.Actividad = (socio.Actividad ?? string.Empty).Trim().ToUpper();
            socio.Dni = PasswordHasher.NormalizeDni(socio.Dni);
            socio.Mail = (socio.Mail ?? string.Empty).Trim().ToLower();
            socio.Usuario = (socio.Usuario ?? string.Empty).Trim().ToLower();
            socio.Nacimiento = socio.Nacimiento ?? string.Empty;
            socio.Foto = socio.Foto ?? string.Empty;
            socio.FotoPendiente = socio.FotoPendiente ?? string.Empty;
            socio.Telefono = (socio.Telefono ?? string.Empty).Trim();
            socio.Baja = socio.Baja ?? string.Empty;
            socio.PasswordHash = socio.PasswordHash ?? string.Empty;
            socio.ActivacionToken = socio.ActivacionToken ?? string.Empty;
            socio.ActivacionTokenExpira = socio.ActivacionTokenExpira ?? string.Empty;
        }

        public async Task<List<Socio>> Listar()
        {
            var respuesta = new List<Socio>();
            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).OnceAsync<Socio>();
            foreach (var registro in registros)
            {
                if (registro.Object != null)
                {
                    respuesta.Add(registro.Object);
                }
            }
            return respuesta;
        }

        public async Task<List<SocioConKey>> ListarConKey()
        {
            var respuesta = new List<SocioConKey>();
            var registros = await _firebase.Child(Tabla).OnceAsync<Socio>();
            foreach (var registro in registros)
            {
                if (registro.Object != null)
                {
                    respuesta.Add(new SocioConKey
                    {
                        Key = registro.Key,
                        Socio = registro.Object
                    });
                }
            }
            return respuesta;
        }

        public async Task<Socio?> LeerXKey(string Id)
        {
            var item = await LeerConKeyXKey(Id);
            return item?.Socio;
        }

        public async Task<SocioConKey?> LeerConKeyXKey(string Id)
        {
            if (string.IsNullOrWhiteSpace(Id)) return null;
            var registro = await _firebase.Child(Tabla).OrderByKey().EqualTo(Id.Trim()).OnceAsync<Socio>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro?.Object == null) return null;
            return new SocioConKey { Key = xRegistro.Key, Socio = xRegistro.Object };
        }

        public async Task<Socio?> Leer(string Codigo)
        {
            var item = await LeerConKeyXCodigo(Codigo);
            return item?.Socio;
        }

        public async Task<SocioConKey?> LeerConKeyXCodigo(string Codigo)
        {
            if (string.IsNullOrWhiteSpace(Codigo)) return null;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo.Trim()).OnceAsync<Socio>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro?.Object == null) return null;
            return new SocioConKey { Key = xRegistro.Key, Socio = xRegistro.Object };
        }

        public Task verificarSocios() => Task.CompletedTask;

        public async Task<string> Agregar(Socio socio)
        {
            NormalizarCampos(socio);
            var registro = await _firebase.Child(Tabla).PostAsync(socio);
            return registro.Key;
        }

        public async Task<string> Modificar(Socio socio)
        {
            NormalizarCampos(socio);
            if (string.IsNullOrWhiteSpace(socio.Codigo)) return string.Empty;

            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(socio.Codigo).OnceAsync<Socio>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro == null) return string.Empty;

            await _firebase.Child(Tabla).Child(xRegistro.Key).PutAsync(socio);
            return xRegistro.Key;
        }

        public async Task<string> ModificarPorKey(string Key, Socio socio)
        {
            if (string.IsNullOrWhiteSpace(Key)) return string.Empty;
            NormalizarCampos(socio);
            await _firebase.Child(Tabla).Child(Key.Trim()).PutAsync(socio);
            return Key.Trim();
        }

        public async Task<string> Eliminar(string Codigo)
        {
            if (string.IsNullOrWhiteSpace(Codigo)) return string.Empty;
            var registro = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo.Trim()).OnceAsync<Socio>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro == null) return string.Empty;

            await _firebase.Child(Tabla).Child(xRegistro.Key).DeleteAsync();
            return xRegistro.Key;
        }

        public async Task<string> EliminarPorKey(string Key)
        {
            if (string.IsNullOrWhiteSpace(Key)) return string.Empty;
            await _firebase.Child(Tabla).Child(Key.Trim()).DeleteAsync();
            return Key.Trim();
        }

        public async Task<string> OntenerId(string Codigo)
        {
            if (string.IsNullOrWhiteSpace(Codigo)) return string.Empty;
            var registros = await _firebase.Child(Tabla).OrderBy(ClavePrimaria).EqualTo(Codigo.Trim()).OnceAsync<Socio>();
            var xRegistro = registros.FirstOrDefault();
            return xRegistro?.Key ?? string.Empty;
        }

        public async Task<Socio?> LeerXDni(string Dni)
        {
            var item = await LeerConKeyXDni(Dni);
            return item?.Socio;
        }

        public async Task<SocioConKey?> LeerConKeyXDni(string Dni)
        {
            var dniLimpio = PasswordHasher.NormalizeDni(Dni);
            if (string.IsNullOrWhiteSpace(dniLimpio)) return null;

            // 1. Intento directo por índice Dni
            var registro = await _firebase.Child(Tabla).OrderBy(ClaveDni).EqualTo(dniLimpio).OnceAsync<Socio>();
            var xRegistro = registro.FirstOrDefault();
            if (xRegistro?.Object != null)
            {
                return new SocioConKey { Key = xRegistro.Key, Socio = xRegistro.Object };
            }

            // 2. Fallback para DNI almacenados históricamente con puntos o espacios (ej. "22.387.265")
            var todos = await ListarConKey();
            return todos.FirstOrDefault(x =>
                string.Equals(PasswordHasher.NormalizeDni(x.Socio.Dni), dniLimpio, StringComparison.Ordinal));
        }
    }
}
