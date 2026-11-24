-- ==============================================================================
-- 03_MejorarSpExportarMarcacion.sql
-- Enriquecimiento del SP de Exportación de Marcaciones para Planillas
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
