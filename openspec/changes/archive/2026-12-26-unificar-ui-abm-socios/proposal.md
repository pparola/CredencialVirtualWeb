# Proposal: Unificar UI de Actividades, Categorías y Usuarios con Socios

## Intent

Tras migrar `/socios` a una tabla nativa Bootstrap 5 con búsqueda, ordenamiento, paginación y botones con íconos, los módulos **Actividades**, **Categorías** y **Usuarios** quedaron visual y funcionalmente desalineados (tablas `table-bordered` sin buscador/paginación, links planos `Modificar`/`Eliminar`, formularios mezclando layouts vertical/horizontal, `input type="Codigo"`/`type="email"` erróneos, título incorrecto en `Usuarios/Eliminar.razor` y errores de validación que ocultan el formulario completo).

## Scope

### In Scope (UI Blazor — 12 pantallas)
- **Listados (`Index.razor`)** de `Actividades`, `Categorias` y `Usuarios`: adoptar el patrón de `Pages/Socios/Index.razor` (card header compacto, búsqueda instantánea con botón limpiar, selector `Por página`, contador, tabla `table-striped table-hover align-middle` con columnas ordenables, badges de estado, acciones en `btn-group btn-group-sm` con `bi-pencil`/`bi-trash`, paginación y botón `Agregar` con `bi-plus-lg`, visible también en estado vacío).
- **Formularios (`Agregar`, `Modificar`, `Eliminar`)** de `Actividades`, `Categorias` y `Usuarios`:
  - Layout horizontal uniforme `row mb-3` (`col-sm-2 col-form-label` + `col-sm-10`) como `Socios`.
  - Corregir inputs (`type="text"` en Código de Actividades/Categorías, `form-check form-switch` en `PuedeEstacionar`, `@bind` seguro en `Perfil` de Usuarios, título `"Eliminar Usuario"`).
  - Separar permiso (`alert-danger` bloqueante) de errores de validación (alert inline dentro de `card-body` sin perder datos ingresados).
  - Botones coherentes con feedback async (`disabled` durante guardado): `Aceptar` (`btn-primary`), `Eliminar` (`btn-danger` + alerta de confirmación en bajas), `Cancelar` (`btn-secondary`).

### Out of Scope
- Cambios en lógica de negocio, contratos de servicios Firebase, modelo de datos o pantallas de `Socios` (referencia base).
- Despliegue a producción (pendiente de confirmación explícita).

## Approach

Replicar el patrón visual nativo Blazor + Bootstrap 5 + Bootstrap Icons ya consolidado en `Pages/Socios/` sin dependencias externas. Aplicar leyes UX/UI: bloqueo con mensajes accionables antes de persistir, recuperación inline sin borrar el formulario, targets claros y consistencia de chrome.

## Affected Areas

| Area | Impact | Description |
|---|---|---|
| `CredencialVirtualWeb/Pages/Actividades/{Index,Agregar,Modificar,Eliminar}.razor` | Modified | Tabla nativa, layout horizontal, `type="text"`, botones y validación inline |
| `CredencialVirtualWeb/Pages/Categorias/{Index,Agregar,Modificar,Eliminar}.razor` | Modified | Tabla nativa con badge, layout horizontal, `type="text"`, switch y validación inline |
| `CredencialVirtualWeb/Pages/Usuarios/{Index,Agregar,Modificar,Eliminar}.razor` | Modified | Tabla nativa con columna Perfil/badge, layout horizontal, título Eliminar y validación inline |

## Risks

| Risk | Likelihood | Mitigation |
|---|---|---|
| Regresión en rutas o bindings de alta/modificación/baja | Low | Mantener intactas rutas `@page`, servicios inyectados y validaciones de negocio; compilar `Release` |
| Doble envío por clics repetidos | Low | Estado `_procesando` deshabilitando botones de acción |

## Rollback Plan

Revertir el commit con `git revert <hash>` (o restaurar las carpetas `Pages/Actividades`, `Pages/Categorias`, `Pages/Usuarios` desde `9da723c`). Sin cambios en base de datos ni dependencias.

## Dependencies

- Ninguna nueva (Bootstrap 5.3.3 y Bootstrap Icons 1.10.3 ya están cargados en `wwwroot/index.html`).

## Success Criteria

- [ ] Los 3 listados (`Actividades`, `Categorías`, `Usuarios`) replican visualmente `/socios` (buscador, ordenamiento, paginación, `btn-group` con íconos, botón `Agregar`).
- [ ] Los 9 formularios (`Agregar`/`Modificar`/`Eliminar`) usan layout horizontal `row mb-3`, inputs correctos, validación inline y botón `btn-danger` en eliminaciones.
- [ ] `dotnet test` y `dotnet build -c Release` finalizan con `0` errores y `0` advertencias nuevas.
