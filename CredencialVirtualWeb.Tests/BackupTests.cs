using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CredencialVirtualWeb.Services;
using CredencialVirtualWeb.Shared;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CredencialVirtualWeb.Tests
{
    public class BackupTests
    {
        private class StubHttpHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
            public List<(HttpMethod Method, string Url, string Body)> Requests { get; } = new();

            public StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                _responder = responder;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var body = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : string.Empty;
                Requests.Add((request.Method, request.RequestUri?.ToString() ?? string.Empty, body));
                return _responder(request);
            }
        }

        [Fact]
        public void BuildBackupPayload_Y_ParseV1_PreservaClavesYConteosDinamicos()
        {
            var root = JObject.Parse(@"{
                ""Socios"": { ""-Nabc1"": { ""Codigo"": ""58"", ""Nombre"": ""PABLO"" }, ""-Nabc2"": { ""Codigo"": ""59"", ""Nombre"": ""ANA"" } },
                ""Actividades"": { ""-Nact1"": { ""Codigo"": ""RUGBY"" } },
                ""NuevaColeccionFutura"": { ""k1"": { ""dato"": 123 } }
            }");

            var (json, meta, summaries) = BackupSerializer.BuildBackupPayload(
                root,
                "admin@club.example",
                "https://mi-club-default-rtdb.firebaseio.com/",
                new DateTime(2026, 12, 26, 22, 0, 0, DateTimeKind.Utc));

            Assert.Equal(1, meta.SchemaVersion);
            Assert.Equal(4, meta.TotalRegistros);
            Assert.Equal(3, summaries.Count);

            var parsed = BackupSerializer.ParseAndValidate(json);
            Assert.True(parsed.Valid);
            Assert.Equal("credencial-v1", parsed.Metadata.Format);
            Assert.Equal(4, parsed.TotalRegistros);
            Assert.Contains("-Nabc1", parsed.RawNodeJsonMap["Socios"]);
            Assert.True(parsed.RawNodeJsonMap.ContainsKey("NuevaColeccionFutura"));
        }

        [Fact]
        public void ParseAndValidate_AceptaExportNativoCrudoDeFirebaseRTDB()
        {
            var rawRtdb = @"{
                ""Actividades"": { ""-Na1"": { ""Nombre"": ""Rugby"" } },
                ""Socios"": { ""-Ns1"": { ""Codigo"": ""1"" }, ""-Ns2"": { ""Codigo"": ""2"" } }
            }";

            var parsed = BackupSerializer.ParseAndValidate(rawRtdb);
            Assert.True(parsed.Valid);
            Assert.Equal("firebase-rtdb-raw", parsed.Metadata.Format);
            Assert.Equal(2, parsed.Nodes.Count);
            Assert.Equal(3, parsed.TotalRegistros);
        }

        [Fact]
        public void ParseAndValidate_RechazaJsonInvalidoVersionNoSoportadaYClavesInvalidas()
        {
            Assert.False(BackupSerializer.ParseAndValidate("").Valid);
            Assert.False(BackupSerializer.ParseAndValidate("{ roto").Valid);
            Assert.False(BackupSerializer.ParseAndValidate(@"{ ""metadata"": { ""SchemaVersion"": 99 }, ""nodes"": { ""Socios"": {} } }").Valid);
            Assert.False(BackupSerializer.ParseAndValidate(@"{ ""Nodo$Invalido"": { ""a"": 1 } }").Valid);
        }

        [Fact]
        public void Seteos_EsAdmin_SoloEsTrueParaPerfilesAdministracionYSuperUsuario()
        {
            var s = new Seteos();
            Assert.False(s.EsAdmin);

            s.Usuario = "socio@club.com";
            s.Perfil = "0";
            Assert.False(s.EsAdmin);

            s.Usuario = "manager@club.com";
            s.Perfil = "7";
            Assert.False(s.EsAdmin);

            s.Usuario = "operador@club.example";
            s.Perfil = "8";
            Assert.True(s.EsAdmin);

            s.Usuario = "admin@club.example";
            s.Perfil = "9";
            Assert.True(s.EsAdmin);
        }

        [Fact]
        public async Task BackupServicio_ExportaDinamico_Y_RestauraEnModoMergeYReplace()
        {
            var seteos = new Seteos
            {
                Base = "https://example-rtdb.firebaseio.com/",
                Auth = "test-secret",
                Usuario = "admin@club.example",
                Perfil = "9"
            };

            var rtdbPayload = @"{
                ""Actividades"": { ""-Na1"": { ""Nombre"": ""Rugby"" } },
                ""Socios"": { ""-Ns1"": { ""Codigo"": ""100"" } }
            }";

            var handler = new StubHttpHandler(req =>
            {
                if (req.Method == HttpMethod.Get)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(rtdbPayload, Encoding.UTF8, "application/json")
                    };
                }
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
            });

            var servicio = new BackupServicio(seteos, new HttpClient(handler));

            var exported = await servicio.ExportarBackupAsync("admin@club.example");
            Assert.StartsWith("backup-credencial-virtual-", exported.FileName);
            Assert.Equal(2, exported.Metadata.TotalRegistros);
            Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);

            var parsed = BackupSerializer.ParseAndValidate(exported.JsonContent);
            Assert.True(parsed.Valid);

            // Restaurar solo Socios en modo Merge -> PATCH
            handler.Requests.Clear();
            var mergeReport = await servicio.RestaurarAsync(parsed, new[] { "Socios" }, BackupRestoreMode.Merge);
            Assert.True(mergeReport.Success);
            Assert.Equal(1, mergeReport.TotalNodosProcesados);
            Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Patch, handler.Requests[0].Method);
            Assert.Contains("/Socios.json?auth=test-secret", handler.Requests[0].Url);

            // Restaurar Actividades en modo Replace -> PUT
            handler.Requests.Clear();
            var replaceReport = await servicio.RestaurarAsync(parsed, new[] { "Actividades" }, BackupRestoreMode.Replace);
            Assert.True(replaceReport.Success);
            Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Put, handler.Requests[0].Method);
            Assert.Contains("/Actividades.json?auth=test-secret", handler.Requests[0].Url);
        }

        [Fact]
        public async Task BackupServicio_ReportaFalloHttpPorNodoSinOcultarErrores()
        {
            var seteos = new Seteos { Base = "https://example-rtdb.firebaseio.com/", Auth = "bad" };
            var handler = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("{\"error\":\"Permission denied\"}", Encoding.UTF8, "application/json")
            });

            var servicio = new BackupServicio(seteos, new HttpClient(handler));
            var parsed = BackupSerializer.ParseAndValidate(@"{ ""Socios"": { ""-Ns1"": { ""Codigo"": ""1"" } } }");

            var report = await servicio.RestaurarAsync(parsed, new[] { "Socios" }, BackupRestoreMode.Merge);
            Assert.False(report.Success);
            Assert.Single(report.Results);
            Assert.False(report.Results[0].Success);
            Assert.Contains("401", report.Results[0].Message);
        }
    }
}
