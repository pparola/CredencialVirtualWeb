using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using CredencialVirtualWeb.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CredencialVirtualWeb.Services
{
    public class MailApiResult
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = string.Empty;
        public string MaskedEmail { get; set; } = string.Empty;
    }

    public class MailConfigStatus
    {
        public bool Configurado { get; set; }
        public bool Habilitado { get; set; } = true;
        public string GmailUser { get; set; } = string.Empty;
        public string GmailAppPasswordMasked { get; set; } = string.Empty;
        public string RemitenteNombre { get; set; } = "Club Vicentinos";
        public string SmtpHost { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 465;
        public string Fuente { get; set; } = "ninguno";
        public string UpdatedAt { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public interface IMailServicio
    {
        Task<MailApiResult> EnviarActivacionAsync(string socioKey, string token, string appBaseUrl);
        Task<MailApiResult> EnviarBienvenidaAsync(string socioKey, string appBaseUrl);
        Task<(bool Ok, MailConfigStatus? Config, string Error)> ObtenerConfiguracionAsync();
        Task<MailApiResult> GuardarConfiguracionAsync(string gmailUser, string gmailAppPassword, string remitenteNombre, bool habilitado);
        Task<MailApiResult> ProbarEnvioAsync(string destinatario, string gmailUser, string gmailAppPassword, string remitenteNombre);
    }

    public class MailServicio : IMailServicio
    {
        private readonly HttpClient _http;
        private readonly Seteos _seteos;

        public MailServicio(HttpClient http, Seteos seteos)
        {
            _http = http;
            _seteos = seteos;
        }

        public static string ResolveEndpointUrl(Uri? baseAddress, string subPath, string? directFunctionBaseUrl = null)
        {
            var cleanSub = "/" + (subPath ?? string.Empty).TrimStart('/');
            var cleanDirect = (directFunctionBaseUrl ?? string.Empty).TrimEnd('/');
            if (!string.IsNullOrWhiteSpace(cleanDirect) && baseAddress != null && (baseAddress.IsLoopback
                || string.Equals(baseAddress.Host, "localhost", StringComparison.OrdinalIgnoreCase)
                || string.Equals(baseAddress.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)))
            {
                return cleanDirect + cleanSub;
            }
            return "/api/mail" + cleanSub;
        }

        private string BuildUrl(string subPath) => ResolveEndpointUrl(_http.BaseAddress, subPath, _seteos.MailApiDirectUrl);

        private void AddAdminHeaders(HttpRequestMessage req)
        {
            req.Headers.TryAddWithoutValidation("X-Admin-Email", _seteos.Usuario ?? string.Empty);
            req.Headers.TryAddWithoutValidation("X-Admin-Password", _seteos.AdminPassword ?? string.Empty);
        }

        private static MailApiResult ParseApiResponse(bool isSuccess, int statusCode, string body)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{"))
                {
                    var obj = JObject.Parse(body);
                    return new MailApiResult
                    {
                        Ok = isSuccess && (obj["ok"]?.Value<bool>() ?? true),
                        Message = obj["message"]?.Value<string>()
                                  ?? obj["error"]?.Value<string>()
                                  ?? (isSuccess ? "Operación completada." : $"HTTP {statusCode}"),
                        MaskedEmail = obj["maskedEmail"]?.Value<string>() ?? string.Empty
                    };
                }
            }
            catch
            {
                // fallback below
            }

            if (statusCode == 404 || (body != null && body.Contains("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase)))
            {
                return new MailApiResult
                {
                    Ok = false,
                    Message = "El servicio de correo (/api/mail) todavía no está desplegado en Firebase Functions."
                };
            }

            return new MailApiResult
            {
                Ok = isSuccess,
                Message = isSuccess ? "Operación completada." : $"Error HTTP {statusCode}: {body}"
            };
        }

        public async Task<MailApiResult> EnviarActivacionAsync(string socioKey, string token, string appBaseUrl)
        {
            try
            {
                var payload = JsonConvert.SerializeObject(new
                {
                    socioKey = socioKey ?? string.Empty,
                    token = token ?? string.Empty,
                    appBaseUrl = (appBaseUrl ?? string.Empty).TrimEnd('/')
                });

                using var req = new HttpRequestMessage(HttpMethod.Post, BuildUrl("/enviar-activacion"))
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                using var res = await _http.SendAsync(req);
                var body = await res.Content.ReadAsStringAsync();
                return ParseApiResponse(res.IsSuccessStatusCode, (int)res.StatusCode, body);
            }
            catch (Exception ex)
            {
                return new MailApiResult { Ok = false, Message = "No se pudo contactar al servicio de correo: " + ex.Message };
            }
        }

        public async Task<MailApiResult> EnviarBienvenidaAsync(string socioKey, string appBaseUrl)
        {
            try
            {
                var payload = JsonConvert.SerializeObject(new
                {
                    socioKey = socioKey ?? string.Empty,
                    appBaseUrl = (appBaseUrl ?? string.Empty).TrimEnd('/')
                });

                using var req = new HttpRequestMessage(HttpMethod.Post, BuildUrl("/enviar-bienvenida"))
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                AddAdminHeaders(req);

                using var res = await _http.SendAsync(req);
                var body = await res.Content.ReadAsStringAsync();
                return ParseApiResponse(res.IsSuccessStatusCode, (int)res.StatusCode, body);
            }
            catch (Exception ex)
            {
                return new MailApiResult { Ok = false, Message = "No se pudo contactar al servicio de correo: " + ex.Message };
            }
        }

        public async Task<(bool Ok, MailConfigStatus? Config, string Error)> ObtenerConfiguracionAsync()
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, BuildUrl("/config"));
                AddAdminHeaders(req);

                using var res = await _http.SendAsync(req);
                var body = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode)
                {
                    var parsed = ParseApiResponse(false, (int)res.StatusCode, body);
                    return (false, null, parsed.Message);
                }

                var obj = JObject.Parse(body);
                var cfg = new MailConfigStatus
                {
                    Configurado = obj["configurado"]?.Value<bool>() ?? false,
                    Habilitado = obj["habilitado"]?.Value<bool>() ?? true,
                    GmailUser = obj["gmailUser"]?.Value<string>() ?? string.Empty,
                    GmailAppPasswordMasked = obj["gmailAppPasswordMasked"]?.Value<string>() ?? string.Empty,
                    RemitenteNombre = obj["remitenteNombre"]?.Value<string>() ?? "Club Vicentinos",
                    SmtpHost = obj["smtpHost"]?.Value<string>() ?? "smtp.gmail.com",
                    SmtpPort = obj["smtpPort"]?.Value<int>() ?? 465,
                    Fuente = obj["fuente"]?.Value<string>() ?? "ninguno",
                    UpdatedAt = obj["updatedAt"]?.Value<string>() ?? string.Empty,
                    UpdatedBy = obj["updatedBy"]?.Value<string>() ?? string.Empty
                };
                return (true, cfg, string.Empty);
            }
            catch (Exception ex)
            {
                return (false, null, "No se pudo leer la configuración de correo: " + ex.Message);
            }
        }

        public async Task<MailApiResult> GuardarConfiguracionAsync(
            string gmailUser,
            string gmailAppPassword,
            string remitenteNombre,
            bool habilitado)
        {
            try
            {
                var payload = JsonConvert.SerializeObject(new
                {
                    gmailUser = (gmailUser ?? string.Empty).Trim(),
                    gmailAppPassword = (gmailAppPassword ?? string.Empty).Trim(),
                    remitenteNombre = (remitenteNombre ?? string.Empty).Trim(),
                    habilitado
                });

                using var req = new HttpRequestMessage(HttpMethod.Put, BuildUrl("/config"))
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                AddAdminHeaders(req);

                using var res = await _http.SendAsync(req);
                var body = await res.Content.ReadAsStringAsync();
                return ParseApiResponse(res.IsSuccessStatusCode, (int)res.StatusCode, body);
            }
            catch (Exception ex)
            {
                return new MailApiResult { Ok = false, Message = "No se pudo guardar la configuración: " + ex.Message };
            }
        }

        public async Task<MailApiResult> ProbarEnvioAsync(
            string destinatario,
            string gmailUser,
            string gmailAppPassword,
            string remitenteNombre)
        {
            try
            {
                var payload = JsonConvert.SerializeObject(new
                {
                    destinatario = (destinatario ?? string.Empty).Trim(),
                    gmailUser = (gmailUser ?? string.Empty).Trim(),
                    gmailAppPassword = (gmailAppPassword ?? string.Empty).Trim(),
                    remitenteNombre = (remitenteNombre ?? string.Empty).Trim()
                });

                using var req = new HttpRequestMessage(HttpMethod.Post, BuildUrl("/test"))
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                AddAdminHeaders(req);

                using var res = await _http.SendAsync(req);
                var body = await res.Content.ReadAsStringAsync();
                return ParseApiResponse(res.IsSuccessStatusCode, (int)res.StatusCode, body);
            }
            catch (Exception ex)
            {
                return new MailApiResult { Ok = false, Message = "No se pudo enviar el correo de prueba: " + ex.Message };
            }
        }
    }
}
