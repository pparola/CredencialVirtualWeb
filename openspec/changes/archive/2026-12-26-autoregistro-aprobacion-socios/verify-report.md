# Verification Report: autoregistro-aprobacion-socios

**Project:** `c:\Publico\Sistemas\CredencialVirtualWeb`  
**Verdict:** PASS

## Completeness

| # | Task | Status |
|---|---|---|
| 1 | Modelo `Socio` + `Seteos` + `PasswordHasher` + `SocioAprobacionRules` + `SociosServicio` por Key + exclusión de `ConfigCorreoSecretos` en `BackupSerializer` + `MailServicio` (`AddScoped`) | Done |
| 2 | Cloud Function `functions/` (`mailApi` Node 20 + Nodemailer Gmail SMTP) y rewrite `/api/mail/**` en `firebase.json` | Done |
| 3 | Pantallas públicas: `/ingreso`, `/activar-cuenta/{Id}/{Token}`, `/mi-foto`, `Pages/Index.razor`, `Shared/NavMenu.razor` | Done |
| 4 | Pantallas admin (solo roles `9` y `8`): `/socios/aprobaciones`, `/admin/correo`, `Administracion.razor`, `Login.razor`, `Logout.razor`, `Pages/Socios/Index.razor` | Done |
| 5 | Tests unitarios (`SocioAuthAndApprovalTests.cs`), `dotnet test`, `dotnet build -c Release` y `node --check functions/index.js` | Done |

## Build & Tests Execution

- **Cloud Function syntax (`node --check functions/index.js`):** PASS (`exit 0`).
- **Unit tests (`dotnet test CredencialVirtualWeb.Tests/CredencialVirtualWeb.Tests.csproj --no-restore`):** PASS (`37/37`, `0` failed, `0` skipped — `6` Backup + `11` Excel/CSV + `20` Auth/Managed-PBKDF2/Approval/WhatsApp/Localhost-Routing/Secret-Exclusion).
- **Release build (`dotnet build CredencialVirtualWeb/CredencialVirtualWeb.csproj -c Release --no-restore`):** PASS (`0` errors, `0` C#/Razor warnings; solo `NETSDK1138` preexistente por EOL `.NET 6`).

## Spec Compliance Matrix

| Requirement | Verification Evidence | Status |
|---|---|---|
| 1. Retrocompatibilidad cookie (`localStorage`) y link directo | `Index.razor` mantiene lectura directa de `SocioId` en `localStorage` y ruta `/{Id?}` sin exigir login si ya existe; solo ofrece `/ingreso` si no hay `SocioId`. | COMPLIANT |
| 2. Ingreso por DNI, activación por correo y autoregistro | `Ingreso.razor` y `ActivarCuenta.razor` cubren login por password (PBKDF2-SHA256 100% administrado para .NET 6 WASM), envío de mail con link de instalación + creación de password (24 h) y autoregistro con `Codigo = ""`, `Categoria = ""`, `Actividad = ""`. | COMPLIANT |
| 3. Visibilidad en credencial (`/`) y foto pendiente (`/mi-foto`) | `Index.razor` bloquea carnet/estacionamiento/token cuando `EstaPendiente` y renderiza exclusivamente `socio.Foto` (nunca `FotoPendiente`). `MiFoto.razor` e `Ingreso.razor` guardan nuevas imágenes solo en `FotoPendiente`. | COMPLIANT |
| 4. Aprobación administrativa y correo SMTP (roles `9` y `8`) | `Aprobaciones.razor` exige `Codigo` único + `Categoría` + `Actividad` obligatorias al aprobar y ofrece al confirmar: **Abrir WhatsApp** (`wa.me` con teléfono normalizado AR y link), **Enviar link por Email** (manual o automático opcional) y **Copiar link**; `Correo.razor` restringido a `_seteos.EsAdmin`; `mailApi` desplegada en Node 22 (`us-central1`) con soporte CORS para `localhost` y rewrite `/api/mail/**` en producción; `BackupSerializer` excluye `ConfigCorreoSecretos`. | COMPLIANT |

## Issues Found

- **Critical:** None.
- **Warnings:** None in changed code.
- **Deploy note:** Antes de probar el envío real de correos en producción, instalar dependencias en `functions/` (`npm install`), desplegar `functions` y `hosting` (`firebase deploy --only functions` y `firebase deploy --only hosting` por separado) y configurar Gmail + App Password desde `/admin/correo`.
