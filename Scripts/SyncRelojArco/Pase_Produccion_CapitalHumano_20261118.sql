-- ==============================================================================
-- PASE A PRODUCCIÓN CONSOLIDADO: CAPITAL HUMANO & RELOJ BIOMÉTRICO
-- Sistema: ERP-Arco v6 (SIGANET 6)
-- Fecha: 18 de Noviembre de 2026
-- ==============================================================================
PRINT '=========================================================================';
PRINT 'PASO 1/4: Configuración de ruta del reloj biométrico (ATT2000.MDB)';
PRINT '=========================================================================';
GO
-- =============================================================================
-- PASE A PRODUCCION: Configuracion de ruta ATT2000.MDB en dbo.reloj
-- Ejecutar en la base de datos de produccion (esderp_v6)
-- =============================================================================
UPDATE dbo.reloj
SET ruta_archivo = '\\192.168.1.2\StarSoft GE\datareloj\ATT2000.MDB',
    fecha_modifica = GETDATE()
WHERE reloj_id = 1;

SELECT reloj_id, empresa_id, nombre, ruta_archivo, es_central, estado
FROM dbo.reloj
ORDER BY reloj_id;

GO

PRINT '=========================================================================';
PRINT 'PASO 2/4: Procedimiento Almacenado sp_perso_marca_sincronizarMarcacion';
PRINT '=========================================================================';
GO
-- =============================================================================
-- MEJORA SP: dbo.sp_perso_marca_sincronizarMarcacion
-- Corrige el calculo de horas extras / refrigerio falsos cuando el empleado
-- solo registra 1 marcacion en el dia (fecha_ingreso = fecha_salida),
-- manteniendo intactas las reglas de jornada y Planillas para dias completos.
-- =============================================================================
ALTER PROCEDURE [dbo].[sp_perso_marca_sincronizarMarcacion]
(
	@empresaId             INT,
	@personalId            INT,
	@fechaDesde            DATETIME,
	@fechaHasta            DATETIME,
	@usuarioAccionId       INT
)
AS
BEGIN

	SET NOCOUNT ON

	DECLARE
		@fechaAccion       DATETIME,
		@si                CHAR(1),
		@no                CHAR(1),
		@ignorarTolerancia CHAR(1),
		@esFalta           CHAR(1),
		@esRemunerado      CHAR(1),
		@estado            CHAR(1)

	SET @fechaAccion = GETDATE()
	SET @si = 'S'
	SET @no = 'N'
	SET @ignorarTolerancia = 'N'
	SET @esFalta = 'N'
	SET @esRemunerado = 'S'
	SET @estado = 'A'

	SET @personalId = NULLIF(@personalId,0)

	CREATE TABLE #tmp_reloj
	(
	   row_id      INT NOT NULL,
		personal_id INT NOT NULL,
		fecha       DATETIME NOT NULL,
		fecha_final DATETIME NOT NULL,
	)

	CREATE TABLE #tmp_perso_marca
	(
	   row_id         INT NOT NULL,
		personal_id    INT NOT NULL,
		fecha          DATETIME NOT NULL,
		hora_minuto    VARCHAR(100),
		ignora_tolera  CHAR(1),
		es_falta       CHAR(1),
		es_remunera    CHAR(1),
		verificado     CHAR(1),
		fecha_i_jorn   DATETIME NOT NULL,
		fecha_s_jorn   DATETIME NOT NULL,
		fecha_ingreso  DATETIME NOT NULL,
		fecha_salida   DATETIME NOT NULL,
		dia_semana     INT NOT NULL,
		hora_dia       INT NOT NULL,
		minuto_a       INT NOT NULL,
		minuto_d       INT NOT NULL,
		minuto_he1     INT NOT NULL,
		minuto_he2     INT NOT NULL
	)

	INSERT INTO #tmp_reloj
	SELECT
		ROW_NUMBER() OVER(ORDER BY rm.personal_id,fecha_final) AS row_id,
		rm.personal_id,
		fecha,
		fecha_final
	FROM reloj_marca rm
	INNER JOIN personal p ON p.personal_id = rm.personal_id
	INNER JOIN empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
	WHERE
		es.empresa_id = @empresaId
		AND fecha BETWEEN @fechaDesde AND @fechaHasta
		AND rm.personal_id = COALESCE(@personalId,rm.personal_id)
	AND rm.estado = @estado

	INSERT INTO #tmp_perso_marca
	SELECT
		row_id,
		personal_id,fecha,'',
		@ignorarTolerancia,
		@no,
		@si,
		@no,
		fecha_i_jorn,fecha_s_jorn,fecha_ingreso,fecha_salida,
		(((DATEPART(dw, fecha) - 1) + @@DATEFIRST) % 7) AS dia_semana,
		CASE WHEN fecha_salida > fecha_ingreso
			THEN DATEDIFF(n,fecha_i_jorn,(CASE WHEN fecha_s_jorn < fecha_salida THEN fecha_s_jorn ELSE fecha_salida END))
			ELSE 0 END AS hora_dia,
		DATEDIFF(n,fecha_ingreso,fecha_i_jorn) AS minuto_a,
		CASE WHEN fecha_salida > fecha_ingreso
			THEN DATEDIFF(n,fecha_s_jorn,fecha_salida)
			ELSE 0 END AS minuto_d,
		0 AS minuto_he1,
		0 AS minuto_he2
	FROM
	(
		SELECT
			ROW_NUMBER() OVER(ORDER BY personal_id,fecha) AS row_id,
			personal_id,
			fecha,
			CONVERT(DATETIME,CONVERT(VARCHAR(10),fecha,112)+' 08:00:00') AS fecha_i_jorn,
			CONVERT(DATETIME,CONVERT(VARCHAR(10),fecha,112)+' ' + 
				CASE WHEN (((DATEPART(dw, fecha) - 1) + @@DATEFIRST) % 7) = 6 THEN '13:30:00' ELSE '17:30:00' END) AS fecha_s_jorn,
			MIN(fecha_final) AS fecha_ingreso,
			MAX(fecha_final) AS fecha_salida
		FROM #tmp_reloj
		GROUP BY personal_id,fecha
	) a
	
	UPDATE #tmp_perso_marca
		SET ignora_tolera = pm.ignora_tolera,
		es_falta = pm.es_falta,
		es_remunera = pm.es_remunera,
		verificado = pm.verificado
	FROM #tmp_perso_marca t
	INNER JOIN perso_marca pm ON (t.personal_id = pm.personal_id AND t.fecha = pm.fecha)

	UPDATE #tmp_perso_marca
		SET 
			minuto_he1 = CASE WHEN fecha_salida > fecha_ingreso THEN
				(CASE WHEN minuto_a>30 AND minuto_a<150 THEN minuto_a ELSE 0 END) + 
				(CASE WHEN minuto_d> (CASE WHEN ignora_tolera=@ignorarTolerancia THEN 30 ELSE 0 END) AND minuto_d<150 THEN minuto_d ELSE 0 END)
			ELSE 0 END,
			minuto_he2 = CASE WHEN fecha_salida > fecha_ingreso THEN
				(CASE WHEN minuto_a>=150 THEN minuto_a ELSE 0 END) + (CASE WHEN minuto_d>=150 THEN minuto_d ELSE 0 END)
			ELSE 0 END

	UPDATE #tmp_perso_marca
		SET hora_minuto = t.hora_minuto
	FROM #tmp_perso_marca pm
	INNER JOIN
	(
		SELECT
			pm.row_id,
			pm.personal_id,
			STUFF((
				SELECT ' ' +CONVERT(VARCHAR(5),fecha_final,108)
				FROM #tmp_reloj rm
				WHERE (rm.personal_id = pm.personal_id AND rm.fecha = pm.fecha)
				ORDER BY rm.fecha_final
				FOR XML PATH(''))
			,1,1,'') AS hora_minuto
		FROM #tmp_perso_marca pm
	) t ON t.row_id = pm.row_id

	UPDATE perso_marca
		SET hora_minuto = t.hora_minuto,
		es_remunera = t.es_remunera,
		verificado = t.verificado
	FROM perso_marca pm
	INNER JOIN #tmp_perso_marca t ON (t.personal_id = pm.personal_id AND t.fecha = pm.fecha)

	INSERT INTO perso_marca
	SELECT
		NEXT VALUE FOR perso_marca_seq,
		t.personal_id,
		t.fecha,
		t.hora_minuto,
		@ignorarTolerancia,
		@esFalta,
		@esRemunerado,
		@no,
		@estado,
		@usuarioAccionId,@fechaAccion,NULL,NULL
	FROM #tmp_perso_marca t
	LEFT JOIN perso_marca pm 
	ON (pm.personal_id = t.personal_id AND pm.fecha = t.fecha)
	WHERE pm.personal_id IS NULL

	UPDATE perso_m_hora 
		SET cantidad = 0
	FROM perso_m_hora pmh
	INNER JOIN
	(
		SELECT
			pm.perso_marca_id
		FROM perso_marca pm
		INNER JOIN #tmp_perso_marca t ON (t.personal_id = pm.personal_id AND t.fecha = pm.fecha)
	) AS t ON t.perso_marca_id = pmh.perso_marca_id

	UPDATE perso_m_hora 
		SET cantidad = t.cantidad
	FROM perso_m_hora pmh
	INNER JOIN
	(
		SELECT
			pm.perso_marca_id,hora_rem_id,cantidad
		FROM
		(
			SELECT
				pm.personal_id,
				pm.fecha,
				hr.hora_rem_id,
				CASE hr.hora_rem
					WHEN '001' THEN
						CASE WHEN pm.es_remunera = @si AND dia_semana <> 0 AND fecha_salida > fecha_ingreso AND hora_dia > 0 THEN
							((hora_dia/60)-(CASE WHEN dia_semana = 6 THEN 0 ELSE 1 END))+CONVERT(DECIMAL(9,2),hora_dia%60)/100
						ELSE 0 END
					WHEN '002' THEN (minuto_he1/60)+CONVERT(DECIMAL(9,2),minuto_he1%60)/100
					WHEN '003' THEN (minuto_he2/60)+CONVERT(DECIMAL(9,2),minuto_he2%60)/100
					WHEN '004' THEN
						CASE WHEN dia_semana = 0 AND fecha_salida > fecha_ingreso THEN
							DATEDIFF(n,fecha_ingreso,fecha_salida)/60 + CONVERT(DECIMAL(9,2),DATEDIFF(n,fecha_ingreso,fecha_salida)%60)/100
						ELSE 0 END
					WHEN '005' THEN
						CASE WHEN dia_semana <> 0 THEN
							CASE WHEN minuto_a < 0 THEN (ABS(minuto_a)/60)+CONVERT(DECIMAL(9,2),ABS(minuto_a)%60)/100 ELSE 0 END
						ELSE 0 END
					WHEN '006' THEN CASE WHEN fecha_salida > fecha_ingreso THEN (CASE WHEN minuto_a >= 150 THEN 1 ELSE 0 END) + (CASE WHEN minuto_d >= 150 THEN 1 ELSE 0 END) ELSE 0 END
					WHEN '007' THEN CASE WHEN pm.es_falta = @si AND pm.es_remunera=@no THEN 8.3 ELSE 0 END
				ELSE 0.00 END AS cantidad
			FROM #tmp_perso_marca pm
			CROSS JOIN
			(SELECT hora_rem_id,hora_rem FROM hora_rem WHERE empresa_id = @empresaId) hr
		) pmh
		INNER JOIN perso_marca pm ON pm.personal_id = pmh.personal_id AND pm.fecha = pmh.fecha
		WHERE pmh.cantidad > 0
	) AS t ON t.perso_marca_id = pmh.perso_marca_id AND t.hora_rem_id = pmh.hora_rem_id

	INSERT INTO perso_m_hora
	SELECT
		NEXT VALUE FOR perso_m_hora_seq,
		t.perso_marca_id,t.hora_rem_id,t.cantidad,
		@estado,
		@usuarioAccionId,@fechaAccion,NULL,NULL
	FROM
	(
		SELECT
			pm.perso_marca_id,hora_rem_id,cantidad
		FROM
		(
			SELECT
				pm.personal_id,
				pm.fecha,
				hr.hora_rem_id,
				CASE hr.hora_rem
					WHEN '001' THEN
						CASE WHEN pm.es_remunera = @si AND dia_semana <> 0 AND fecha_salida > fecha_ingreso AND hora_dia > 0 THEN
							((hora_dia/60)-(CASE WHEN dia_semana = 6 THEN 0 ELSE 1 END))+CONVERT(DECIMAL(9,2),hora_dia%60)/100
						ELSE 0 END
					WHEN '002' THEN (minuto_he1/60)+CONVERT(DECIMAL(9,2),minuto_he1%60)/100
					WHEN '003' THEN (minuto_he2/60)+CONVERT(DECIMAL(9,2),minuto_he2%60)/100
					WHEN '004' THEN
						CASE WHEN dia_semana = 0 AND fecha_salida > fecha_ingreso THEN
							DATEDIFF(n,fecha_ingreso,fecha_salida)/60 + CONVERT(DECIMAL(9,2),DATEDIFF(n,fecha_ingreso,fecha_salida)%60)/100
						ELSE 0 END
					WHEN '005' THEN
						CASE WHEN dia_semana <> 0 THEN
							CASE WHEN minuto_a < 0 THEN (ABS(minuto_a)/60)+CONVERT(DECIMAL(9,2),ABS(minuto_a)%60)/100 ELSE 0 END
						ELSE 0 END
					WHEN '006' THEN CASE WHEN fecha_salida > fecha_ingreso THEN (CASE WHEN minuto_a >= 150 THEN 1 ELSE 0 END) + (CASE WHEN minuto_d >= 150 THEN 1 ELSE 0 END) ELSE 0 END
					WHEN '007' THEN CASE WHEN pm.es_falta = @si AND pm.es_remunera=@no THEN 8.3 ELSE 0 END
				ELSE 0.00 END AS cantidad
			FROM #tmp_perso_marca pm
			CROSS JOIN
			(SELECT hora_rem_id,hora_rem FROM hora_rem WHERE empresa_id = @empresaId) hr
		) pmh
		INNER JOIN perso_marca pm ON pm.personal_id = pmh.personal_id AND pm.fecha = pmh.fecha
		WHERE pmh.cantidad > 0
	) AS t 
	LEFT JOIN perso_m_hora pmh	ON t.perso_marca_id = pmh.perso_marca_id AND t.hora_rem_id = pmh.hora_rem_id
	WHERE pmh.perso_marca_id IS NULL

	DROP TABLE #tmp_perso_marca
	DROP TABLE #tmp_reloj

	SET NOCOUNT OFF
