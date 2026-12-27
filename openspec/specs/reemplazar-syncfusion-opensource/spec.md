# Spec: reemplazar-syncfusion-opensource

## Requirements & Scenarios

### 1. Eliminación total de Syncfusion
- **Then:** Ningún archivo del repositorio contiene `Syncfusion.Blazor`, `Syncfusion.XlsIO`, `SyncfusionLicenseProvider`, `<SfGrid>` ni referencias `_content/Syncfusion.Blazor`.

### 2. Grilla nativa de Socios (`/socios`)
- **Given:** Un usuario autorizado abre `/socios`.
- **Then:** Visualiza la tabla nativa Bootstrap 5 con buscador instantáneo (por código, nombre, DNI o categoría), selector de orden y tamaño de página, paginación anterior/siguiente y botones claros para **Estacionamiento**, **Modificar** y **Eliminar**.

### 3. Exportación Excel `.xlsx` y CSV (`/exportar`)
- **Given:** El usuario accede a `/exportar`.
- **When:** Pulsa **Reporte Socios Habilitados (Excel .xlsx)**.
- **Then:** Genera un archivo `.xlsx` válido con `DocumentFormat.OpenXml` (título, encabezados, datos y pie de cantidad) y lo descarga vía `JS.SaveAs`.
- **When:** Pulsa **Reporte Socios Habilitados (CSV)**.
- **Then:** Genera un archivo `.csv` UTF-8 con BOM y separador `;` (compatible con Excel en español) y lo descarga vía `JS.SaveAs`.

### 4. Importación `.xls` y `.xlsx` (`/importar`)
- **Given:** El usuario sube un archivo `.xls` o `.xlsx` en cualquiera de los 4 importadores de `/importar`.
- **Then:** `ExcelSheetReader` lee la primera hoja por coordenada de celda (`A2`, `Q5`, etc.), devolviendo `""` para celdas vacías y `dd/MM/yyyy` para fechas de Excel, preservando 100% la lógica de negocio existente.
