using System.Collections.Generic;
using System.Threading.Tasks;

namespace StarterKit.Project.App.Shared.Data
{
    /// <summary>
    /// Ejecuta funciones y procedimientos de la base de datos usando la conexión y transacción de la
    /// unidad de trabajo actual. El dominio no lo usa directamente: lo consumen las implementaciones
    /// <c>Sql*</c> de los puertos de negocio. Ver ADR-004.
    /// </summary>
    public interface IStoredProcedureExecutor
    {
        /// <summary><c>SELECT * FROM fn(...)</c> mapeando cada fila a <typeparamref name="T"/> (columnas snake_case a propiedades PascalCase).</summary>
        Task<IReadOnlyList<T>> QueryAsync<T>(string functionName, params DbParam[] parameters) where T : new();

        /// <summary><c>SELECT * FROM fn(...)</c> devolviendo la primera columna de la primera fila convertida a <typeparamref name="T"/>.</summary>
        Task<T> ScalarAsync<T>(string functionName, params DbParam[] parameters);

        /// <summary><c>SELECT * FROM fn(...)</c> devolviendo cada fila como diccionario columna/valor (reportes genéricos).</summary>
        Task<IReadOnlyList<IDictionary<string, object>>> QueryTableAsync(string functionName, params DbParam[] parameters);

        /// <summary><c>CALL sp(...)</c> para un <c>PROCEDURE</c>.</summary>
        Task ExecuteProcedureAsync(string procedureName, params DbParam[] parameters);
    }
}