END
GO

GO

PRINT '=========================================================================';
PRINT 'PASO 3/4: Procedimiento Almacenado sp_rhrpt_exportarMarcacion';
PRINT '=========================================================================';
GO
-- ==============================================================================
-- 03_MejorarSpExportarMarcacion.sql
-- Enriquecimiento del SP de ExportaciÃ³n de Marcaciones para Planillas
-- Base de datos: esderp_v6
-- ==============================================================================
USE esderp_v6;
GO

IF OBJECT_ID('dbo.sp_rhrpt_exportarMarcacion', 'P') IS NOT NULL
   DROP PROCEDURE dbo.sp_rhrpt_exportarMarcacion;
GO

CREATE PROCEDURE dbo.sp_rhrpt_exportarMarcacion
(
	@empresaId      INT,
	@fechaDesde     VARCHAR(8),
	@fechaHasta     VARCHAR(8)
)
AS
BEGIN
	SET NOCOUNT ON;

	DECLARE
		@fechaInicio DATETIME,
		@fechaFin    DATETIME;

	SET @fechaInicio = CONVERT(DATETIME, @fechaDesde);
	SET @fechaFin = CONVERT(DATETIME, @fechaHasta);

	SELECT
		ISNULL(td.abrev, 'DNI') AS tipo_doc,
		ISNULL(prv.num_doc_iden, '') AS num_doc_iden,
		ISNULL(prv.razon_social, '') AS razon_social,
		ISNULL(es.nombre, 'SEDE CENTRAL') AS sede,
		ISNULL(cp.nombre, '-') AS cargo,
		pm.fecha,
		DATENAME(dw, pm.fecha) AS dia_semana,
		ISNULL(pm.hora_minuto, '') AS marcacion,
		ISNULL(pm.es_falta, 'N') AS es_falta,
		ISNULL(pm.es_remunera, 'S') AS es_remunera,
		ISNULL(pm.verificado, 'N') AS verificado,
		ISNULL(piv.HN, '00.00') AS hn,
		ISNULL(piv.HEN, '00.00') AS hen,
		ISNULL(piv.HE15, '00.00') AS he15,
		ISNULL(piv.HE20, '00.00') AS he20,
		ISNULL(piv.HTARDA, '00.00') AS htarda,
		ISNULL(piv.HREFRI, '00.00') AS hrefri
	FROM dbo.perso_marca pm
	INNER JOIN dbo.personal p ON p.personal_id = pm.personal_id
	INNER JOIN dbo.proveedor prv ON prv.proveedor_id = p.proveedor_id
	LEFT JOIN dbo.tipo_doc_iden td ON td.tipo_doc_iden_id = prv.tipo_doc_iden_id
	LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
	LEFT JOIN dbo.cargo_perso cp ON cp.cargo_perso_id = p.cargo_perso_id
	LEFT JOIN (
		SELECT perso_marca_id,
			FORMAT(ISNULL([HN], 0), '00.00') AS HN,
			FORMAT(ISNULL([HEN], 0), '00.00') AS HEN,
			FORMAT(ISNULL([HE15], 0), '00.00') AS HE15,
			FORMAT(ISNULL([HE20], 0), '00.00') AS HE20,
			FORMAT(ISNULL([HTARDA], 0), '00.00') AS HTARDA,
			FORMAT(ISNULL([HREFRI], 0), '00.00') AS HREFRI
		FROM (
			SELECT pmh.perso_marca_id, pmh.cantidad, vc.var_calc
			FROM dbo.perso_m_hora pmh
			INNER JOIN dbo.hora_rem hr ON pmh.hora_rem_id = hr.hora_rem_id
			INNER JOIN dbo.var_calc vc ON hr.var_calc_id = vc.var_calc_id
		) src
		PIVOT (
			SUM(cantidad) FOR var_calc IN ([HN], [HEN], [HE15], [HE20], [HTARDA], [HREFRI])
		) pvt
	) piv ON pm.perso_marca_id = piv.perso_marca_id
	WHERE
		(@empresaId <= 0 OR es.empresa_id = @empresaId)
		AND (pm.fecha BETWEEN @fechaInicio AND @fechaFin)
	ORDER BY prv.razon_social, pm.fecha;

	SET NOCOUNT OFF;
