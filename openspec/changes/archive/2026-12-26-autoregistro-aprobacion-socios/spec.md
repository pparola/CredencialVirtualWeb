# Spec: autoregistro-aprobacion-socios

## Requirements & Scenarios

### 1. Retrocompatibilidad de cookie (`localStorage`) y link directo
- **Given:** Un socio ya tiene `SocioId` guardado en `localStorage` (o abre su link directo `/{Key}`).
- **When:** Accede a `/`.
- **Then:** MUST visualizar su credencial directamente sin pedirle login, y persistir `SocioId` en `localStorage`.
- **Given:** No existe `SocioId` en `localStorage` (dispositivo nuevo o datos borrados).
- **When:** Accede a `/`.
- **Then:** MUST ver la pantalla de bienvenida con acceso directo a `/ingreso` (*Ingresar / Registrarme*) y `/Cambiar` (*Buscar por clave*).

### 2. Ingreso por DNI, activación por correo y autoregistro (`/ingreso`, `/activar-cuenta/{Id}/{Token}`)
- **Given:** Un socio ingresa su DNI en `/ingreso`.
- **When:** El DNI existe en `Socios` y ya tiene `PasswordHash`.
- **Then:** MUST solicitar su contraseña; si es válida, guarda `SocioId` en `localStorage` y navega a `/`. MUST ofrecer opción *"Olvidé mi contraseña"* que envía mail al correo registrado.
- **When:** El DNI existe en `Socios` pero NO tiene `PasswordHash`.
- **Then:** MUST mostrar el correo registrado enmascarado y permitir enviar un email con el **link de instalación** (`https://credencial-virtual-vicen-2668e.web.app/{Key}`) y un **link temporal (24 h)** a `/activar-cuenta/{Key}/{Token}` para crear su contraseña. Si no tiene email registrado, MUST bloquear y mostrar mensaje para contactar administración.
- **When:** El socio abre `/activar-cuenta/{Key}/{Token}` con un token válido y vigente y define su contraseña (doble verificación, mínimo 6 caracteres).
- **Then:** MUST guardar `PasswordHash`, invalidar el token, guardar `SocioId` en `localStorage` y redirigir a `/`.
- **When:** El DNI NO existe en `Socios`.
- **Then:** MUST mostrar el formulario de autoregistro (`Nombre` mín. 6 chars, `DNI`, `Nacimiento`, `Email`, `Teléfono`, `Password` x2 y foto opcional — sin pedir `Categoría` ni `Actividad`, que asigna administración). MUST guardar con `Codigo = ""`, `Categoria = ""`, `Actividad = ""`, foto en `FotoPendiente` (NUNCA en `Foto`), grabar `SocioId` y navegar a `/`.

### 3. Reglas de visibilidad en credencial (`/`) y subida de foto (`/mi-foto`)
- **Given:** Un socio con `Codigo` vacío abre `/`.
- **Then:** MUST ver estado **"Pendiente de aprobación administrativa"** y NO ver número de socio, estado de estacionamiento ni token.
- **Given:** Un socio aprobado sube una nueva foto desde `/mi-foto` o durante el registro.
- **Then:** La imagen MUST guardarse en `FotoPendiente` y NO mostrarse en la credencial; la credencial MUST renderizar exclusivamente `Foto` (aprobada) e informar con un badge si existe una foto pendiente.

### 4. Aprobación administrativa y configuración de correo (solo roles `9` y `8`)
- **Given:** Un usuario sin rol `8` ni `9` (`!_seteos.EsAdmin`) intenta abrir `/socios/aprobaciones` o `/admin/correo`.
- **Then:** MUST bloquear el acceso con `alert-danger`.
- **Given:** Un administrador (`Perfil 8` o `9`) abre `/socios/aprobaciones`.
- **Then:** MUST ver dos pestañas: **Altas pendientes** (`Codigo == ""`) y **Fotos pendientes** (`FotoPendiente != ""`).
- **When:** Aprueba un alta ingresando un `Codigo` válido y único junto con `Categoría` y `Actividad` obligatorias.
- **Then:** MUST asignar `Codigo`, `Categoría` y `Actividad` (y aprobar `FotoPendiente` si está marcado), guardar por `Key` y ofrecer al administrador **abrir WhatsApp** (`wa.me` con teléfono normalizado y mensaje con el link de instalación), **enviar el link por email** (o envío automático opcional) y **copiar el link**.
- **When:** Aprueba una foto pendiente.
- **Then:** MUST copiar `FotoPendiente` a `Foto` y limpiar `FotoPendiente`.
- **When:** Rechaza una foto pendiente.
- **Then:** MUST limpiar `FotoPendiente` conservando intacta la `Foto` aprobada anterior.
- **Given:** Un administrador abre `/admin/correo`.
- **Then:** MUST poder guardar `GMAIL_USER`, `GMAIL_APP_PASSWORD`, `Remitente` (en `ConfigCorreoSecretos`, excluido de backups RTDB) y ejecutar un envío de prueba.
