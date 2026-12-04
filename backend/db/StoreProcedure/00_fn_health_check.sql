-- 00_fn_health_check.sql
-- Prueba del pipeline de funciones: devuelve la hora y la versión del servidor.
-- Consumidor: StoredProcedureNames.HealthCheck (pruebas / diagnóstico).
CREATE OR REPLACE FUNCTION fn_health_check()
RETURNS TABLE (
    server_time timestamptz,
    db_version  text
)
LANGUAGE sql
STABLE
AS $$
    SELECT now(), version();
$$;