END;
GO

GO

PRINT '=========================================================================';
PRINT 'PASO 4/4: Saneamiento de menús y activación del módulo de Vacaciones';
PRINT '=========================================================================';
GO
-- ==============================================================================
-- 04_SaneamientoMenuCapitalHumano.sql
-- Limpieza de accesos inexistentes/rotos y activaciÃ³n del mÃ³dulo de Vacaciones
-- Base de datos: esderp_v6
-- ==============================================================================
PRINT 'Iniciando saneamiento de menu para Capital Humano...';

-- 1. Rescate y activaciÃ³n de Vacaciones (Controlador RegVacacionController.cs ya existe)
UPDATE dbo.menu
SET url = 'regVacacion/index',
    estado = 'A'
WHERE menu_id = 45; -- Vacaciones

-- Inactivar submenÃºs sin URL dentro de Vacaciones (la pantalla principal agrupa toda la funcionalidad)
UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id IN (46, 47); -- ProgramaciÃ³n, GestiÃ³n de descansos

-- Asegurar permisos de lectura y escritura en Vacaciones para roles de Capital Humano (8) y TI (19)
UPDATE dbo.rol_menu
SET lectura = 'S',
    escritura = 'S'
WHERE menu_id = 45 AND rol_id IN (8, 19);

-- Si no existieran los permisos en rol_menu, insertarlos
IF NOT EXISTS (SELECT 1 FROM dbo.rol_menu WHERE menu_id = 45 AND rol_id = 8)
BEGIN
    INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
    VALUES (NEXT VALUE FOR dbo.rol_menu_seq, 8, 45, 'S', 'S');
