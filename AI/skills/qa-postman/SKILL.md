---
name: qa-postman
description: Estrategia de QA de Viamatica — de criterios REQ a pruebas xUnit por rol, pruebas de integración con Testcontainers, colección Postman + newman y reporte de aceptación. Úsalo siempre que escribas o ejecutes pruebas, armes o actualices la colección Postman, valides un gate de fase o redactes un reporte de QA.
---

# QA y Postman

## De REQ a prueba

Cada fila de `docs/requisitos/criterios-aceptacion.md` (REQ-xx, Dado/Cuando/Entonces) tiene al menos una prueba automatizada; la relación vive en `docs/requisitos/trazabilidad.md`:

| REQ | Prueba unitaria | Integración | Postman | Estado |
|---|---|---|---|---|
| REQ-07 Máx. 2 asesores por punto | `FrontDeskManager_Tests.Third_advisor_is_rejected` | `DeskAssignmentTests` | `Attention/DeskAssignments/Assign 3rd → 400` | ✓ |

## xUnit (`backend/test/StarterKit.Project.Tests`)

- Base `ProjectTestBase` (InMemory + seed). Helpers `LoginAsAdmin()`, `LoginAsSupervisor()`, `LoginAsAsesor()`.
- Por AppService: `{Recurso}AppService_Tests` con
  - caso feliz,
  - cada regla inválida → `UserFriendlyException` con la clave esperada,
  - **cada rol**: permitido / `AbpAuthorizationException`.
- Nombres en inglés descriptivos: `Supervisor_created_user_starts_pending`.
- Los puertos SQL se reemplazan por fakes registrados en `ProjectTestModule`.

## Integración (`backend/test/StarterKit.Project.IntegrationTests`)

- `Testcontainers.PostgreSql` (postgres:16) — fixture compartido por colección: aplica migraciones, seed y funciones SQL.
- Casos obligatorios:
  - 50 emisiones concurrentes de turno → 50 códigos únicos `INS0001…INS0050`.
  - Reinicio diario de la secuencia (otra `BusinessDate` vuelve a `0001`).
  - Índice parcial: 2 `DeskSession` abiertas en el mismo punto → violación.
  - Máximo 2 asesores por punto bajo concurrencia (`xmin`).
  - `fn_menu_by_user` devuelve menú distinto por rol.
  - Columnas cifradas: la BD guarda `enc:v1:…`, la app lee el valor claro.
- Requieren Docker; marcarlas con `[Trait("Category","Integration")]`.

## Postman

- Archivo: `postman/GimnasioAtencion.postman_collection.json` · entornos `postman/local.postman_environment.json` (https://localhost:44311) y `postman/docker.postman_environment.json` (http://localhost:4200 vía nginx).
- Estructura:
  ```
  00 Auth (login por rol → guarda {{tokenAdmin}}, {{tokenSupervisor}}, {{tokenAsesor}}; logout)
  01 Registro y aprobación de usuarios (Supervisor crea → PEN; Admin aprueba → ACT)
  02..17 Una carpeta por tabla del enunciado (rol, user, userstatus, frontdesk, userdesk, ticket, attentiontype,
         attentionstatus, attention, member, payment, membershipstatus, methodpayment, membership, plan, benefit)
         con Create / GetAll / GetForEdit / Update / Delete
  18 Flujo completo de atención (turno → sesión de punto → inscripción → pago → cambio de plan → cancelación)
  19 Negativos (permiso denegado por rol, 3er asesor, 2da sesión, socio duplicado, menor de 16)
  ```
- IDs encadenados con `pm.collectionVariables.set("memberId", …)`; cada request con tests (`pm.response.to.have.status(200)`, campos clave).
- Sin credenciales reales: contraseñas demo en el entorno, documentadas en el README.
- Ejecución: `npx newman run postman/GimnasioAtencion.postman_collection.json -e postman/docker.postman_environment.json --reporters cli,junit`.

## Recorridos por rol (manual, al cierre de F4/F6)

Admin, Supervisor, Asesor: menú visible, URL prohibida redirige, flujo principal del rol, mensajes y loading visibles.

## Reporte de fase (`docs/qa/fase-N.md`) y final (`docs/qa/reporte-final.md`)

```
# QA Fase N — {fecha}
Build/Test: dotnet test 142/142 · npm test:ci 38/38 · newman 210/210
| REQ | Resultado | Evidencia |
|---|---|---|
| REQ-07 | ✓ | test X, newman carpeta Y |
Bugs abiertos: …
Veredicto: APTO / NO APTO para gate
```
