-- =============================================================================
-- PASE 25-11-2026 · 02_Corregir_Correlativos_Almacen.sql
-- Base: esderp_v6 (producción)
--
-- Problema (incidente Ilo, 21-nov-2026):
--   El script 05_Ajuste_Inventario puso dbo.mov_alm_corre.correla = 416 y el
--   rollback 07 lo devolvió a 399, valor fijo tomado de una copia local del
--   9-nov. En producción ya existían I000000400..I000000415, así que la web
--   volvió a emitir I000000400 e I000000401 (números repetidos).
--
-- Qué hace (genérico, para todos los almacenes, periodos y tipos):
--   1. Calcula el mayor número usado en dbo.mov_almacen por
--      (periodo_emp_sede_id, almacen_id, tipo_mov_alma_id).
--   2. Si mov_alm_corre.correla va por detrás de ese número, lo sube a ese
--      número (correla = último usado; la web emite correla + 1).
--   3. Lista los números repetidos dentro de un mismo periodo/almacén/tipo.
--   4. Opcional (@renumerar = 1): a los repetidos creados desde @desde les
--      asigna el siguiente número libre. El más antiguo conserva su número.
--
-- Seguridad:
--   * Nunca baja un correlativo.
--   * @aplicar = 0 -> solo informa. @renumerar viene apagado: revisar primero
--     el listado de repetidos con el área de almacén (los números pueden estar
--     impresos en documentos físicos).
--   * Idempotente.
-- =============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET DATEFORMAT ymd;

DECLARE @aplicar   BIT  = 1;           -- 0 = solo reporte, 1 = corrige mov_alm_corre
DECLARE @renumerar BIT  = 0;           -- 1 = renumera los repetidos creados desde @desde
DECLARE @desde     DATE = '20261121';  -- solo se renumeran movimientos creados desde esta fecha
DECLARE @usuario_id INT = 1;           -- usuario que figura en usuario_modifica_id

-------------------------------------------------------------------------------
-- 1. Mayor número usado por periodo / almacén / tipo
-------------------------------------------------------------------------------
IF OBJECT_ID('tempdb..#usado') IS NOT NULL DROP TABLE #usado;

SELECT m.periodo_emp_sede_id,
       m.almacen_id,
       m.tipo_mov_alma_id,
       MAX(TRY_CAST(SUBSTRING(m.mov_almacen, 2, 20) AS BIGINT)) AS max_usado,
       COUNT(*) AS movimientos
INTO #usado
FROM dbo.mov_almacen m
WHERE m.mov_almacen LIKE '[A-Z][0-9]%'
  AND TRY_CAST(SUBSTRING(m.mov_almacen, 2, 20) AS BIGINT) IS NOT NULL
GROUP BY m.periodo_emp_sede_id, m.almacen_id, m.tipo_mov_alma_id;

-------------------------------------------------------------------------------
-- 2. Correlativos que van por detrás
-------------------------------------------------------------------------------
IF OBJECT_ID('tempdb..#atrasados') IS NOT NULL DROP TABLE #atrasados;

SELECT c.mov_alm_corre_id,
       c.periodo_emp_sede_id,
       c.almacen_id,
       c.tipo_mov_alma_id,
       c.correla   AS correla_actual,
       u.max_usado AS max_usado
INTO #atrasados
FROM dbo.mov_alm_corre c
JOIN #usado u
  ON u.periodo_emp_sede_id = c.periodo_emp_sede_id
 AND u.almacen_id          = c.almacen_id
 AND u.tipo_mov_alma_id    = c.tipo_mov_alma_id
WHERE c.correla < u.max_usado;

