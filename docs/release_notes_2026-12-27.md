# Release Notes 2026-12-27

## Rediseño minimalista del panel de administración, carnet institucional azul/naranja y limpieza de navegación

- **Resumen de contexto:** Mejoras visuales sobre el menú de administración y la credencial digital del socio alineados a la identidad azul y naranja de Club Vicentinos, eliminando la opción redundante de búsqueda por clave.
- **Cambios principales:**
  - Panel `/administracion` (`Pages/Administracion.razor` + `wwwroot/css/app.css`): diseño minimalista en tarjeta blanca, agrupación por secciones (*Pendientes*, *Gestión*, *Datos y Reportes*, *Sistema*), badges de estado y grilla responsive de 2 columnas.
  - Credencial digital (`Pages/Index.razor` + `wwwroot/css/app.css`): cabecera bipartita diagonal azul marino y naranja con escudo del club, foto circular aprobada de `185×185 px` con aro naranja, chips de Categoría/Actividad, franja de Estacionamiento y recuadro de Token.
  - Limpieza de *Buscar por Clave*: removido de `Shared/NavMenu.razor`, `Pages/Index.razor` y `Pages/Ingreso.razor`; `/Cambiar` (`Pages/Cambiar.razor`) redirige a `/ingreso`.
  - Cache-busting CSS actualizado en `wwwroot/index.html` (`?v=20261227b`).
- **Estado de verificación:** `PASS` (`dotnet build -c Release` con `0` errores).


### Preparación open-source (Licencia MIT, README y externalización de credenciales)

- **Contexto:** Preparación del repositorio para publicación pública bajo licencia MIT sin credenciales ni datos reales de clubes.
- **Cambios principales:**
  - Licencia actualizada a MIT en `LICENSE.txt` (autoría original: Pablo Parola — Club Los Pinos).
  - Documentación completa para desarrolladores y otros clubes en `README.md`.
  - Configuración privada externalizada a `CredencialVirtualWeb/wwwroot/appsettings.json` y `.firebaserc` (ignorados en `.gitignore`), provistos con plantillas `appsettings.example.json` y `.firebaserc.example`.
  - Removido del control de versiones el export RTDB antiguo y credenciales/PII embebidas en servicios, Cloud Functions, vistas y tests.
- **Verificación:** `PASS` (`ZERO_SECRETS_IN_REPO_FILES`, `37/37` tests unitarios, `dotnet build -c Release` con `0` errores, `node --check functions/index.js` OK).
