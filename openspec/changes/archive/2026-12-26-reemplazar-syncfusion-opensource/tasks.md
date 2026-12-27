# Tasks: reemplazar-syncfusion-opensource

- [x] Agregar paquetes MIT (`ExcelDataReader`, `System.Text.Encoding.CodePages`, `DocumentFormat.OpenXml`) y crear `CredencialVirtualWeb.Services/ExcelHelper.cs`.
- [x] Reemplazar `<SfGrid>` por tabla nativa Blazor + Bootstrap 5 en `Pages/Socios/Index.razor`.
- [x] Migrar `Pages/Socios/Exportar.razor` (`.xlsx` + nuevo botón `.csv`) e `ImportarDeSistema.razor` (4 handlers) a `ExcelHelper`.
- [x] Remover 100% las referencias y paquetes de Syncfusion (`CredencialVirtualWeb.csproj`, `Program.cs`, `_Imports.razor`, `wwwroot/index.html`).
- [x] Agregar tests unitarios en `CredencialVirtualWeb.Tests/ExcelHelperTests.cs`, ejecutar `dotnet test` y `dotnet build -c Release`, y escribir `verify-report.md`.
