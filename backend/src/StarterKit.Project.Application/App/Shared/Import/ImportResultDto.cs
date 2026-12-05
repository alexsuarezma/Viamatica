using System.Collections.Generic;

namespace StarterKit.Project.App.Shared.Import
{
    /// <summary>Resultado de una carga masiva (contrato §7.2). <see cref="Errors"/> lleva una entrada por fila fallida.</summary>
    public class ImportResultDto
    {
        public int Total { get; set; }

        public int Succeeded { get; set; }

        public int Failed { get; set; }

        public List<ImportRowErrorDto> Errors { get; set; } = new();

        public void AddSuccess() => Succeeded++;

        public void AddError(int row, string field, string message)
        {
            Failed++;
            Errors.Add(new ImportRowErrorDto { Row = row, Field = field, Message = message });
        }
    }

    /// <summary>Error de una fila. <see cref="Row"/> es la fila del archivo (la 1 es el encabezado).</summary>
    public class ImportRowErrorDto
    {
        public int Row { get; set; }

        /// <summary>Columna de la plantilla que causó el error, si se conoce.</summary>
        public string Field { get; set; }

        public string Message { get; set; }
    }
}