END

IF NOT EXISTS (SELECT 1 FROM dbo.rol_menu WHERE menu_id = 45 AND rol_id = 19)
BEGIN
    INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
    VALUES (NEXT VALUE FOR dbo.rol_menu_seq, 19, 45, 'S', 'S');
END

-- 2. Inactivar accesos que generan Error 404 (no existen controladores en Web.v6)
UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 51; -- T-Registro (tregistro/index no existe)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 33; -- Registro de Contratos (registroContrato/index no existe en Web.v6)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 34; -- ImpresiÃ³n de Contratos (URL NULL)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 32; -- Carpeta Contratos (al no tener hijos activos, se oculta)

-- 3. Inactivar opciones "fantasma" que tienen URL = NULL y no hacen ninguna acciÃ³n
UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 29; -- Experiencia/Grado de InstrucciÃ³n

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 43; -- Bonificaciones (se gestiona vÃ­a Regularizaciones de Planilla)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 53; -- Reporte Planilla (actualmente sin vista, se mantiene Boletas)

PRINT 'Saneamiento de menu completado con exito.';
GO

-- VerificaciÃ³n de menÃºs activos en Capital Humano
SELECT menu_id, menu_padre_id, nombre, ISNULL(url, '[Carpeta/Contenedor]') AS url, estado, orden
FROM dbo.menu
WHERE area = 'rh' AND estado = 'A'
ORDER BY ISNULL(menu_padre_id, 0), orden, menu_id;
GO

GO

PRINT '=========================================================================';
PRINT 'PASE A PRODUCCIÓN DE BASE DE DATOS FINALIZADO EXITOSAMENTE';
PRINT '=========================================================================';
GO
