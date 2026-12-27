# Proposal: Autoregistro de Socios, Aprobación Administrativa y Foto Pendiente

## Intent

Hoy en `CredencialVirtualWeb` todos los socios deben ser cargados manualmente por un administrador y acceden solo mediante una `Key` enviada por fuera. Se busca replicar el flujo de **Club Los Pinos**: los socios ingresan por DNI (registro autónomo o activación por email), su credencial queda bloqueada hasta que un administrador (`Perfil 8` o `9`) les asigne su `Codigo` de socio, y toda foto nueva cargada por el socio permanece oculta hasta aprobación manual.

## Scope

### In Scope
- **Modelo y Servicios (`Shared/Socio.cs`, `CredencialVirtualWeb.Services/`):**
  - Extender `Socio` (100% retrocompatible) con `PasswordHash`, `FotoPendiente`, `ActivacionToken`, `ActivacionTokenExpira`.
  - Agregar `PasswordHasher` (PBKDF2-SHA256) y operaciones por `Key` en `SociosServicio` (`ListarConKey`, `LeerConKeyXDni`, `ModificarPorKey`, `EliminarPorKey`) para gestionar pendientes sin `Codigo`.
  - Servicio de correo (`MailServicio`) respaldado por Cloud Function (`functions/` con Nodemailer Gmail SMTP, configurable desde panel admin, igual que Los Pinos) para enviar el **link de instalación** (`https://credencial-virtual-vicen-2668e.web.app/{Key}`) y el **link de activación/recupero de contraseña**.
- **UI Pública de Socios:**
  - `/ingreso`: flujo por **DNI** → (a) existente con password: login; (b) existente en padrón sin password: envío de mail al correo registrado con link de instalación + link para definir password; (c) inexistente: formulario de **autoregistro** (`Codigo = ""`, foto sube a `FotoPendiente`).
  - `/activar-cuenta/{Id}/{Token}`: creación/recupero de contraseña (doble verificación, mín. 6 caracteres).
  - `/` (`Index.razor`): bloquea carnet/estacionamiento si `Codigo == ""` (muestra estado *Pendiente de aprobación*); solo muestra `Foto` aprobada (nunca `FotoPendiente`); agrega acción para que el socio suba/actualice su foto a `FotoPendiente`.
- **UI de Administración (solo `Perfil 8` y `9` — `_seteos.EsAdmin`):**
  - `/socios/aprobaciones` (con contador en `/administracion`): pestaña **Altas pendientes** (revisar datos, asignar `Codigo` único, aprobar alta + foto opcional y enviar mail con link de instalación, o rechazar) y pestaña **Fotos pendientes** (comparar foto actual vs nueva, aprobar o rechazar).
  - `/admin/correo`: configuración web de Gmail SMTP + botón de envío de prueba (mismo patrón que Los Pinos).

### Out of Scope
- Cambios en cuotas, caja o portería.
- Despliegue a producción sin confirmación explícita.

## Approach

Reutilizar Firebase RTDB y Firebase Storage existentes. Identificar solicitudes pendientes por Firebase `Key` hasta asignar `Codigo`. Enviar correos desde una Cloud Function HTTP (`/api/mail/**` con rewrite en `firebase.json`) usando Gmail SMTP y configuración en RTDB restringida a `_seteos.EsAdmin` (con fallback visual de "Copiar link de instalación/activación" si aún no se configura SMTP/Blaze).

## Affected Areas

| Area | Impact | Description |
|---|---|---|
| `Shared/Socio.cs` | Modified | Campos `PasswordHash`, `FotoPendiente`, `ActivacionToken`, `ActivacionTokenExpira` |
| `CredencialVirtualWeb.Services/{SociosServicio,PasswordHasher,MailServicio}.cs` | Modified/New | CRUD por Key, hash seguro, cliente HTTP de correo |
| `CredencialVirtualWeb/Pages/{Ingreso,ActivarCuenta,MiFoto,Index,Administracion}.razor` | New/Modified | Flujo DNI, registro, activación, subida foto pendiente, estado pendiente en carnet |
| `CredencialVirtualWeb/Pages/Socios/Aprobaciones.razor` & `Pages/Admin/Correo.razor` | New | Bandeja de aprobación (roles 8/9) y config SMTP web |
| `functions/` & `firebase.json` | New/Modified | Cloud Function Nodemailer Gmail SMTP + rewrite `/api/mail/**` |
| `CredencialVirtualWeb.Tests/` | New | Tests xUnit para `PasswordHasher`, reglas de aprobación/foto y validación de tokens |

## Risks

| Risk | Likelihood | Mitigation |
|---|---|---|
| Proyecto `credencial-virtual-vicen-2668e` en plan Spark (sin Cloud Functions) | Med | Confirmar plan Blaze; incluir fallback en UI admin para copiar/compartir link de instalación/activación |
| Colisión de `Codigo` al aprobar | Low | Validar unicidad de `Codigo` contra RTDB antes de persistir |
| Exposición de foto no aprobada | Low | Separar `Foto` (aprobada) de `FotoPendiente` (oculta en `Index.razor`) |

## Rollback Plan

Revertir el commit con `git revert <hash>`. Los campos nuevos en `Socio` tienen defaults vacíos y no rompen registros existentes ni el acceso previo por `/{Id}`.

## Dependencies

- Plan **Blaze** en Firebase (`credencial-virtual-vicen-2668e`) y cuenta Gmail + App Password para el envío automático de correos.

## Success Criteria

- [ ] Un socio nuevo se registra por DNI y queda con `Codigo = ""` y estado *Pendiente* en su credencial.
- [ ] Un socio existente sin password recibe en su mail registrado el link de instalación y el link de activación de contraseña.
- [ ] Toda foto subida por el socio se guarda en `FotoPendiente` y no se muestra en la credencial hasta aprobación de rol `8` o `9`.
- [ ] Solo roles `8` y `9` acceden a `/socios/aprobaciones` para asignar `Codigo` único y aprobar/rechazar altas y fotos.
- [ ] `dotnet test` y `dotnet build -c Release` finalizan con `0` errores.
