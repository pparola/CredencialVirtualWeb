# Design: backup-restore-sistema

- `Shared/Seteos.cs`: agregar `public string Perfil { get; set; } = "0";` y helper `public bool EsAdmin => Usuario != "Anonimo" && Perfil == "9";`.
- `Shared/BackupModels.cs`: `BackupSchemaVersion = 1`, `BackupMetadata`, `BackupNodeSummary`, `BackupParseResult`, `BackupRestoreMode` (`Merge` | `Replace`), `BackupNodeRestoreResult`, `BackupRestoreReport`.
- `CredencialVirtualWeb.Services/BackupSerializer.cs` (lógica pura 100% testeable con xUnit):
  - `BuildBackupFilename(DateTime now)`
  - `BuildBackupJson(JObject rootNodes, string exportedBy, DateTime exportedAt)`
  - `ParseAndValidate(string rawJson)` (soporta formato v1 con `metadata + nodes` y formato nativo crudo RTDB)
  - `CountNodeItems(JToken nodeToken)`
- `CredencialVirtualWeb.Services/BackupServicio.cs` (`IBackupServicio`):
  - `ObtenerResumenActualAsync()` / `ExportarBackupAsync(string exportedBy)` (`GET {Base}/.json?auth={Auth}`)
  - `RestaurarAsync(BackupParseResult parsed, IEnumerable<string> nodosSeleccionados, BackupRestoreMode modo, Action<string>? onProgress)` (`PATCH` para Merge, `PUT` para Replace).
- `CredencialVirtualWeb/wwwroot/index.html`: mejorar `saveAsFile` con `Blob` + `URL.createObjectURL` para soportar backups grandes (> 2 MB) sin límite de `data:` URL.
- `CredencialVirtualWeb/Pages/Backup/Index.razor` (`/backup`) + link en `Pages/Administracion.razor` + `Login.razor`/`Logout.razor` + `Program.cs` DI.
- `CredencialVirtualWeb.Tests/` (xUnit `net9.0` referenciando `Shared` y `Services`) para testear `BackupSerializer` y el flujo de `BackupServicio` con `HttpMessageHandler` simulado.
