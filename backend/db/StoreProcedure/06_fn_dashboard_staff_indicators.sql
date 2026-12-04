-- 06_fn_dashboard_staff_indicators.sql
-- Indicadores por usuario Supervisor o Asesor (no borrado, cualquier estado) entre p_from y p_to (fechas de negocio, inclusive).
--   Supervisor: tickets_issued (turnos que emitió), users_created (usuarios creados por él, fecha de creación
--               convertida a America/Guayaquil), users_pending (sus usuarios PEN actuales, sin rango).
--   Asesor:     desk_id/desk_name (punto asignado), attentions_completed (FIN, 3), attentions_annulled (ANU, 4),
--               avg_attention_minutes (promedio de EndTime - StartTime de sus FIN). Las atenciones cuentan por el
--               BusinessDate de su turno.
--   has_active_session: sesión de usuario activa ahora (S-52, now() en UTC).
-- Las columnas que no aplican al rol salen en 0 / NULL.
-- Consumidor: StoredProcedureNames.DashboardStaffIndicators → SqlDashboardQueries.
CREATE OR REPLACE FUNCTION fn_dashboard_staff_indicators(
    p_from date,
    p_to   date
)
RETURNS TABLE (
    user_id               bigint,
    user_name             varchar,
    full_name             varchar,
    role_name             varchar,
    status_id             varchar,
    desk_id               integer,
    desk_name             varchar,
    has_active_session    boolean,
    tickets_issued        integer,
    users_created         integer,
    users_pending         integer,
    attentions_completed  integer,
    attentions_annulled   integer,
    avg_attention_minutes numeric
)
LANGUAGE sql
STABLE
AS $$
    WITH staff AS (
        SELECT DISTINCT ON (u."Id")
               u."Id"       AS user_id,
               u."UserName" AS user_name,
               btrim(coalesce(u."Name", '') || ' ' || coalesce(u."Surname", '')) AS full_name,
               r."Name"     AS role_name,
               u."StatusId" AS status_id
          FROM "Users" u
          JOIN "UserRoles" ur ON ur."UserId" = u."Id"
          JOIN "Roles" r      ON r."Id" = ur."RoleId" AND NOT r."IsDeleted"
         WHERE NOT u."IsDeleted"
           AND r."TenantId" IS NOT NULL
           AND r."Name" IN ('Supervisor', 'Asesor')
         ORDER BY u."Id", CASE r."Name" WHEN 'Supervisor' THEN 1 ELSE 2 END
    ),
    issued AS (
        SELECT t."SupervisorUserId" AS user_id, COUNT(*) AS n
          FROM "Tickets" t
         WHERE t."BusinessDate" BETWEEN p_from AND p_to
           AND NOT t."IsDeleted"
         GROUP BY t."SupervisorUserId"
    ),
    created AS (
        SELECT c."CreatorUserId" AS user_id,
               COUNT(*) FILTER (WHERE (c."CreationTime" AT TIME ZONE 'UTC' AT TIME ZONE 'America/Guayaquil')::date
                                      BETWEEN p_from AND p_to) AS n_created,
               COUNT(*) FILTER (WHERE c."StatusId" = 'PEN') AS n_pending
          FROM "Users" c
         WHERE NOT c."IsDeleted"
           AND c."CreatorUserId" IS NOT NULL
         GROUP BY c."CreatorUserId"
    ),
    attended AS (
        SELECT a."AdvisorUserId" AS user_id,
               COUNT(*) FILTER (WHERE a."StatusId" = 3) AS n_fin,
               COUNT(*) FILTER (WHERE a."StatusId" = 4) AS n_anu,
               AVG(EXTRACT(EPOCH FROM (a."EndTime" - a."StartTime")) / 60.0)
                   FILTER (WHERE a."StatusId" = 3 AND a."StartTime" IS NOT NULL AND a."EndTime" IS NOT NULL) AS avg_minutes
          FROM "Attentions" a
          JOIN "Tickets" t ON t."Id" = a."TicketId" AND NOT t."IsDeleted"
         WHERE NOT a."IsDeleted"
           AND a."AdvisorUserId" IS NOT NULL
           AND t."BusinessDate" BETWEEN p_from AND p_to
         GROUP BY a."AdvisorUserId"
    ),
    active_sessions AS (
        SELECT DISTINCT s."UserId"
          FROM "UserSessions" s
         WHERE s."LogoutTime" IS NULL
           AND s."RevokedTime" IS NULL
           AND s."ExpirationTime" > (now() AT TIME ZONE 'UTC')
    )
    SELECT st.user_id,
           st.user_name::varchar,
           st.full_name::varchar,
           st.role_name::varchar,
           st.status_id::varchar,
           d."Id",
           d."Name"::varchar,
           (se."UserId" IS NOT NULL),
           CASE WHEN st.role_name = 'Supervisor' THEN COALESCE(i.n, 0) ELSE 0 END::integer,
           CASE WHEN st.role_name = 'Supervisor' THEN COALESCE(c.n_created, 0) ELSE 0 END::integer,
           CASE WHEN st.role_name = 'Supervisor' THEN COALESCE(c.n_pending, 0) ELSE 0 END::integer,
           CASE WHEN st.role_name = 'Asesor' THEN COALESCE(att.n_fin, 0) ELSE 0 END::integer,
           CASE WHEN st.role_name = 'Asesor' THEN COALESCE(att.n_anu, 0) ELSE 0 END::integer,
           CASE WHEN st.role_name = 'Asesor' THEN ROUND(att.avg_minutes::numeric, 2) END
      FROM staff st
      LEFT JOIN issued i            ON i.user_id = st.user_id
      LEFT JOIN created c           ON c.user_id = st.user_id
      LEFT JOIN attended att        ON att.user_id = st.user_id
      LEFT JOIN active_sessions se  ON se."UserId" = st.user_id
      LEFT JOIN "UserDesks" ud      ON st.role_name = 'Asesor' AND ud."UserId" = st.user_id AND NOT ud."IsDeleted"
      LEFT JOIN "FrontDesks" d      ON d."Id" = ud."DeskId" AND NOT d."IsDeleted"
     ORDER BY CASE st.role_name WHEN 'Supervisor' THEN 1 ELSE 2 END, st.user_name;
$$;
