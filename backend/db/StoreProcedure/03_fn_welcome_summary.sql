-- 03_fn_welcome_summary.sql
-- Resumen de la bienvenida para un usuario y una fecha de negocio (S-34, S-54). Una fila (ninguna si el usuario
-- no existe o está borrado).
--   scope: ALL (Admin) | SUPERVISOR | ADVISOR | NONE (sin rol de negocio). Si tuviera varios roles, gana Admin > Supervisor > Asesor.
--   attended_tickets_today: turnos de p_business_date con al menos una atención FIN (3).
--       Admin: todos; Supervisor: los que emitió (SupervisorUserId); Asesor: los que tienen una atención FIN suya.
--   pending_approvals_count: Admin, todos los usuarios PEN; Supervisor, los PEN que él creó; Asesor, 0.
--   recent_rejections_count: Supervisor, sus usuarios REC rechazados en los últimos 7 días de negocio
--       (ApprovalTime convertido a America/Guayaquil); resto, 0.
--   assigned_desk_id / assigned_desk_name: Asesor, su punto asignado (UserDesks vigente); resto, NULL.
-- Los listados (pendientes y rechazados con motivo) los arma el AppService con LINQ.
-- Consumidor: StoredProcedureNames.WelcomeSummary → SqlWelcomeQueries.
CREATE OR REPLACE FUNCTION fn_welcome_summary(
    p_user_id       bigint,
    p_business_date date
)
RETURNS TABLE (
    scope                   varchar,
    attended_tickets_today  integer,
    pending_approvals_count integer,
    recent_rejections_count integer,
    assigned_desk_id        integer,
    assigned_desk_name      varchar
)
LANGUAGE sql
STABLE
AS $$
    WITH me AS (
        SELECT u."Id"       AS user_id,
               u."TenantId" AS tenant_id,
               CASE
                   WHEN bool_or(r."Name" = 'Admin')      THEN 'ALL'
                   WHEN bool_or(r."Name" = 'Supervisor') THEN 'SUPERVISOR'
                   WHEN bool_or(r."Name" = 'Asesor')     THEN 'ADVISOR'
                   ELSE 'NONE'
               END AS scope
          FROM "Users" u
          LEFT JOIN "UserRoles" ur ON ur."UserId" = u."Id"
          LEFT JOIN "Roles" r      ON r."Id" = ur."RoleId" AND NOT r."IsDeleted"
         WHERE u."Id" = p_user_id
           AND NOT u."IsDeleted"
         GROUP BY u."Id", u."TenantId"
    )
    SELECT me.scope::varchar,
           (SELECT COUNT(*)::integer
              FROM "Tickets" t
             WHERE t."BusinessDate" = p_business_date
               AND NOT t."IsDeleted"
               AND (me.scope IN ('ALL', 'ADVISOR')
                    OR (me.scope = 'SUPERVISOR' AND t."SupervisorUserId" = me.user_id))
               AND me.scope <> 'NONE'
               AND EXISTS (SELECT 1
                             FROM "Attentions" a
                            WHERE a."TicketId" = t."Id"
                              AND NOT a."IsDeleted"
                              AND a."StatusId" = 3
                              AND (me.scope <> 'ADVISOR' OR a."AdvisorUserId" = me.user_id))),
           (SELECT COUNT(*)::integer
              FROM "Users" p
             WHERE NOT p."IsDeleted"
               AND p."StatusId" = 'PEN'
               AND p."TenantId" IS NOT DISTINCT FROM me.tenant_id
               AND (me.scope = 'ALL'
                    OR (me.scope = 'SUPERVISOR' AND p."CreatorUserId" = me.user_id))),
           (SELECT COUNT(*)::integer
              FROM "Users" x
             WHERE me.scope = 'SUPERVISOR'
               AND NOT x."IsDeleted"
               AND x."StatusId" = 'REC'
               AND x."CreatorUserId" = me.user_id
               AND x."ApprovalTime" IS NOT NULL
               AND (x."ApprovalTime" AT TIME ZONE 'UTC' AT TIME ZONE 'America/Guayaquil')::date > p_business_date - 7),
           d."Id",
           d."Name"::varchar
      FROM me
      LEFT JOIN "UserDesks" ud ON me.scope = 'ADVISOR' AND ud."UserId" = me.user_id AND NOT ud."IsDeleted"
      LEFT JOIN "FrontDesks" d ON d."Id" = ud."DeskId" AND NOT d."IsDeleted";
$$;
