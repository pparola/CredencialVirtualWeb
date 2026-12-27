# Proposal: Backup y Restauración de Firebase Realtime Database (`/backup`)

## Intent

Incorporar en **CredencialVirtualWeb** (.NET 6 Blazor WebAssembly + Firebase Realtime Database) un módulo administrativo de **Backup y Restauración directa desde la web**, equivalente al de `carnetClubLosPinos`, para resguardar todos los nodos del club conservando las claves originales de Firebase (de las que dependen los links de credenciales) y poder recuperar datos ante errores o desastres sin depender de la consola de Firebase.

## Scope

### In Scope
- **Acceso exclusivo Administrador (`Perfil == "9"`):**
  - Guardar `Perfil` en `Seteos` al autenticar en `Login.razor` y validar sesión activa + `Perfil == "9"` en `/backup` (redirigiendo a `/login` o mostrando acceso denegado en caso contrario).
  - Acceso directo **"Backup y Restauración"** en `Pages/Administracion.razor`.
- **Servicio `IBackupServicio` / `BackupServicio` (`CredencialVirtualWeb.Services`):**
  - **Exportación dinámica completa:** `GET {Base}/.json?auth={Auth}` (respalda automáticamente todos los nodos raíz actuales —`Actividades`, `Categorias`, `Estacionamientos`, `Managers`, `Socios`, `Usuarios`— y cualquier nodo futuro), envuelto en JSON con `metadata` (`schemaVersion: 1`, `exportedAt`, `exportedBy`, `counts`, `totalRegistros`) + `nodes`, descargado vía `FileUtils.SaveAs("backup-credencial-virtual-YYYY-MM-DD_HHmm.json", bytes)`.
  - **Validación y vista previa de archivo (`.json`):** soporta tanto el formato con `metadata + nodes` como un export nativo crudo de Firebase RTDB (retrocompatible con backups históricos en `CredencialVirtualWeb/Backup/`).
  - **Restauración controlada con progreso por nodo:**
    - Selección por checkboxes de nodos a restaurar.
    - Modo **Merge / Combinar (por defecto, no destructivo)** usando `PATCH {Base}/{nodo}.json?auth={Auth}` (preserva keys exactas y no borra registros nuevos).
    - Modo **Reemplazar nodo completo** (opcional, con advertencia reforzada) usando `PUT {Base}/{nodo}.json?auth={Auth}`.
    - Confirmación obligatoria escribiendo **`RESTAURAR`** y botón rápido para descargar un backup preventivo previo.
- **UI Blazor (`Pages/Backup/Index.razor` en `/backup`):** cards de Exportación, Vista Previa y Restauración con indicadores de progreso.
- **Protección en `.gitignore`:** ignorar `backup-credencial-virtual-*.json`.
- **Tests unitarios (xUnit / lógica pura de serialización y validación):** si la solución no tiene proyecto de tests, agregar proyecto liviano `CredencialVirtualWeb.Tests` para validar `BackupSerializer` (formato v1, formato crudo RTDB, archivos inválidos, conteo de nodos y modos de restauración).

### Out of Scope
- Migración de Realtime Database a Firestore o cambios en Firebase Storage (fotos).
- Backups programados automáticos en servidor (Cloud Functions).

## Approach

Implementar lógica pura y testeable de parseo/validación (`BackupSerializer.cs` + DTOs en `Shared`) separada del cliente HTTP REST contra Firebase RTDB (`BackupServicio.cs` usando `HttpClient` + `Newtonsoft.Json`), y exponerla en `Pages/Backup/Index.razor` reutilizando Bootstrap y `FileUtils.SaveAs`.

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `Shared/BackupModels.cs`, `Shared/Seteos.cs` | New/Modified | DTOs de backup/resumen y propiedad `Perfil` en sesión `Seteos`. |
| `CredencialVirtualWeb.Services/BackupSerializer.cs`, `BackupServicio.cs` | New | Validación/parseo puro (formato v1 + RTDB nativo) y export/restore HTTP (`GET`/`PATCH`/`PUT`). |
| `CredencialVirtualWeb/Pages/Backup/Index.razor`, `Pages/Administracion.razor`, `Pages/Login.razor`, `Program.cs` | New/Modified | Pantalla `/backup`, registro DI de `IBackupServicio`, enlace en Administración y control de `Perfil == "9"`. |
| `.gitignore`, `CredencialVirtualWeb.Tests/` | Modified/New | Exclusión de backups locales y pruebas unitarias del serializador/validador. |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| Sobrescritura accidental de datos en producción | Med | Modo **Merge** por defecto, vista previa obligatoria, botón de backup preventivo y confirmación literal `RESTAURAR`. |
| Archivo JSON grande en Blazor WASM (`InputFile` límite 512 KB por defecto) | High | Configurar `OpenReadStream(maxAllowedSize: 20 * 1024 * 1024)` (20 MB) y validar tamaño antes de parsear. |

## Rollback Plan

Revertir `Administracion.razor`, `Login.razor`, `Program.cs`, `Seteos.cs` y eliminar `Pages/Backup/Index.razor`, `BackupServicio.cs`, `BackupSerializer.cs` y `BackupModels.cs`.

## Dependencies

- `Newtonsoft.Json` y `FileUtils.SaveAs` (ya presentes en el proyecto).

## Success Criteria

- [ ] Solo usuarios autenticados con `Perfil == "9"` pueden acceder a `/backup`.
- [ ] El botón de backup descarga un JSON completo y dinámico de todos los nodos de RTDB preservando las keys exactas.
- [ ] La restauración valida tanto backups generados por la app como exports nativos de Firebase RTDB, muestra vista previa por nodo, exige escribir `RESTAURAR` y aplica `PATCH` (Merge) o `PUT` (Reemplazo) informando el resultado por nodo.
- [ ] Compilación `dotnet build` y tests unitarios pasan sin errores.
