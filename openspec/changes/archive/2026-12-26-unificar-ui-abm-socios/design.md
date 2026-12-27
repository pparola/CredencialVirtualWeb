# Design: unificar-ui-abm-socios

## Visual & Interaction Alignment (Reference: `Pages/Socios/`)

1. **Card chrome:** `<div class="card">` → `<div class="card-header"><div class="h3 text-center mb-0">Título</div></div>` → `<div class="card-body">` → `<div class="card-footer">`.
2. **Listados (`Index.razor`):**
   - Misma barra de herramientas responsive de `Pages/Socios/Index.razor`: `col-12 col-md-6` buscador con `bi-search` + clear `bi-x-lg`, `col-6 col-md-3` `Por página` (`15/25/50/100`), `col-6 col-md-3` contador.
   - Ordenamiento con íconos `bi-arrow-down-up` / `bi-sort-up` / `bi-sort-down` y orden natural numérico cuando `Codigo` es entero.
   - Botones por fila en `btn-group btn-group-sm`: `btn-outline-primary` (`bi-pencil`, Modificar) y `btn-outline-danger` (`bi-trash`, Eliminar) navegando por `NavigationManager` (mismas rutas existentes).
   - **Actividades:** columnas `Código`, `Nombre`, `Acciones`.
   - **Categorías:** columnas `Código`, `Nombre`, `Estacionamiento` (badge `bg-success` `Si` / `bg-secondary` `No`), `Acciones`.
   - **Usuarios:** columnas `Email`, `Nombre`, `Perfil` (badge por rol: `SuperUsuario` `bg-danger`, `Administración` `bg-primary`, `Manager` `bg-info text-dark`), `Acciones`.
3. **Formularios (`Agregar`, `Modificar`, `Eliminar`):**
   - Estado `_sinPermiso` separado de `Mensaje` (error inline dentro de `card-body`).
   - Estado `_cargando` (en `Modificar`/`Eliminar`) y `_procesando` (deshabilita botones durante operaciones async).
   - Footer `card-footer d-flex justify-content-end gap-2`:
     - Alta/Modificación: `Cancelar` (`btn-secondary`) + `Aceptar` (`btn-primary` con `bi-check-lg`).
     - Eliminación: `Cancelar` (`btn-secondary`) + `Eliminar` (`btn-danger` con `bi-trash`) precedido por `alert-warning`.
   - **Anti-patrones evitados:** ocultar el formulario al fallar validación, `input type="Codigo"`/`type="email"` en códigos alfanuméricos, checkboxes sin `form-switch`, y duplicación de lista `opciones` en `OnParametersSetAsync`.
