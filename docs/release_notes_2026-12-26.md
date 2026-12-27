# Release Notes 2026-12-26

## Módulo de Backup y Restauración de Firebase Realtime Database (`/backup`)

- **Resumen de contexto:** Cierre del cambio archivado `backup-restore-sistema` incorporando respaldo dinámico completo y restauración segura de Firebase Realtime Database directamente desde la web en `CredencialVirtualWeb` (.NET 6 Blazor WebAssembly).
- **Cambios principales:**
  - **Control de acceso exclusivo Administración (`Perfil == "8"`) y SuperUsuario (`Perfil == "9"`):** propiedad `Perfil` y helper `EsAdmin` en `Shared/Seteos.cs`, persistencia al loguear/desloguear (`Login.razor`, `Logout.razor`), acceso directo en `Administracion.razor` y guarda en `/backup`.
  - **Serializador y servicio RTDB (`Shared/BackupModels.cs`, `CredencialVirtualWeb.Services/BackupSerializer.cs`, `BackupServicio.cs`, registrado como `AddScoped` en `Program.cs`):** exportación dinámica completa (`GET /.json`) preservando Firebase push-keys en formato `metadata + nodes`, validación compatible tanto con formato v1 como con exports nativos crudos de Firebase RTDB, y restauración selectiva por nodo en modo **Merge (`PATCH`)** o **Reemplazar (`PUT`)**.
  - **Pantalla `/backup` (`CredencialVirtualWeb/Pages/Backup/Index.razor`) y descarga `Blob` (`wwwroot/index.html`):** tabla de conteos en vivo, carga de `.json` hasta 20 MB, vista previa con checkboxes, botón de backup preventivo previo, confirmación obligatoria `RESTAURAR`, reporte por nodo y actualización de `saveAsFile` usando `Blob` + `URL.createObjectURL`.
  - **Pruebas y seguridad:** nuevo proyecto xUnit `CredencialVirtualWeb.Tests` (`6/6` tests PASS) y reglas en `.gitignore` excluyendo backups locales y exports RTDB con PII mientras se trackea `CredencialVirtualWeb/Pages/Backup/`.
- **Estado de verificación:** `PASS` (`dotnet test` 6/6 tests, `dotnet build -c Release` 0 errores, `dotnet publish -c Release` + `firebase deploy --only hosting --project credencial-virtual-vicen-2668e` OK).

## Reemplazo total de Syncfusion por grilla nativa Blazor y Excel/CSV open-source (MIT)

- **Resumen de contexto:** Eliminación completa de dependencias comerciales de Syncfusion en `CredencialVirtualWeb` para reducir peso WASM y eliminar licencias pagas.
- **Cambios principales:**
  - Reemplazo de `<SfGrid>` en `Pages/Socios/Index.razor` por tabla nativa Blazor + Bootstrap 5 (búsqueda instantánea, ordenamiento, tamaño de página, paginación y acciones).
  - Nuevo `CredencialVirtualWeb.Services/ExcelHelper.cs` con `DocumentFormat.OpenXml` (`3.1.0`), `ExcelDataReader` (`3.7.0`) y `System.Text.Encoding.CodePages` (`8.0.0`).
  - Migración de `Pages/Socios/Exportar.razor` (`.xlsx` + nuevo botón `.csv` UTF-8 con BOM) e `ImportarDeSistema.razor` (los 4 importadores `.xls`/`.xlsx`).
  - Remoción total de paquetes, licencia, `@using` y assets CSS/JS de Syncfusion (`CredencialVirtualWeb.csproj`, `Program.cs`, `_Imports.razor`, `wwwroot/index.html`).
  - Tests unitarios agregados en `CredencialVirtualWeb.Tests/ExcelHelperTests.cs` y cierre SDD archivado (`openspec/changes/archive/2026-12-26-reemplazar-syncfusion-opensource/`).
- **Estado de verificación:** `PASS` (`17/17` tests unitarios en verde, `dotnet build -c Release` con `0` errores, auditoría de código fuente con `0` referencias a Syncfusion).

## Unificación de UI de Actividades, Categorías y Usuarios con el patrón de Socios

- **Resumen de contexto:** Homologación visual y de interacción de las 12 pantallas ABM de Actividades, Categorías y Usuarios al estándar Bootstrap 5 nativo de Socios.
- **Cambios principales:**
  - Listados `Index.razor` de Actividades, Categorías y Usuarios migrados a tabla nativa `table-striped table-hover` con buscador instantáneo, ordenamiento por columna, selector `Por página`, paginación, badges (`Estacionamiento`, `Perfil`), `btn-group` con íconos (`bi-pencil`, `bi-trash`) y botón `Agregar` visible incluso en lista vacía.
  - Formularios `Agregar`/`Modificar`/`Eliminar` unificados con layout horizontal `row mb-3`, corrección de inputs (`type="text"` en códigos, `form-switch` en Estacionamiento, título `"Eliminar Usuario"`, `@bind` seguro con placeholder en Perfil y hint de 6 caracteres en Password).
  - Validación inline sin ocultar ni vaciar el formulario, alerta `alert-warning` + botón `btn-danger` en eliminaciones, y bloqueo de doble envío (`_procesando`).
  - Cierre SDD archivado (`openspec/changes/archive/2026-12-26-unificar-ui-abm-socios/` y `openspec/specs/unificar-ui-abm-socios/spec.md`).
- **Estado de verificación:** `PASS` (`17/17` tests unitarios en verde, `dotnet build -c Release` con `0` errores y `0` advertencias de código, auditoría de legado UI con `0` coincidencias).

## Autoregistro de socios por DNI, aprobación administrativa, revisión de fotos y envío por Email/WhatsApp

- **Resumen de contexto:** Incorporación del flujo completo de acceso/autoregistro de socios estilo Club Los Pinos, manteniendo retrocompatibilidad con la sesión (`SocioId` en `localStorage`) de los socios actuales.
- **Cambios principales:**
  - Ingreso por DNI (`/ingreso`), activación/recupero de contraseña por email con link de instalación (`/activar-cuenta/{Id}/{Token}`), autoregistro con `Codigo = ""` (sin pedir categoría/actividad al socio) y subida de foto en `/mi-foto` guardada exclusivamente en `FotoPendiente`.
  - Credencial (`/`) bloqueada con aviso de *Pendiente de aprobación administrativa* cuando `Codigo == ""`, y renderizando solo `Foto` aprobada.
  - Bandeja `/socios/aprobaciones` (solo roles `9` y `8`): asignación obligatoria de `Codigo` único, `Categoría` y `Actividad`, aprobación opcional de foto adjunta, envío del link de instalación por **WhatsApp**, **Email** o copiado al portapapeles, y pestaña comparativa de fotos pendientes.
  - Cloud Function `mailApi` (`functions/`, Node 22 + Nodemailer Gmail SMTP), rewrite `/api/mail/**` en `firebase.json`, soporte `localhost` en `MailServicio`, panel `/admin/correo` y exclusión de `ConfigCorreoSecretos` en `BackupSerializer`.
  - Implementación PBKDF2-HMAC-SHA256 100% administrada en `PasswordHasher.cs` compatible con .NET 6 Blazor WebAssembly, tests xUnit en `SocioAuthAndApprovalTests.cs`, y cierre SDD archivado.
- **Estado de verificación:** `PASS` (`37/37` tests unitarios en verde, `dotnet build -c Release` con `0` errores, `node --check functions/index.js` OK, `mailApi` desplegada y probada en vivo).

