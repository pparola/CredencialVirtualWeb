# Proposal: Reemplazo de Syncfusion por Componentes Open-Source y Blazor Nativo

## Intent

Eliminar por completo las dependencias comerciales de **Syncfusion** (`Syncfusion.Blazor` y `Syncfusion.XlsIO.Net.Core`, licencia hardcodeada y assets pesados en Blazor WebAssembly) de **CredencialVirtualWeb**, reemplazándolas por código nativo Blazor + Bootstrap 5 para la grilla de socios y librerías open-source MIT (`ExcelDataReader` + `DocumentFormat.OpenXml`) más exportación CSV para planillas.

## Scope

### In Scope
- **Grilla nativa de Socios (`Pages/Socios/Index.razor`):** reemplazar `<SfGrid>` por tabla responsiva Blazor + Bootstrap 5 con búsqueda instantánea (código, nombre, DNI, categoría), ordenamiento por columna, paginación configurable y botones de acción con Bootstrap Icons (`Estacionamiento`, `Modificar`, `Eliminar`).
- **Motor Excel/CSV Open-Source (`CredencialVirtualWeb.Services/ExcelHelper.cs`):**
  - Lectura de `.xls` y `.xlsx` con `ExcelDataReader` (MIT) + `System.Text.Encoding.CodePages`, exponiendo `GetCellValue("A2")` compatible con el mapeo exacto de columnas de `ImportarDeSistema.razor`.
  - Escritura de `.xlsx` nativo con `DocumentFormat.OpenXml` (MIT, sin dependencias gráficas en WASM) y generación de **CSV (UTF-8 con BOM)** para Excel.
- **Migración de `Exportar.razor` e `ImportarDeSistema.razor`:**
  - `Exportar.razor`: mantiene descarga **Excel `.xlsx`** y suma descarga **CSV** (`.csv`).
  - `ImportarDeSistema.razor`: migra los 4 importadores (`HandleJugadoresFile`, `HandleSociosFile`, `HandleFotosFile`, `HandleSaldosFile`) a `ExcelSheetReader`.
- **Limpieza total de Syncfusion:** quitar paquetes de `CredencialVirtualWeb.csproj`, quitar `AddSyncfusionBlazor()` y `SyncfusionLicenseProvider` de `Program.cs` (registrando `CodePagesEncodingProvider`), quitar `@using Syncfusion.*` de `_Imports.razor` y CSS/JS de Syncfusion de `wwwroot/index.html`.
- **Tests unitarios (xUnit):** agregar `ExcelHelperTests.cs` verificando ida y vuelta `.xlsx` (escribir y releer por celda), formato de fechas, lectura de celdas vacías y generación CSV con escape RFC-4180.

### Out of Scope
- Rediseño visual del resto de pantallas que ya usan Bootstrap nativo.

## Rollback Plan

Restaurar `CredencialVirtualWeb.csproj`, `Program.cs`, `_Imports.razor`, `index.html`, `Index.razor`, `Exportar.razor` e `ImportarDeSistema.razor` y eliminar `ExcelHelper.cs`.

## Success Criteria

- [ ] Cero referencias a `Syncfusion` en todo el repositorio (`csproj`, `.cs`, `.razor`, `index.html`).
- [ ] `/socios` ofrece búsqueda, ordenamiento, paginación y acciones con Blazor + Bootstrap 5.
- [ ] `/exportar` genera tanto `.xlsx` válido como `.csv` (UTF-8 BOM), e `/importar` lee `.xls` y `.xlsx` con el mismo mapeo de columnas.
- [ ] `dotnet test` y `dotnet build -c Release` pasan con 0 errores.
