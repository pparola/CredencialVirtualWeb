# Credencial Virtual Web

Aplicación **PWA (Progressive Web App)** en **.NET Blazor WebAssembly + Firebase** para gestionar credenciales digitales de clubes deportivos, habilitación de estacionamiento con token dinámico, autoregistro y aprobación de socios, moderación de fotos, importación/exportación Excel y CSV, correo SMTP y respaldos de base de datos.

> **100% open-source (Licencia MIT):** sin dependencias comerciales ni licencias pagas (grillas nativas Bootstrap 5 y capa Excel/CSV con librerías MIT).

---

## Funcionalidades principales

| Módulo                                      | Ruta(s)                                        | Qué resuelve                                                                                                                                                                                                                                        |
| -------------------------------------------- | ---------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Credencial Digital**                 | `/`, `/{Key}`                              | Muestra carnet institucional, foto aprobada, categoría, actividad, estado de estacionamiento y token dinámico. Recuerda la sesión en `localStorage` (`SocioId`).                                                                              |
| **Acceso y Autoregistro**              | `/ingreso`, `/activar-cuenta/{Id}/{Token}` | Flujo por DNI: login con contraseña, envío de mail con link de instalación + creación de contraseña (24 h) para socios ya cargados, o registro autónomo con estado *Pendiente*.                                                              |
| **Moderación de Fotos**               | `/mi-foto`                                   | Toda foto nueva subida por un socio se guarda en `FotoPendiente` y **no se muestra** en el carnet hasta aprobación administrativa.                                                                                                          |
| **Panel de Administración**           | `/administracion`, `/login`                | Tablero minimalista con contadores de socios y pendientes, acceso a ABM unificados de **Socios**, **Actividades**, **Categorías** y **Usuarios**.                                                                           |
| **Aprobaciones** *(roles 8 y 9)*     | `/socios/aprobaciones`                       | Asignación obligatoria de **Código de Socio único**, **Categoría** y **Actividad**, revisión comparativa de fotos nuevas y envío del link de instalación por **WhatsApp**, **Email** o copiado al portapapeles. |
| **Excel y CSV**                        | `/importar`, `/exportar`                   | Importación de planillas `.xls`/`.xlsx` (`ExcelDataReader`) y exportación de reportes `.xlsx` (`DocumentFormat.OpenXml`) y `.csv` (UTF-8 con BOM, separador `;`).                                                                    |
| **Correo SMTP** *(roles 8 y 9)*      | `/admin/correo`                              | Configuración web de cuenta **Gmail + App Password** y envío de prueba vía Cloud Function `mailApi` (Nodemailer).                                                                                                                         |
| **Backup y Restore** *(roles 8 y 9)* | `/backup`                                    | Respaldo JSON dinámico de Firebase Realtime Database (excluyendo secretos SMTP) y restauración selectiva en modo *Merge* (`PATCH`) o *Replace* (`PUT`).                                                                                    |

---

## Arquitectura y estructura del repositorio

```text
CredencialVirtualWeb/
├── CredencialVirtualWeb/           # Frontend PWA Blazor WebAssembly (.NET 6 + Bootstrap 5.3)
│   ├── Pages/                      # Vistas públicas (Index, Ingreso, ActivarCuenta, MiFoto) y ABM admin
│   ├── Shared/                     # MainLayout y NavMenu
│   └── wwwroot/                    # index.html, manifest.json, serevice-worker, css/app.css, escudo/íconos
├── CredencialVirtualWeb.Services/  # Servicios Firebase RTDB, ExcelHelper, PasswordHasher, MailServicio, BackupServicio
├── Shared/                         # Modelos de dominio (Socio, Usuario, Actividad, Categoria, Estacionamiento, Seteos)
├── CredencialVirtualWeb.Tests/     # Suite de pruebas unitarias xUnit (.NET 9 referenciando Shared y Services)
├── functions/                      # Firebase Cloud Function Gen2 (Node.js 22) — endpoint HTTP mailApi (Nodemailer)
├── openspec/                       # Especificaciones y reportes SDD archivados
├── docs/figma/                     # Vistas previas PNG y enlace al archivo editable de Figma
├── firebase.json                   # Hosting + Functions + rewrite /api/mail/** -> mailApi
└── LICENSE.txt                     # Licencia MIT
```

### Paquetes y decisiones técnicas clave

- **Sin Syncfusion:** tablas nativas Blazor + Bootstrap 5 (`Pages/*/Index.razor`), lectura Excel con `ExcelDataReader` + `System.Text.Encoding.CodePages`, generación `.xlsx` pura con `DocumentFormat.OpenXml` (sin dependencias GDI+ en WASM).
- **Criptografía compatible con .NET 6 WASM:** `PasswordHasher.cs` implementa `SHA-256`, `HMAC-SHA256` y `PBKDF2-HMAC-SHA256` (10.000 iteraciones + salt único + comparación en tiempo constante) en C# 100% administrado, evitando `PlatformNotSupportedException` en Mono WASM.
- **Seguridad en respaldos:** `BackupSerializer` excluye automáticamente el nodo `ConfigCorreoSecretos` de los JSON exportados.

---

## Inicio rápido (entorno local)

### Prerrequisitos

- **.NET SDK 6.0** o superior (probado con .NET SDK 9/10 compilando `net6.0` para Blazor WASM y `net9.0` para tests).
- **Node.js 22+** (para la Cloud Function en `functions/`).
- **Firebase CLI** (`npm install -g firebase-tools`) si vas a desplegar Hosting/Functions.

