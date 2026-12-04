-- 05_fn_dashboard_desk_indicators.sql
-- Indicadores por punto de atención (no borrado, activo o no) para los turnos con BusinessDate entre p_from y p_to (inclusive).
-- Estado del turno derivado de sus atenciones (modelo-dominio §8.2, S-29), por prioridad:
--   alguna ATE (2) → en atención; todas PEN (1) → pendiente; todas ANU (4) → anulado; resto → atendido (finalizado).
--   assigned_advisors: asesores asignados (UserDesks vigente) con estado ACT.
--   has_open_session: hay una DeskSession abierta en el punto.
--   avg_wait_minutes: promedio por turno de (primer StartTime de sus atenciones - IssuedTime).
--   avg_attention_minutes: promedio de (EndTime - StartTime) de las atenciones FIN (3). NULL si no hay datos.
-- Consumidor: StoredProcedureNames.DashboardDeskIndicators → SqlDashboardQueries.
CREATE OR REPLACE FUNCTION fn_dashboard_desk_indicators(
    p_from date,
    p_to   date
)
RETURNS TABLE (
    desk_id               integer,
    desk_name             varchar,
    is_active             boolean,
    assigned_advisors     integer,
    has_open_session      boolean,
    tickets_issued        integer,
    tickets_attended      integer,
    tickets_in_progress   integer,
    tickets_annulled      integer,
    tickets_pending       integer,
    avg_wait_minutes      numeric,
    avg_attention_minutes numeric
)
LANGUAGE sql
STABLE
AS $$
    WITH ticket_state AS (
        SELECT t."Id"        AS ticket_id,
               t."DeskId"    AS desk_id,
               t."IssuedTime" AS issued_time,
               COUNT(a."Id")                                 AS n_total,
               COUNT(a."Id") FILTER (WHERE a."StatusId" = 1) AS n_pen,
               COUNT(a."Id") FILTER (WHERE a."StatusId" = 2) AS n_ate,
               COUNT(a."Id") FILTER (WHERE a."StatusId" = 4) AS n_anu,
               MIN(a."StartTime")                            AS first_start
          FROM "Tickets" t
          LEFT JOIN "Attentions" a ON a."TicketId" = t."Id" AND NOT a."IsDeleted"
         WHERE t."BusinessDate" BETWEEN p_from AND p_to
           AND NOT t."IsDeleted"
         GROUP BY t."Id", t."DeskId", t."IssuedTime"
    ),
    ticket_by_desk AS (
        SELECT ts.desk_id,
               COUNT(*) AS issued,
               COUNT(*) FILTER (WHERE ts.n_ate > 0)                                          AS in_progress,
               COUNT(*) FILTER (WHERE ts.n_ate = 0 AND ts.n_pen = ts.n_total)                AS pending,
               COUNT(*) FILTER (WHERE ts.n_ate = 0 AND ts.n_total > 0 AND ts.n_anu = ts.n_total) AS annulled,
               COUNT(*) FILTER (WHERE ts.n_ate = 0 AND ts.n_pen < ts.n_total AND ts.n_anu < ts.n_total) AS attended,
               AVG(EXTRACT(EPOCH FROM (ts.first_start - ts.issued_time)) / 60.0)
                   FILTER (WHERE ts.first_start IS NOT NULL)                                  AS avg_wait
          FROM ticket_state ts
         GROUP BY ts.desk_id
    ),
    attention_by_desk AS (
        SELECT t."DeskId" AS desk_id,
               AVG(EXTRACT(EPOCH FROM (a."EndTime" - a."StartTime")) / 60.0) AS avg_attention
          FROM "Tickets" t
          JOIN "Attentions" a ON a."TicketId" = t."Id" AND NOT a."IsDeleted"
         WHERE t."BusinessDate" BETWEEN p_from AND p_to
           AND NOT t."IsDeleted"
           AND a."StatusId" = 3
           AND a."StartTime" IS NOT NULL
           AND a."EndTime" IS NOT NULL
         GROUP BY t."DeskId"
    )
    SELECT d."Id",
           d."Name"::varchar,
           d."IsActive",
           (SELECT COUNT(*)::integer
              FROM "UserDesks" ud
              JOIN "Users" u ON u."Id" = ud."UserId" AND NOT u."IsDeleted" AND u."StatusId" = 'ACT'
             WHERE ud."DeskId" = d."Id"
               AND NOT ud."IsDeleted"),
           EXISTS (SELECT 1 FROM "DeskSessions" s WHERE s."DeskId" = d."Id" AND s."EndTime" IS NULL),
           COALESCE(tb.issued, 0)::integer,
           COALESCE(tb.attended, 0)::integer,
           COALESCE(tb.in_progress, 0)::integer,
           COALESCE(tb.annulled, 0)::integer,
           COALESCE(tb.pending, 0)::integer,
           ROUND(tb.avg_wait::numeric, 2),
           ROUND(ab.avg_attention::numeric, 2)
      FROM "FrontDesks" d
      LEFT JOIN ticket_by_desk tb    ON tb.desk_id = d."Id"
      LEFT JOIN attention_by_desk ab ON ab.desk_id = d."Id"
     WHERE NOT d."IsDeleted"
     ORDER BY d."Name";
$$;
