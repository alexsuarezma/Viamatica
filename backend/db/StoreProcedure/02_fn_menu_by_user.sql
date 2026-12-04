-- 02_fn_menu_by_user.sql
-- Ítems de menú de los roles del usuario (UserRoles → RoleMenus → Menus) más sus ancestros, sin duplicados.
-- Sólo cuentan ítems activos y no borrados cuya cadena completa de padres también está activa (un grupo
-- desactivado oculta a sus hijos). Lista plana ordenada; el AppService arma el árbol y filtra por permiso.
-- Consumidor: StoredProcedureNames.MenuByUser → SqlMenuQueries.
CREATE OR REPLACE FUNCTION fn_menu_by_user(
    p_user_id bigint
)
RETURNS TABLE (
    id              integer,
    parent_id       integer,
    name            varchar,
    route           varchar,
    icon            varchar,
    permission_name varchar,
    sort_order      integer
)
LANGUAGE sql
STABLE
AS $$
    WITH RECURSIVE visible AS (
        SELECT m."Id", m."ParentId"
          FROM "Menus" m
         WHERE m."ParentId" IS NULL
           AND m."IsActive"
           AND NOT m."IsDeleted"
        UNION ALL
        SELECT c."Id", c."ParentId"
          FROM "Menus" c
          JOIN visible v ON c."ParentId" = v."Id"
         WHERE c."IsActive"
           AND NOT c."IsDeleted"
    ),
    granted AS (
        SELECT DISTINCT rm."MenuId"
          FROM "Users" u
          JOIN "UserRoles" ur ON ur."UserId" = u."Id"
          JOIN "Roles" r      ON r."Id" = ur."RoleId" AND NOT r."IsDeleted"
          JOIN "RoleMenus" rm ON rm."RoleId" = r."Id" AND NOT rm."IsDeleted"
         WHERE u."Id" = p_user_id
           AND NOT u."IsDeleted"
    ),
    tree AS (
        SELECT v."Id", v."ParentId"
          FROM visible v
          JOIN granted g ON g."MenuId" = v."Id"
        UNION
        SELECT p."Id", p."ParentId"
          FROM visible p
          JOIN tree t ON p."Id" = t."ParentId"
    )
    SELECT m."Id",
           m."ParentId",
           m."Name"::varchar,
           m."Route"::varchar,
           m."Icon"::varchar,
           m."PermissionName"::varchar,
           m."Order"
      FROM "Menus" m
     WHERE m."Id" IN (SELECT t."Id" FROM tree t)
     ORDER BY m."ParentId" NULLS FIRST, m."Order", m."Id";
$$;
