# Spec: unificar-ui-abm-socios

## Requirements & Scenarios

### 1. Listados nativos consistentes (`/actividades`, `/categorias`, `/usuarios`)
- **Given:** Un usuario autenticado abre `/actividades`, `/categorias` o `/usuarios`.
- **When:** El listado está cargando.
- **Then:** MUST mostrar `alert-info` con `"Cargando..."`.
- **When:** El listado no tiene registros.
- **Then:** MUST mostrar el `card` con `alert-warning` indicando el estado vacío y mantener visible el botón **Agregar** (`btn-primary` + `bi-plus-lg`) en `card-footer`.
- **When:** Existen registros.
- **Then:** MUST mostrar barra de búsqueda instantánea (con botón limpiar), selector `Por página` (`15/25/50/100`), contador `Mostrando X–Y de Z`, tabla `table-responsive` (`table-striped table-hover align-middle`) con encabezados ordenables, badges de estado (`Estacionamiento` en Categorías, `Perfil` en Usuarios), acciones en `btn-group btn-group-sm` (`bi-pencil` `btn-outline-primary` y `bi-trash` `btn-outline-danger`) y paginación cuando `TotalPages > 1`.

### 2. Formularios horizontales y corrección de controles (`Agregar`, `Modificar`, `Eliminar`)
- **Given:** El usuario abre un formulario de alta, modificación o eliminación en Actividades, Categorías o Usuarios.
- **Then:** MUST usar layout horizontal `row mb-3` (`col-sm-2 col-form-label` + `col-sm-10`) consistente con `Socios`.
- **Then:** MUST usar `type="text"` para `Codigo` en Actividades y Categorías, `form-check form-switch` para `PuedeEstacionar`, título `"Eliminar Usuario"` en `Usuarios/Eliminar.razor` y `@bind` directo en `Perfil` con opción placeholder `"-- Seleccionar perfil --"` y hint de mínimo 6 caracteres en `Password`.
- **Then:** Los campos de clave primaria en `Modificar` y todos los campos en `Eliminar` MUST mostrarse `disabled`.

### 3. Permisos, validación inline y prevención de errores
- **Given:** Un usuario anónimo (`_seteos.Usuario == "Anonimo"`) intenta acceder a cualquiera de las 12 pantallas.
- **Then:** MUST bloquear el acceso mostrando `alert-danger` `"No tiene permiso de Ingreso a esta tarea!"`.
- **Given:** Un usuario autorizado envía un formulario con datos inválidos o código/email duplicado.
- **Then:** MUST bloquear el guardado mostrando `alert-danger` inline dentro de `card-body` sin ocultar ni vaciar los campos ingresados para permitir recuperación inmediata.
- **Given:** El usuario accede a una pantalla `Eliminar`.
- **Then:** MUST mostrar advertencia visual (`alert-warning`) y separar la acción destructiva (`btn-danger` `"Eliminar"`) de `"Cancelar"` (`btn-secondary`).
- **Given:** Una acción async (`Aceptar` / `Eliminar`) está en curso.
- **Then:** MUST deshabilitar botones de acción (`disabled="@_procesando"`) hasta finalizar.

### 4. Superficies sin cambios (N/A)
- **N/A:** `Pages/Socios/*`, `Pages/Backup/*`, `CredencialVirtualWeb.Services/*` y `Shared/*` no sufren cambios funcionales ni de contrato.
