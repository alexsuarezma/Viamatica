using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Transactions;
using Abp;
using Abp.UI;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Shared.Import
{
    /// <summary>Error de una columna detectado al leer la fila (obligatorio, largo, formato). El mensaje ya está localizado.</summary>
    public class ImportFieldException : Exception
    {
        public ImportFieldException(string field, string message)
            : base(message)
        {
            Field = field;
        }

        public string Field { get; }
    }

    /// <summary>
    /// Flujo común de la carga masiva (S-55, skill <c>carga-masiva</c>): valida el archivo, lee las filas, interpreta cada una,
    /// descarta los duplicados dentro del archivo y procesa cada fila válida en su propia UoW (<c>RequiresNew</c>), así una
    /// fila mala no revierte las buenas. Las reglas son las de los managers; aquí sólo se valida la forma de cada columna,
    /// igual que lo harían los DTO del alta manual. Nunca se registran valores de las filas.
    /// </summary>
    public abstract class ImportServiceBase<TRow> : AbpServiceBase
        where TRow : class
    {
        protected ImportServiceBase()
        {
            LocalizationSourceName = ProjectConsts.LocalizationSourceName;
        }

        /// <summary>Nombre para el log ("usuarios", "socios").</summary>
        protected abstract string ResourceName { get; }

        /// <summary>Columnas de la plantilla, en orden.</summary>
        public abstract IReadOnlyList<string> Columns { get; }

        /// <summary>Columnas que deben estar en el encabezado (las opcionales pueden faltar).</summary>
        protected virtual IReadOnlyList<string> RequiredColumns => Columns;

        /// <summary>Fila de ejemplo de la plantilla.</summary>
        protected abstract IReadOnlyDictionary<string, string> SampleRow { get; }

        /// <summary>Columna asociada a cada clave de error de negocio, para el campo <c>field</c> del resultado.</summary>
        protected abstract IReadOnlyDictionary<string, string> FieldByErrorKey { get; }

        public byte[] BuildTemplate(ImportFileFormat format) => ImportSpreadsheet.BuildTemplate(Columns, SampleRow, format);

        /// <summary>Lanza <c>ImportInvalidExtension</c>, <c>ImportFileTooLarge</c>, <c>ImportTooManyRows</c> y similares antes de procesar.</summary>
        protected async Task<ImportResultDto> RunAsync(string fileName, long length, Stream content)
        {
            var format = ImportSpreadsheet.ValidateFile(fileName, length);
            var rows = ImportSpreadsheet.Read(content, format, RequiredColumns);
            var result = new ImportResultDto { Total = rows.Count };

            var parsed = new List<(ImportRow Row, TRow Data)>();
            foreach (var row in rows)
            {
                try
                {
                    parsed.Add((row, Parse(row)));
                }
                catch (Exception ex)
                {
                    AddError(result, row.Number, ex);
                }
            }

            var unique = RemoveDuplicates(parsed, result);
            await PrepareAsync();
            foreach (var (row, data) in unique)
            {
                try
                {
                    using (var uow = UnitOfWorkManager.Begin(TransactionScopeOption.RequiresNew))
                    {
                        await ImportRowAsync(data);
                        await uow.CompleteAsync();
                    }

                    result.AddSuccess();
                }
                catch (Exception ex)
                {
                    AddError(result, row.Number, ex);
                }
            }

            result.Errors = result.Errors.OrderBy(e => e.Row).ToList();
            Logger.Info($"Importación de {ResourceName}: {result.Total} filas, {result.Succeeded} correctas, {result.Failed} con error");
            return result;
        }

        /// <summary>Se llama una vez antes de procesar las filas (p. ej. para consultar permisos).</summary>
        protected virtual Task PrepareAsync() => Task.CompletedTask;

        /// <summary>Convierte la fila en datos del alta; lanza <see cref="ImportFieldException"/> si una columna no es válida.</summary>
        protected abstract TRow Parse(ImportRow row);

        /// <summary>Claves que no pueden repetirse dentro del archivo: (columna, valor normalizado).</summary>
        protected abstract IEnumerable<(string Field, string Value)> UniqueKeys(TRow data);

        /// <summary>Alta de la fila dentro de su propia UoW.</summary>
        protected abstract Task ImportRowAsync(TRow data);

        protected string Required(ImportRow row, string column, int maxLength)
        {
            var value = row[column];
            if (string.IsNullOrEmpty(value))
            {
                throw new ImportFieldException(column, L("ThisFieldIsRequired"));
            }

            return MaxLength(column, value, maxLength);
        }

        protected string Optional(ImportRow row, string column, int maxLength)
        {
            var value = row[column];
            return value == null ? null : MaxLength(column, value, maxLength);
        }

        /// <summary>Crea un value object y asocia su error de negocio a la columna.</summary>
        protected static T Field<T>(string column, Func<T> create)
        {
            try
            {
                return create();
            }
            catch (BusinessRuleException ex)
            {
                throw new ImportFieldException(column, ex.Message);
            }
        }

        private string MaxLength(string column, string value, int maxLength)
        {
            if (value.Length > maxLength)
            {
                throw new ImportFieldException(column, L("Import.FieldTooLong", maxLength));
            }

            return value;
        }

        private List<(ImportRow Row, TRow Data)> RemoveDuplicates(List<(ImportRow Row, TRow Data)> parsed, ImportResultDto result)
        {
            var firstRowByKey = new Dictionary<(string, string), int>();
            var unique = new List<(ImportRow Row, TRow Data)>();
            foreach (var item in parsed)
            {
                var duplicate = UniqueKeys(item.Data)
                    .Where(k => !string.IsNullOrEmpty(k.Value))
                    .Select(k => (Key: k, Found: firstRowByKey.TryGetValue(k, out var first) ? first : (int?)null))
                    .FirstOrDefault(k => k.Found.HasValue);
                if (duplicate.Found.HasValue)
                {
                    result.AddError(item.Row.Number, duplicate.Key.Field, L("Import.DuplicateInFile", duplicate.Found.Value));
                    continue;
                }

                foreach (var key in UniqueKeys(item.Data).Where(k => !string.IsNullOrEmpty(k.Value)))
                {
                    firstRowByKey[key] = item.Row.Number;
                }

                unique.Add(item);
            }

            return unique;
        }

        private void AddError(ImportResultDto result, int row, Exception ex)
        {
            switch (ex)
            {
                case ImportFieldException field:
                    result.AddError(row, field.Field, field.Message);
                    break;
                case BusinessRuleException rule:
                    result.AddError(row, FieldByErrorKey.TryGetValue(rule.Key, out var column) ? column : null, rule.Message);
                    break;
                case UserFriendlyException friendly:
                    result.AddError(row, null, friendly.Message);
                    break;
                default:
                    // Sólo el tipo: el mensaje podría incluir valores de la fila (correo, identificación).
                    Logger.Warn($"Importación de {ResourceName}: la fila {row} falló con {ex.GetType().Name}");
                    result.AddError(row, null, L("Import.UnexpectedRowError"));
                    break;
            }
        }
    }
}
