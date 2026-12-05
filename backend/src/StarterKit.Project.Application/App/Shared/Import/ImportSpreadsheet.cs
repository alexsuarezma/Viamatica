using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using MiniExcelLibs;
using MiniExcelLibs.Attributes;
using MiniExcelLibs.Csv;
using MiniExcelLibs.OpenXml;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Shared.Import
{
    public enum ImportFileFormat
    {
        Xlsx,
        Csv
    }

    /// <summary>Fila leída del archivo: número de fila (la 1 es el encabezado) y valores recortados por columna.</summary>
    public sealed class ImportRow
    {
        private readonly IReadOnlyDictionary<string, string> _values;

        public ImportRow(int number, IReadOnlyDictionary<string, string> values)
        {
            Number = number;
            _values = values;
        }

        public int Number { get; }

        /// <summary>Valor recortado o <c>null</c> si la celda está vacía o la columna no existe.</summary>
        public string this[string column] => _values.TryGetValue(column, out var value) ? value : null;
    }

    /// <summary>
    /// Lectura y escritura de plantillas con MiniExcel (S-55): límites de tamaño, filas y extensión; CSV con <c>;</c> o
    /// <c>,</c> (se detecta por el encabezado) y UTF-8 con o sin BOM; todo se lee como texto para no perder ceros a la izquierda.
    /// </summary>
    public static class ImportSpreadsheet
    {
        public const int MaxFileSizeMb = 5;
        public const long MaxFileSizeBytes = MaxFileSizeMb * 1024L * 1024L;
        public const int MaxRows = 1000;

        /// <summary>Valida nombre y tamaño antes de leer. Lanza <c>ImportInvalidExtension</c> o <c>ImportFileTooLarge</c>.</summary>
        public static ImportFileFormat ValidateFile(string fileName, long length)
        {
            var format = ParseExtension(fileName) ?? throw new BusinessRuleException("ImportInvalidExtension");
            if (length > MaxFileSizeBytes)
            {
                throw new BusinessRuleException("ImportFileTooLarge", MaxFileSizeMb);
            }

            if (length <= 0)
            {
                throw new BusinessRuleException("Import.EmptyFile");
            }

            return format;
        }

        public static ImportFileFormat? ParseExtension(string fileName)
        {
            return Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
            {
                ".xlsx" => ImportFileFormat.Xlsx,
                ".csv" => ImportFileFormat.Csv,
                _ => null
            };
        }

        /// <summary>
        /// Lee las filas no vacías. Lanza <c>Import.UnreadableFile</c>, <c>Import.MissingColumns</c>, <c>Import.EmptyFile</c>
        /// o <c>ImportTooManyRows</c>.
        /// </summary>
        public static IReadOnlyList<ImportRow> Read(Stream content, ImportFileFormat format, IReadOnlyCollection<string> requiredColumns)
        {
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);
            if (buffer.Length > MaxFileSizeBytes)
            {
                throw new BusinessRuleException("ImportFileTooLarge", MaxFileSizeMb);
            }

            if (format == ImportFileFormat.Xlsx)
            {
                EnsureSafeXlsx(buffer);
            }

            var configuration = format == ImportFileFormat.Csv ? CsvConfigurationFor(buffer) : null;
            var excelType = format == ImportFileFormat.Csv ? ExcelType.CSV : ExcelType.XLSX;

            try
            {
                buffer.Position = 0;
                var headers = MiniExcel.GetColumns(buffer, useHeaderRow: true, excelType: excelType, configuration: configuration)?
                    .Select(NormalizeHeader)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>();
                var missing = requiredColumns.Where(c => !headers.Contains(c)).ToList();
                if (missing.Count > 0)
                {
                    throw new BusinessRuleException("Import.MissingColumns", string.Join(", ", missing));
                }

                buffer.Position = 0;
                var rows = new List<ImportRow>();
                var number = 1;
                foreach (IDictionary<string, object> raw in MiniExcel.Query(buffer, useHeaderRow: true, excelType: excelType, configuration: configuration))
                {
                    number++;
                    if (number > MaxPhysicalRows)
                    {
                        // Tope también de filas físicas (vacías incluidas): una hoja con millones de filas en blanco no se recorre.
                        throw new BusinessRuleException("ImportTooManyRows", MaxRows);
                    }

                    var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var (key, value) in raw)
                    {
                        values[NormalizeHeader(key)] = ToText(value);
                    }

                    if (values.Values.All(string.IsNullOrEmpty))
                    {
                        continue;
                    }

                    if (rows.Count == MaxRows)
                    {
                        throw new BusinessRuleException("ImportTooManyRows", MaxRows);
                    }

                    rows.Add(new ImportRow(number, values));
                }

                if (rows.Count == 0)
                {
                    throw new BusinessRuleException("Import.EmptyFile");
                }

                return rows;
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception)
            {
                // Archivo corrupto o con otro formato (p. ej. un .csv renombrado a .xlsx).
                throw new BusinessRuleException("Import.UnreadableFile");
            }
        }

        private const int MaxPhysicalRows = MaxRows * 5;
        private const int MaxZipEntries = 200;
        private const long MaxUncompressedBytes = 50L * 1024 * 1024;
        private const int MaxCompressionRatio = 100;

        /// <summary>
        /// Un .xlsx es un zip: antes de parsearlo se acotan entradas, tamaño descomprimido declarado y relación de compresión, para
        /// que un archivo de pocos MB no se infle a cientos (bomba zip). Lanza <c>Import.UnreadableFile</c>.
        /// </summary>
        private static void EnsureSafeXlsx(MemoryStream buffer)
        {
            buffer.Position = 0;
            try
            {
                using var zip = new ZipArchive(buffer, ZipArchiveMode.Read, leaveOpen: true);
                if (zip.Entries.Count > MaxZipEntries)
                {
                    throw new BusinessRuleException("Import.UnreadableFile");
                }

                long total = 0;
                foreach (var entry in zip.Entries)
                {
                    total += entry.Length;
                    var ratio = entry.CompressedLength > 0 ? entry.Length / entry.CompressedLength : entry.Length;
                    if (total > MaxUncompressedBytes || (entry.Length > 1024 * 1024 && ratio > MaxCompressionRatio))
                    {
                        throw new BusinessRuleException("Import.UnreadableFile");
                    }
                }
            }
            catch (InvalidDataException)
            {
                throw new BusinessRuleException("Import.UnreadableFile");
            }
            finally
            {
                buffer.Position = 0;
            }
        }

        /// <summary>Plantilla con el encabezado y una fila de ejemplo; en xlsx todas las columnas son de texto.</summary>
        public static byte[] BuildTemplate(IReadOnlyList<string> columns, IReadOnlyDictionary<string, string> sample, ImportFileFormat format)
        {
            var row = columns.ToDictionary(c => c, c => (object)(sample.TryGetValue(c, out var v) ? v : string.Empty));
            using var output = new MemoryStream();
            if (format == ImportFileFormat.Csv)
            {
                // ';' para que Excel en es-EC abra el archivo en columnas; BOM para que muestre bien las tildes.
                var csv = new CsvConfiguration
                {
                    Seperator = ';',
                    StreamWriterFunc = stream => new StreamWriter(stream, new UTF8Encoding(true))
                };
                MiniExcel.SaveAs(output, new[] { row }, excelType: ExcelType.CSV, configuration: csv);
            }
            else
            {
                var xlsx = new OpenXmlConfiguration
                {
                    DynamicColumns = columns.Select(c => new DynamicExcelColumn(c) { Format = "@", Width = 22 }).ToArray()
                };
                MiniExcel.SaveAs(output, new[] { row }, sheetName: "Datos", excelType: ExcelType.XLSX, configuration: xlsx);
            }

            return output.ToArray();
        }

        public static string ContentType(ImportFileFormat format) => format == ImportFileFormat.Csv
            ? "text/csv"
            : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public static string Extension(ImportFileFormat format) => format == ImportFileFormat.Csv ? ".csv" : ".xlsx";

        private static CsvConfiguration CsvConfigurationFor(MemoryStream buffer)
        {
            buffer.Position = 0;
            using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var header = reader.ReadLine() ?? string.Empty;
            var separator = header.Count(c => c == ';') > header.Count(c => c == ',') ? ';' : ',';
            return new CsvConfiguration
            {
                Seperator = separator,
                StreamReaderFunc = stream => new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true)
            };
        }

        private static string NormalizeHeader(string header) => (header ?? string.Empty).Trim().Trim('\uFEFF').Trim();

        /// <summary>Celdas a texto: números sin decimales ni separadores, fechas en ISO <c>yyyy-MM-dd</c>.</summary>
        private static string ToText(object value)
        {
            var text = value switch
            {
                null => null,
                string s => s,
                DateTime d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                double d when d % 1 == 0 => d.ToString("0", CultureInfo.InvariantCulture),
                decimal d when d % 1 == 0 => d.ToString("0", CultureInfo.InvariantCulture),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };

            text = text?.Trim();
            return string.IsNullOrEmpty(text) ? null : text;
        }
    }
}