### 1. Clonar, compilar y ejecutar tests

```bash
git clone <URL_DEL_REPOSITORIO>
cd CredencialVirtualWeb

# Ejecutar pruebas unitarias (Backup, Excel/CSV, PBKDF2, aprobaciones y WhatsApp)
dotnet test CredencialVirtualWeb.Tests/CredencialVirtualWeb.Tests.csproj

# Compilar app Blazor WebAssembly en Release
dotnet build CredencialVirtualWeb/CredencialVirtualWeb.csproj -c Release
```

### 2. Ejecutar localmente

```bash
dotnet run --project CredencialVirtualWeb/CredencialVirtualWeb.csproj
```

> **Nota sobre correos en `localhost`:** cuando la app corre en `localhost` / `127.0.0.1`, `MailServicio` redirige automáticamente las llamadas a `ClubConfig.MailApiDirectUrl` (Cloud Function con CORS habilitado). En producción usa el rewrite `/api/mail/**` de Firebase Hosting.

---

## Cómo configurar y adaptar el sistema a otro club

Toda la configuración privada del club vive fuera de Git en dos archivos locales creados a partir de plantillas:

1. Copiá `CredencialVirtualWeb/wwwroot/appsettings.example.json` a `CredencialVirtualWeb/wwwroot/appsettings.json` *(ignorado por `.gitignore`)* y completá tus valores en `ClubConfig`:
   - `ClubNombre`: nombre visible en la credencial y reportes.
   - `Base` y `Auth`: URL y credencial de tu **Firebase Realtime Database**.
   - `PublicUrl`: URL de tu sitio en Firebase Hosting (`https://<tu-proyecto>.web.app/`).
   - `MailApiDirectUrl`: URL directa de la Cloud Function `mailApi` (usada automáticamente en `localhost`).
   - `StorageApiKey`, `StorageBucket`, `StorageEmail`, `StoragePassword`: datos de tu bucket de **Firebase Storage**.
   - `AdminSeedEmail`, `AdminSeedPassword`: cuenta SuperUsuario inicial *(opcional; se recomienda dejarla vacía tras crear el primer admin)*.
2. Copiá `.firebaserc.example` a `.firebaserc` *(ignorado por `.gitignore`)* y colocá tu Project ID de Firebase (plan **Blaze** requerido para Cloud Functions).
3. Personalizá tu identidad visual en `wwwroot/img/splash.svg`, `wwwroot/icon-192.png`, `wwwroot/icon-512.png`, `wwwroot/manifest.json`, `wwwroot/css/app.css` y `Shared/MainLayout.razor.css`.

---

## Perfiles y permisos

| Perfil                    | Código          | Alcance                                                                                                                              |
| ------------------------- | ---------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| **SuperUsuario**    | `9`            | Acceso total (`EsAdmin = true`): ABM, Importar/Exportar, **Aprobaciones**, **Correo SMTP** y **Backup/Restore**. |
| **Administración** | `8`            | Acceso total (`EsAdmin = true`): mismo alcance administrativo que SuperUsuario.                                                    |
| **Manager**         | `7`            | Acceso operativo a ABM e Importar/Exportar (sin acceso a Aprobaciones, Correo SMTP ni Backup/Restore).                               |
| **Socio**           | `0` / público | Acceso por DNI (`/ingreso`) o link directo (`/{Key}`) a su credencial y cambio de foto (`/mi-foto`).                           |

---

## Despliegue en producción (Firebase)

1. **Instalar dependencias y desplegar Cloud Function (`mailApi`):**

   ```bash
   cd functions
   npm install
   cd ..
   firebase deploy --only functions
   ```
2. **Publicar Blazor WebAssembly en Release (limpiando `publish/` previo) y desplegar Hosting:**

   ```bash
   dotnet publish CredencialVirtualWeb/CredencialVirtualWeb.csproj -c Release -o CredencialVirtualWeb/bin/Release/publish
   firebase deploy --only hosting
   ```

   *(En Windows PowerShell, ejecutá cada `firebase deploy --only ...` en un comando separado.)*
3. **Configurar envío de correos desde la web:**

   - Ingresá a `/login` con una cuenta de perfil `8` o `9`.
   - Abrí `/admin/correo`, cargá el nombre remitente del club, la cuenta Gmail y su **Contraseña de Aplicación (16 caracteres)**.
   - Guardá y presioná **Probar envío** para confirmar la recepción.

### Checklist post-deploy

- [ ] `dotnet test` pasa al 100%.
- [ ] `/ingreso` valida DNI existente y permite registro nuevo con `Codigo = ""`.
- [ ] `/socios/aprobaciones` permite asignar Código/Categoría/Actividad y abrir WhatsApp o enviar Email.
- [ ] `/admin/correo` envía el correo de prueba sin errores.
- [ ] `/backup` descarga el JSON sin incluir el nodo `ConfigCorreoSecretos`.

---

## Seguridad y buenas prácticas

- **No commitees datos reales de socios:** `.gitignore` ya excluye `*-default-rtdb-export*.json`; evitá subir backups o planillas con PII al repositorio.
- **Rotá credenciales si forkéas el proyecto:** nunca reutilices tokens, keys ni buckets de otro club.

---

## Licencia y autoría

Este proyecto se distribuye bajo la **Licencia MIT** — consultá [LICENSE.txt](./LICENSE.txt) para el texto completo.

Desarrollado originalmente por **Pablo Parola — Club Vicentinos**. Podés usar, modificar y distribuir el código libremente manteniendo la atribución de autoría original.
