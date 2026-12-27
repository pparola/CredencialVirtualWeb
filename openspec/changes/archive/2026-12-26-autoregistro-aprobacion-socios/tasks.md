# Tasks: autoregistro-aprobacion-socios

- [x] Extender `Shared/Socio.cs`, `Shared/Seteos.cs`, crear `PasswordHasher.cs` y `SocioAprobacionRules.cs`, agregar operaciones por `Key` en `SociosServicio.cs`, excluir `ConfigCorreoSecretos` en `BackupSerializer.cs`, y crear `MailServicio.cs` (registrado `AddScoped` en `Program.cs`).
- [x] Crear Cloud Function `functions/` (`package.json`, `index.js`) con Nodemailer Gmail SMTP + endpoints `/api/mail/**` y configurar `firebase.json`.
- [x] Implementar pantallas públicas: `Pages/Ingreso.razor`, `Pages/ActivarCuenta.razor`, `Pages/MiFoto.razor`, actualizar `Pages/Index.razor` y `Shared/NavMenu.razor`.
- [x] Implementar pantallas admin (roles 8/9): `Pages/Socios/Aprobaciones.razor`, `Pages/Admin/Correo.razor`, actualizar `Pages/Administracion.razor` y `Pages/Login.razor`.
- [x] Crear tests unitarios (`SocioAuthAndApprovalTests.cs`), verificar `dotnet test`, `dotnet build -c Release`, sintaxis `node --check functions/index.js`, y escribir `verify-report.md`.
