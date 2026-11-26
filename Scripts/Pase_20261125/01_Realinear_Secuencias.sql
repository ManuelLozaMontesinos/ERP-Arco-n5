-- =============================================================================
-- PASE 25-11-2026 · 01_Realinear_Secuencias.sql
-- Base: esderp_v6 (producción)
--
-- Qué hace:
--   Para cada secuencia dbo.<tabla>_seq cuya tabla dbo.<tabla> tiene una PK de
--   una sola columna numérica, calcula el próximo valor que entregaría la
--   secuencia. Si ese valor ya existe en la tabla (<= MAX(PK)), la reinicia en
--   MAX(PK) + 1. Así se evitan los errores "Infracción de la restricción
--   PRIMARY KEY ... clave duplicada" (por ejemplo pk_rol_menu 762).
--
-- Por qué hace falta:
--   Varios scripts insertaron con ISNULL(MAX(id),0)+1 sin avanzar la secuencia
--   (04 áreas/cargos -> cargo_perso, centro_costo; Marketing -> menu, rol_menu).
--   En la copia del 9-nov ya venían atrasadas cortes_gratis, puesto,
--   reporte_expo, estado_mov_rec y ruta_p_s_p_p.
--
-- Seguridad:
--   * Solo toca secuencias que van por detrás; nunca retrocede una secuencia.
--   * @aplicar = 0 -> solo informa. @aplicar = 1 -> aplica.
--   * Es idempotente: se puede correr antes y después del resto del pase.
-- =============================================================================
SET NOCOUNT ON;

DECLARE @aplicar BIT = 1;   -- 0 = solo reporte, 1 = aplicar

DECLARE @resultado TABLE (
    secuencia      SYSNAME,
    tabla          SYSNAME,
    columna_pk     SYSNAME,
    proximo_valor  BIGINT,
    max_tabla      BIGINT,
    accion         VARCHAR(30)
);

DECLARE @seq SYSNAME, @tabla SYSNAME, @col SYSNAME,
        @current BIGINT, @last_used SQL_VARIANT, @incr BIGINT,
        @proximo BIGINT, @max BIGINT, @sql NVARCHAR(MAX);

DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT s.name,
           t.name,
           c.name,
           CAST(s.current_value AS BIGINT),
           s.last_used_value,
           CAST(s.increment AS BIGINT)
    FROM sys.sequences s
    JOIN sys.tables t
      ON t.schema_id = s.schema_id
     AND t.name = LEFT(s.name, LEN(s.name) - 4)
    JOIN sys.indexes i
      ON i.object_id = t.object_id AND i.is_primary_key = 1
    JOIN sys.index_columns ic
      ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    JOIN sys.columns c
      ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE s.schema_id = SCHEMA_ID('dbo')
      AND s.name LIKE '%[_]seq'
      AND CAST(s.increment AS BIGINT) > 0
      AND TYPE_NAME(c.system_type_id) IN ('int', 'bigint', 'smallint', 'tinyint', 'numeric', 'decimal')
      AND (SELECT COUNT(*) FROM sys.index_columns x
           WHERE x.object_id = i.object_id AND x.index_id = i.index_id) = 1;

OPEN cur;
FETCH NEXT FROM cur INTO @seq, @tabla, @col, @current, @last_used, @incr;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- Si la secuencia nunca se usó, el próximo NEXT VALUE devuelve current_value tal cual.
    SET @proximo = CASE WHEN @last_used IS NULL THEN @current ELSE @current + @incr END;

    SET @max = NULL;
    SET @sql = N'SELECT @m = CAST(MAX(' + QUOTENAME(@col) + N') AS BIGINT) FROM dbo.' + QUOTENAME(@tabla) + N';';
    EXEC sp_executesql @sql, N'@m BIGINT OUTPUT', @m = @max OUTPUT;

    IF @max IS NOT NULL AND @proximo <= @max
    BEGIN
        INSERT INTO @resultado VALUES (@seq, @tabla, @col, @proximo, @max,
            CASE WHEN @aplicar = 1 THEN 'REINICIADA' ELSE 'PENDIENTE (solo reporte)' END);

        IF @aplicar = 1
        BEGIN
            SET @sql = N'ALTER SEQUENCE dbo.' + QUOTENAME(@seq) + N' RESTART WITH ' + CAST(@max + 1 AS NVARCHAR(30)) + N';';
            EXEC sp_executesql @sql;
        END
    END

    FETCH NEXT FROM cur INTO @seq, @tabla, @col, @current, @last_used, @incr;
END
CLOSE cur;
DEALLOCATE cur;

IF EXISTS (SELECT 1 FROM @resultado)
BEGIN
    DECLARE @n_res INT = (SELECT COUNT(*) FROM @resultado);  -- PRINT no admite subconsultas (Msg 1046)
    PRINT 'Secuencias atrasadas encontradas: ' + CAST(@n_res AS VARCHAR(10));
    SELECT secuencia, tabla, columna_pk, proximo_valor, max_tabla,
           max_tabla + 1 AS reiniciar_en, accion
    FROM @resultado
    ORDER BY max_tabla - proximo_valor DESC;
END
ELSE
    PRINT 'OK: ninguna secuencia va por detrás de su tabla.';
GO
