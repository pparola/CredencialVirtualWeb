using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using ExcelDataReader;

namespace CredencialVirtualWeb.Services
{
    /// <summary>
    /// Lector liviano open-source (MIT) compatible con .xls y .xlsx en Blazor WebAssembly.
    /// Permite acceder por coordenada de celda ("A2", "Q5", etc.) devolviendo string vacío si no existe.
    /// </summary>
    public class ExcelSheetReader
    {
        private static readonly Regex CellRefRegex = new Regex(@"^([A-Za-z]+)(\d+)$", RegexOptions.Compiled);
        private static bool _encodingRegistered;

        private readonly List<string[]> _rows;

        private ExcelSheetReader(List<string[]> rows)
        {
            _rows = rows;
        }

        public int RowCount => _rows.Count;

        public static void EnsureEncodingProvider()
        {
            if (!_encodingRegistered)
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                _encodingRegistered = true;
            }
        }

        public static ExcelSheetReader FromStream(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            EnsureEncodingProvider();

            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            var rows = new List<string[]>();
            using var reader = ExcelReaderFactory.CreateReader(stream);
            while (reader.Read())
            {
                int fieldCount = reader.FieldCount;
                var rowValues = new string[fieldCount];
                for (int c = 0; c < fieldCount; c++)
                {
                    rowValues[c] = FormatCellValue(reader.GetValue(c));
                }
                rows.Add(rowValues);
            }

            return new ExcelSheetReader(rows);
        }

        public static int ColumnLettersToIndex(string letters)
        {
            if (string.IsNullOrWhiteSpace(letters)) return -1;
            int col = 0;
            foreach (char ch in letters.Trim().ToUpperInvariant())
            {
                if (ch < 'A' || ch > 'Z') return -1;
                col = col * 26 + (ch - 'A' + 1);
            }
            return col - 1;
        }

        public string GetCellValue(string cellRef)
        {
            if (string.IsNullOrWhiteSpace(cellRef)) return string.Empty;
            var match = CellRefRegex.Match(cellRef.Trim());
            if (!match.Success) return string.Empty;

            int colIdx = ColumnLettersToIndex(match.Groups[1].Value);
            if (!int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rowNum))
            {
                return string.Empty;
            }

            int rowIdx = rowNum - 1;
            if (rowIdx < 0 || rowIdx >= _rows.Count) return string.Empty;
            var row = _rows[rowIdx];
            if (colIdx < 0 || colIdx >= row.Length) return string.Empty;
            return row[colIdx] ?? string.Empty;
        }

        private static string FormatCellValue(object? raw)
        {
            if (raw == null || raw is DBNull) return string.Empty;
            if (raw is DateTime dt)
            {
                return dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            if (raw is double d)
            {
                if (Math.Abs(d - Math.Truncate(d)) < 1e-9)
                {
                    return ((long)Math.Truncate(d)).ToString(CultureInfo.InvariantCulture);
                }
                return d.ToString(CultureInfo.InvariantCulture);
            }
            if (raw is float f)
            {
                return f.ToString(CultureInfo.InvariantCulture);
            }
            if (raw is decimal dec)
            {
                return dec.ToString(CultureInfo.InvariantCulture);
            }
            return Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
        }
    }

    /// <summary>
    /// Generador open-source (MIT) de planillas Excel (.xlsx vía DocumentFormat.OpenXml) y CSV (UTF-8 BOM).
    /// </summary>
    public static class ExcelHelper
    {
        public static byte[] CreateXlsxBytes(
            string sheetName,
            string? title,
            IReadOnlyList<string> headers,
            IReadOnlyList<IReadOnlyList<string>> rows,
            string? footerText = null,
            IReadOnlyList<double>? columnWidths = null)
        {
            using var ms = new MemoryStream();
            using (var document = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook))
            {
                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                var sheetData = new SheetData();
                var worksheet = new Worksheet();

                if (columnWidths != null && columnWidths.Count > 0)
                {
                    var columns = new Columns();
                    for (int i = 0; i < columnWidths.Count; i++)
                    {
                        columns.Append(new Column
                        {
                            Min = (uint)(i + 1),
                            Max = (uint)(i + 1),
                            Width = columnWidths[i],
                            CustomWidth = true
                        });
                    }
                    worksheet.Append(columns);
                }

                worksheet.Append(sheetData);
                worksheetPart.Worksheet = worksheet;

                var sheets = workbookPart.Workbook.AppendChild(new Sheets());
                sheets.Append(new Sheet
                {
                    Id = workbookPart.GetIdOfPart(worksheetPart),
                    SheetId = 1,
                    Name = string.IsNullOrWhiteSpace(sheetName) ? "Reporte" : sheetName.Trim()
                });

                uint rowIndex = 1;

                if (!string.IsNullOrWhiteSpace(title))
                {
                    sheetData.Append(CreateRow(rowIndex, new[] { title }));
                    rowIndex += 2; // Deja una fila libre como el diseño previo
                }

                if (headers != null && headers.Count > 0)
                {
                    sheetData.Append(CreateRow(rowIndex, headers));
                    rowIndex++;
                }

                if (rows != null)
                {
                    foreach (var dataRow in rows)
                    {
                        sheetData.Append(CreateRow(rowIndex, dataRow));
                        rowIndex++;
                    }
                }

                if (!string.IsNullOrWhiteSpace(footerText))
                {
                    sheetData.Append(CreateRow(rowIndex, new[] { footerText }));
                }

                worksheetPart.Worksheet.Save();
                workbookPart.Workbook.Save();
            }

            return ms.ToArray();
        }

        public static byte[] CreateCsvBytes(
            IReadOnlyList<string> headers,
            IReadOnlyList<IReadOnlyList<string>> rows,
            char separator = ';')
        {
            var sb = new StringBuilder();
            if (headers != null && headers.Count > 0)
            {
                sb.AppendLine(string.Join(separator, headers.Select(v => EscapeCsvField(v, separator))));
            }
            if (rows != null)
            {
                foreach (var row in rows)
                {
                    sb.AppendLine(string.Join(separator, row.Select(v => EscapeCsvField(v, separator))));
                }
            }

            // UTF-8 con BOM para que Excel en español reconozca acentos y ñ automáticamente
            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
            var result = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, result, preamble.Length, contentBytes.Length);
            return result;
        }

        private static string EscapeCsvField(string? value, char separator)
        {
            var str = value ?? string.Empty;
            bool mustQuote = str.Contains(separator) || str.Contains('"') || str.Contains('\n') || str.Contains('\r');
            if (!mustQuote) return str;
            return "\"" + str.Replace("\"", "\"\"") + "\"";
        }

        private static Row CreateRow(uint rowIndex, IReadOnlyList<string> values)
        {
            var row = new Row { RowIndex = rowIndex };
            for (int c = 0; c < values.Count; c++)
            {
                string colName = GetColumnName(c);
                var cell = new Cell
                {
                    CellReference = $"{colName}{rowIndex}",
                    DataType = CellValues.InlineString,
                    InlineString = new InlineString(new Text(values[c] ?? string.Empty))
                };
                row.Append(cell);
            }
            return row;
        }

        private static string GetColumnName(int zeroBasedIndex)
        {
            int dividend = zeroBasedIndex + 1;
            string colName = string.Empty;
            while (dividend > 0)
            {
                int modulo = (dividend - 1) % 26;
                colName = Convert.ToChar('A' + modulo) + colName;
                dividend = (dividend - modulo) / 26;
            }
            return colName;
        }
    }
}
