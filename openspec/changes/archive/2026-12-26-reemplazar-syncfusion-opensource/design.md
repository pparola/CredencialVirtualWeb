# Design: reemplazar-syncfusion-opensource

- Paquetes MIT agregados a `CredencialVirtualWeb.Services.csproj`:
  - `ExcelDataReader` `3.7.0`
  - `System.Text.Encoding.CodePages` `8.0.0`
  - `DocumentFormat.OpenXml` `3.1.0`
- `CredencialVirtualWeb.Services/ExcelHelper.cs`:
  - `ExcelSheetReader.FromStream(Stream)` + `GetCellValue(string cellRef)` + `ColumnLettersToIndex(string letters)`
  - `ExcelHelper.CreateXlsxBytes(sheetName, title, headers, rows, footerText)`
  - `ExcelHelper.CreateCsvBytes(headers, rows)`
- `CredencialVirtualWeb/Program.cs`: registrar `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` y remover Syncfusion.
- `CredencialVirtualWeb/Pages/Socios/Index.razor`: tabla nativa Bootstrap 5 con búsqueda, orden y paginación.
- `CredencialVirtualWeb/Pages/Socios/Exportar.razor`: compartir preparación de filas entre `.xlsx` y `.csv`.
- `CredencialVirtualWeb/Pages/Socios/ImportarDeSistema.razor`: reemplazar `ExcelEngine` por `ExcelSheetReader.FromStream(streamExcel)`.
