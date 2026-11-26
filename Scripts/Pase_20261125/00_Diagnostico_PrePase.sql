-- =============================================================================
-- PASE 25-11-2026 · 00_Diagnostico_PrePase.sql   (SOLO LECTURA)
-- Base: esderp_v6 (producción)
--
-- Correrlo ANTES de tocar nada y guardar el resultado (Resultados -> Guardar
-- como, o captura). Sirve para saber en qué estado quedó producción después
-- del pase del 21-nov y para comparar con 07_Validacion_PostPase.sql.
-- No modifica datos.
-- =============================================================================
SET NOCOUNT ON;

PRINT '=== 1. Sesión y base ===';
SELECT DB_NAME()                                   AS base,
       @@LANGUAGE                                  AS idioma_sesion,
       (SELECT date_format FROM sys.dm_exec_sessions WHERE session_id = @@SPID) AS dateformat_sesion,
       DATABASEPROPERTYEX(DB_NAME(), 'Collation')  AS collation_base,
       (SELECT compatibility_level FROM sys.databases WHERE name = DB_NAME()) AS compat_level,
       SUSER_SNAME()                               AS login,
       GETDATE()                                   AS ahora;
-- Si idioma_sesion = Español y dateformat_sesion = dmy, los literales
-- 'yyyy-mm-dd hh:mi:ss' fallan (Msg 242). Por eso los scripts del pase llevan
-- SET DATEFORMAT ymd.

PRINT '=== 2. Objetos del desarrollo 9-18 nov (Pase_Maestro) ===';
SELECT o.nombre,
       CASE WHEN OBJECT_ID(o.nombre) IS NULL THEN 'NO EXISTE' ELSE 'existe' END AS estado
FROM (VALUES ('dbo.almacen_usuario'), ('dbo.entrega_catalogo'), ('dbo.entrega_catalogo_detalle'),
             ('dbo.entrega_catalogo_estado'), ('dbo.entrega_catalogo_regla'), ('dbo.entrega_catalogo_tipo'),
             ('dbo.entrega_uniforme_epp'), ('dbo.sp_rhrpt_exportarMarcacion'),
             ('dbo.mk_lead'), ('dbo.mk_visita_guiada')) o(nombre);

-- SPs que el Pase_Maestro amplía con filtro de fechas: si no tienen el
-- parámetro, la web publicada el 21-nov falla al filtrar por fecha.
SELECT p.name AS sp,
       CASE WHEN EXISTS (SELECT 1 FROM sys.parameters x
                         WHERE x.object_id = p.object_id
                           AND x.name IN ('@fechaDesde', '@fecha_desde', '@fechaInicio', '@fecha_inicio'))
            THEN 'con filtro de fechas' ELSE 'SIN filtro de fechas' END AS estado,
       p.modify_date
FROM sys.procedures p
WHERE p.name IN ('sp_comprob_autoriza_buscarPor', 'sp_comprobante_buscarDespacho', 'sp_comprobante_buscarPor',
                 'sp_comprobante_buscarPorEmpresaSede', 'sp_cotiza_autoriza_buscarPor', 'sp_cotiza_buscarPor',
                 'sp_guia_remision_buscarPor', 'sp_mov_almacen_buscarPor', 'sp_mov_almacen_buscarPorEmpresa',
                 'sp_mov_reclasi_buscarPor', 'sp_nota_credito_buscarPor', 'sp_orden_c_comp_buscarPor',
                 'sp_orden_co_buscarPor', 'sp_orden_pro_buscarPor', 'sp_pedido_co_buscarPor',
                 'sp_perso_sol_acc_buscarPor')
ORDER BY estado, p.name;

SELECT name AS sp, modify_date
FROM sys.procedures
WHERE name IN ('sp_perso_marca_sincronizarMarcacion', 'sp_plan_p_hora_actualizarDesdeMarcacion');

PRINT '=== 3. Marketing (pase 21-nov) ===';
IF OBJECT_ID('dbo.mk_lead') IS NOT NULL
    EXEC (N'SELECT ''mk_lead'' AS tabla, COUNT(*) AS filas FROM dbo.mk_lead');
IF OBJECT_ID('dbo.mk_visita_guiada') IS NOT NULL
    EXEC (N'SELECT ''mk_visita_guiada'' AS tabla, COUNT(*) AS filas FROM dbo.mk_visita_guiada');
