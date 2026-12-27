# Spec: backup-restore-sistema

## Requirements & Scenarios

### 1. Control de acceso exclusivo Administrador (`Perfil == "9"`)
- **Given:** Un usuario no autenticado (`_seteos.Usuario == "Anonimo"`) o autenticado con `Perfil != "9"` intenta acceder a `/backup`.
- **Then:** La pantalla bloquea la operación y ofrece regresar al ingreso (`/login`), sin exponer controles de exportación ni restauración.
- **Given:** Un administrador (`Perfil == "9"`) inicia sesión en `/login`.
- **Then:** `Seteos.Perfil` guarda `"9"`, ve la opción **Backup y Restauración** en `/administracion` y accede a `/backup`.

### 2. Exportación dinámica completa de Firebase Realtime Database
- **Given:** El administrador pulsa **Descargar Backup Completo** en `/backup`.
- **When:** `BackupServicio` consulta `GET {Base}/.json?auth={Auth}`.
- **Then:** Empaqueta dinámicamente todos los nodos raíz existentes (`Actividades`, `Categorias`, `Estacionamientos`, `Managers`, `Socios`, `Usuarios` y cualquier nodo futuro) preservando sus Firebase push-keys exactas dentro de `{ metadata: { app, schemaVersion: 1, exportedAt, exportedBy, totalRegistros, counts }, nodes: { ... } }` y dispara la descarga `backup-credencial-virtual-YYYY-MM-DD_HHmm.json` usando `Blob` + `URL.createObjectURL`.

### 3. Validación, vista previa y restauración controlada
- **Given:** El administrador selecciona un archivo `.json` (hasta 20 MB) en `/backup`.
- **When:** El archivo es un backup v1 de la app (`metadata + nodes`) O un export nativo crudo de Firebase RTDB (nodos directamente en la raíz).
- **Then:** `BackupSerializer.ParseAndValidate` valida la estructura y muestra vista previa con cantidad de registros por nodo, total y checkboxes de selección.
- **When:** El archivo no es JSON válido, está vacío o no tiene nodos reconocibles.
- **Then:** Muestra error claro y deshabilita la restauración.
- **When:** El administrador escribe exactamente `RESTAURAR` y ejecuta la restauración.
- **Then:**
  - En modo **Combinar / Merge** (por defecto), ejecuta `PATCH {Base}/{nodo}.json?auth={Auth}` por cada nodo seleccionado sin borrar registros nuevos ajenos al backup.
  - En modo **Reemplazar nodo completo** (opcional), ejecuta `PUT {Base}/{nodo}.json?auth={Auth}` reemplazando el nodo íntegro.
  - Reporta progreso por nodo y resumen final de éxito o error sin ocultar fallos.
