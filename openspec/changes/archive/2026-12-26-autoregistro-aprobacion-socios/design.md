# Design: autoregistro-aprobacion-socios

## Architecture & Data Model

1. **`Shared/Socio.cs` (retrocompatible):**
   - Nuevas propiedades inicializadas a `""`: `PasswordHash`, `FotoPendiente`, `ActivacionToken`, `ActivacionTokenExpira` (ISO-8601 UTC `yyyy-MM-ddTHH:mm:ssZ`).
   - Propiedades calculadas `[JsonIgnore]` (con `Newtonsoft.Json`): `EstaPendiente => string.IsNullOrWhiteSpace(Codigo)`, `TienePassword => !string.IsNullOrWhiteSpace(PasswordHash)`, `TieneFotoPendiente => !string.IsNullOrWhiteSpace(FotoPendiente)`.
   - Nuevo DTO `SocioConKey` (`string Key`, `Socio Socio`) para operar sobre registros sin `Codigo`.
2. **`Shared/Seteos.cs`:**
   - Agregar `AdminPassword` en memoria de sesión (solo mientras dura la sesión Blazor WASM) para autenticar llamadas admin contra `mailApi` verificadas contra RTDB `Usuarios`.
3. **Seguridad (`PasswordHasher.cs`):**
   - PBKDF2-SHA256 (`100_000` iteraciones, salt 16 bytes, hash 32 bytes) en formato `pbkdf2$<iter>$<saltB64>$<hashB64>` con comparación en tiempo constante (`CryptographicOperations.FixedTimeEquals`).
   - Helpers puros `MaskEmail(string)` (`p***@gmail.com`), `NormalizeDni(string)` (solo dígitos), `GenerateActivationToken()` (32 bytes hex) y `IsTokenValid(storedToken, providedToken, expiresUtcIso, nowUtc)`.
   - Helper puro `SocioAprobacionRules` para validar aprobación de alta (`Codigo` único y no vacío), aprobación de foto (`Foto = FotoPendiente; FotoPendiente = ""`) y rechazo de foto (`FotoPendiente = ""`).
4. **Exclusión de secretos en Backup (`BackupSerializer.cs`):**
   - Excluir el nodo raíz `ConfigCorreoSecretos` en `BuildBackupPayload` para que las credenciales SMTP nunca se exporten en archivos JSON de backup.
5. **Cloud Function `functions/` (Node 20, Gen2 HTTP `mailApi`) + `firebase.json`:**
   - Rewrite en `firebase.json`: `/api/mail/**` → `mailApi` (`us-central1`) antes del fallback `** → /index.html`.
   - Endpoints:
     - `POST /api/mail/enviar-activacion`: recibe `{ socioKey, token }` (con rate limit por IP/key), lee `Socios/{socioKey}` desde RTDB con Firebase Admin SDK, valida que el `ActivacionToken` coincida y esté vigente y que exista `Mail`, y envía el correo con **link de instalación** (`https://credencial-virtual-vicen-2668e.web.app/{socioKey}`) + **link de activación/contraseña** (`https://credencial-virtual-vicen-2668e.web.app/activar-cuenta/{socioKey}/{token}`).
     - `POST /api/mail/enviar-bienvenida`: autentica admin (`X-Admin-Email` + `X-Admin-Password` contra RTDB `Usuarios` con `Perfil` `"8"` o `"9"`), lee `Socios/{socioKey}` y envía correo de aprobación confirmando su `Codigo` y el link de instalación.
     - `GET /api/mail/config`, `PUT /api/mail/config`, `POST /api/mail/test`: solo admin (`Perfil 8` o `9`), gestiona `ConfigCorreoSecretos` en RTDB (nunca devuelve `gmailAppPassword` en claro, solo enmascarado).
   - Fallback amigable en frontend: si `mailApi` no está desplegada o SMTP no está configurado, la UI informa claramente y en administración permite copiar el link de instalación/activación.
6. **UI consistente (Bootstrap 5 + Bootstrap Icons):**
   - `/ingreso`, `/activar-cuenta/{Id}/{Token}`, `/mi-foto`, `/socios/aprobaciones`, `/admin/correo`, actualización de `/`, `NavMenu.razor`, `Administracion.razor`, `Login.razor`.
