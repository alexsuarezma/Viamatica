# ADR-005 — Código de turno con `TicketSequences` + `INSERT … ON CONFLICT … RETURNING` dentro de la UoW

- **Estado:** Aceptado (plan aprobado, 2026-12-04)
- **Requisitos:** REQ-B16, REQ-B17, REQ-B18, REQ-R06

## Contexto

El código de turno debe:

- tener 7 caracteres: 3 letras mayúsculas (el tipo de atención) y 4 dígitos (`INS0001`, `PAG0001`);
- seguir una secuencia **por tipo** que **se reinicia cada día**;
- ser único aunque varios supervisores emitan a la vez.

El "día" es la fecha de negocio en America/Guayaquil (S-03), no la del servidor (UTC en Docker).

## Decisión

1. **Tabla `TicketSequences`.** PK `(AttentionTypeId, BusinessDate)`, columna `LastNumber int` con check `1..9999`. No es un agregado; sólo la escribe la función.
2. **Función `fn_ticket_next_code(p_attention_type_id, p_business_date) → varchar(7)`:**
   ```sql
   INSERT INTO "TicketSequences" ("AttentionTypeId", "BusinessDate", "LastNumber")
   VALUES (p_attention_type_id, p_business_date, 1)
   ON CONFLICT ("AttentionTypeId", "BusinessDate")
   DO UPDATE SET "LastNumber" = "TicketSequences"."LastNumber" + 1
   RETURNING "LastNumber" INTO v_next;
   IF v_next > 9999 THEN RAISE EXCEPTION 'TICKET_SEQUENCE_EXHAUSTED' USING ERRCODE = 'P0001'; END IF;
   RETURN p_attention_type_id || lpad(v_next::text, 4, '0');
   ```
   - El `UPSERT` bloquea la fila `(tipo, día)`: las emisiones concurrentes del mismo tipo se serializan y las de tipos distintos no se bloquean entre sí.
   - El primer turno de un día nuevo inserta la fila con 1, y así la secuencia se reinicia sola.
3. **Dentro de la transacción del caso de uso.**
   - `TicketManager.IssueAsync` pide el código a `ITicketCodeGenerator` (adaptador `SqlTicketCodeGenerator` vía `IStoredProcedureExecutor`, ADR-004), sobre la misma conexión y transacción de la UoW. Después crea el `Ticket` y su atención inicial.
   - Si algo falla, el rollback deshace también el incremento: **no hay huecos por errores**. Un turno *anulado* sí conserva su número (S-30).
   - El bloqueo dura hasta el commit de la UoW. Por eso la UoW de emisión debe ser corta (sin E/S externa).
4. **Fecha.** `BusinessDate = IBusinessClock.Today` (Guayaquil), calculada en la aplicación y pasada como parámetro. La función no usa `now()`.
5. **Respaldo.** Único `(BusinessDate, Code)` en `Tickets` y check `Code ~ '^[A-Z]{3}[0-9]{4}$'`. El VO `TicketCode` valida en el dominio.

## Consecuencias

- **+** Códigos únicos y consecutivos bajo concurrencia (prueba de integración: 50 emisiones → `INS0001…INS0050`).
- **+** El reinicio diario no necesita un job ni lógica de "medianoche".
- **+** Funciona con varias instancias de la API, porque el lock está en la BD.
- **−** Emisiones simultáneas del mismo tipo se serializan por la duración de la transacción. Es aceptable con el volumen de un punto de gimnasio.
- **−** Hay un tope de 9999 turnos por tipo y día, que se maneja con un error de negocio.
- **−** La tabla crece en (tipos × días): ~5 filas por día. Es despreciable.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| `SELECT MAX(code)+1` | Condición de carrera: dos emisiones obtienen el mismo número. Exigiría reintentos ante una violación de unicidad. |
| `SEQUENCE` de PostgreSQL por tipo | No se reinicia por día sin un job. `nextval` no es transaccional: deja huecos en el rollback. |
| Lock en la aplicación (`SemaphoreSlim`) | No funciona con varias instancias ni protege contra otros clientes de la BD. |
| `SERIALIZABLE` + reintentos | Más complejo y con más abortos que un `UPSERT` puntual. |
| Redis `INCR` | Infraestructura extra. No es atómico con la transacción de la BD. |