-- Esperado tras el 21-nov: mk_lead = 374, mk_visita_guiada = 0 (el 02 falló).

SELECT m.menu_id, m.nombre, m.area, m.url, m.menu_padre_id, m.estado
FROM dbo.menu m
WHERE m.menu_id BETWEEN 190 AND 205
   OR m.url LIKE '%/MK/%'
ORDER BY m.menu_id;

PRINT '=== 4. Secuencias que van por detrás de su tabla ===';
-- Mismo cálculo que 01_Realinear_Secuencias.sql, solo lectura.
DECLARE @r TABLE (secuencia SYSNAME, tabla SYSNAME, proximo BIGINT, max_tabla BIGINT);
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
    IF @max IS NOT NULL AND @prox <= @max INSERT INTO @r VALUES (@seq, @tabla, @prox, @max);
    FETCH NEXT FROM cur INTO @seq, @tabla, @col, @current, @last, @incr;
END
CLOSE cur; DEALLOCATE cur;
SELECT secuencia, tabla, proximo AS proximo_valor, max_tabla FROM @r ORDER BY max_tabla - proximo DESC;
-- Esperado en prod: al menos menu_seq, rol_menu_seq (incidente pk_rol_menu 762),
-- cargo_perso_seq y centro_costo_seq.

PRINT '=== 5. Correlativos de almacén vs números usados ===';
;WITH usado AS (
    SELECT periodo_emp_sede_id, almacen_id, tipo_mov_alma_id,
           MAX(TRY_CAST(SUBSTRING(mov_almacen, 2, 20) AS BIGINT)) AS max_usado
    FROM dbo.mov_almacen
    WHERE mov_almacen LIKE '[A-Z][0-9]%'
    GROUP BY periodo_emp_sede_id, almacen_id, tipo_mov_alma_id
)
SELECT c.mov_alm_corre_id, c.periodo_emp_sede_id, c.almacen_id, c.tipo_mov_alma_id,
       c.correla, u.max_usado
FROM dbo.mov_alm_corre c
JOIN usado u ON u.periodo_emp_sede_id = c.periodo_emp_sede_id
            AND u.almacen_id = c.almacen_id
            AND u.tipo_mov_alma_id = c.tipo_mov_alma_id
WHERE c.correla < u.max_usado
ORDER BY u.max_usado - c.correla DESC;

-- Números de movimiento repetidos
SELECT m.periodo_emp_sede_id, m.almacen_id, m.tipo_mov_alma_id, m.mov_almacen,
       COUNT(*) AS veces, MIN(m.mov_almacen_id) AS primer_id, MAX(m.mov_almacen_id) AS ultimo_id,
       MAX(m.fecha_creacion) AS ultima_creacion
FROM dbo.mov_almacen m
WHERE ISNULL(m.mov_almacen, '') <> ''
GROUP BY m.periodo_emp_sede_id, m.almacen_id, m.tipo_mov_alma_id, m.mov_almacen
HAVING COUNT(*) > 1
ORDER BY ultima_creacion DESC;

-- Estado de Ilo (almacén 3, periodo_emp_sede 12)
SELECT c.tipo_mov_alma_id, c.correla, c.fecha_modifica
FROM dbo.mov_alm_corre c
WHERE c.periodo_emp_sede_id = 12 AND c.almacen_id = 3;

SELECT TOP (25) m.mov_almacen_id, m.tipo_mov_alma_id, m.mov_almacen, m.fecha, m.fecha_creacion,
       m.usuario_creacion_id, m.estado, m.observacion
FROM dbo.mov_almacen m
WHERE m.periodo_emp_sede_id = 12 AND m.almacen_id = 3
ORDER BY m.mov_almacen_id DESC;

-- Restos del ajuste 05 (no deberían existir tras el rollback 07)
SELECT m.mov_almacen_id, m.mov_almacen, m.observacion,
       (SELECT COUNT(*) FROM dbo.mov_alm_prod p WHERE p.mov_almacen_id = m.mov_almacen_id) AS lineas
FROM dbo.mov_almacen m
WHERE m.observacion LIKE N'AJUSTE DE INVENTARIO%(HOJA EXCEL)%';
GO
