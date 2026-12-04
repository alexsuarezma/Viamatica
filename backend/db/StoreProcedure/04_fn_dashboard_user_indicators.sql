-- 04_fn_dashboard_user_indicators.sql
-- Indicadores de usuarios por rol (Admin, Supervisor, Asesor) del tenant, en el instante p_now (UTC).
-- Una fila por rol aunque no tenga usuarios; el total general lo suma el AppService. Excluye usuarios borrados.
--   active/pending/rejected/inactive/blocked: por StatusId (ACT, PEN, REC, INA, BLO).
--   locked_out: lockout temporal de ABP vigente ("LockoutEndDateUtc" > p_now); no cambia el estado (S-11).
--   with_session / without_session: sesión activa = UserSessions sin logout, sin revocar y ExpirationTime > p_now (S-52).
-- Consumidor: StoredProcedureNames.DashboardUserIndicators → SqlDashboardQueries.
CREATE OR REPLACE FUNCTION fn_dashboard_user_indicators(
    p_now timestamp
)
RETURNS TABLE (
    role_name       varchar,
    total           integer,
    active          integer,
    inactive        integer,
    pending         integer,
    rejected        integer,
    blocked         integer,
    locked_out      integer,
    with_session    integer,
    without_session integer
)
LANGUAGE sql
STABLE
AS $$
    WITH active_sessions AS (
        SELECT DISTINCT s."UserId"
          FROM "UserSessions" s
         WHERE s."LogoutTime" IS NULL
           AND s."RevokedTime" IS NULL
           AND s."ExpirationTime" > p_now
    ),
    role_users AS (
        SELECT r."Name"              AS role_name,
               u."Id"                AS user_id,
               u."StatusId"          AS status_id,
               u."LockoutEndDateUtc" AS lockout_end,
               (a."UserId" IS NOT NULL) AS has_session
          FROM "Roles" r
          LEFT JOIN ("UserRoles" ur
                     JOIN "Users" u ON u."Id" = ur."UserId" AND NOT u."IsDeleted")
                 ON ur."RoleId" = r."Id"
          LEFT JOIN active_sessions a ON a."UserId" = u."Id"
         WHERE NOT r."IsDeleted"
           AND r."TenantId" IS NOT NULL
           AND r."Name" IN ('Admin', 'Supervisor', 'Asesor')
    )
    SELECT ru.role_name::varchar,
           COUNT(ru.user_id)::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.status_id = 'ACT')::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.status_id = 'INA')::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.status_id = 'PEN')::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.status_id = 'REC')::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.status_id = 'BLO')::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.lockout_end > p_now)::integer,
           COUNT(ru.user_id) FILTER (WHERE ru.has_session)::integer,
           COUNT(ru.user_id) FILTER (WHERE NOT ru.has_session)::integer
      FROM role_users ru
     GROUP BY ru.role_name
     ORDER BY CASE ru.role_name WHEN 'Admin' THEN 1 WHEN 'Supervisor' THEN 2 ELSE 3 END;
$$;
