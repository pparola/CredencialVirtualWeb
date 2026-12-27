using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using CredencialVirtualWeb.Shared;
using Newtonsoft.Json.Linq;

namespace CredencialVirtualWeb.Services
{
    public interface IBackupServicio
    {
        Task<List<BackupNodeSummary>> ObtenerResumenActualAsync();
        Task<BackupExportResult> ExportarBackupAsync(string exportedBy);
        Task<BackupRestoreReport> RestaurarAsync(
            BackupParseResult parsed,
            IEnumerable<string> nodosSeleccionados,
            BackupRestoreMode modo = BackupRestoreMode.Merge,
            Action<string>? onProgress = null);
    }

    public class BackupServicio : IBackupServicio
    {
        private readonly Seteos _seteos;
        private readonly HttpClient _http;

        public BackupServicio(Seteos seteos, HttpClient? httpClient = null)
        {
            _seteos = seteos;
            _http = httpClient ?? new HttpClient();
        }

        private string BuildRtdbUrl(string? nodePath = null)
        {
            var baseUrl = (_seteos.Base ?? string.Empty).TrimEnd('/');
            var auth = Uri.EscapeDataString(_seteos.Auth ?? string.Empty);
            if (string.IsNullOrWhiteSpace(nodePath))
            {
                return $"{baseUrl}/.json?auth={auth}";
            }
            var encodedNode = Uri.EscapeDataString(nodePath.Trim('/'));
            return $"{baseUrl}/{encodedNode}.json?auth={auth}";
        }

        private async Task<JObject> FetchRootNodesAsync()
        {
            var url = BuildRtdbUrl();
            using var response = await _http.GetAsync(url);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Error al leer Firebase Realtime Database (HTTP {(int)response.StatusCode}): {body}");
            }

            if (string.IsNullOrWhiteSpace(body) || body.Trim().Equals("null", StringComparison.OrdinalIgnoreCase))
            {
                return new JObject();
            }

            var token = JToken.Parse(body);
            if (token is not JObject rootObj)
            {
                throw new InvalidOperationException("La raíz de Firebase Realtime Database no devolvió un objeto JSON.");
            }
            return rootObj;
        }

        public async Task<List<BackupNodeSummary>> ObtenerResumenActualAsync()
        {
            var root = await FetchRootNodesAsync();
            var (_, _, summaries) = BackupSerializer.BuildBackupPayload(root, _seteos.Usuario, _seteos.Base);
            return summaries;
        }

        public async Task<BackupExportResult> ExportarBackupAsync(string exportedBy)
        {
            var root = await FetchRootNodesAsync();
            var now = DateTime.Now;
            var (json, metadata, summaries) = BackupSerializer.BuildBackupPayload(
                root,
                string.IsNullOrWhiteSpace(exportedBy) ? _seteos.Usuario : exportedBy,
                _seteos.Base,
                now.ToUniversalTime());

            return new BackupExportResult
            {
                FileName = BackupSerializer.BuildBackupFilename(now),
                JsonContent = json,
                Bytes = Encoding.UTF8.GetBytes(json),
                Metadata = metadata,
                Nodes = summaries
            };
        }

        public async Task<BackupRestoreReport> RestaurarAsync(
            BackupParseResult parsed,
            IEnumerable<string> nodosSeleccionados,
            BackupRestoreMode modo = BackupRestoreMode.Merge,
            Action<string>? onProgress = null)
        {
            if (parsed == null || !parsed.Valid)
            {
                throw new ArgumentException("El archivo de backup no es válido.");
            }

            var selectedSet = new HashSet<string>(
                (nodosSeleccionados ?? Enumerable.Empty<string>()).Where(n => !string.IsNullOrWhiteSpace(n)),
                StringComparer.Ordinal);

            if (selectedSet.Count == 0)
            {
                throw new ArgumentException("Seleccioná al menos un nodo para restaurar.");
            }

            var report = new BackupRestoreReport
            {
                Mode = modo,
                Success = true
            };

            var nodesToProcess = parsed.Nodes.Where(n => selectedSet.Contains(n.Name)).ToList();

            foreach (var node in nodesToProcess)
            {
                if (!parsed.RawNodeJsonMap.TryGetValue(node.Name, out var nodeJson))
                {
                    continue;
                }

                // Firebase RTDB solo admite PATCH sobre objetos JSON; para arreglos/escalares se usa PUT
                bool usePatch = modo == BackupRestoreMode.Merge && node.IsObjectMap;
                var httpMethod = usePatch ? HttpMethod.Patch : HttpMethod.Put;
                var methodName = usePatch ? "PATCH" : "PUT";

                onProgress?.Invoke($"Restaurando nodo '{node.Name}' ({node.Count} registros) vía {methodName}...");

                var nodeResult = new BackupNodeRestoreResult
                {
                    NodeName = node.Name,
                    Count = node.Count,
                    MethodUsed = methodName
                };

                try
                {
                    var url = BuildRtdbUrl(node.Name);
                    using var request = new HttpRequestMessage(httpMethod, url)
                    {
                        Content = new StringContent(nodeJson, Encoding.UTF8, "application/json")
                    };
                    using var response = await _http.SendAsync(request);

                    if (response.IsSuccessStatusCode)
                    {
                        nodeResult.Success = true;
                        nodeResult.Message = $"Restaurado correctamente ({node.Count} registros).";
                        report.TotalRegistrosRestaurados += node.Count;
                    }
                    else
                    {
                        var errBody = await response.Content.ReadAsStringAsync();
                        nodeResult.Success = false;
                        nodeResult.Message = $"HTTP {(int)response.StatusCode}: {errBody}";
                        report.Success = false;
                    }
                }
                catch (Exception ex)
                {
                    nodeResult.Success = false;
                    nodeResult.Message = ex.Message;
                    report.Success = false;
                }

                report.Results.Add(nodeResult);
                report.TotalNodosProcesados++;
            }

            return report;
        }
    }
}