IF EXISTS (SELECT 1 FROM #atrasados)
BEGIN
    DECLARE @n_atr INT = (SELECT COUNT(*) FROM #atrasados);  -- PRINT no admite subconsultas (Msg 1046)
    PRINT 'Correlativos de almacén atrasados: ' + CAST(@n_atr AS VARCHAR(10));
    SELECT a.*, a.max_usado + 1 AS proximo_que_emitira,
           CASE WHEN @aplicar = 1 THEN 'CORREGIDO' ELSE 'PENDIENTE (solo reporte)' END AS accion
    FROM #atrasados a
    ORDER BY a.max_usado - a.correla_actual DESC;

    IF @aplicar = 1
    BEGIN
        UPDATE c
        SET c.correla = a.max_usado,
            c.usuario_modifica_id = @usuario_id,
            c.fecha_modifica = GETDATE()
        FROM dbo.mov_alm_corre c
        JOIN #atrasados a ON a.mov_alm_corre_id = c.mov_alm_corre_id;
    END
END
ELSE
    PRINT 'OK: ningún correlativo de almacén va por detrás de los números usados.';

-- Combinaciones con movimientos pero sin fila en mov_alm_corre (solo informativo)
IF EXISTS (SELECT 1 FROM #usado u
           WHERE NOT EXISTS (SELECT 1 FROM dbo.mov_alm_corre c
                             WHERE c.periodo_emp_sede_id = u.periodo_emp_sede_id
                               AND c.almacen_id = u.almacen_id
                               AND c.tipo_mov_alma_id = u.tipo_mov_alma_id))
BEGIN
    PRINT 'Aviso: hay movimientos sin fila en mov_alm_corre (no se crean, solo se listan).';
    SELECT u.* FROM #usado u
    WHERE NOT EXISTS (SELECT 1 FROM dbo.mov_alm_corre c
                      WHERE c.periodo_emp_sede_id = u.periodo_emp_sede_id
                        AND c.almacen_id = u.almacen_id
                        AND c.tipo_mov_alma_id = u.tipo_mov_alma_id);
END

-------------------------------------------------------------------------------
-- 3. Números repetidos
-------------------------------------------------------------------------------
IF OBJECT_ID('tempdb..#repetidos') IS NOT NULL DROP TABLE #repetidos;

SELECT m.mov_almacen_id,
       m.periodo_emp_sede_id,
       m.almacen_id,
       m.tipo_mov_alma_id,
       m.mov_almacen,
       m.fecha,
       m.fecha_creacion,
       m.usuario_creacion_id,
       m.estado,
       m.observacion,
       ROW_NUMBER() OVER (PARTITION BY m.periodo_emp_sede_id, m.almacen_id, m.tipo_mov_alma_id, m.mov_almacen
                          ORDER BY m.mov_almacen_id) AS orden
INTO #repetidos
FROM dbo.mov_almacen m
WHERE EXISTS (SELECT 1
              FROM dbo.mov_almacen x
              WHERE x.periodo_emp_sede_id = m.periodo_emp_sede_id
                AND x.almacen_id          = m.almacen_id
                AND x.tipo_mov_alma_id    = m.tipo_mov_alma_id
                AND x.mov_almacen         = m.mov_almacen
                AND x.mov_almacen_id     <> m.mov_almacen_id)
  AND ISNULL(m.mov_almacen, '') <> '';

IF EXISTS (SELECT 1 FROM #repetidos)
BEGIN
    DECLARE @n_rep INT = (SELECT COUNT(*) FROM #repetidos);
    PRINT 'Movimientos con número repetido: ' + CAST(@n_rep AS VARCHAR(10))
        + ' (orden = 1 es el original y conserva su número).';
    SELECT r.*,
           CASE WHEN r.orden = 1 THEN 'CONSERVA'
                WHEN r.fecha_creacion >= @desde THEN 'RENUMERABLE'
                ELSE 'REVISAR A MANO (anterior a @desde)' END AS sugerencia
    FROM #repetidos r
    ORDER BY r.periodo_emp_sede_id, r.almacen_id, r.tipo_mov_alma_id, r.mov_almacen, r.orden;
END
ELSE
    PRINT 'OK: no hay números de movimiento repetidos.';

-------------------------------------------------------------------------------
-- 4. Renumeración opcional de los repetidos recientes
-------------------------------------------------------------------------------
IF @renumerar = 1 AND @aplicar = 1 AND EXISTS (SELECT 1 FROM #repetidos WHERE orden > 1 AND fecha_creacion >= @desde)
BEGIN
    BEGIN TRANSACTION;

    DECLARE @id INT, @pes INT, @alm INT, @tipo INT, @viejo VARCHAR(20), @nuevo VARCHAR(20),
            @corre_id INT, @siguiente BIGINT, @digitos INT;

    DECLARE cur_ren CURSOR LOCAL FAST_FORWARD FOR
        SELECT mov_almacen_id, periodo_emp_sede_id, almacen_id, tipo_mov_alma_id, mov_almacen
        FROM #repetidos
        WHERE orden > 1 AND fecha_creacion >= @desde
        ORDER BY mov_almacen_id;

    OPEN cur_ren;
    FETCH NEXT FROM cur_ren INTO @id, @pes, @alm, @tipo, @viejo;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SELECT @corre_id = c.mov_alm_corre_id, @siguiente = c.correla + 1
        FROM dbo.mov_alm_corre c WITH (UPDLOCK, HOLDLOCK)
        WHERE c.periodo_emp_sede_id = @pes AND c.almacen_id = @alm AND c.tipo_mov_alma_id = @tipo;

        IF @corre_id IS NULL
        BEGIN
            PRINT 'Sin fila en mov_alm_corre para mov_almacen_id ' + CAST(@id AS VARCHAR(20)) + '; se omite.';
        END
        ELSE
        BEGIN
            SET @digitos = LEN(@viejo) - 1;
            SET @nuevo = LEFT(@viejo, 1) + RIGHT(REPLICATE('0', @digitos) + CAST(@siguiente AS VARCHAR(20)), @digitos);

            UPDATE dbo.mov_almacen
            SET mov_almacen = @nuevo,
                usuario_modifica_id = @usuario_id,
                fecha_modifica = GETDATE()
            WHERE mov_almacen_id = @id;

            UPDATE dbo.mov_alm_corre
            SET correla = @siguiente,
                usuario_modifica_id = @usuario_id,
                fecha_modifica = GETDATE()
            WHERE mov_alm_corre_id = @corre_id;

            PRINT 'mov_almacen_id ' + CAST(@id AS VARCHAR(20)) + ': ' + @viejo + ' -> ' + @nuevo;
        END

        SET @corre_id = NULL;
        FETCH NEXT FROM cur_ren INTO @id, @pes, @alm, @tipo, @viejo;
    END
    CLOSE cur_ren;
    DEALLOCATE cur_ren;

    COMMIT TRANSACTION;
END
ELSE IF @renumerar = 1 AND @aplicar = 0
    PRINT 'Renumeración no aplicada porque @aplicar = 0.';
GO
