namespace StarterKit.Project.App.Shared.Data
{
    /// <summary>Nombres de funciones/procedimientos PostgreSQL. Cada constante corresponde a un script en backend/db/StoreProcedure.</summary>
    public static class StoredProcedureNames
    {
        /// <summary>00_fn_health_check.sql: hora y versión del servidor (prueba del pipeline).</summary>
        public const string HealthCheck = "fn_health_check";
    }
}
