# Tasks: backup-restore-sistema

- [x] Actualizar `Shared/Seteos.cs` (`Perfil`, `EsAdmin`), crear `Shared/BackupModels.cs` y agregar exclusión `backup-credencial-virtual-*.json` en `.gitignore`.
- [x] Implementar `CredencialVirtualWeb.Services/BackupSerializer.cs` y `CredencialVirtualWeb.Services/BackupServicio.cs`, y registrar `IBackupServicio` en `Program.cs`.
- [x] Actualizar `Login.razor`, `Logout.razor`, `Administracion.razor`, mejorar `saveAsFile` en `wwwroot/index.html` y crear `Pages/Backup/Index.razor` (`/backup`).
- [x] Crear proyecto de pruebas unitarias `CredencialVirtualWeb.Tests` (xUnit) cubriendo `BackupSerializer` y `BackupServicio` (Export, Parse v1/RTDB crudo, Merge PATCH, Replace PUT, errores).
- [x] Ejecutar `dotnet test` y `dotnet build -c Release` y redactar `verify-report.md`.
