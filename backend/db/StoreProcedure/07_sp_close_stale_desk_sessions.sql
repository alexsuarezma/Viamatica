-- 07_sp_close_stale_desk_sessions.sql
-- Cierra las sesiones de punto abiertas sin heartbeat durante más de p_max_idle_minutes (S-26: 15 min).
-- EndTime = ahora (UTC) y EndReason = 'ABN'. Idempotente: una sesión ya cerrada no se toca.
-- Lo invoca el worker periódico (CALL sp_close_stale_desk_sessions(p_max_idle_minutes => @p_max_idle_minutes)).
-- Consumidor: StoredProcedureNames.CloseStaleDeskSessions → SqlDeskSessionMaintenance.
CREATE OR REPLACE PROCEDURE sp_close_stale_desk_sessions(
    p_max_idle_minutes integer
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_now timestamp := now() AT TIME ZONE 'UTC';
BEGIN
    IF p_max_idle_minutes IS NULL OR p_max_idle_minutes < 1 THEN
        RAISE EXCEPTION 'INVALID_MAX_IDLE_MINUTES' USING ERRCODE = '22023';
    END IF;

    UPDATE "DeskSessions"
       SET "EndTime"   = v_now,
           "EndReason" = 'ABN'
     WHERE "EndTime" IS NULL
       AND "LastHeartbeatTime" < v_now - make_interval(mins => p_max_idle_minutes);
END;
$$;
