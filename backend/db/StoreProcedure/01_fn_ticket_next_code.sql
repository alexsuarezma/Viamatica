-- 01_fn_ticket_next_code.sql
-- Siguiente código de turno AAA9999 para un tipo de atención y una fecha de negocio (S-30).
-- La secuencia es por (tipo, fecha) y la comparten todos los puntos. El UPSERT bloquea la fila, así que dos
-- emisiones concurrentes nunca obtienen el mismo número; corre en la transacción de la UoW (ADR-005), de modo que
-- si el INSERT del ticket falla también se revierte el número.
-- Al llegar a 9999 no escribe (el WHERE del DO UPDATE evita que salte el check de la tabla) y lanza
-- TICKET_SEQUENCE_EXHAUSTED (P0001), que SqlTicketCodeGenerator traduce a TicketSequenceExhausted.
-- Consumidor: StoredProcedureNames.TicketNextCode → SqlTicketCodeGenerator.
CREATE OR REPLACE FUNCTION fn_ticket_next_code(
    p_attention_type_id varchar,
    p_business_date     date
)
RETURNS varchar
LANGUAGE plpgsql
VOLATILE
AS $$
DECLARE
    v_number integer;
BEGIN
    IF p_attention_type_id IS NULL OR p_attention_type_id !~ '^[A-Z]{3}$' OR p_business_date IS NULL THEN
        RAISE EXCEPTION 'TICKET_INVALID_ARGUMENTS' USING ERRCODE = '22023';
    END IF;

    INSERT INTO "TicketSequences" AS s ("AttentionTypeId", "BusinessDate", "LastNumber")
    VALUES (p_attention_type_id, p_business_date, 1)
    ON CONFLICT ("AttentionTypeId", "BusinessDate")
    DO UPDATE SET "LastNumber" = s."LastNumber" + 1
          WHERE s."LastNumber" < 9999
    RETURNING s."LastNumber" INTO v_number;

    IF v_number IS NULL THEN
        RAISE EXCEPTION 'TICKET_SEQUENCE_EXHAUSTED' USING ERRCODE = 'P0001';
    END IF;

    RETURN (p_attention_type_id || lpad(v_number::text, 4, '0'))::varchar(7);
END;
$$;
