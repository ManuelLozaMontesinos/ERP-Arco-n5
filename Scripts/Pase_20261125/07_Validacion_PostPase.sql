-- =============================================================================
-- PASE 25-11-2026 · 07_Validacion_PostPase.sql   (SOLO LECTURA)
-- Base: esderp_v6 (producción)
--
-- Correr al final del pase. Devuelve una grilla OK / FALLA por cada control.
-- Si algo sale FALLA, no publicar la web hasta revisarlo.
-- =============================================================================
SET NOCOUNT ON;

DECLARE @v TABLE (control VARCHAR(120), resultado VARCHAR(10), detalle NVARCHAR(400));

-------------------------------------------------------------------------------
-- 1. Secuencias al día
-------------------------------------------------------------------------------
DECLARE @atrasadas INT = 0, @lista NVARCHAR(MAX) = N'';
DECLARE @seq SYSNAME, @tabla SYSNAME, @col SYSNAME, @current BIGINT, @last SQL_VARIANT,
        @incr BIGINT, @prox BIGINT, @max BIGINT, @sql NVARCHAR(MAX);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT s.name, t.name, c.name, CAST(s.current_value AS BIGINT), s.last_used_value, CAST(s.increment AS BIGINT)
    FROM sys.sequences s
    JOIN sys.tables t ON t.schema_id = s.schema_id AND t.name = LEFT(s.name, LEN(s.name) - 4)
    JOIN sys.indexes i ON i.object_id = t.object_id AND i.is_primary_key = 1
    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE s.schema_id = SCHEMA_ID('dbo') AND s.name LIKE '%[_]seq' AND CAST(s.increment AS BIGINT) > 0
      AND TYPE_NAME(c.system_type_id) IN ('int', 'bigint', 'smallint', 'tinyint', 'numeric', 'decimal')
      AND (SELECT COUNT(*) FROM sys.index_columns x WHERE x.object_id = i.object_id AND x.index_id = i.index_id) = 1;
OPEN cur;
FETCH NEXT FROM cur INTO @seq, @tabla, @col, @current, @last, @incr;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @prox = CASE WHEN @last IS NULL THEN @current ELSE @current + @incr END;
    SET @max = NULL;
    SET @sql = N'SELECT @m = CAST(MAX(' + QUOTENAME(@col) + N') AS BIGINT) FROM dbo.' + QUOTENAME(@tabla) + N';';
    EXEC sp_executesql @sql, N'@m BIGINT OUTPUT', @m = @max OUTPUT;
    IF @max IS NOT NULL AND @prox <= @max
    BEGIN
        SET @atrasadas += 1;
        SET @lista += @seq + N' ';
    END
    FETCH NEXT FROM cur INTO @seq, @tabla, @col, @current, @last, @incr;
END
CLOSE cur; DEALLOCATE cur;
INSERT INTO @v VALUES ('Secuencias al día (evita PK duplicada en rol_menu, menu, etc.)',
    IIF(@atrasadas = 0, 'OK', 'FALLA'), IIF(@atrasadas = 0, N'', N'Atrasadas: ' + @lista));

-------------------------------------------------------------------------------
-- 2. Correlativos de almacén
-------------------------------------------------------------------------------
DECLARE @corre INT;
;WITH usado AS (
    SELECT periodo_emp_sede_id, almacen_id, tipo_mov_alma_id,
           MAX(TRY_CAST(SUBSTRING(mov_almacen, 2, 20) AS BIGINT)) AS max_usado
    FROM dbo.mov_almacen
    WHERE mov_almacen LIKE '[A-Z][0-9]%'
    GROUP BY periodo_emp_sede_id, almacen_id, tipo_mov_alma_id
)
SELECT @corre = COUNT(*)
FROM dbo.mov_alm_corre c
JOIN usado u ON u.periodo_emp_sede_id = c.periodo_emp_sede_id
            AND u.almacen_id = c.almacen_id
            AND u.tipo_mov_alma_id = c.tipo_mov_alma_id
WHERE c.correla < u.max_usado;
INSERT INTO @v VALUES ('Correlativos de almacén al día (evita I000000400 repetido)',
    IIF(@corre = 0, 'OK', 'FALLA'), CAST(@corre AS NVARCHAR(10)) + N' atrasados');

DECLARE @corre_ilo NVARCHAR(200);
SELECT @corre_ilo = STRING_AGG(CAST(tipo_mov_alma_id AS NVARCHAR(5)) + N'=' + CAST(correla AS NVARCHAR(12)), N', ')
FROM dbo.mov_alm_corre WHERE periodo_emp_sede_id = 12 AND almacen_id = 3;
INSERT INTO @v VALUES ('Ilo (pes 12, almacén 3): correla por tipo', 'INFO', @corre_ilo);

DECLARE @rep INT;
SELECT @rep = COUNT(*) FROM (
    SELECT 1 AS x FROM dbo.mov_almacen
    WHERE ISNULL(mov_almacen, '') <> ''
    GROUP BY periodo_emp_sede_id, almacen_id, tipo_mov_alma_id, mov_almacen
    HAVING COUNT(*) > 1) d;
