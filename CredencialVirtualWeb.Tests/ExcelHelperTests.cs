using System.Text;
using CredencialVirtualWeb.Services;
using Xunit;

namespace CredencialVirtualWeb.Tests;

public class ExcelHelperTests
{
    [Fact]
    public void CreateXlsxBytes_And_ExcelSheetReader_RoundTrip_PreservesCoordinatesAndValues()
    {
        var headers = new[] { "Codigo", "Nombre", "Foto", "Habilitado", "Link", "Telefono", "Ult.Mod." };
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "101", "Pérez, Juan", "https://img/1", "Habilitado hasta 31/12/2026", "https://app/1", "1155551234", "2026-04-01" },
            new[] { "205", "Gómez, María Ñ", "", "No Habilitado", "https://app/2", "", "2026-04-02" }
        };

        var bytes = ExcelHelper.CreateXlsxBytes(
            sheetName: "Socios",
            title: "Club Vicentinos - Reporte de Socios Habilitados",
            headers: headers,
            rows: rows,
            footerText: "Cantidad de Socios Habilitados 2",
            columnWidths: new double[] { 10, 35, 15, 25, 50, 15, 15 });

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 100);
        // Archivo ZIP válido (PK\x03\x04)
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);

        using var ms = new MemoryStream(bytes);
        var reader = ExcelSheetReader.FromStream(ms);

        Assert.Equal("Club Vicentinos - Reporte de Socios Habilitados", reader.GetCellValue("A1"));
        Assert.Equal(string.Empty, reader.GetCellValue("A2"));
        Assert.Equal("Codigo", reader.GetCellValue("A3"));
        Assert.Equal("Ult.Mod.", reader.GetCellValue("G3"));
        Assert.Equal("101", reader.GetCellValue("A4"));
        Assert.Equal("Pérez, Juan", reader.GetCellValue("B4"));
        Assert.Equal("Habilitado hasta 31/12/2026", reader.GetCellValue("D4"));
        Assert.Equal("205", reader.GetCellValue("A5"));
        Assert.Equal("Gómez, María Ñ", reader.GetCellValue("B5"));
        Assert.Equal("Cantidad de Socios Habilitados 2", reader.GetCellValue("A6"));

        // Celdas fuera de rango o inexistentes devuelven string vacío sin lanzar excepción
        Assert.Equal(string.Empty, reader.GetCellValue("A99"));
        Assert.Equal(string.Empty, reader.GetCellValue("Z4"));
        Assert.Equal(string.Empty, reader.GetCellValue(""));
        Assert.Equal(string.Empty, reader.GetCellValue("INVALID"));
    }

    [Fact]
    public void CreateXlsxBytes_WithoutTitle_StartsAtRow1AndSupportsImportarLayout()
    {
        var headers = new[] { "Socio", "Cat", "C", "Acuerdo", "Forma", "MesVig", "MesAnt", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Saldo" };
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "(117-Juan)", "Activo", "", "Si", "Débito", "1000", "1000", "", "", "", "", "", "", "", "", "", "1500" }
        };

        var bytes = ExcelHelper.CreateXlsxBytes("Saldos", null, headers, rows);

        using var ms = new MemoryStream(bytes);
        var sheet = ExcelSheetReader.FromStream(ms);

        Assert.Equal("(117-Juan)", sheet.GetCellValue("A2"));
        Assert.Equal("Activo", sheet.GetCellValue("B2"));
        Assert.Equal("Si", sheet.GetCellValue("D2"));
        Assert.Equal("Débito", sheet.GetCellValue("E2"));
        Assert.Equal("1500", sheet.GetCellValue("Q2"));
        Assert.Equal(string.Empty, sheet.GetCellValue("A3"));
    }

    [Theory]
    [InlineData("A", 0)]
    [InlineData("B", 1)]
    [InlineData("Q", 16)]
    [InlineData("Z", 25)]
    [InlineData("AA", 26)]
    [InlineData("ab", 27)]
    [InlineData("", -1)]
    [InlineData("1A", -1)]
    public void ColumnLettersToIndex_ConvertsCorrectly(string letters, int expected)
    {
        Assert.Equal(expected, ExcelSheetReader.ColumnLettersToIndex(letters));
    }

    [Fact]
    public void CreateCsvBytes_IncludesUtf8Bom_EscapesFields_AndPreservesAccents()
    {
        var headers = new[] { "Codigo", "Nombre", "Observación" };
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "10", "Pérez; Juan", "Con \"comillas\" y ñ" },
            new[] { "20", "Línea 1\nLínea 2", "Normal" }
        };

        var bytes = ExcelHelper.CreateCsvBytes(headers, rows, ';');

        // Verifica BOM UTF-8 (EF BB BF)
        Assert.True(bytes.Length >= 3);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("Codigo;Nombre;Observación", text);
        Assert.Contains("10;\"Pérez; Juan\";\"Con \"\"comillas\"\" y ñ\"", text);
        Assert.Contains("20;\"Línea 1\nLínea 2\";Normal", text);
    }
}
