using System;
using System.Collections.Generic;
using System.Linq;
using CredencialVirtualWeb.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CredencialVirtualWeb.Services
{
    public static class BackupSerializer
    {
        public const int CurrentSchemaVersion = 1;
        public const long MaxBackupFileBytes = 20 * 1024 * 1024; // 20 MB
        public const string ExcludedSecretsNode = "ConfigCorreoSecretos";

        public static string BuildBackupFilename(DateTime? now = null)
        {
            var dt = now ?? DateTime.Now;
            return $"backup-credencial-virtual-{dt:yyyy-MM-dd_HHmm}.json";
        }

        public static int CountNodeItems(JToken? token)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                return 0;
            }
            if (token is JObject obj)
            {
                return obj.Count;
            }
            if (token is JArray arr)
            {
                return arr.Count(x => x != null && x.Type != JTokenType.Null);
            }
            return 1;
        }

        public static (string Json, BackupMetadata Metadata, List<BackupNodeSummary> Nodes) BuildBackupPayload(
            JObject? rootNodes,
            string exportedBy,
            string databaseUrl,
            DateTime? exportedAt = null)
        {
            var safeNodes = new JObject();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var summaries = new List<BackupNodeSummary>();
            int total = 0;

            if (rootNodes != null)
            {
                foreach (var prop in rootNodes.Properties().OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(prop.Name)
                        || prop.Value.Type == JTokenType.Null
                        || string.Equals(prop.Name, ExcludedSecretsNode, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    int count = CountNodeItems(prop.Value);
                    safeNodes[prop.Name] = prop.Value;
                    counts[prop.Name] = count;
                    total += count;
                    summaries.Add(new BackupNodeSummary
                    {
                        Name = prop.Name,
                        Count = count,
                        IsObjectMap = prop.Value is JObject,
                        Selected = true
                    });
                }
            }

            var metadata = new BackupMetadata
            {
                App = "credencial-virtual-web",
                SchemaVersion = CurrentSchemaVersion,
                DatabaseUrl = databaseUrl ?? string.Empty,
                ExportedAt = (exportedAt ?? DateTime.UtcNow).ToString("o"),
                ExportedBy = string.IsNullOrWhiteSpace(exportedBy) ? "admin" : exportedBy.Trim(),
                Format = "credencial-v1",
                TotalRegistros = total,
                Counts = counts
            };

            var envelope = new JObject
            {
                ["metadata"] = JObject.FromObject(metadata),
                ["nodes"] = safeNodes
            };

            string json = envelope.ToString(Formatting.Indented);
            return (json, metadata, summaries);
        }

        /// <summary>
        /// Valida y parsea tanto un backup generado por la app (`metadata` + `nodes`, v1)
        /// como un export nativo directo de Firebase Realtime Database (nodos en la raíz).
        /// </summary>
        public static BackupParseResult ParseAndValidate(string? rawJson)
        {
            var result = new BackupParseResult();

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                result.Errors.Add("El archivo está vacío.");
                return result;
            }

            JToken rootToken;
            try
            {
                rootToken = JToken.Parse(rawJson);
            }
            catch (JsonException ex)
            {
                result.Errors.Add($"El archivo no contiene JSON válido: {ex.Message}");
                return result;
            }

            if (rootToken is not JObject rootObj || rootObj.Count == 0)
            {
                result.Errors.Add("El archivo JSON debe contener un objeto con al menos un nodo de base de datos.");
                return result;
            }

            JObject nodesObj;
            JToken? metaToken = null;
            JToken? nodesToken = null;
            bool isWrappedV1 = rootObj.TryGetValue("metadata", out metaToken)
                && rootObj.TryGetValue("nodes", out nodesToken);

            if (isWrappedV1)
            {
                if (metaToken is not JObject metaObj)
                {
                    result.Errors.Add("La sección 'metadata' del backup tiene un formato inválido.");
                    return result;
                }
                int version = metaObj["SchemaVersion"]?.Value<int?>()
                    ?? metaObj["schemaVersion"]?.Value<int?>()
                    ?? 0;
                if (version != CurrentSchemaVersion)
                {
                    result.Errors.Add($"Versión de esquema de backup no soportada ({version}). Se esperaba versión {CurrentSchemaVersion}.");
                    return result;
                }
                if (nodesToken is not JObject parsedNodes)
                {
                    result.Errors.Add("La sección 'nodes' del backup debe ser un objeto JSON.");
                    return result;
                }

                nodesObj = parsedNodes;
                result.Metadata = new BackupMetadata
                {
                    App = metaObj["App"]?.Value<string>() ?? metaObj["app"]?.Value<string>() ?? "credencial-virtual-web",
                    SchemaVersion = version,
                    DatabaseUrl = metaObj["DatabaseUrl"]?.Value<string>() ?? metaObj["databaseUrl"]?.Value<string>() ?? string.Empty,
                    ExportedAt = metaObj["ExportedAt"]?.Value<string>() ?? metaObj["exportedAt"]?.Value<string>() ?? string.Empty,
                    ExportedBy = metaObj["ExportedBy"]?.Value<string>() ?? metaObj["exportedBy"]?.Value<string>() ?? string.Empty,
                    Format = "credencial-v1"
                };
            }
            else
            {
                // Formato nativo de exportación de consola de Firebase RTDB
                nodesObj = rootObj;
                result.Metadata = new BackupMetadata
                {
                    App = "firebase-rtdb-export",
                    SchemaVersion = CurrentSchemaVersion,
                    Format = "firebase-rtdb-raw",
                    ExportedAt = string.Empty,
                    ExportedBy = "Consola Firebase RTDB"
                };
            }

            int total = 0;
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var prop in nodesObj.Properties().OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(prop.Name) || prop.Value.Type == JTokenType.Null)
                {
                    continue;
                }

                // Firebase RTDB no permite ., $, #, [, ], / en claves de nodos raíz
                if (prop.Name.IndexOfAny(new[] { '.', '$', '#', '[', ']', '/' }) >= 0)
                {
                    result.Errors.Add($"Nombre de nodo inválido para Firebase Realtime Database: '{prop.Name}'.");
                    continue;
                }

                int count = CountNodeItems(prop.Value);
                counts[prop.Name] = count;
                total += count;
                result.Nodes.Add(new BackupNodeSummary
                {
                    Name = prop.Name,
                    Count = count,
                    IsObjectMap = prop.Value is JObject,
                    Selected = true
                });
                result.RawNodeJsonMap[prop.Name] = prop.Value.ToString(Formatting.None);
            }

            if (result.Errors.Count > 0)
            {
                return result;
            }

            if (result.Nodes.Count == 0)
            {
                result.Errors.Add("El archivo no contiene nodos con datos para restaurar.");
                return result;
            }

            result.TotalRegistros = total;
            result.Metadata.TotalRegistros = total;
            result.Metadata.Counts = counts;
            result.Valid = true;
            return result;
        }
    }
}