INSERT INTO @v VALUES ('Números de movimiento repetidos', IIF(@rep = 0, 'OK', 'REVISAR'),
    CAST(@rep AS NVARCHAR(10)) + N' grupos (ver 02_Corregir_Correlativos_Almacen)');

-------------------------------------------------------------------------------
-- 3. Desarrollo 9-18 nov (Pase_Maestro)
-------------------------------------------------------------------------------
DECLARE @faltan NVARCHAR(MAX);
SELECT @faltan = STRING_AGG(CAST(o.nombre AS NVARCHAR(200)), N', ')  -- varchar + separador N'' da Msg 8116
FROM (VALUES ('dbo.almacen_usuario'), ('dbo.entrega_catalogo'), ('dbo.entrega_catalogo_detalle'),
             ('dbo.entrega_catalogo_estado'), ('dbo.entrega_catalogo_regla'), ('dbo.entrega_catalogo_tipo'),
             ('dbo.entrega_uniforme_epp'), ('dbo.sp_rhrpt_exportarMarcacion')) o(nombre)
WHERE OBJECT_ID(o.nombre) IS NULL;
INSERT INTO @v VALUES ('Tablas y SP del Pase_Maestro', IIF(@faltan IS NULL, 'OK', 'FALLA'), ISNULL(N'Faltan: ' + @faltan, N''));

DECLARE @sin_filtro NVARCHAR(MAX);
SELECT @sin_filtro = STRING_AGG(p.name, N', ')
FROM sys.procedures p
WHERE p.name IN ('sp_comprob_autoriza_buscarPor', 'sp_comprobante_buscarDespacho', 'sp_comprobante_buscarPor',
                 'sp_comprobante_buscarPorEmpresaSede', 'sp_cotiza_autoriza_buscarPor', 'sp_cotiza_buscarPor',
                 'sp_guia_remision_buscarPor', 'sp_mov_almacen_buscarPor', 'sp_mov_almacen_buscarPorEmpresa',
                 'sp_mov_reclasi_buscarPor', 'sp_nota_credito_buscarPor', 'sp_orden_c_comp_buscarPor',
                 'sp_orden_co_buscarPor', 'sp_orden_pro_buscarPor', 'sp_pedido_co_buscarPor',
                 'sp_perso_sol_acc_buscarPor')
  AND NOT EXISTS (SELECT 1 FROM sys.parameters x
                  WHERE x.object_id = p.object_id
                    AND x.name IN ('@fechaDesde', '@fecha_desde', '@fechaInicio', '@fecha_inicio'));
INSERT INTO @v VALUES ('SP de bandejas con filtro de fechas', IIF(@sin_filtro IS NULL, 'OK', 'FALLA'),
    ISNULL(N'Sin filtro: ' + @sin_filtro, N''));

-- Después del Pase_Maestro hay que volver a correr 05_Actualizar_SP_SincronizarMarcaciones
-- (el maestro trae una versión anterior). La versión buena contiene '16:30:00'.
INSERT INTO @v
SELECT 'SP de marcaciones en la versión del 21-nov (05)',
       IIF(OBJECT_DEFINITION(OBJECT_ID('dbo.sp_perso_marca_sincronizarMarcacion')) LIKE '%16:30:00%', 'OK', 'FALLA'),
       N'Si falla: correr Migraciones_SQL/05_Actualizar_SP_SincronizarMarcaciones.sql';

-------------------------------------------------------------------------------
-- 4. Marketing
-------------------------------------------------------------------------------
DECLARE @leads INT = NULL, @visitas INT = NULL;
IF OBJECT_ID('dbo.mk_lead') IS NOT NULL
    EXEC sp_executesql N'SELECT @n = COUNT(*) FROM dbo.mk_lead', N'@n INT OUTPUT', @n = @leads OUTPUT;
IF OBJECT_ID('dbo.mk_visita_guiada') IS NOT NULL
    EXEC sp_executesql N'SELECT @n = COUNT(*) FROM dbo.mk_visita_guiada', N'@n INT OUTPUT', @n = @visitas OUTPUT;
INSERT INTO @v VALUES ('Leads de Marketing migrados', IIF(ISNULL(@leads, 0) > 0, 'OK', 'FALLA'), CAST(@leads AS NVARCHAR(10)));
INSERT INTO @v VALUES ('Visitas guiadas migradas (falló el 21-nov)', IIF(ISNULL(@visitas, 0) > 0, 'OK', 'FALLA'), CAST(@visitas AS NVARCHAR(10)));

-------------------------------------------------------------------------------
-- 5. Tildes (pase 21-nov sin -f 65001)
-------------------------------------------------------------------------------
DECLARE @mojibake INT;
SELECT @mojibake = COUNT(*) FROM dbo.menu
WHERE nombre COLLATE Latin1_General_BIN LIKE N'%Ã%' OR nombre COLLATE Latin1_General_BIN LIKE N'%Â%';
INSERT INTO @v VALUES ('Menús sin tildes rotas (Ã³, Ã±...)', IIF(@mojibake = 0, 'OK', 'REVISAR'), CAST(@mojibake AS NVARCHAR(10)) + N' menús');

SELECT control, resultado, detalle FROM @v;
GO
