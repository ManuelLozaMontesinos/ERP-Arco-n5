-- =============================================================================
-- MEJORA SP: dbo.sp_perso_marca_sincronizarMarcacion
-- Corrige el calculo de horas extras / refrigerio falsos cuando el empleado
-- solo registra 1 marcacion en el dia (fecha_ingreso = fecha_salida),
-- manteniendo intactas las reglas de jornada y Planillas para dias completos.
-- =============================================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_perso_marca_sincronizarMarcacion]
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
				CASE 
					WHEN (((DATEPART(dw, fecha) - 1) + @@DATEFIRST) % 7) = 6 
					     AND MAX(fecha_final) < CONVERT(DATETIME, CONVERT(VARCHAR(10), fecha, 112) + ' 16:30:00')
					THEN '13:30:00' 
					ELSE '17:30:00' 
				END) AS fecha_s_jorn,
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
				CASE 
					WHEN (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					) > 120 THEN 120
					ELSE (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					)
				END
			ELSE 0 END,
			minuto_he2 = CASE WHEN fecha_salida > fecha_ingreso THEN
				CASE 
					WHEN (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					) > 120 
					THEN (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					) - 120
					ELSE 0
				END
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
							((hora_dia/60)-(CASE WHEN fecha_s_jorn <= CONVERT(DATETIME, CONVERT(VARCHAR(10), pm.fecha, 112) + ' 13:30:00') THEN 0 ELSE 1 END))+CONVERT(DECIMAL(9,2),hora_dia%60)/100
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
							((hora_dia/60)-(CASE WHEN fecha_s_jorn <= CONVERT(DATETIME, CONVERT(VARCHAR(10), pm.fecha, 112) + ' 13:30:00') THEN 0 ELSE 1 END))+CONVERT(DECIMAL(9,2),hora_dia%60)/100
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



