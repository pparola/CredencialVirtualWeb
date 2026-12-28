# Diseño UI en Figma — Credencial Virtual Web

Archivo fuente editable en Figma (100% construido con variables locales, estilos tipográficos/sombra e instancias de componentes reutilizables):

- **Abrir en Figma:** https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f

---

## Pantallas incluidas

| # | Pantalla | Dispositivo | Nodo en Figma |
|---|---|---|---|
| — | **Design System · Components** | Componentes base (`Brand/ClubShield`, `UI/InputField`, `UI/Button/Primary`, `UI/Button/Secondary`, `UI/Alert/Info`, `UI/AdminTile`) | [Ver componentes](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=2-30) |
| `01` | **Ingreso Socios — DNI** (`/ingreso`, Paso 1) | Mobile PWA `390×844` | [Ver pantalla 01](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=3-3) |
| `02` | **Ingreso Socios — Contraseña** (`/ingreso`, Paso 2) | Mobile PWA `390×844` | [Ver pantalla 02](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=3-33) |
| `03` | **Login Administración** (`/login`) | Desktop `1280×800` | [Ver pantalla 03](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=3-66) |
| `04` | **Credencial Digital — Aprobada** (`/`) | Mobile PWA `390×844` | [Ver pantalla 04](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=6-50) |
| `05` | **Credencial — Pendiente de Aprobación** (`/`) | Mobile PWA `390×844` | [Ver pantalla 05](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=6-92) |
| `06` | **Panel de Administración Minimalista** (`/administracion`) | Desktop `1280×820` | [Ver pantalla 06](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=6-133) |
| `07` | **Bandeja de Aprobaciones** (`/socios/aprobaciones`) | Desktop `1280×820` | [Ver pantalla 07](https://www.figma.com/design/ag5YPmMRnWO12ScSO0fB3f?node-id=6-299) |

---

## Vistas previas exportadas

### 1. Login y Acceso (`01` · `02` · `03`)
![Pantallas de Login y Acceso](./01-login-screens.png)

### 2. Credencial Digital, Panel Minimalista y Aprobaciones (`04` · `05` · `06` · `07`)
![Pantallas Principales](./02-app-screens.png)

---

## Tokens principales (`Credencial Virtual Tokens`)

| Token | Valor | Uso |
|---|---|---|
| `brand/navy-dark` | `#071952` | Fondo principal, sidebar y cabecera institucional |
| `brand/navy` | `#0D2B82` | Degradado hero, íconos y caja de Token |
| `brand/orange` | `#F95715` | Barra superior, diagonal del carnet y aro de foto |
| `action/primary` | `#1B6EC2` | Botones primarios y enlaces de acción |
| `surface/card` | `#FFFFFF` | Tarjetas principales |
| `surface/subtle` | `#F8FAFC` | Pies de tarjeta y contenedores secundarios |
| `text/primary` / `text/muted` | `#0F172A` / `#64748B` | Jerarquía tipográfica (`Inter`) |
| `radius/input` · `card` · `hero` | `8px` · `16px` · `20px` | Bordes consistentes Bootstrap 5 |
