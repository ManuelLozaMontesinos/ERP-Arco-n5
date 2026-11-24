-- =========================================================================================
-- ERP-ARCO v6 (SIGANET 6) - SCRIPT MAESTRO DE MIGRACIÓN CONSOLIDADA PARA PRODUCCIÓN
-- Fecha de Generación: 18 de Noviembre de 2026
-- Objetivo: Actualizar la base de datos de Producción con TODOS los desarrollos acumulados:
--   =======================================================================================
--   SECCIÓN A: MARKETING, ALMACENES INTERNOS Y FILTROS DE FECHAS (Desarrollo Noviembre 2026)
--   =======================================================================================
--     1. 17 Procedimientos Almacenados (Desacoplamiento de rango de fechas Desde/Hasta en Compras, Ventas, Almacén)
--     2. Módulo de Almacenes Internos (Marketing, EPPs, Repuestos, Oficina)
--     3. Módulo de Entrega de Catálogos, Muestrarios y Reglas de Fidelización (Tier Cliente)
--     4. Módulo de Control Matricial de Uniformes y EPPs
--     5. Catálogo Homologado de 44 Productos y Muestrarios en dbo.producto
--     6. Menús Dinámicos y Permisos de Rol en dbo.menu y dbo.rol_menu para Marketing
--     7. Resincronización Automática de Secuencias del Sistema
--   =======================================================================================
--   SECCIÓN B: CAPITAL HUMANO, RELOJ BIOMÉTRICO Y VACACIONES (Desarrollo Noviembre 2026)
--   =======================================================================================
--     8. Configuración de ruta y tipo de conexión para Reloj Biométrico ZKTeco (ATT2000.MDB)
--     9. Optimización de sp_perso_marca_sincronizarMarcacion (Sincronización bajo demanda, cálculo de horas)
--    10. Optimización de sp_rhrpt_exportarMarcacion (Reporte de asistencia enriquecido para Excel)
--    11. Saneamiento de menús de Capital Humano (Inactivar 404s y menús vacíos)
--    12. Rescate, activación y permisos de escritura en el módulo de Vacaciones (regVacacion/index)
-- =========================================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

PRINT '=========================================================================================';
PRINT '>>> INICIANDO SECCIÓN A: MARKETING, ALMACENES INTERNOS Y PROCEDIMIENTOS ALMACENADOS <<<';
PRINT '=========================================================================================';
GO

-- =========================================================================================
-- ERP-ARCO v6 (SIGANET 6) - SCRIPT MAESTRO DE MIGRACIÓN PARA BASE DE DATOS DE PRODUCCIÓN
-- Fecha de Generación: 17/11/2026
-- Objetivo: Actualizar la base de datos de Producción con todos los desarrollos completados:
--   1. 17 Procedimientos Almacenados (Desacoplamiento de rango de fechas + Fix Planilla)
--   2. Módulo de Almacenes Internos (Marketing, EPPs, Repuestos, Oficina)
--   3. Módulo de Entrega de Catálogos, Muestrarios y Reglas de Fidelización (Fases 1, 2, 3)
--   4. Módulo de Control Matricial de Uniformes y EPPs (Fase 4)
--   5. Catálogo Homologado de 44 Productos y Muestrarios en dbo.producto
--   6. Menús Dinámicos y Permisos de Rol en dbo.menu y dbo.rol_menu
--   7. Resincronización Automática de Secuencias del Sistema
-- =========================================================================================

-- =========================================================================================
-- MIGRACIÓN PRODUCCIÓN - PARTE 1: PROCEDIMIENTOS ALMACENADOS (17 PROCEDIMIENTOS)
-- Sistema: ERP-Arco v6 (SIGANET 6)
-- Fecha: 17/11/2026
-- Incluye:
--   - 16 SPs con optimización y desacoplamiento de filtros por rango de fechas (Desde/Hasta).
--   - Corrección crítica de variables y joins en sp_mov_reclasi_buscarPor y sp_orden_c_comp_buscarPor.
--   - 1 SP de cálculo de planilla: sp_plan_p_hora_actualizarDesdeMarcacion (corrección JOIN periodo).
-- =========================================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
-- =========================================================================================
-- SCRIPT DE MIGRACION PARA PRODUCCION - CORRECCION FILTRO RANGO DE FECHAS (DESDE - HASTA)
-- Base de Datos: esderp_v6
-- Fecha: 09/11/2026
-- Descripcion: 
--   1. Corrige la condicion AND/WHERE en 16 procedimientos almacenados para que el filtro
--      por rango de fechas 'Desde' y 'Hasta' funcione de manera desacoplada e inclusiva.
--   2. Corrige el error de tipos y comparacion con hora (CAST(fecha AS DATE)).
--   3. Corrige el bug critico de variable en sp_mov_reclasi_buscarPor (@fechaDesde / @fechaHasta).
--   4. Agrega los parametros y filtro de fechas a sp_orden_c_comp_buscarPor (Valorizacion de Compra).
-- =========================================================================================

GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
PRINT 'Iniciando actualizacion de procedimientos almacenados...';
GO
-- -----------------------------------------------------------------------------------------
-- 1. Procedimiento: sp_pedido_co_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_pedido_co_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@periodoEmpresaSedeId      INT,
	@pedidoCompra              CHAR(5) = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@tipoProductoId            INT = NULL,
	@tipoProducto              CHAR(1) = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@estadoAprobacion          CHAR(1) = NULL,
	@estadoPedidoCompra        CHAR(1) = NULL,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @pedidoCompra = NULLIF(@pedidoCompra,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @tipoProductoId = NULLIF(@tipoProductoId,0)
	SET @tipoProducto = NULLIF(@tipoProducto,'')
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'pc.pedido_co_id,'
		+ 'pc.periodo_emp_sede_id,'
		+ 'pc.pedido_co,'
		+ 'pc.fecha,'
		+ 'pc.fecha_aproba,'
		+ 'pc.es_modifica,'
		+ 'pc.observa,'
		+ 'pc.estado_p_c_ant_id,'
		+ 'pc.estado,'
		+ 'tp.tipo_producto_id,'
		+ 'tp.nombre,'
		+ 'p.proveedor_id,'
		+ 'p.proveedor,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'p.cond_pago_id,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre,'
		+ 'epc.estado_pedido_co_id,'
		+ 'epc.estado_pedido_co,'
		+ 'epc.nombre'
		+ CHAR(13) + 'FROM pedido_co pc'
		+ CHAR(13) + 'INNER JOIN tipo_producto tp ON tp.tipo_producto_id = pc.tipo_producto_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = pc.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN estado_aproba ea ON ea.estado_aproba_id = pc.estado_aproba_id'
		+ CHAR(13) + 'INNER JOIN estado_pedido_co epc ON epc.estado_pedido_co_id = pc.estado_pedido_co_id'

	SET @whereStat = CHAR(13) + 'WHERE pc.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @pedidoCompra IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' pc.pedido_co = @pedido_co'
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(pc.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(pc.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @tipoProductoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tp.tipo_producto_id = @tipo_producto_id'
	END
	IF @tipoProducto IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tp.tipo_producto = @tipo_producto'
	END
	IF @estadoAprobacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
	END
	IF @estadoPedidoCompra IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' epc.estado_pedido_co = @estado_pedido_co'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' pc.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@pedido_co CHAR(5),@fecha_desde DATETIME,@fecha_hasta DATETIME,@num_doc_iden VARCHAR(35),
		@tipo_producto_id INT,@tipo_producto CHAR(1),@estado_aproba CHAR(1),@estado_pedido_co CHAR(1),@estado CHAR(1)',
		@periodoEmpresaSedeId,@pedidoCompra,@fechaDesde,@fechaHasta,@numeroDocumentoIdentidad,
		@tipoProductoId,@tipoProducto,@estadoAprobacion,@estadoPedidoCompra,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_pedido_co_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 2. Procedimiento: sp_orden_co_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_orden_co_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@periodoEmpresaSedeId      INT,
	@ordenCompra               CHAR(5) = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@tipoProductoId            INT = NULL,
	@tipoProducto              CHAR(1) = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@estadoAprobacion          CHAR(1) = NULL,
	@estadoOrdenCompraId       INT = NULL,
	@estadoOrdenCompraList     dbo.ListString READONLY,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @ordenCompra = NULLIF(@ordenCompra,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @tipoProductoId = NULLIF(@tipoProductoId,0)
	SET @tipoProducto = NULLIF(@tipoProducto,'')
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @estadoOrdenCompraId = NULLIF(@estadoOrdenCompraId,0)
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'oc.orden_co_id,'
		+ 'oc.periodo_emp_sede_id,'
		+ 'oc.orden_co,'
		+ 'oc.fecha,'
		+ 'oc.fecha_entrega,'
		+ 'oc.tipo_cambio,'
		+ 'oc.impuesto_tasa_id,'
		+ 'oc.monto_bruto,'
		+ 'oc.monto_impuesto,'
		+ 'oc.monto_total,'
		+ 'oc.plazo_entrega,'
		+ 'oc.lugar_entrega,'
		+ 'oc.cond_pago_id,'
		+ 'oc.observa,'
		+ 'oc.permite_pago_p,'
		+ 'oc.es_modifica,'
		+ 'oc.fecha_aproba,'
		+ 'oc.estado_oc_ant_id,'
		+ 'oc.estado,'
		+ 'tp.tipo_producto_id,'
		+ 'tp.nombre,'
		+ 'p.proveedor_id,'
		+ 'p.proveedor,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre,'
		+ 'eoc.estado_orden_co_id,'
		+ 'eoc.estado_orden_co,'
		+ 'eoc.nombre'
		+ CHAR(13) + 'FROM orden_co oc '
		+ CHAR(13) + 'INNER JOIN tipo_producto tp ON tp.tipo_producto_id = oc.tipo_producto_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = oc.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = oc.moneda_id'
		+ CHAR(13) + 'LEFT JOIN estado_aproba ea ON ea.estado_aproba_id = oc.estado_aproba_id'
		+ CHAR(13) + 'INNER JOIN estado_orden_co eoc ON eoc.estado_orden_co_id = oc.estado_orden_co_id'
		
	SET @whereStat = CHAR(13) + 'WHERE oc.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @ordenCompra IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' oc.orden_co = @orden_co'
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(oc.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(oc.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @tipoProductoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tp.tipo_producto_id = @tipo_producto_id'
	END
	IF @tipoProducto IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tp.tipo_producto = @tipo_producto'
	END
	IF @estadoAprobacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
	END
	IF @estadoOrdenCompraId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' oc.estado_orden_co_id = @estado_orden_co_id'
	END
	IF EXISTS (SELECT 1 FROM @estadoOrdenCompraList)
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' eoc.estado_orden_co IN (SELECT [value] FROM @estado_orden_co_tvp)'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' oc.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	--print @selectStat
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@orden_co CHAR(5),@fecha_desde DATETIME,@fecha_hasta DATETIME,@num_doc_iden VARCHAR(35),
		@tipo_producto_id INT,@tipo_producto CHAR(1),@estado_aproba CHAR(1),@estado_orden_co_id INT,@estado_orden_co_tvp dbo.ListString READONLY,@estado CHAR(1)',
		@periodoEmpresaSedeId,@ordenCompra,@fechaDesde,@fechaHasta,@numeroDocumentoIdentidad,
		@tipoProductoId,@tipoProducto,@estadoAprobacion,@estadoOrdenCompraId,@estadoOrdenCompraList,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_orden_co_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 3. Procedimiento: sp_orden_c_comp_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_orden_c_comp_buscarPor]
(
	@pageSize                 INT,
	@orderBy                  VARCHAR(100) = NULL,
	@periodoId                INT = NULL,
	@ordenCompraId            INT = NULL,
	@ordenCompra              VARCHAR(5) = NULL,
	@containsRazonSocial      VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad VARCHAR(35) = NULL,
	@tipoDocumentoComercialId INT = NULL,
	@serie                    CHAR(4) = NULL,
	@numero                   CHAR(8) = NULL,
	@registroReferencialId    INT = NULL,
	@condicionPagoId          INT = NULL,
	@estado                   CHAR(1) = NULL,
	@fechaDesde               DATETIME = NULL,
	@fechaHasta               DATETIME = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @periodoId = NULLIF(@periodoId,0)
	SET @ordenCompraId = NULLIF(@ordenCompraId,0)
	SET @ordenCompra = NULLIF(@ordenCompra,0)
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @tipoDocumentoComercialId = NULLIF(@tipoDocumentoComercialId,0)
	SET @serie = NULLIF(@serie,'')
	SET @numero = NULLIF(@numero,'')
	SET @registroReferencialId = NULLIF(@registroReferencialId,0)
	SET @condicionPagoId = NULLIF(@condicionPagoId,0)
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'occ.orden_c_comp_id,'
		+ 'occ.serie,'
		+ 'occ.numero,'
		+ 'occ.fecha,'
		+ 'occ.fecha_vcto,'
		+ 'occ.monto_bruto,'
		+ 'occ.monto_impuesto,'
		+ 'occ.monto_total,'
		+ 'occ.reg_refe_id,'
		+ 'occ.estado,'
		+ 'oc.orden_co_id,'
		+ 'oc.orden_co,'
		+ 'oc.cond_pago_id,'
		+ 'p.proveedor_id,'
		+ 'p.proveedor,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'cp.cond_pago_id,'
		+ 'cp.cond_pago,'
		+ 'cp.nombre'
		+ CHAR(13) + 'FROM orden_c_comp occ'
		+ CHAR(13) + 'INNER JOIN orden_co oc ON oc.orden_co_id = occ.orden_co_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = oc.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = oc.moneda_id'
		+ CHAR(13) + 'INNER JOIN periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id'
		+ CHAR(13) + 'INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = occ.tipo_doc_com_id'
		+ CHAR(13) + 'LEFT JOIN cond_pago cp ON cp.cond_pago_id = occ.cond_pago_id'

	--// ParÃ¡metros de filtro.
	IF @periodoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' pes.periodo_id = @periodo_id'
	END
	IF @ordenCompraId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' occ.orden_co_id = @orden_co_id'
	END
	IF @ordenCompra IS NOT NULL
	BEGIN 
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' oc.orden_co = @ordenCompra'
	END
	IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(occ.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(occ.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @tipoDocumentoComercialId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com_id = @tipo_doc_com_id'
	END
	IF @serie IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' occ.serie = @serie'
	END
	IF @numero IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' occ.numero = @numero'
	END
	IF @registroReferencialId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' occ.reg_refe_id = @reg_refe_id'
	END
	IF @condicionPagoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' cp.cond_pago_id = @condicionPagoId'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' occ.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinÃ¡mica.
	EXEC sp_executesql @selectStat,
		N'@periodo_id INT,@orden_co_id INT,@ordenCompra VARCHAR(5),@num_doc_iden VARCHAR(35),@tipo_doc_com_id INT,@serie CHAR(4),
		@numero CHAR(10),@reg_refe_id INT,@condicionPagoId INT,@estado CHAR(1),@fecha_desde DATETIME,@fecha_hasta DATETIME',
		@periodoId,@ordenCompraId,@ordenCompra,@numeroDocumentoIdentidad,@tipoDocumentoComercialId,@serie,
		@numero,@registroReferencialId,@condicionPagoId,@estado,@fechaDesde,@fechaHasta

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_orden_c_comp_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 4. Procedimiento: sp_mov_almacen_buscarPorEmpresa
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_mov_almacen_buscarPorEmpresa]
(
	@pageSize                         INT,
	@orderBy                          VARCHAR(100) = NULL,
	@periodoId                        INT,
	@empresaId                        INT,
	@almacenId                        INT = NULL,
	@transaccionAlmacenId             INT = NULL,
	@transaccionAlmacen               CHAR(3) = NULL,
	@tipoMovimientoAlmacenId          INT = NULL,
	@tipoMovimientoAlmacen            CHAR(1) = NULL,
	@containsRazonSocial              VARCHAR(150) = NULL,
	@numeroRuc                        VARCHAR(35) = NULL,
	@containsMovimientoAlmacen        VARCHAR(10) = NULL,
	@containsNumeroGuiaRemision       VARCHAR(20) = NULL,
	@almacenDestinoId                 INT = NULL,
	@fechaDesde                       DATETIME = NULL,
	@fechaHasta                       DATETIME = NULL,
	@comprobanteId                    INT = NULL,
	@estadoMovimientoAlmacenId        INT = NULL,
	@estadoMovimientoAlmacen          CHAR(1) = NULL,
	@estadoMovimientoAlmacenList      dbo.ListString READONLY,
	@estado                           CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @almacenId = NULLIF(@almacenId,0)
	SET @transaccionAlmacenId = NULLIF(@transaccionAlmacenId,0)
	SET @transaccionAlmacen = NULLIF(@transaccionAlmacen,'')
	SET @tipoMovimientoAlmacenId = NULLIF(@tipoMovimientoAlmacenId,0)
	SET @tipoMovimientoAlmacen = NULLIF(@tipoMovimientoAlmacen,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroRuc = NULLIF(@numeroRuc,'')
	SET @containsMovimientoAlmacen = NULLIF(@containsMovimientoAlmacen,'')
	SET @containsNumeroGuiaRemision = NULLIF(@containsNumeroGuiaRemision,'')
	SET @almacenDestinoId = NULLIF(@almacenDestinoId,0)
	SET @comprobanteId = NULLIF(@comprobanteId,0)
	SET @estadoMovimientoAlmacenId = NULLIF(@estadoMovimientoAlmacenId,0)
	SET @estadoMovimientoAlmacen = NULLIF(@estadoMovimientoAlmacen,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'ma.mov_almacen_id,'
		+ 'ma.periodo_emp_sede_id,'
		+ 'ma.mov_almacen,'
		+ 'ma.almacen_destino_id,'
		+ 'ma.fecha,'
		+ 'ma.orden_cs_id,'
		+ 'ma.orden_cs,'
		+ 'ma.nro_guia_rem,'
		+ 'ma.comprobante_id,'
		+ 'ma.serie_doc,'
		+ 'ma.numero_doc,'
		+ 'ma.tiene_guia_rem,'
		+ 'ma.g_r_en_modi,'
		+ 'ma.personal_id,'
		+ 'ma.centro_costo_id,'
		+ 'ma.perso_auto_id,'
		+ 'ma.afecta_saldo,'
		+ 'ma.estado,'
		+ 'a.almacen_id,'
		+ 'a.nombre,'
		+ 'ta.trans_alma_id,'
		+ 'ta.nombre,'
		+ 'tma.tipo_mov_alma_id,'
		+ 'tma.tipo_mov_alma,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'ad.almacen_id,'
		+ 'ad.nombre,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'tdc.codigo_sunat,'
		+ 'ema.estado_mov_alm_id,'
		+ 'ema.nombre,'
		+ 'u.usuario_id,'
		+ 'u.usuario_logon'
		+ CHAR(13) + 'FROM mov_almacen ma'
		+ CHAR(13) + 'INNER JOIN periodo_emp_sede pes ON pes.periodo_emp_sede_id = ma.periodo_emp_sede_id'
		+ CHAR(13) + 'INNER JOIN empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id'
		+ CHAR(13) + 'INNER JOIN almacen a ON a.almacen_id = ma.almacen_id'
		+ CHAR(13) + 'INNER JOIN trans_alma ta ON ta.trans_alma_id = ma.trans_alma_id'
		+ CHAR(13) + 'INNER JOIN tipo_mov_alma tma ON tma.tipo_mov_alma_id = ma.tipo_mov_alma_id'
		+ CHAR(13) + 'LEFT JOIN proveedor p ON p.proveedor_id = ma.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN almacen ad ON ad.almacen_id = ma.almacen_destino_id'
		+ CHAR(13) + 'LEFT JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = ma.tipo_doc_com_id'
		+ CHAR(13) + 'INNER JOIN estado_mov_alm ema ON ema.estado_mov_alm_id = ma.estado_mov_alm_id'
		+ CHAR(13) + 'INNER JOIN usuario u ON u.usuario_id = ma.usuario_creacion_id'

	SET @whereStat = CHAR(13) + 'WHERE pes.periodo_id = @periodo_id AND es.empresa_id = @empresa_id'

	--// Parámetros de filtro.
	IF @almacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.almacen_id = @almacen_id'
   END
	IF @transaccionAlmacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ta.trans_alma_id = @trans_alma_id'
   END
	IF @transaccionAlmacen IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ta.trans_alma = @trans_alma'
   END
	IF @tipoMovimientoAlmacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tma.tipo_mov_alma_id = @tipo_mov_alma_id'
   END
	IF @tipoMovimientoAlmacen IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tma.tipo_mov_alma = @tipo_mov_alma'
   END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroRuc IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.numero_ruc = @numero_ruc'
	END
	IF @containsMovimientoAlmacen IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.mov_almacen LIKE ''%' + @containsMovimientoAlmacen + '%'''
	END
	IF @almacenDestinoId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.almacen_destino_id = @almacen_destino_id'
   END
	IF @containsNumeroGuiaRemision IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.nro_guia_rem LIKE ''%' + @containsNumeroGuiaRemision + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(ma.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(ma.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @comprobanteId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.comprobante_id = @comprobante_id'
   END
	IF @estadoMovimientoAlmacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ema.estado_mov_alm_id = @estado_mov_alm_id'
   END
	IF @estadoMovimientoAlmacen IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ema.estado_mov_alm = @estado_mov_alm'
   END
	IF EXISTS (SELECT 1 FROM @estadoMovimientoAlmacenList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ema.estado_mov_alm IN (SELECT [value] FROM @estado_mov_alm_tvp)'
   END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_id INT,@empresa_id INT,@almacen_id INT,@trans_alma_id INT,@trans_alma CHAR(3),@tipo_mov_alma_id INT,
		@tipo_mov_alma CHAR(1),@numero_ruc VARCHAR(35),@almacen_destino_id INT,@fecha_desde DATETIME,@fecha_hasta DATETIME,@comprobante_id INT,
		@estado_mov_alma_id INT,@estado_mov_alma CHAR(1),@estado_mov_alm_tvp dbo.ListString READONLY,@estado CHAR(1)',
		@periodoId,@empresaId,@almacenId,@transaccionAlmacenId,@transaccionAlmacen,@tipoMovimientoAlmacenId,
		@tipoMovimientoAlmacen,@numeroRuc,@almacenDestinoId,@fechaDesde,@fechaHasta,@comprobanteId,
		@estadoMovimientoAlmacenId,@estadoMovimientoAlmacen,@estadoMovimientoAlmacenList,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_mov_almacen_buscarPorEmpresa actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 5. Procedimiento: sp_mov_almacen_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_mov_almacen_buscarPor]
(
	@pageSize                         INT,
	@orderBy                          VARCHAR(100) = NULL,
	@periodoEmpresaSedeId             INT,
	@almacenId                        INT = NULL,
	@transaccionAlmacenId             INT = NULL,
	@transaccionAlmacen               CHAR(3) = NULL,
	@transaccionAlmacenList           dbo.ListString READONLY,
	@notTransaccionAlmacenList        dbo.ListString READONLY,
	@tipoMovimientoAlmacenId          INT = NULL,
	@tipoMovimientoAlmacen            CHAR(1) = NULL,
	@containsRazonSocial              VARCHAR(150) = NULL,
	@numeroRuc                        VARCHAR(35) = NULL,
	@containsMovimientoAlmacen        VARCHAR(10) = NULL,
	@containsNumeroGuiaRemision       VARCHAR(20) = NULL,
	@containsNumeroDocumento          VARCHAR(20) = NULL,
	@almacenDestinoId                 INT = NULL,
	@movimientoAlmacenReferencialId   INT = NULL,
	@fechaDesde                       DATETIME = NULL,
	@fechaHasta                       DATETIME = NULL,
	@comprobanteId                    INT = NULL,
	@tieneGuiaRemision                CHAR(1) = NULL,
	@guiaRemisionEnModificacion       CHAR(1) = NULL,
	@containsPersonal                 VARCHAR(150) = NULL,
	@centroCostoId                    INT = NULL,
	@movimientoReclasificacionId      INT = NULL,
	@estadoAprobacionId               INT = NULL,
	@estadoAprobacion                 CHAR(1) = NULL,
	@estadoMovimientoAlmacenId        INT = NULL,
	@estadoMovimientoAlmacen          CHAR(1) = NULL,
	@estadoMovimientoAlmacenList      dbo.ListString READONLY,
	@esEditable												CHAR(1) = NULL,
	@estado                           CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @almacenId = NULLIF(@almacenId,0)
	SET @transaccionAlmacenId = NULLIF(@transaccionAlmacenId,0)
	SET @transaccionAlmacen = NULLIF(@transaccionAlmacen,'')
	SET @tipoMovimientoAlmacenId = NULLIF(@tipoMovimientoAlmacenId,0)
	SET @tipoMovimientoAlmacen = NULLIF(@tipoMovimientoAlmacen,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroRuc = NULLIF(@numeroRuc,'')
	SET @containsMovimientoAlmacen = NULLIF(@containsMovimientoAlmacen,'')
	SET @containsNumeroGuiaRemision = NULLIF(@containsNumeroGuiaRemision,'')
	SET @containsNumeroDocumento = NULLIF(@containsNumeroDocumento,'')
	SET @almacenDestinoId = NULLIF(@almacenDestinoId,0)
	SET @movimientoAlmacenReferencialId = NULLIF(@movimientoAlmacenReferencialId,0)
	SET @comprobanteId = NULLIF(@comprobanteId,0)
	SET @tieneGuiaRemision = NULLIF(@tieneGuiaRemision,'')
	SET @guiaRemisionEnModificacion = NULLIF(@guiaRemisionEnModificacion,'')
	SET @containsPersonal = NULLIF(@containsPersonal,'')
	SET @centroCostoId = NULLIF(@centroCostoId,0)
	SET @estadoAprobacionId = NULLIF(@estadoAprobacionId,0)
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @movimientoReclasificacionId = NULLIF(@movimientoReclasificacionId,0)
	SET @estadoMovimientoAlmacenId = NULLIF(@estadoMovimientoAlmacenId,0)
	SET @estadoMovimientoAlmacen = NULLIF(@estadoMovimientoAlmacen,'')
	SET @esEditable = NULLIF(@esEditable,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'ma.mov_almacen_id,'
		+ 'ma.periodo_emp_sede_id,'
		+ 'ma.mov_almacen,'
		+ 'ma.almacen_destino_id,'
		+ 'ma.mov_alma_ref_id,'
		+ 'ma.fecha,'
		+ 'ma.orden_cs_id,'
		+ 'ma.orden_cs,'
		+ 'ma.nro_guia_rem,'
		+ 'ma.comprobante_id,'
		+ 'ma.serie_doc,'
		+ 'ma.numero_doc,'
		+ 'ma.tiene_guia_rem,'
		+ 'ma.g_r_en_modi,'
		+ 'ma.perso_auto_id,'
		+ 'ma.fecha_auto,'
		+ 'ma.afecta_saldo,'
		+ 'ma.es_editable,'
		+ 'ma.estado,'
		+ 'a.almacen_id,'
		+ 'a.nombre,'
		+ 'a.codigo_sunat,'
		+ 'ta.trans_alma_id,'
		+ 'ta.trans_alma,'
		+ 'ta.nombre,'
		+ 'tma.tipo_mov_alma_id,'
		+ 'tma.tipo_mov_alma,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'ad.almacen_id,'
		+ 'ad.nombre,'
		+ 'ad.codigo_sunat,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'tdc.codigo_sunat,'
		+ 'per.personal_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'cc.centro_costo_id,'
		+ 'cc.nombre,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre,'
		+ 'per3.personal_id,'
		+ 'p3.proveedor_id,'
		+ 'p3.razon_social,'
		+ 'ema.estado_mov_alm_id,'
		+ 'ema.nombre,'
		+ 'u.usuario_id,'
		+ 'u.usuario_logon'
		+ CHAR(13) + 'FROM mov_almacen ma'
		+ CHAR(13) + 'INNER JOIN almacen a ON a.almacen_id = ma.almacen_id'
		+ CHAR(13) + 'INNER JOIN trans_alma ta ON ta.trans_alma_id = ma.trans_alma_id'
		+ CHAR(13) + 'INNER JOIN tipo_mov_alma tma ON tma.tipo_mov_alma_id = ma.tipo_mov_alma_id'
		+ CHAR(13) + 'LEFT JOIN proveedor p ON p.proveedor_id = ma.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN almacen ad ON ad.almacen_id = ma.almacen_destino_id'
		+ CHAR(13) + 'LEFT JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = ma.tipo_doc_com_id'
		+ CHAR(13) + 'LEFT JOIN personal per ON per.personal_id = ma.personal_id'
		+ CHAR(13) + 'LEFT JOIN proveedor p2 ON p2.proveedor_id = per.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN centro_costo cc ON cc.centro_costo_id = ma.centro_costo_id'
		+ CHAR(13) + 'LEFT JOIN estado_aproba ea ON ea.estado_aproba_id = ma.estado_aproba_id'
		+ CHAR(13) + 'LEFT JOIN personal per3 ON per3.personal_id = ma.perso_auto_id'
		+ CHAR(13) + 'LEFT JOIN proveedor p3 ON p3.proveedor_id = per3.proveedor_id'
		+ CHAR(13) + 'INNER JOIN estado_mov_alm ema ON ema.estado_mov_alm_id = ma.estado_mov_alm_id'
		+ CHAR(13) + 'INNER JOIN usuario u ON u.usuario_id = ma.usuario_creacion_id'

	SET @whereStat = CHAR(13) + 'WHERE ma.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @almacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.almacen_id = @almacen_id'
   END
	IF @transaccionAlmacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ta.trans_alma_id = @trans_alma_id'
   END
	IF @transaccionAlmacen IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ta.trans_alma = @trans_alma'
   END
	IF EXISTS (SELECT 1 FROM @transaccionAlmacenList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ta.trans_alma IN (SELECT [value] FROM @trans_alma_tvp)'
   END
	IF EXISTS (SELECT 1 FROM @notTransaccionAlmacenList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' NOT ta.trans_alma IN (SELECT [value] FROM @not_trans_alma_tvp)'
   END
	IF @tipoMovimientoAlmacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tma.tipo_mov_alma_id = @tipo_mov_alma_id'
   END
	IF @tipoMovimientoAlmacen IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tma.tipo_mov_alma = @tipo_mov_alma'
   END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroRuc IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.numero_ruc = @numero_ruc'
	END
	IF @containsMovimientoAlmacen IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.mov_almacen LIKE ''%' + @containsMovimientoAlmacen + '%'''
	END
	IF @almacenDestinoId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.almacen_destino_id = @almacen_destino_id'
   END
	IF @movimientoAlmacenReferencialId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.mov_alma_ref_id = @mov_alma_ref_id'
   END
	IF @containsNumeroGuiaRemision IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.nro_guia_rem LIKE ''%' + @containsNumeroGuiaRemision + '%'''
	END
	IF @containsNumeroDocumento IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.numero_doc LIKE ''%' + @containsNumeroDocumento + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(ma.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(ma.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @comprobanteId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.comprobante_id = @comprobante_id'
   END
	IF @tieneGuiaRemision IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.tiene_guia_rem = @tiene_guia_rem'
   END
	IF @guiaRemisionEnModificacion IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.g_r_en_modi = @g_r_en_modi'
   END
	IF @containsPersonal IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsPersonal + '%'''
	END
	IF @centroCostoId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.centro_costo_id = @centro_costo_id'
   END
	IF @movimientoReclasificacionId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.mov_reclasi_id = @mov_reclasi_id'
   END
	IF @estadoAprobacionId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba_id = @estado_aproba_id'
   END
	IF @estadoAprobacion IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
   END
	IF @estadoMovimientoAlmacenId IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ema.estado_mov_alm_id = @estado_mov_alm_id'
   END
	IF @estadoMovimientoAlmacen IS NOT NULL
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ema.estado_mov_alm = @estado_mov_alm'
   END
	IF EXISTS (SELECT 1 FROM @estadoMovimientoAlmacenList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ema.estado_mov_alm IN (SELECT [value] FROM @estado_mov_alm_tvp)'
   END
	 IF @esEditable IS NOT NULL
	 BEGIN 
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.es_editable = @esEditable' 
	 END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@almacen_id INT,@trans_alma_id INT,@trans_alma CHAR(3),@trans_alma_tvp dbo.ListString READONLY,@not_trans_alma_tvp dbo.ListString READONLY,
		@tipo_mov_alma_id INT,
		@tipo_mov_alma CHAR(1),@numero_ruc VARCHAR(35),@almacen_destino_id INT,@mov_alma_ref_id INT,@fecha_desde DATETIME,@fecha_hasta DATETIME,@comprobante_id INT,
		@tiene_guia_rem CHAR(1),@g_r_en_modi CHAR(1),@centro_costo_id INT,@mov_reclasi_id INT,@estado_aproba_id INT,@estado_aproba CHAR(1),
		@estado_mov_alma_id INT,@estado_mov_alma CHAR(1),@estado_mov_alm_tvp dbo.ListString READONLY,@esEditable CHAR(1),@estado CHAR(1)',
		@periodoEmpresaSedeId,@almacenId,@transaccionAlmacenId,@transaccionAlmacen,@transaccionAlmacenList,@notTransaccionAlmacenList,
		@tipoMovimientoAlmacenId,
		@tipoMovimientoAlmacen,@numeroRuc,@almacenDestinoId,@movimientoAlmacenReferencialId,@fechaDesde,@fechaHasta,@comprobanteId,
		@tieneGuiaRemision,@guiaRemisionEnModificacion,@centroCostoId,@movimientoReclasificacionId,@estadoAprobacionId,@estadoAprobacion,
		@estadoMovimientoAlmacenId,@estadoMovimientoAlmacen,@estadoMovimientoAlmacenList,@esEditable,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_mov_almacen_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 6. Procedimiento: sp_guia_remision_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_guia_remision_buscarPor]
(
	@pageSize                          INT,
	@orderBy                           VARCHAR(100) = NULL,
	@periodoEmpresaSedeId              INT,
	@serie                             CHAR(4) = NULL,
	@containsNumero                    VARCHAR(8) = NULL,
	@containsRazonSocial               VARCHAR(150) = NULL,
	@razonSocialGR										 VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad          VARCHAR(35) = NULL,
	@fechaDesde                        DATETIME = NULL,
	@fechaHasta                        DATETIME = NULL,
	@EsInterno                         CHAR(1) = NULL,
	@esVenta                           CHAR(1) = NULL,
	@estadoAprobacion                  CHAR(1) = NULL,
	@estadoGuiaRemisionId              INT = NULL,
  @docRef                            VARCHAR(35) = NULL,
	@estado                            CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @orderBy = NULLIF(@orderBy,'')
	SET @serie = NULLIF(@serie,'')
	SET @containsNumero = NULLIF(@containsNumero,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @esInterno = NULLIF(@esInterno,'')
	SET @esVenta = NULLIF(@esVenta,'')
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @estadoGuiaRemisionId = NULLIF(@estadoGuiaRemisionId,0)
  SET @docRef = NULLIF(@docRef,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'gr.guia_remision_id,'
		+ 'gr.periodo_emp_sede_id,'
		+ 'gr.tipo_doc_com_id,'
		+ 'gr.serie,'
		+ 'gr.numero,'
		+ 'gr.fecha,'
		+ 'gr.fec_ini_tra,'
		+ 'gr.costo_flete,'
		+ 'gr.es_interno,'
		+ 'gr.distrito_id,'
		+ 'gr.punto_partida,'
		+ 'gr.cod_sunat_par,'
		+ 'gr.tipo_d_com_ref_id,'
		+ 'gr.serie_d_ref,'
		+ 'gr.numero_d_ref,'
		+ 'gr.distrito_llegada_id,'
		+ 'gr.punto_llegada,'
		+ 'gr.cod_sunat_lle,'
		+ 'gr.transp_unid_id,'
		+ 'gr.transp_condu_id,'
		+ 'gr.motivo_trasla_id,'
		+ 'gr.es_venta,'
		+ 'gr.impreso,'
		+ 'gr.peso_b_total,'
		+ 'gr.compro_elec_id,'
		+ 'gr.es_modifica,'
		+ 'gr.estado_g_r_ant_id,'
		+ 'gr.observa,'
		+ 'gr.estado,'
		+ 'ma.mov_almacen_id,'
		+ 'ma.mov_almacen,'
		+ 'ma.serie_doc,'
		+ 'ma.numero_doc,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'tdc.codigo_sunat,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'p2.num_doc_iden,'
		+ 'p2.numero_ruc,'
		+ 'u.usuario_id,'
		+ 'u.usuario_logon,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre,'
		+ 'egr.estado_guia_r_id,'
		+ 'egr.estado_guia_r,'
		+ 'egr.nombre,'
		+ 'es.estado_sunat_id,'
		+ 'es.estado_sunat,'
		+ 'es.nombre'
		+ CHAR(13) + 'FROM guia_remision gr'
		+ CHAR(13) + 'LEFT JOIN mov_almacen ma ON ma.mov_almacen_id = gr.mov_almacen_id'
		+ CHAR(13) + 'LEFT JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = ma.tipo_doc_com_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = gr.proveedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = gr.proveedor2_id'
		+ CHAR(13) + 'INNER JOIN usuario u ON u.usuario_id = gr.usuario_creacion_id'
		+ CHAR(13) + 'LEFT JOIN estado_aproba ea ON ea.estado_aproba_id = gr.estado_aproba_id'
		+ CHAR(13) + 'INNER JOIN estado_guia_r egr ON egr.estado_guia_r_id = gr.estado_guia_r_id'
		+ CHAR(13) + 'LEFT JOIN estado_sunat es ON es.estado_sunat_id = gr.estado_sunat_id'

	SET @whereStat = CHAR(13) + 'WHERE gr.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @serie IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' gr.serie = @serie'
	END
	IF @containsNumero IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' gr.numero LIKE ''%' + @containsNumero + '%'''
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @razonSocialGR IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @razonSocialGR + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
  IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(gr.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(gr.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @esInterno IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' gr.es_interno = @es_interno'
	END
	IF @esVenta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' gr.es_venta = @es_venta'
	END
	IF @estadoAprobacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
	END
	IF @estadoGuiaRemisionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' gr.estado_guia_r_id = @estado_guia_r_id'
	END
  IF @docRef IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.numero_doc LIKE ''%' + @docRef + '%'''
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' gr.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@serie CHAR(4),@num_doc_iden VARCHAR(35),
		@fecha_desde DATETIME,@fecha_hasta DATETIME,@es_interno CHAR(1),@es_venta CHAR(1),@estado_aproba CHAR(1),@estado_guia_r_id INT,
    @docRef VARCHAR(35), @estado CHAR(1)',
		@periodoEmpresaSedeId,@serie,@numeroDocumentoIdentidad,
		@fechaDesde,@fechaHasta,@EsInterno,@esVenta,@estadoAprobacion,@estadoGuiaRemisionId,@docRef,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_guia_remision_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 7. Procedimiento: sp_mov_reclasi_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_mov_reclasi_buscarPor]
(
	@pageSize                          INT,
	@orderBy                           VARCHAR(100) = NULL,
	@periodoEmpresaSedeId              INT,
	@containsMovimientoReclasificacion VARCHAR(10) = NULL,
	@almacenId                         INT = NULL,
	@fechaDesde                        DATETIME = NULL,
	@fechaHasta                        DATETIME = NULL,
	@estado                            CHAR(1) = NULL,
	@estadomovRecla										 CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON
DECLARE
    @selectStat NVARCHAR(4000),
    @whereStat NVARCHAR(4000)

SET @whereStat = ''

--// Verificar valores nulos.
SET @orderBy = NULLIF(@orderBy,'')
SET @containsMovimientoReclasificacion = NULLIF(@containsMovimientoReclasificacion,'')
SET @almacenId = NULLIF(@almacenId,0)
SET @estado = NULLIF(@estado,'')
SET @estadomovRecla = NULLIF(@estadomovRecla, '')

--// Construir expression SQL.
SET @selectStat = 'SELECT '
    + (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
    + CHAR(13) +
    + 'mr.mov_reclasi_id,'
    + 'mr.periodo_emp_sede_id,'
    + 'mr.mov_reclasi,'
    + 'mr.fecha,'
    + 'mr.mes_contable_id,'
    + 'mr.observacion,'
    + 'mr.estado,'
    + 'ma.mov_almacen_id,'
    + 'ma.mov_almacen,'
    + 'ma.serie_doc,'
    + 'ma.numero_doc,'
		+ 'u.usuario_id,'
    + 'u.nombre_completo,'
    + 'a.almacen_id,'
    + 'a.nombre,'
    + 'ta.trans_alma_id,'
    + 'ta.trans_alma,'
    + 'ta.nombre,'
    + 'tma.tipo_mov_alma_id,'
    + 'tma.tipo_mov_alma,'
    + 'tdc.tipo_doc_com_id,'
    + 'tdc.tipo_doc_com,'
    + 'tdc.abrev,'
    + 'p.proveedor_id,'
    + 'p.razon_social,'
    + 'emr.estado_mov_rec_id,'
    + 'emr.estado_mov_rec,'
    + 'emr.nombre'
    + CHAR(13) + 'FROM mov_reclasi mr'
    + CHAR(13) + 'INNER JOIN mov_almacen ma ON ma.mov_almacen_id = mr.mov_almacen_id'
    + CHAR(13) + 'INNER JOIN almacen a ON a.almacen_id = ma.almacen_id'
    + CHAR(13) + 'INNER JOIN trans_alma ta ON ta.trans_alma_id = ma.trans_alma_id'
    + CHAR(13) + 'INNER JOIN tipo_mov_alma tma ON tma.tipo_mov_alma_id = ma.tipo_mov_alma_id'
    + CHAR(13) + 'LEFT JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = ma.tipo_doc_com_id'
    + CHAR(13) + 'LEFT JOIN proveedor p ON p.proveedor_id = ma.proveedor_id'
    + CHAR(13) + 'INNER JOIN estado_mov_rec emr ON emr.estado_mov_rec_id = mr.estado_mov_rec_id'
    + CHAR(13) + 'LEFT JOIN usuario u on mr.usuario_autoriza_id = u.usuario_id'

SET @whereStat = CHAR(13) + 'WHERE mr.periodo_emp_sede_id = @periodo_emp_sede_id'

--// Parámetros de filtro.
IF @containsMovimientoReclasificacion IS NOT NULL
BEGIN
    SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' mr.mov_reclasi LIKE ''%' + @containsMovimientoReclasificacion + '%'''
END
IF @almacenId IS NOT NULL
BEGIN
    SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ma.almacen_id = @almacen_id'
END
IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(mr.fecha AS DATE) >= CAST(@fechaDesde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(mr.fecha AS DATE) <= CAST(@fechaHasta AS DATE)'
	END
IF @estado IS NOT NULL
BEGIN
    SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' mr.estado = @estado'
END
IF @estadomovRecla IS NOT NULL
BEGIN 
    SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' emr.estado_mov_rec = @estadomovRecla'
END

SET @selectStat = @selectStat + @whereStat

--// Agregar ORDER BY.
IF @orderBy IS NOT NULL
BEGIN
    SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
END

--// Ejecutar consulta dinámica.
EXEC sp_executesql @selectStat,
    N'@periodo_emp_sede_id INT,@almacen_id INT,@fechaDesde DATETIME,@fechaHasta DATETIME,
    @estado CHAR(1), @estadomovRecla CHAR(1)',
    @periodoEmpresaSedeId,@almacenId,@fechaDesde,@fechaHasta,
    @estado,@estadomovRecla

SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_mov_reclasi_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 8. Procedimiento: sp_cotiza_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_cotiza_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@periodoEmpresaSedeId      INT,
	@cotizacion                CHAR(7) = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@containsVendedor          VARCHAR(150) = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@esPedido                  CHAR(1) = NULL,
	@estadoCotizacionId        INT = NULL,
	@estadoCotizacionList      dbo.ListString READONLY,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @cotizacion = NULLIF(@cotizacion,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @esPedido = NULLIF(@esPedido,'')
	SET @estadoCotizacionId = NULLIF(@estadoCotizacionId,0)
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'c.cotiza_id,'
		+ 'c.periodo_emp_sede_id,'
		+ 'c.cotiza,'
		+ 'c.fecha,'
		+ 'c.monto_tc,'
		+ 'c.lista_precio_id,'
		+ 'c.tipo_c_pago_id,'
		+ 'c.observa,'
		+ 'c.impuesto_tasa_id,'
		+ 'c.monto_bruto,'
		+ 'c.porc_dcto,'
		+ 'c.monto_dcto,'
		+ 'c.monto_dcto_item,'
		+ 'c.monto_neto,'
		+ 'c.monto_igv,'
		+ 'c.monto_isc,'
		+ 'c.monto_anticipo,'
		+ 'c.monto_total,'
		+ 'c.almacen_id,'
		+ 'c.mes_contable_id,'
		+ 'c.es_pedido,'
		+ 'c.envia_prod,'
		+ 'c.estado,'
		+ 'p.proveedor_id,'
		+ 'p.proveedor,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'tnj.tipo_nat_juri_id,'
		+ 'tnj.tipo_nat_juri,'
		+ 'tdi.tipo_doc_iden_id,'
		+ 'tdi.tipo_doc_iden,'
		+ 'tdi.abrev,'
		+ 'v.vendedor_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'ec.estado_cotiza_id,'
		+ 'ec.estado_cotiza,'
		+ 'ec.nombre'
		+ CHAR(13) + 'FROM cotiza c'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN tipo_nat_juri tnj ON tnj.tipo_nat_juri_id = p.tipo_nat_juri_id'
		+ CHAR(13) + 'INNER JOIN tipo_doc_iden tdi ON tdi.tipo_doc_iden_id = p.tipo_doc_iden_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = c.moneda_id'
		+ CHAR(13) + 'INNER JOIN estado_cotiza ec ON ec.estado_cotiza_id = c.estado_cotiza_id'

	SET @whereStat = CHAR(13) + 'WHERE c.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @cotizacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.cotiza = @cotiza'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @esPedido IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.es_pedido = @es_pedido'
	END
	IF EXISTS (SELECT 1 FROM @estadoCotizacionList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_cotiza IN (SELECT [value] FROM @estado_cotiza_tvp) '
   END
	IF @estadoCotizacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado_cotiza_id = @estado_cotiza_id'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@cotiza CHAR(7),@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@es_pedido CHAR(1),@estado_cotiza_tvp dbo.ListString READONLY,@estado_cotiza_id INT,@estado CHAR(1)',
		@periodoEmpresaSedeId,@cotizacion,@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@esPedido,@estadoCotizacionList,@estadoCotizacionId,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_cotiza_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 9. Procedimiento: sp_cotiza_autoriza_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_cotiza_autoriza_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@empresaId                 INT,
	@cotizacionId              INT = NULL,
	@cotizacion 			   VARCHAR(7) = NULL,
	@periodoEmpresaSedeId      INT = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@containsVendedor          VARCHAR(150) = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@tipoAutorizacion          CHAR(2) = NULL,
	@estadoAprobacionId        INT = NULL,
	@estadoAprobacion          CHAR(1) = NULL,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @cotizacionId = NULLIF(@cotizacionId,'')
	SET @cotizacion = NULLIF(@cotizacion, '')
	SET @periodoEmpresaSedeId = NULLIF(@periodoEmpresaSedeId,0)
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @tipoAutorizacion = NULLIF(@tipoAutorizacion,'')
	SET @estadoAprobacionId = NULLIF(@estadoAprobacionId,0)
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'ca.cotiza_autoriza_id,'
		+ 'ca.fecha_auto,'
		+ 'ca.estado,'
		+ 'ta.tipo_autoriza_id,'
		+ 'ta.tipo_autoriza,'
		+ 'ta.nombre,'
		+ 'c.cotiza_id,'
		+ 'c.cotiza,'
		+ 'c.fecha,'
		+ 'c.monto_total,'
		+ 'pes.periodo_emp_sede_id,'
		+ 'es.empresa_sede_id,'
		+ 'es.nombre,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'v.vendedor_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'u.usuario_id,'
		+ 'u.usuario_logon,'
		+ 'u.nombre_completo,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre'
		+ CHAR(13) + 'FROM cotiza_autoriza ca'
		+ CHAR(13) + 'INNER JOIN tipo_autoriza ta ON ta.tipo_autoriza_id = ca.tipo_autoriza_id'
		+ CHAR(13) + 'INNER JOIN cotiza c ON c.cotiza_id = ca.cotiza_id'
		+ CHAR(13) + 'INNER JOIN periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id'
		+ CHAR(13) + 'INNER JOIN empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = c.moneda_id'
		+ CHAR(13) + 'LEFT JOIN usuario u ON u.usuario_id = ca.usuario_id'
		+ CHAR(13) + 'INNER JOIN estado_aproba ea ON ea.estado_aproba_id = ca.estado_aproba_id'

	SET @whereStat = CHAR(13) + 'WHERE es.empresa_id = @empresa_id'

	--// Parámetros de filtro.
	IF @cotizacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.cotiza_id = @cotiza_id'
	END
	IF @cotizacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.cotiza LIKE ''%' + @cotizacion + '%'''
	END
	IF @periodoEmpresaSedeId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' pes.periodo_emp_sede_id = @periodo_emp_sede_id'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @tipoAutorizacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ta.tipo_autoriza = @tipo_autoriza'
	END
	IF @estadoAprobacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba_id = @estado_aproba_id'
	END
	IF @estadoAprobacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ca.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@empresa_id INT, @cotiza_id INT,@periodo_emp_sede_id INT,@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@tipo_autoriza CHAR(2),@estado_aproba_id INT,@estado_aproba CHAR(1),@estado CHAR(1)',
		@empresaId,@cotizacionId,@periodoEmpresaSedeId,@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@tipoAutorizacion,@estadoAprobacionId,@estadoAprobacion,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_cotiza_autoriza_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 10. Procedimiento: sp_comprobante_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_comprobante_buscarPor]
(
	@pageSize                    INT,
	@orderBy                     VARCHAR(100) = NULL,
	@periodoEmpresaSedeId        INT,
	@tipoDocumentoComercial      CHAR(2) = NULL,
	@tipoDocumentoComercialList  dbo.ListString READONLY,
	@containsRazonSocial         VARCHAR(150) = NULL,
	@numero                      CHAR(8) = NULL,
	@cotizacion                  CHAR(7) = NULL,
	@numeroDocumentoIdentidad    VARCHAR(35) = NULL,
	@containsVendedor            VARCHAR(150) = NULL,
	@fechaDesde                  DATETIME = NULL,
	@fechaHasta                  DATETIME = NULL,
	@cotizacionId                INT = NULL,
	@montoTotalMayorIgual        DECIMAL(19,4),
	@tipoComprobanteId           INT = NULL,
	@tipoComprobante             CHAR(1) = NULL,
	@tipoComprobanteList         dbo.ListString READONLY,
	@estadoSunat                 CHAR(1) = NULL,
	@tipoDetraccion              CHAR(3) = NULL,
	@notTipoDetraccion           CHAR(3) = NULL,
	@estadoComprobanteId         INT = NULL,
	@estadoComprobanteList       dbo.ListString READONLY,
	@bancarizado                 CHAR(1) = NULL,
	@estadoDespachoId            INT = NULL,
	@estado                      CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @tipoDocumentoComercial = NULLIF(@tipoDocumentoComercial,'')
	SET @numero = NULLIF(@numero,'')
	SET @cotizacion = NULLIF(@cotizacion,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @estadoComprobanteId = NULLIF(@estadoComprobanteId,0)
	SET @cotizacionId = NULLIF(@cotizacionId,0)
	SET @montoTotalMayorIgual = NULLIF(@montoTotalMayorIgual,0)
	SET @tipoComprobanteId = NULLIF(@tipoComprobanteId,0)
	SET @tipoComprobante = NULLIF(@tipoComprobante,'')
	SET @estadoSunat = NULLIF(@estadoSunat,'')
	SET @tipoDetraccion = NULLIF(@tipoDetraccion,'')
	SET @notTipoDetraccion = NULLIF(@notTipoDetraccion,'')
	SET @bancarizado = NULLIF(@bancarizado,'')
	SET @estadoDespachoId = NULLIF(@estadoDespachoId,0)
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'c.comprobante_id,'
		+ 'c.periodo_emp_sede_id,'
		+ 'c.numero_opera,'
		+ 'c.serie,'
		+ 'c.numero,'
		+ 'c.fecha,'
		+ 'c.nombre_alte,'
		+ 'c.monto_tc,'
		+ 'c.lista_precio_id,'
		+ 'c.almacen_id,'
		+ 'c.observa,'
		+ 'c.porcen_tarj,'
		+ 'c.impuesto_tasa_id,'
		+ 'c.nro_guia_rem,'
		+ 'c.monto_bru_d,'
		+ 'c.monto_net_d,'
		+ 'c.monto_igv_d,'
		+ 'c.monto_tot_d,'
		+ 'c.monto_bruto,'
		+ 'c.monto_neto,'
		+ 'c.porc_dcto,'
		+ 'c.monto_dcto,'
		+ 'c.monto_dcto_item,'
		+ 'c.monto_neto,'
		+ 'c.monto_igv,'
		+ 'c.monto_isc,'
		+ 'c.monto_anticipo,'
		+ 'c.monto_total,'
		+ 'c.monto_ant_dcto,'
		+ 'c.canjeado,'
		+ 'c.tipo_comprob_id,'
		+ 'c.comp_canje_id,'
		+ 'c.estado_sunat_id,'
		+ 'c.porc_detrac,'
		+ 'c.monto_detrac,'
		+ 'c.num_opera_pago,'
		+ 'c.monto_pago,'
		+ 'c.fecha_pago,'
		+ 'c.monto_cargo,'
		+ 'c.es_contingencia,'
		+ 'c.emitido,'
		+ 'c.compro_elec_id,'
		+ 'c.codigo_hash,'
		+ 'c.bancariza,'
		+ 'c.estado_despacho_id,'
		+ 'c.personal_id,'
		+ 'c.fecha_desp,'
		+ 'c.observa_desp,'
		+ 'c.entrega_desp,'
		+ 'c.estado,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'ct.cotiza_id,'
		+ 'ct.cotiza,'
		+ 'ped.pedido_id,'
		+ 'ped.pedido,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'v.vendedor_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'tcp.tipo_c_pago_id,'
		+ 'tcp.tipo_c_pago,'
		+ 'tcp.nombre,'
		+ 'mp.medio_pago_id,'
		+ 'mp.medio_pago,'
		+ 'mp.nombre,'
		+ 'tc.tipo_comprob_id,'
		+ 'tc.tipo_comprob,'
		+ 'tc.nombre,'
		+ 'td.tipo_detrac_id,'
		+ 'td.nombre,'
		+ 'td.tasa,'
		+ 'ec.estado_compro_id,'
		+ 'ec.estado_compro,'
		+ 'ec.nombre,'
		+ 'es.estado_sunat_id,'
		+ 'es.estado_sunat,'
		+ 'es.nombre'
		+ CHAR(13) + 'FROM comprobante c'
		+ CHAR(13) + 'INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id'
		+ CHAR(13) + 'LEFT JOIN cotiza ct ON ct.cotiza_id = c.cotiza_id'
		+ CHAR(13) + 'LEFT JOIN pedido ped ON ped.pedido_id = c.pedido_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = c.moneda_id'
		+ CHAR(13) + 'INNER JOIN tipo_c_pago tcp ON tcp.tipo_c_pago_id = c.tipo_c_pago_id'
		+ CHAR(13) + 'INNER JOIN medio_pago mp ON mp.medio_pago_id = c.medio_pago_id'
		+ CHAR(13) + 'INNER JOIN tipo_comprob tc ON tc.tipo_comprob_id = c.tipo_comprob_id'
		+ CHAR(13) + 'INNER JOIN tipo_detrac td ON td.tipo_detrac_id = c.tipo_detrac_id'
		+ CHAR(13) + 'INNER JOIN estado_compro ec ON ec.estado_compro_id = c.estado_compro_id'
		+ CHAR(13) + 'LEFT JOIN estado_sunat es ON es.estado_sunat_id = c.estado_sunat_id'

	SET @whereStat = CHAR(13) + 'WHERE c.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @tipoDocumentoComercial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com = @tipo_doc_com'
	END
	IF EXISTS (SELECT 1 FROM @tipoDocumentoComercialList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com IN (SELECT [value] FROM @tipo_doc_com_tvp) '
   END
	IF @numero IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.numero = @numero'
	END
	IF @cotizacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ct.cotiza = @cotizacion'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @estadoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro_id = @estado_compro_id'
	END
	IF EXISTS (SELECT 1 FROM @estadoComprobanteList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro IN (SELECT [value] FROM @estado_compro_tvp) '
   END
	IF @cotizacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.cotiza_id = @cotiza_id'
	END
	IF @montoTotalMayorIgual IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ((CASE WHEN m.es_local=''N'' THEN c.monto_tc ELSE 1 END) * c.monto_total) >= @monto_total_mayor_igual'
	END
	IF @estadoSunat IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' es.estado_sunat = @estado_sunat'
	END
	IF @tipoDetraccion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' td.tipo_detrac = @tipo_detrac'
	END
	IF @notTipoDetraccion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' td.tipo_detrac <> @not_tipo_detrac'
	END
	IF @tipoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob_id = @tipo_comprob_id'
	END
	IF @tipoComprobante IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob = @tipo_comprob'
	END
	IF EXISTS (SELECT 1 FROM @tipoComprobanteList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob IN (SELECT [value] FROM @tipo_comprob_tvp) '
   END
	IF @bancarizado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.bancariza = @bancariza'
	END
	IF @estadoDespachoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado_despacho_id = @estado_despacho_id'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@tipo_doc_com CHAR(2),@tipo_doc_com_tvp dbo.ListString READONLY,@numero CHAR(8),@cotizacion CHAR(7),
		@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@cotiza_id INT,@monto_total_mayor_igual DECIMAL(19,4),@estado_sunat CHAR(1),@tipo_detrac CHAR(3),
		@not_tipo_detrac CHAR(3),@tipo_comprob_id INT,@tipo_comprob CHAR(1),@tipo_comprob_tvp dbo.ListString READONLY,@estado_compro_id INT,
		@estado_compro_tvp dbo.ListString READONLY,@bancariza CHAR(1),@estado_despacho_id INT,@estado CHAR(1)',
		@periodoEmpresaSedeId,@tipoDocumentoComercial,@tipoDocumentoComercialList,@numero,@cotizacion,
		@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@cotizacionId,@montoTotalMayorIgual,@estadoSunat,@tipoDetraccion,
		@notTipoDetraccion,@tipoComprobanteId,@tipoComprobante,@tipoComprobanteList,@estadoComprobanteId,
		@estadoComprobanteList,@bancarizado,@estadoDespachoId,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_comprobante_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 11. Procedimiento: sp_comprobante_buscarPorEmpresaSede
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_comprobante_buscarPorEmpresaSede]
(
	@pageSize                    INT,
	@orderBy                     VARCHAR(100) = NULL,
	@empresaSedeId               INT,
	@tipoDocumentoComercial      CHAR(2) = NULL,
	@tipoDocumentoComercialList  dbo.ListString READONLY,
	@containsRazonSocial         VARCHAR(150) = NULL,
	@numero                      CHAR(8) = NULL,
	@cotizacion                  CHAR(7) = NULL,
	@numeroDocumentoIdentidad    VARCHAR(35) = NULL,
	@containsVendedor            VARCHAR(150) = NULL,
	@fechaDesde                  DATETIME = NULL,
	@fechaHasta                  DATETIME = NULL,
	@cotizacionId                INT = NULL,
	@montoTotalMayorIgual        DECIMAL(19,4),
	@tipoComprobanteId           INT = NULL,
	@tipoComprobante             CHAR(1) = NULL,
	@tipoComprobanteList         dbo.ListString READONLY,
	@estadoSunat                 CHAR(1) = NULL,
	@tipoDetraccion              CHAR(3) = NULL,
	@notTipoDetraccion           CHAR(3) = NULL,
	@estadoComprobanteId         INT = NULL,
	@estadoComprobanteList       dbo.ListString READONLY,
	@bancarizado                 CHAR(1) = NULL,
	@estado                      CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @tipoDocumentoComercial = NULLIF(@tipoDocumentoComercial,'')
	SET @numero = NULLIF(@numero,'')
	SET @cotizacion = NULLIF(@cotizacion,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @estadoComprobanteId = NULLIF(@estadoComprobanteId,0)
	SET @cotizacionId = NULLIF(@cotizacionId,0)
	SET @montoTotalMayorIgual = NULLIF(@montoTotalMayorIgual,0)
	SET @tipoComprobanteId = NULLIF(@tipoComprobanteId,0)
	SET @tipoComprobante = NULLIF(@tipoComprobante,'')
	SET @estadoSunat = NULLIF(@estadoSunat,'')
	SET @tipoDetraccion = NULLIF(@tipoDetraccion,'')
	SET @notTipoDetraccion = NULLIF(@notTipoDetraccion,'')
	SET @bancarizado = NULLIF(@bancarizado,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'c.comprobante_id,'
		+ 'c.periodo_emp_sede_id,'
		+ 'c.numero_opera,'
		+ 'c.serie,'
		+ 'c.numero,'
		+ 'c.fecha,'
		+ 'c.nombre_alte,'
		+ 'c.monto_tc,'
		+ 'c.lista_precio_id,'
		+ 'c.almacen_id,'
		+ 'c.observa,'
		+ 'c.porcen_tarj,'
		+ 'c.impuesto_tasa_id,'
		+ 'c.nro_guia_rem,'
		+ 'c.monto_bru_d,'
		+ 'c.monto_net_d,'
		+ 'c.monto_igv_d,'
		+ 'c.monto_tot_d,'
		+ 'c.monto_bruto,'
		+ 'c.porc_dcto,'
		+ 'c.monto_dcto,'
		+ 'c.monto_dcto_item,'
		+ 'c.monto_neto,'
		+ 'c.monto_igv,'
		+ 'c.monto_isc,'
		+ 'c.monto_anticipo,'
		+ 'c.monto_total,'
		+ 'c.monto_ant_dcto,'
		+ 'c.canjeado,'
		+ 'c.tipo_comprob_id,'
		+ 'c.comp_canje_id,'
		+ 'c.estado_sunat_id,'
		+ 'c.porc_detrac,'
		+ 'c.monto_detrac,'
		+ 'c.num_opera_pago,'
		+ 'c.monto_pago,'
		+ 'c.fecha_pago,'
		+ 'c.monto_cargo,'
		+ 'c.es_contingencia,'
		+ 'c.emitido,'
		+ 'c.compro_elec_id,'
		+ 'c.codigo_hash,'
		+ 'c.bancariza,'
		+ 'c.estado_despacho_id,'
		+ 'c.personal_id,'
		+ 'c.fecha_desp,'
		+ 'c.observa_desp,'
		+ 'c.entrega_desp,'
		+ 'c.estado,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.abrev,'
		+ 'ct.cotiza_id,'
		+ 'ct.cotiza,'
		+ 'ped.pedido_id,'
		+ 'ped.pedido,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'v.vendedor_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'tcp.tipo_c_pago_id,'
		+ 'tcp.tipo_c_pago,'
		+ 'tcp.nombre,'
		+ 'mp.medio_pago_id,'
		+ 'mp.medio_pago,'
		+ 'mp.nombre,'
		+ 'tc.tipo_comprob_id,'
		+ 'tc.tipo_comprob,'
		+ 'tc.nombre,'
		+ 'td.tipo_detrac_id,'
		+ 'td.nombre,'
		+ 'td.tasa,'
		+ 'ec.estado_compro_id,'
		+ 'ec.estado_compro,'
		+ 'ec.nombre,'
		+ 'es.estado_sunat_id,'
		+ 'es.estado_sunat,'
		+ 'es.nombre'
		+ CHAR(13) + 'FROM comprobante c'
		+ CHAR(13) + 'INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id'
		+ CHAR(13) + 'LEFT JOIN cotiza ct ON ct.cotiza_id = c.cotiza_id'
		+ CHAR(13) + 'LEFT JOIN pedido ped ON ped.pedido_id = c.pedido_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = c.moneda_id'
		+ CHAR(13) + 'INNER JOIN tipo_c_pago tcp ON tcp.tipo_c_pago_id = c.tipo_c_pago_id'
		+ CHAR(13) + 'INNER JOIN medio_pago mp ON mp.medio_pago_id = c.medio_pago_id'
		+ CHAR(13) + 'INNER JOIN tipo_comprob tc ON tc.tipo_comprob_id = c.tipo_comprob_id'
		+ CHAR(13) + 'INNER JOIN tipo_detrac td ON td.tipo_detrac_id = c.tipo_detrac_id'
		+ CHAR(13) + 'INNER JOIN estado_compro ec ON ec.estado_compro_id = c.estado_compro_id'
		+ CHAR(13) + 'LEFT JOIN estado_sunat es ON es.estado_sunat_id = c.estado_sunat_id'
		+ CHAR(13) + 'INNER JOIN periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id'

	SET @whereStat = CHAR(13) + 'WHERE pes.empresa_sede_id = @empresa_sede_id'

	--// Parámetros de filtro.
	IF @tipoDocumentoComercial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com = @tipo_doc_com'
	END
	IF EXISTS (SELECT 1 FROM @tipoDocumentoComercialList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com IN (SELECT [value] FROM @tipo_doc_com_tvp) '
   END
	IF @numero IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.numero = @numero'
	END
	IF @cotizacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ct.cotiza = @cotizacion'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @estadoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro_id = @estado_compro_id'
	END
	IF EXISTS (SELECT 1 FROM @estadoComprobanteList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro IN (SELECT [value] FROM @estado_compro_tvp) '
   END
	IF @cotizacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.cotiza_id = @cotiza_id'
	END
	IF @montoTotalMayorIgual IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ((CASE WHEN m.es_local=''N'' THEN c.monto_tc ELSE 1 END) * c.monto_total) >= @monto_total_mayor_igual'
	END
	IF @estadoSunat IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' es.estado_sunat = @estado_sunat'
	END
	IF @tipoDetraccion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' td.tipo_detrac = @tipo_detrac'
	END
	IF @notTipoDetraccion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' td.tipo_detrac <> @not_tipo_detrac'
	END
	IF @tipoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob_id = @tipo_comprob_id'
	END
	IF @tipoComprobante IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob = @tipo_comprob'
	END
	IF EXISTS (SELECT 1 FROM @tipoComprobanteList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob IN (SELECT [value] FROM @tipo_comprob_tvp) '
   END
	IF @bancarizado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.bancariza = @bancariza'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@empresa_sede_id INT,@tipo_doc_com CHAR(2),@tipo_doc_com_tvp dbo.ListString READONLY,@numero CHAR(8),@cotizacion CHAR(7),
		@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@cotiza_id INT,@monto_total_mayor_igual DECIMAL(19,4),@estado_sunat CHAR(1),@tipo_detrac CHAR(3),
		@not_tipo_detrac CHAR(3),@tipo_comprob_id INT,@tipo_comprob CHAR(1),@tipo_comprob_tvp dbo.ListString READONLY,@estado_compro_id INT,
		@estado_compro_tvp dbo.ListString READONLY,@bancariza CHAR(1),@estado CHAR(1)',
		@empresaSedeId,@tipoDocumentoComercial,@tipoDocumentoComercialList,@numero,@cotizacion,
		@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@cotizacionId,@montoTotalMayorIgual,@estadoSunat,@tipoDetraccion,
		@notTipoDetraccion,@tipoComprobanteId,@tipoComprobante,@tipoComprobanteList,@estadoComprobanteId,
		@estadoComprobanteList,@bancarizado,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_comprobante_buscarPorEmpresaSede actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 12. Procedimiento: sp_comprob_autoriza_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_comprob_autoriza_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@empresaId                 INT,
	@comprobanteId             INT = NULL,
	@periodoEmpresaSedeId      INT = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@containsVendedor          VARCHAR(150) = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@estadoAprobacionId        INT = NULL,
	@estadoAprobacion          CHAR(1) = NULL,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @comprobanteId = NULLIF(@comprobanteId,'')
	SET @periodoEmpresaSedeId = NULLIF(@periodoEmpresaSedeId,0)
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @estadoAprobacionId = NULLIF(@estadoAprobacionId,0)
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'ca.comprob_autoriza_id,'
		+ 'ca.fecha_auto,'
		+ 'ca.estado,'
		+ 'ta.tipo_autoriza_id,'
		+ 'ta.tipo_autoriza,'
		+ 'ta.nombre,'
		+ 'c.comprobante_id,'
		+ 'c.serie,'
		+ 'c.fecha,'
		+ 'c.monto_total,'
		+ 'pes.periodo_emp_sede_id,'
		+ 'es.empresa_sede_id,'
		+ 'es.nombre,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'v.vendedor_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'u.usuario_id,'
		+ 'u.usuario_logon,'
		+ 'u.nombre_completo,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre'
		+ CHAR(13) + 'FROM comprob_autoriza ca'
		+ CHAR(13) + 'INNER JOIN tipo_autoriza ta ON ta.tipo_autoriza_id = ca.tipo_autoriza_id'
		+ CHAR(13) + 'INNER JOIN comprobante c ON c.comprobante_id = ca.comprobante_id'
		+ CHAR(13) + 'INNER JOIN periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id'
		+ CHAR(13) + 'INNER JOIN empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id'
		+ CHAR(13) + 'INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = c.moneda_id'
		+ CHAR(13) + 'LEFT JOIN usuario u ON u.usuario_id = ca.usuario_id'
		+ CHAR(13) + 'INNER JOIN estado_aproba ea ON ea.estado_aproba_id = ca.estado_aproba_id'

	SET @whereStat = CHAR(13) + 'WHERE es.empresa_id = @empresa_id'

	--// Parámetros de filtro.
	IF @comprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.comprobante_id = @comprobante_id'
	END
	IF @periodoEmpresaSedeId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' pes.periodo_emp_sede_id = @periodo_emp_sede_id'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @estadoAprobacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba_id = @estado_aproba_id'
	END
	IF @estadoAprobacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ca.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@empresa_id INT, @comprobante_id INT,@periodo_emp_sede_id INT,@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@estado_aproba_id INT,@estado_aproba CHAR(1),@estado CHAR(1)',
		@empresaId,@comprobanteId,@periodoEmpresaSedeId,@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@estadoAprobacionId,@estadoAprobacion,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_comprob_autoriza_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 13. Procedimiento: sp_comprobante_buscarDespacho
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_comprobante_buscarDespacho]
(
	@pageSize                    INT,
	@orderBy                     VARCHAR(100) = NULL,
	@periodoEmpresaSedeId        INT,
	@tipoDocumentoComercial      CHAR(2) = NULL,
	@tipoDocumentoComercialList  dbo.ListString READONLY,
	@containsRazonSocial         VARCHAR(150) = NULL,
	@numero                      CHAR(8) = NULL,
	@cotizacion                  CHAR(7) = NULL,
	@numeroDocumentoIdentidad    VARCHAR(35) = NULL,
	@containsVendedor            VARCHAR(150) = NULL,
	@fechaDesde                  DATETIME = NULL,
	@fechaHasta                  DATETIME = NULL,
	@tipoComprobanteId           INT = NULL,
	@tipoComprobante             CHAR(1) = NULL,
	@tipoComprobanteList         dbo.ListString READONLY,
	@estadoComprobanteId         INT = NULL,
	@estadoComprobanteList       dbo.ListString READONLY,
	@estadoDespachoId            INT = NULL,
	@estado                      CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

   CREATE TABLE #result_tmp(
      id         INT,
		rowNumber  INT
   )

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @tipoDocumentoComercial = NULLIF(@tipoDocumentoComercial,'')
	SET @numero = NULLIF(@numero,'')
	SET @cotizacion = NULLIF(@cotizacion,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @estadoComprobanteId = NULLIF(@estadoComprobanteId,0)
	SET @tipoComprobanteId = NULLIF(@tipoComprobanteId,0)
	SET @tipoComprobante = NULLIF(@tipoComprobante,'')
	SET @estadoDespachoId = NULLIF(@estadoDespachoId,0)
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'INSERT INTO #result_tmp(id,rowNumber)' 
		+ CHAR(13) +
		+ 'SELECT ' + (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) + 'c.comprobante_id,'
		+ CHAR(13) + 'ROW_NUMBER() OVER (ORDER BY ' + @orderBy + ')' +
		+ CHAR(13) + 'FROM comprobante c'
		+ CHAR(13) + 'INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id'
		+ CHAR(13) + 'LEFT JOIN cotiza ct ON ct.cotiza_id = c.cotiza_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN tipo_comprob tc ON tc.tipo_comprob_id = c.tipo_comprob_id'
		+ CHAR(13) + 'INNER JOIN estado_compro ec ON ec.estado_compro_id = c.estado_compro_id'

	SET @whereStat = CHAR(13) + 'WHERE c.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @tipoDocumentoComercial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com = @tipo_doc_com'
	END
	IF EXISTS (SELECT 1 FROM @tipoDocumentoComercialList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tdc.tipo_doc_com IN (SELECT [value] FROM @tipo_doc_com_tvp) '
   END
	IF @numero IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.numero = @numero'
	END
	IF @cotizacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ct.cotiza = @cotizacion'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
   IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(c.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @estadoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro_id = @estado_compro_id'
	END
	IF EXISTS (SELECT 1 FROM @estadoComprobanteList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro IN (SELECT [value] FROM @estado_compro_tvp) '
   END
	IF @tipoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob_id = @tipo_comprob_id'
	END
	IF @tipoComprobante IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob = @tipo_comprob'
	END
	IF EXISTS (SELECT 1 FROM @tipoComprobanteList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tc.tipo_comprob IN (SELECT [value] FROM @tipo_comprob_tvp) '
   END
	IF @estadoDespachoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado_despacho_id = @estado_despacho_id'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@tipo_doc_com CHAR(2),@tipo_doc_com_tvp dbo.ListString READONLY,@numero CHAR(8),@cotizacion CHAR(7),
		@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@tipo_comprob_id INT,@tipo_comprob CHAR(1),@tipo_comprob_tvp dbo.ListString READONLY,@estado_compro_id INT,
		@estado_compro_tvp dbo.ListString READONLY,@estado_despacho_id INT,@estado CHAR(1)',
		@periodoEmpresaSedeId,@tipoDocumentoComercial,@tipoDocumentoComercialList,@numero,@cotizacion,
		@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@tipoComprobanteId,@tipoComprobante,@tipoComprobanteList,@estadoComprobanteId,
		@estadoComprobanteList,@estadoDespachoId,@estado

	SELECT
		c.comprobante_id,
		c.periodo_emp_sede_id,
		c.numero_opera,
		c.serie,
		c.numero,
		c.fecha,
		c.nombre_alte,
		c.monto_tc,
		c.lista_precio_id,
		c.almacen_id,
		c.observa,
		c.porcen_tarj,
		c.impuesto_tasa_id,
		c.nro_guia_rem,
		c.monto_bru_d,
		c.monto_net_d,
		c.monto_igv_d,
		c.monto_tot_d,
		c.monto_bruto,
		c.monto_neto,
		c.monto_igv,
		c.monto_isc,
		c.monto_anticipo,
		c.monto_total,
		c.monto_ant_dcto,
		c.canjeado,
		c.tipo_comprob_id,
		c.comp_canje_id,
		c.estado_sunat_id,
		c.porc_detrac,
		c.monto_detrac,
		c.num_opera_pago,
		c.monto_pago,
		c.fecha_pago,
		c.monto_cargo,
		c.es_contingencia,
		c.emitido,
		c.compro_elec_id,
		c.codigo_hash,
		c.bancariza,
		c.fecha_desp,
		c.observa_desp,
		c.entrega_desp,
		c.estado,
		cp.color_lista,
		tdc.tipo_doc_com_id,
		tdc.abrev,
		ct.cotiza_id,
		ct.cotiza,
		p.proveedor_id,
		p.razon_social,
		p.num_doc_iden,
		p.numero_ruc,
		v.vendedor_id,
		p2.proveedor_id,
		p2.razon_social,
		tc.tipo_comprob_id,
		tc.tipo_comprob,
		tc.nombre,
		ec.estado_compro_id,
		ec.estado_compro,
		ec.nombre,
		ed.estado_despacho_id,
		ed.estado_despacho,
		ed.nombre,
		per.personal_id,
		p3.proveedor_id,
		p3.razon_social
	FROM comprobante c
	INNER JOIN #result_tmp tmp ON c.comprobante_id = tmp.id
	INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
	LEFT JOIN cotiza ct ON ct.cotiza_id = c.cotiza_id
	INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id
	INNER JOIN vendedor v ON v.vendedor_id = c.vendedor_id
	INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id
	INNER JOIN tipo_comprob tc ON tc.tipo_comprob_id = c.tipo_comprob_id
	INNER JOIN estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
	LEFT JOIN estado_despacho ed ON ed.estado_despacho_id = c.estado_despacho_id
	LEFT JOIN personal per ON per.personal_id = c.personal_id
	LEFT JOIN proveedor p3 ON p3.proveedor_id = per.proveedor_id
	LEFT JOIN 
	(
		SELECT 
			comprobante_id,
			STRING_AGG(nombre,',') WITHIN GROUP(ORDER BY comprobante_id ASC) AS color_lista
		FROM
		(
			SELECT
				cp.comprobante_id,
				c.nombre
			FROM comprob_prod cp
			INNER JOIN #result_tmp tmp ON cp.comprobante_id = tmp.id
			INNER JOIN producto p ON p.producto_id = cp.producto_id
			INNER JOIN color c ON c.color_id = p.color_id
			WHERE cp.estado = @estado 
			GROUP BY cp.comprobante_id,c.nombre
		) cp
		GROUP BY cp.comprobante_id
	) cp ON cp.comprobante_id = c.comprobante_id
	ORDER BY tmp.rowNumber

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_comprobante_buscarDespacho actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 14. Procedimiento: sp_orden_pro_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_orden_pro_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@periodoEmpresaSedeId      INT = NULL,
	@ordenProduccion           VARCHAR(7) = NULL,
	@cotizacionId              INT = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@estadoOrdenProduccionList dbo.ListString READONLY,
	@incluyeInsumo             CHAR(1) = NULL,
	@estadoDespachoId          INT = NULL,
	@cotiza										 VARCHAR(8) = NULL,
	@containsVendedor					 VARCHAR(150) = NULL,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @periodoEmpresaSedeId = NULLIF(@periodoEmpresaSedeId,0)
	SET @ordenProduccion = NULLIF(@ordenProduccion,'')
	SET @cotizacionId = NULLIF(@cotizacionId,0)
	SET @cotiza = NULLIF(@cotiza, '')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @incluyeInsumo = NULLIF(@incluyeInsumo,'')
	SET @estadoDespachoId = NULLIF(@estadoDespachoId,0)
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'op.orden_pro_id,'
		+ 'op.periodo_emp_sede_id,'
		+ 'op.orden_pro,'
		+ 'op.almacen_id,'
		+ 'op.fecha,'
		+ 'op.observa,'
		+ 'op.ruta_prod_id,'
		+ 'op.fecha_ent,'
		+ 'op.incluye_insu,'
		+ 'op.fecha_desp,'
		+ 'op.modificaciones,'
		+ 'op.observa_desp,'
		+ 'op.estado_plano_mel_id,'
		+ 'op.estado_plano_mdf_id,'
		+ 'op.comentarios,'
		+ 'op.estado,'
		+ 'd.colores,'
		+ 'c.cotiza_id,'
		+ 'c.cotiza,'
		+ 'c.vendedor_id,'
		+ 'p.proveedor_id,'
		+ 'p.proveedor,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'eop.estado_orden_p_id,'
		+ 'eop.estado_orden_p,'
		+ 'eop.nombre,'
		+ 'ed.estado_despacho_id,'
		+ 'ed.estado_despacho,'
		+ 'ed.nombre,'
		+ 'per.personal_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'v.vendedor_id,'
		+ 'v.proveedor_id,'
		+ 'v.abrev,'
		+ 'pvd.proveedor_id,'
		+ 'pvd.razon_social,'
		+ 'mel.estado_orden_p_id,'
		+ 'mel.estado_orden_p,'
		+ 'mel.nombre,'
		+ 'mdf.estado_orden_p_id,'
		+ 'mdf.estado_orden_p,'
		+ 'mdf.nombre'
		+ CHAR(13) + 'FROM orden_pro op'
		+ CHAR(13) + 'LEFT JOIN cotiza c ON c.cotiza_id = op.cotiza_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = op.proveedor_id'
		+ CHAR(13) + 'INNER JOIN estado_orden_p eop ON eop.estado_orden_p_id = op.estado_orden_p_id'
		+ CHAR(13) + 'LEFT JOIN estado_despacho ed ON ed.estado_despacho_id = op.estado_despacho_id'
		+ CHAR(13) + 'LEFT JOIN personal per ON per.personal_id = op.personal_id'
		+ CHAR(13) + 'LEFT JOIN proveedor p2 ON p2.proveedor_id = per.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN vendedor v ON v.vendedor_id = c.vendedor_id'
		+ CHAR(13) + 'LEFT JOIN proveedor pvd ON pvd.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN estado_orden_p mel ON mel.estado_orden_p_id = op.estado_plano_mel_id'
		+ CHAR(13) + 'LEFT JOIN estado_orden_p mdf ON mdf.estado_orden_p_id = op.estado_plano_mdf_id'
		+ CHAR(13) + 'LEFT JOIN (SELECT orden_pro_id, colores FROM'
		+ CHAR(13) + '(SELECT a.orden_pro_id, STRING_AGG(a.colores, '' - '') as colores FROM'
		+ CHAR(13) + '(SELECT c.orden_pro_id, CONCAT(c.colores, '', '', FORMAT(c.cantidad, ''N2'')) as colores FROM'
		+ CHAR(13) + '(SELECT opp.orden_pro_id, fp.nombre AS colores, SUM(opp.cantidad) AS cantidad FROM orden_p_prod opp'
		+ CHAR(13) + 'INNER JOIN producto p on p.producto_id = opp.producto_id'
		+ CHAR(13) + 'INNER JOIN familia_producto fp ON fp.familia_producto_id = p.familia_producto_id'
		+ CHAR(13) + 'INNER JOIN clase_producto cp ON cp.clase_producto_id = fp.clase_producto_id' 
		+ CHAR(13) + 'WHERE cp.grupo_producto_id IN (5, 6) GROUP BY opp.orden_pro_id, fp.nombre) c) a GROUP BY a.orden_pro_id)'
		+ CHAR(13) + 'c) d ON d.orden_pro_id = op.orden_pro_id'
		
		
	--// Parámetros de filtro.
	IF @periodoEmpresaSedeId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' op.periodo_emp_sede_id = @periodo_emp_sede_id'
	END
	IF @ordenProduccion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' op.orden_pro LIKE ''%' + @ordenProduccion + '%'''
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' pvd.razon_social LIKE ''%' +@containsVendedor + '%'''
	END
	IF @cotizacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' op.cotiza_id = @cotiza_id'
	END
	IF @cotiza IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.cotiza LIKE ''%' + @cotiza + '%'''
	END
  IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(op.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(op.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF EXISTS (SELECT 1 FROM @estadoOrdenProduccionList)
   BEGIN
      SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' eop.estado_orden_p IN (SELECT [value] FROM @estado_orden_p_tvp)'
   END
	IF @incluyeInsumo IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' op.incluye_insu = @incluye_insu'
	END
	IF @estadoDespachoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ed.estado_despacho_id = @estado_despacho_id'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' op.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@orden_po CHAR(7),@cotiza_id INT,@fecha_desde DATETIME,@fecha_hasta DATETIME,@num_doc_iden VARCHAR(35),
		@estado_orden_p_tvp dbo.ListString READONLY,@incluye_insu CHAR(1),@estado_despacho_id INT,@cotiza CHAR(8),@estado CHAR(1)',
		@periodoEmpresaSedeId,@ordenProduccion,@cotizacionId,@fechaDesde,@fechaHasta,@numeroDocumentoIdentidad,
		@estadoOrdenProduccionList,@incluyeInsumo,@estadoDespachoId,@cotiza,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_orden_pro_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 15. Procedimiento: sp_nota_credito_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_nota_credito_buscarPor]
(
	@pageSize                  INT,
	@orderBy                   VARCHAR(100) = NULL,
	@periodoEmpresaSedeId      INT,
	@numero                    CHAR(8) = NULL,
	@containsRazonSocial       VARCHAR(150) = NULL,
	@numeroDocumentoIdentidad  VARCHAR(35) = NULL,
	@comprobanteId             INT = NULL,
	@containsVendedor          VARCHAR(150) = NULL,
	@fechaDesde                DATETIME = NULL,
	@fechaHasta                DATETIME = NULL,
	@tipoNotaCreditoId         INT = NULL,
	@tipoNotaCreditoList       dbo.ListString READONLY,
	@estadoComprobanteId       INT = NULL,
	@tipoDocComprobanteId			 INT = NULL,
	@comprobante							 VARCHAR(8) = NULL,
	@estado                    CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @numero = NULLIF(@numero,'')
	SET @containsRazonSocial = NULLIF(@containsRazonSocial,'')
	SET @numeroDocumentoIdentidad = NULLIF(@numeroDocumentoIdentidad,'')
	SET @comprobanteId = NULLIF(@comprobanteId,0)
	SET @containsVendedor = NULLIF(@containsVendedor,'')
	SET @tipoNotaCreditoId = NULLIF(@tipoNotaCreditoId,0)
	SET @estadoComprobanteId = NULLIF(@estadoComprobanteId,0)
	SET @tipoDocComprobanteId = NULLIF(@tipoDocComprobanteId, 0)
	SET @comprobante = NULLIF(@comprobante,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'nc.nota_credito_id,'
		+ 'nc.periodo_emp_sede_id,'
		+ 'nc.numero_opera,'
		+ 'nc.serie,'
		+ 'nc.numero,'
		+ 'nc.fecha,'
		+ 'nc.observa,'
		+ 'nc.impuesto_tasa_id,'
		+ 'nc.monto_bruto,'
		+ 'nc.monto_neto,'
		+ 'nc.monto_igv,'
		+ 'nc.monto_isc,'
		+ 'nc.monto_total,'
		+ 'nc.es_contingencia,'
		+ 'nc.emitido,'
		+ 'nc.compro_elec_id,'
		+ 'nc.codigo_hash,'
		+ 'nc.estado_compro_id,'
		+ 'nc.estado_sunat_id,'
		+ 'nc.caja_id,'
		+ 'nc.estado,'
		+ 'tnc.tipo_nota_c_id,'
		+ 'tnc.tipo_nota_c,'
		+ 'tnc.nombre,'
		+ 'tnc.permite_edit_item,'
		+ 'tnc.permite_edit_cant,'
		+ 'c.comprobante_id,'
		+ 'c.serie,'
		+ 'c.numero,'
		+ 'c.fecha,'
		+ 'c.tipo_doc_com_id,'
		+ 'c.lista_precio_id,'
		+ 'tdc.tipo_doc_com_id,'
		+ 'tdc.tipo_doc_com,'
		+ 'tdc.abrev,'
		+ 'p.proveedor_id,'
		+ 'p.razon_social,'
		+ 'p.num_doc_iden,'
		+ 'p.numero_ruc,'
		+ 'm.moneda_id,'
		+ 'm.moneda,'
		+ 'm.simbolo,'
		+ 'v.vendedor_id,'
		+ 'p2.proveedor_id,'
		+ 'p2.razon_social,'
		+ 'ec.estado_compro_id,'
		+ 'ec.estado_compro,'
		+ 'ec.nombre,'
		+ 'es.estado_sunat_id,'
		+ 'es.estado_sunat,'
		+ 'es.nombre'
		+ CHAR(13) + 'FROM nota_credito nc'
		+ CHAR(13) + 'INNER JOIN tipo_nota_c tnc ON tnc.tipo_nota_c_id = nc.tipo_nota_c_id'
		+ CHAR(13) + 'INNER JOIN comprobante c ON c.comprobante_id = nc.comprobante_id'
		+ CHAR(13) + 'INNER JOIN tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id'
		+ CHAR(13) + 'INNER JOIN proveedor p ON p.proveedor_id = c.proveedor_id'
		+ CHAR(13) + 'INNER JOIN moneda m ON m.moneda_id = c.moneda_id'
		+ CHAR(13) + 'INNER JOIN vendedor v ON v.vendedor_id = nc.vendedor_id'
		+ CHAR(13) + 'INNER JOIN proveedor p2 ON p2.proveedor_id = v.proveedor_id'
		+ CHAR(13) + 'INNER JOIN estado_compro ec ON ec.estado_compro_id = nc.estado_compro_id'
		+ CHAR(13) + 'LEFT JOIN estado_sunat es ON es.estado_sunat_id = nc.estado_sunat_id'

	SET @whereStat = CHAR(13) + 'WHERE nc.periodo_emp_sede_id = @periodo_emp_sede_id'

	--// Parámetros de filtro.
	IF @numero IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' nc.numero = @numero'
	END
	IF @containsRazonSocial IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.razon_social LIKE ''%' + @containsRazonSocial + '%'''
	END
	IF @numeroDocumentoIdentidad IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p.num_doc_iden = @num_doc_iden'
	END
	IF @comprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' nc.comprobante_id = @comprobante_id'
	END
	IF @containsVendedor IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' p2.razon_social LIKE ''%' + @containsVendedor + '%'''
	END
	IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(nc.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(nc.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @tipoNotaCreditoId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' nc.tipo_nota_c_id = @tipo_nota_c_id'
	END
	IF EXISTS (SELECT 1 FROM @tipoNotaCreditoList)
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' tnc.tipo_nota_c IN (SELECT [value] FROM @tipo_nota_c_tvp) '
	END
	IF @estadoComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ec.estado_compro_id = @estado_compro_id'
	END
	IF @tipoDocComprobanteId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.tipo_doc_com_id = @tipoDocComprobanteId' 
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' nc.estado = @estado'
	END
	IF @comprobante IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' c.numero = @comprobante'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@periodo_emp_sede_id INT,@numero CHAR(8),@num_doc_iden VARCHAR(35),@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@comprobante_id INT,@tipo_nota_c_id INT,@tipo_nota_c_tvp dbo.ListString READONLY,@estado_compro_id INT,@tipoDocComprobanteId INT,@comprobante CHAR(8),@estado CHAR(1)',
		@periodoEmpresaSedeId,@numero,@numeroDocumentoIdentidad,@fechaDesde,@fechaHasta,
		@comprobanteId,@tipoNotaCreditoId,@tipoNotaCreditoList,@estadoComprobanteId,@tipoDocComprobanteId,@comprobante,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_nota_credito_buscarPor actualizado correctamente.';
GO
-- -----------------------------------------------------------------------------------------
-- 16. Procedimiento: sp_perso_sol_acc_buscarPor
-- -----------------------------------------------------------------------------------------
ALTER PROCEDURE [dbo].[sp_perso_sol_acc_buscarPor]
(
	@pageSize              INT,
	@orderBy               VARCHAR(100) = NULL,
	@fechaDesde            DATETIME = NULL,
	@fechaHasta            DATETIME = NULL,
	@usuarioId             INT = NULL,
	@estadoAprobacionId    INT = NULL,
	@estadoAprobacion      CHAR(1) = NULL,
	@estado                CHAR(1) = NULL
)
AS
BEGIN
	SET NOCOUNT ON

	DECLARE
		@selectStat NVARCHAR(4000),
		@whereStat NVARCHAR(4000)

	SET @whereStat = ''

	--// Verificar valores nulos.
	SET @orderBy = NULLIF(@orderBy,'')
	SET @usuarioId = NULLIF(@usuarioId,0)
	SET @estadoAprobacionId = NULLIF(@estadoAprobacionId,0)
	SET @estadoAprobacion = NULLIF(@estadoAprobacion,'')
	SET @estado = NULLIF(@estado,'')

	--// Construir expression SQL.
	SET @selectStat = 'SELECT '
		+ (CASE WHEN @pageSize > 0 THEN CONCAT('TOP(',CONVERT(NVARCHAR(10),@pageSize),') ') ELSE '' END)
		+ CHAR(13) +
		+ 'psa.perso_sol_acc_id,'
		+ 'psa.fecha,'
		+ 'psa.fecha_registro,'
		+ 'psa.hora_sol,'
		+ 'psa.hora_auto,'
		+ 'psa.fecha_auto,'
		+ 'psa.estado,'
		+ 'p.personal_id,'
		+ 'prv.proveedor_id,'
		+ 'prv.razon_social,'
		+ 'pa.personal_id,'
		+ 'prv2.proveedor_id,'
		+ 'prv2.razon_social,'
		+ 'ea.estado_aproba_id,'
		+ 'ea.estado_aproba,'
		+ 'ea.nombre'
		+ CHAR(13) + 'FROM perso_sol_acc psa'
		+ CHAR(13) + 'INNER JOIN personal p ON p.personal_id = psa.personal_id'
		+ CHAR(13) + 'INNER JOIN proveedor prv ON prv.proveedor_id = p.proveedor_id'
		+ CHAR(13) + 'LEFT JOIN personal pa ON pa.personal_id = psa.perso_auto_id'
		+ CHAR(13) + 'LEFT JOIN proveedor prv2 ON prv2.proveedor_id = pa.proveedor_id'
		+ CHAR(13) + 'INNER JOIN estado_aproba ea ON ea.estado_aproba_id = psa.estado_aproba_id'

	--// Parámetros de filtro.
	IF @fechaDesde IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(psa.fecha AS DATE) >= CAST(@fecha_desde AS DATE)'
	END
	IF @fechaHasta IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' CAST(psa.fecha AS DATE) <= CAST(@fecha_hasta AS DATE)'
	END
	IF @usuarioId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' prv.usuario_id = @usuario_id'
	END
	IF @estadoAprobacionId IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba_id = @estado_aproba_id'
	END
	IF @estadoAprobacion IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' ea.estado_aproba = @estado_aproba'
	END
	IF @estado IS NOT NULL
	BEGIN
		SET @whereStat = @whereStat + CHAR(13) + IIF(LEN(@whereStat) = 0, 'WHERE', 'AND') + ' psa.estado = @estado'
	END

	SET @selectStat = @selectStat + @whereStat

	--// Agregar ORDER BY.
	IF @orderBy IS NOT NULL
	BEGIN
		SET @selectStat = @selectStat + CHAR(13)+'ORDER BY ' + @orderBy
	END

	--// Ejecutar consulta dinámica.
	EXEC sp_executesql @selectStat,
		N'@usuario_id INT,@fecha_desde DATETIME,@fecha_hasta DATETIME,
		@estado_aproba_id INT,@estado_aproba CHAR(1),@estado CHAR(1)',
		@usuarioId,@fechaDesde,@fechaHasta,
		@estadoAprobacionId,@estadoAprobacion,@estado

	SET NOCOUNT OFF
END
GO
PRINT 'Procedimiento sp_perso_sol_acc_buscarPor actualizado correctamente.';
GO
PRINT '=======================================================';
PRINT 'Migracion de procedimientos completada exitosamente.';
PRINT '=======================================================';
GO


-- -----------------------------------------------------------------------------------------
-- 17. Procedimiento: sp_plan_p_hora_actualizarDesdeMarcacion
-- Corrección de JOIN cartesiano / incorrecto pp.periodo_emp_sede_id = pes.periodo_emp_sede_id
-- y optimización de actualización de horas y cálculo dominical.
-- -----------------------------------------------------------------------------------------
PRINT 'Actualizando procedimiento 17: sp_plan_p_hora_actualizarDesdeMarcacion...';
GO
ALTER PROCEDURE [dbo].[sp_plan_p_hora_actualizarDesdeMarcacion]
(
	@planillaProcesoId     INT,
	@usuarioAccionId       INT
)
AS
BEGIN
	
	SET NOCOUNT ON

	DECLARE
		@personalIdList  dbo.ListInt,
		@empresaId       INT,
		@planillaId      INT,
		@totalDomingo    INT,
		@horaDomingoId   INT,
		@fechaDesde      DATETIME,
		@fechaHasta      DATETIME,
		@estadoActivo    CHAR(1),
		@estadoInactivo  CHAR(1),
		@fechaAccion     DATETIME

	SET @fechaAccion = GETDATE()
	SET @estadoActivo = 'A'
	SET @estadoInactivo = 'I'

	SELECT
		@empresaId = es.empresa_id,
		@planillaId = pp.planilla_id,
		@fechaDesde = pp.fecha_desde,
		@fechaHasta = pp.fecha_hasta
	FROM plan_proce pp
	INNER JOIN periodo_emp_sede pes ON pp.periodo_emp_sede_id = pes.periodo_emp_sede_id
	INNER JOIN empresa_sede es ON pes.empresa_sede_id = es.empresa_sede_id
	WHERE pp.plan_proce_id = @planillaProcesoId

	SELECT @horaDomingoId = hora_rem_id FROM hora_rem WHERE hora_rem='008'

	SELECT @totalDomingo = (DATEDIFF(day,@fechaDesde,@fechaHasta)-DATEPART(dw,@fechaHasta)+8)/7

	INSERT INTO @personalIdList
	SELECT
		pp.personal_id
	FROM perso_plan pp
	INNER JOIN personal p ON p.personal_id = pp.personal_id
	INNER JOIN empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
	WHERE es.empresa_id = @empresaId
		AND pp.planilla_id = @planillaId

	UPDATE plan_p_hora
		SET cantidad=0,
			estado = @estadoInactivo
	FROM plan_p_hora pph
	INNER JOIN plan_proce pp ON pp.plan_proce_id = pph.plan_proce_id
	WHERE pp.plan_proce_id = @planillaProcesoId

	UPDATE plan_p_hora
		SET cantidad=CONVERT(INT,t.cantidad/60)+CONVERT(DECIMAL(9,2),t.cantidad%60)/100,
			estado = @estadoActivo,
			usuario_creacion_id = @usuarioAccionId,
			fecha_modifica = @fechaAccion
	FROM plan_p_hora pph
	INNER JOIN
	(
		SELECT
			pph.plan_p_hora_id,pph.hora_rem_id,pph.personal_id
		FROM plan_p_hora pph
		WHERE pph.plan_proce_id = @planillaProcesoId
	) pph2 ON pph.plan_p_hora_id = pph2.plan_p_hora_id
	INNER JOIN
	(
		SELECT
			pm.personal_id,pmh.hora_rem_id,
			SUM(CASE WHEN pmh.cantidad < 1 THEN pmh.cantidad*100 ELSE 0 END 
				+
				CASE WHEN pmh.cantidad >= 1 THEN ((pmh.cantidad-pmh.cantidad%1)*60)+(pmh.cantidad%1)*100 ELSE 0 END)
			AS cantidad
		FROM perso_m_hora pmh
		INNER JOIN perso_marca pm ON pm.perso_marca_id = pmh.perso_marca_id
		INNER JOIN personal p ON p.personal_id = pm.personal_id
		INNER JOIN empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
		WHERE
			pm.personal_id IN (SELECT value FROM @personalIdList)
			AND pmh.cantidad > 0
			AND pm.fecha BETWEEN @fechaDesde AND @fechaHasta
		GROUP BY pm.personal_id,pmh.hora_rem_id
	) t ON t.hora_rem_id = pph2.hora_rem_id
	AND t.personal_id = pph2.personal_id

	INSERT INTO plan_p_hora
	SELECT
		NEXT VALUE FOR plan_p_hora_seq,
		@planillaProcesoId,
		t.hora_rem_id,t.personal_id,
		CONVERT(INT,t.cantidad/60)+CONVERT(DECIMAL(9,2),t.cantidad%60)/100,
		@estadoActivo,@usuarioAccionId,@fechaAccion,NULL,NULL
	FROM
	(
		SELECT
			pm.personal_id,pmh.hora_rem_id,
			SUM(CASE WHEN pmh.cantidad < 1 THEN pmh.cantidad*100 ELSE 0 END 
				+
				CASE WHEN pmh.cantidad >= 1 THEN ((pmh.cantidad-pmh.cantidad%1)*60)+(pmh.cantidad%1)*100 ELSE 0 END)
			AS cantidad
		FROM perso_m_hora pmh
		INNER JOIN perso_marca pm ON pm.perso_marca_id = pmh.perso_marca_id
		INNER JOIN personal p ON p.personal_id = pm.personal_id
		INNER JOIN empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
		WHERE
			pm.personal_id IN (SELECT value FROM @personalIdList)
			AND pmh.cantidad > 0
			AND pm.fecha BETWEEN @fechaDesde AND @fechaHasta
		GROUP BY pm.personal_id,pmh.hora_rem_id
	) t 
	LEFT JOIN
	(
		SELECT
			pph.plan_p_hora_id,pph.hora_rem_id,pph.personal_id
		FROM plan_p_hora pph
		WHERE pph.plan_proce_id = @planillaProcesoId
	) pph
	ON t.hora_rem_id = pph.hora_rem_id	AND t.personal_id = pph.personal_id
	WHERE	pph.plan_p_hora_id IS NULL

	-------------------------------------------------------------------------------------------------------
	-- Dominical
	-------------------------------------------------------------------------------------------------------
	UPDATE plan_p_hora
		SET cantidad = t.cantidad
	FROM plan_p_hora pph
	INNER JOIN
	(
		SELECT
			pph.plan_proce_id,
			@horaDomingoId AS hora_rem_id,
			pph.personal_id,
			(CONVERT(INT,cantidad) + CONVERT(INT,((cantidad - CONVERT(INT,cantidad))/60)*100))/60 AS cantidad
		FROM
		(
			SELECT
				pph.plan_proce_id,
				pph.personal_id,
				ROUND((pph.cantidad*60 * (@totalDomingo*8*60))/(104*60),2) AS cantidad
			FROM plan_p_hora pph
			INNER JOIN hora_rem hr ON hr.hora_rem_id = pph.hora_rem_id
			WHERE 
				pph.plan_proce_id = @planillaProcesoId AND hr.hora_rem = '001'
		) pph
	) t ON t.plan_proce_id = pph.plan_proce_id
	AND t.hora_rem_id = pph.hora_rem_id
	AND t.personal_id = pph.personal_id

	INSERT INTO plan_p_hora
	SELECT
		NEXT VALUE FOR plan_p_hora_seq,
		t.plan_proce_id,
		t.hora_rem_id,
		t.personal_id,
		t.cantidad,
		@estadoActivo,@usuarioAccionId,@fechaAccion,NULL,NULL
	FROM
	(
		SELECT
			pph.plan_proce_id,
			@horaDomingoId AS hora_rem_id,
			pph.personal_id,
			(CONVERT(INT,cantidad) + CONVERT(INT,((cantidad - CONVERT(INT,cantidad))/60)*100))/60 AS cantidad
		FROM
		(
			SELECT
				pph.plan_proce_id,
				pph.personal_id,
				ROUND((pph.cantidad*60 * (@totalDomingo*8*60))/(104*60),2) AS cantidad
			FROM plan_p_hora pph
			INNER JOIN hora_rem hr ON hr.hora_rem_id = pph.hora_rem_id
			WHERE 
				pph.plan_proce_id = @planillaProcesoId AND hr.hora_rem = '001'
		) pph
	) t
	LEFT JOIN plan_p_hora pph ON 
		t.plan_proce_id = pph.plan_proce_id
		AND t.hora_rem_id = pph.hora_rem_id
		AND t.personal_id = pph.personal_id
	WHERE pph.plan_proce_id IS NULL 

	SET NOCOUNT OFF
END
GO

PRINT '=========================================================================================';
PRINT 'Parte 1: Los 17 Procedimientos Almacenados fueron actualizados exitosamente en Producción.';
PRINT '=========================================================================================';
GO

GO

-- =========================================================================================
-- MIGRACIÓN PRODUCCIÓN - PARTE 2: ESTRUCTURAS, DATOS MAESTROS, MENÚS Y PERMISOS
-- Sistema: ERP-Arco v6 (SIGANET 6)
-- Fecha: 17/11/2026
-- =========================================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    PRINT '====================================================================';
    PRINT '1. CREACIÓN DE GRUPO, CLASES Y FAMILIAS DE PRODUCTOS INTERNOS';
    PRINT '====================================================================';

    -- Grupo de Producto 'INT' (PRODUCTOS INTERNOS)
    DECLARE @grupoInternoId INT;
    SELECT @grupoInternoId = grupo_producto_id FROM dbo.grupo_producto WHERE grupo_producto = 'INT';

    IF @grupoInternoId IS NULL
    BEGIN
        SET @grupoInternoId = NEXT VALUE FOR dbo.grupo_producto_seq;
        INSERT INTO dbo.grupo_producto (
            grupo_producto_id, tipo_producto_id, grupo_producto, nombre, correla,
            usar_inc_fracc, es_combo, es_insumo, estado, fecha_alta, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            @grupoInternoId, 1, 'INT', 'PRODUCTOS INTERNOS', 0,
            'N', 'N', 'N', 'A', CAST(GETDATE() AS DATE), 1, GETDATE()
        );
        PRINT 'Grupo de Producto INT creado con ID: ' + CAST(@grupoInternoId AS VARCHAR);
    END

    -- Clases de Producto: MKT, EPP, REP, OFI
    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'MKT')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'MKT', 'MARKETING', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase MKT creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'EPP')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'EPP', 'EPPS', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase EPP creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'REP')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'REP', 'REPUESTOS', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase REP creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'OFI')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'OFI', 'OFICINA', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase OFI creada.';
    END

    -- Familias de Producto bajo Clase MKT: CATALOGOS (001) y MERCH (002)
    DECLARE @claseMktId INT;
    SELECT @claseMktId = clase_producto_id FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'MKT';

    IF NOT EXISTS (SELECT 1 FROM dbo.familia_producto WHERE clase_producto_id = @claseMktId AND familia_producto = '001')
    BEGIN
        INSERT INTO dbo.familia_producto (familia_producto_id, clase_producto_id, familia_producto, nombre, correla, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.familia_producto_seq, @claseMktId, '001', 'CATALOGOS', 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Familia CATALOGOS (001) creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.familia_producto WHERE clase_producto_id = @claseMktId AND familia_producto = '002')
    BEGIN
        INSERT INTO dbo.familia_producto (familia_producto_id, clase_producto_id, familia_producto, nombre, correla, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.familia_producto_seq, @claseMktId, '002', 'MERCH', 0, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Familia MERCH (002) creada.';
    END

    PRINT '====================================================================';
    PRINT '2. CREACIÓN DE ALMACENES INTERNOS Y TRANSACCIONES ESTÁNDAR';
    PRINT '====================================================================';

    -- Almacén 5: MARKETING ASESOR (Sede Central = 1)
    IF NOT EXISTS (SELECT 1 FROM dbo.almacen WHERE nombre = 'MARKETING ASESOR')
    BEGIN
        INSERT INTO dbo.almacen (
            almacen_id, empresa_sede_id, nombre, abrev, es_venta, tipo_via_id, nombre_via,
            numero_via, dpto, interior, manzana, lote, kilometro, block, etapa,
            tipo_zona_id, nombre_zona, distrito_id, codigo_sunat, origen_registro_id,
            servidor_imp, estado, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            NEXT VALUE FOR dbo.almacen_seq, 1, 'MARKETING ASESOR', 'MARKETING', 'I', 12, 'PQE.IND.EL ASESOR',
            '', '', '', 'X', '34', '', '', '',
            12, '', 1283, '', 2,
            '', 'A', 1, GETDATE()
        );
        PRINT 'Almacén MARKETING ASESOR creado.';
    END

    -- Almacén 6: MARKETING ILO (Sede Ilo = 2)
    IF NOT EXISTS (SELECT 1 FROM dbo.almacen WHERE nombre = 'MARKETING ILO')
    BEGIN
        INSERT INTO dbo.almacen (
            almacen_id, empresa_sede_id, nombre, abrev, es_venta, tipo_via_id, nombre_via,
            numero_via, dpto, interior, manzana, lote, kilometro, block, etapa,
            tipo_zona_id, nombre_zona, distrito_id, codigo_sunat, origen_registro_id,
            servidor_imp, estado, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            NEXT VALUE FOR dbo.almacen_seq, 2, 'MARKETING ILO', 'MKI', 'I', 1, 'PRUEBA',
            '', '', '', '', '', '', '', '',
            1, '', 1281, '', 2,
            '', 'A', 1, GETDATE()
        );
        PRINT 'Almacén MARKETING ILO creado.';
    END

    -- Almacén 7: EPP ASESOR (Sede Central = 1)
    IF NOT EXISTS (SELECT 1 FROM dbo.almacen WHERE nombre = 'EPP ASESOR')
    BEGIN
        INSERT INTO dbo.almacen (
            almacen_id, empresa_sede_id, nombre, abrev, es_venta, tipo_via_id, nombre_via,
            numero_via, dpto, interior, manzana, lote, kilometro, block, etapa,
            tipo_zona_id, nombre_zona, distrito_id, codigo_sunat, origen_registro_id,
            servidor_imp, estado, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            NEXT VALUE FOR dbo.almacen_seq, 1, 'EPP ASESOR', 'EPPA', 'I', 12, '',
            '', '', '', '', '', '', '', '',
            12, '', 1281, '', 2,
            '', 'A', 1, GETDATE()
        );
        PRINT 'Almacén EPP ASESOR creado.';
    END

    -- Asegurar es_venta = 'I' en almacenes internos
    UPDATE dbo.almacen
    SET es_venta = 'I'
    WHERE nombre IN ('MARKETING ASESOR', 'MARKETING ILO', 'EPP ASESOR') AND es_venta <> 'I';

    -- Habilitar Transacciones Estándar para Almacenes Internos en dbo.alm_transa
    -- (1: S01 INGRESO COMPRA, 3: S03 AJUSTE(I), 4: S04 AJUSTE(S), 9: S09 SALIDA CONSUMO INTERNO,
    --  11: S11 TRANSFERENCIA ENTRE ALMACENES, 16: S13 INGRESO COMPRA O/C, 18: 004 INGRESO INVENTARIO)
    DECLARE @almId INT;
    DECLARE curAlm CURSOR LOCAL FAST_FORWARD FOR
        SELECT almacen_id FROM dbo.almacen WHERE es_venta = 'I' AND estado = 'A';
    OPEN curAlm;
    FETCH NEXT FROM curAlm INTO @almId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        INSERT INTO dbo.alm_transa (alm_transa_id, almacen_id, trans_alma_id, estado, usuario_creacion_id, fecha_creacion)
        SELECT NEXT VALUE FOR dbo.alm_transa_seq, @almId, ta.trans_alma_id, 'A', 1, GETDATE()
        FROM dbo.trans_alma ta
        WHERE ta.trans_alma_id IN (1, 3, 4, 9, 11, 16, 18)
          AND NOT EXISTS (
              SELECT 1 FROM dbo.alm_transa x
              WHERE x.almacen_id = @almId AND x.trans_alma_id = ta.trans_alma_id
          );

        FETCH NEXT FROM curAlm INTO @almId;
    END
    CLOSE curAlm;
    DEALLOCATE curAlm;

    -- Configurar Atributos Visibles y Requeridos para Transacciones en Almacenes Internos (dbo.alm_trans_config)
    INSERT INTO dbo.alm_trans_config (alm_trans_config_id, alm_transa_id, atrib_config_id, visible, requerido, estado, usuario_creacion_id, fecha_creacion)
    SELECT NEXT VALUE FOR dbo.alm_trans_config_seq, at.alm_transa_id, ac.atrib_id, ac.vis, ac.req, 'A', 1, GETDATE()
    FROM dbo.alm_transa at
    CROSS JOIN (
        VALUES (1, 'S', 'S'), (2, 'S', 'S'), (3, 'S', 'S'), (4, 'S', 'S'), (5, 'S', 'S')
    ) ac(atrib_id, vis, req)
    INNER JOIN dbo.almacen a ON at.almacen_id = a.almacen_id
    WHERE a.es_venta = 'I' AND at.trans_alma_id IN (1, 11)
      AND NOT EXISTS (
          SELECT 1 FROM dbo.alm_trans_config tc
          WHERE tc.alm_transa_id = at.alm_transa_id AND tc.atrib_config_id = ac.atrib_id
      );

    PRINT '====================================================================';
    PRINT '3. TABLA DE PERMISOS USUARIO <-> ALMACÉN INTERNO (almacen_usuario)';
    PRINT '====================================================================';

    IF OBJECT_ID('dbo.almacen_usuario', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.almacen_usuario (
            almacen_usuario_id   INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            almacen_id           INT NOT NULL,
            usuario_id           INT NOT NULL,
            estado               CHAR(1) NOT NULL CONSTRAINT DF_almacen_usuario_estado DEFAULT 'A',
            usuario_creacion_id  INT NOT NULL,
            fecha_creacion       DATETIME NOT NULL CONSTRAINT DF_almacen_usuario_fecha DEFAULT GETDATE(),
            CONSTRAINT FK_almacen_usuario_almacen FOREIGN KEY (almacen_id) REFERENCES dbo.almacen(almacen_id),
            CONSTRAINT FK_almacen_usuario_usuario FOREIGN KEY (usuario_id) REFERENCES dbo.usuario(usuario_id),
            CONSTRAINT UQ_almacen_usuario UNIQUE (almacen_id, usuario_id)
        );
        PRINT 'Tabla dbo.almacen_usuario creada.';
    END

    -- Asignación inicial de permisos a usuarios clave en Almacenes Internos
    INSERT INTO dbo.almacen_usuario (almacen_id, usuario_id, estado, usuario_creacion_id, fecha_creacion)
    SELECT a.almacen_id, u.usuario_id, 'A', 1, GETDATE()
    FROM dbo.almacen a
    CROSS JOIN dbo.usuario u
    WHERE (
        (a.nombre = 'MARKETING ASESOR' AND u.usuario_logon IN ('ploaiza', 'administrador'))
        OR (a.nombre = 'MARKETING ILO' AND u.usuario_logon IN ('ploaiza', 'administrador'))
        OR (a.nombre = 'EPP ASESOR' AND u.usuario_logon IN ('ploaiza', 'doropeza'))
    )
    AND NOT EXISTS (
        SELECT 1 FROM dbo.almacen_usuario au WHERE au.almacen_id = a.almacen_id AND au.usuario_id = u.usuario_id
    );

    PRINT '====================================================================';
    PRINT '4. TABLAS DEL MÓDULO DE ENTREGA DE CATÁLOGOS, FIDELIZACIÓN Y EPPS';
    PRINT '====================================================================';

    -- Tipos de Entrega
    IF OBJECT_ID('dbo.entrega_catalogo_tipo', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_tipo (
            tipo_entrega_id     INT NOT NULL PRIMARY KEY,
            codigo              VARCHAR(10) NOT NULL UNIQUE,
            nombre              VARCHAR(100) NOT NULL,
            requiere_comprobante CHAR(1) NOT NULL DEFAULT 'N',
            descripcion         VARCHAR(250) NULL,
            estado              CHAR(1) NOT NULL DEFAULT 'A'
        );

        INSERT INTO dbo.entrega_catalogo_tipo (tipo_entrega_id, codigo, nombre, requiere_comprobante, descripcion)
        VALUES 
            (1, 'VENTA', 'Venta Directa con Comprobante', 'S', 'Venta facturada emitiendo Factura FF01 o Boleta BB01'),
            (2, 'OBSEQUIO', 'Obsequio / Fidelización Comercial', 'N', 'Bonificación a clientes clave por compras y fidelización'),
            (3, 'CAPACITA', 'Jornada de Capacitación / Charla Técnica', 'N', 'Entrega a participantes en capacitaciones y eventos técnicos'),
            (4, 'PROYECTO', 'Muestrario de Proyecto / Arquitectura', 'N', 'Entrega de muestras para especificación en obras y estudios de diseño'),
            (5, 'SEDE', 'Transferencia entre Sedes (Lima / Ilo)', 'N', 'Despacho interno de catálogos para stock de sucursal');
        PRINT 'Tabla dbo.entrega_catalogo_tipo creada y poblada.';
    END

    -- Estados de Entrega
    IF OBJECT_ID('dbo.entrega_catalogo_estado', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_estado (
            estado_entrega_id   INT NOT NULL PRIMARY KEY,
            codigo              VARCHAR(15) NOT NULL UNIQUE,
            nombre              VARCHAR(80) NOT NULL,
            color_badge         VARCHAR(30) NOT NULL DEFAULT 'secondary',
            estado              CHAR(1) NOT NULL DEFAULT 'A'
        );

        INSERT INTO dbo.entrega_catalogo_estado (estado_entrega_id, codigo, nombre, color_badge)
        VALUES 
            (1, 'ENTREGADO', 'Entregado al Cliente', 'success'),
            (2, 'PENDIENTE', 'Pendiente / En Espera (Sin Stock)', 'warning'),
            (3, 'ANULADO', 'Anulado', 'danger');
        PRINT 'Tabla dbo.entrega_catalogo_estado creada y poblada.';
    END

    -- Reglas de Fidelización (Tiers de Clientes)
    IF OBJECT_ID('dbo.entrega_catalogo_regla', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_regla (
            regla_id INT IDENTITY(1,1) PRIMARY KEY,
            tier_codigo VARCHAR(20) NOT NULL,
            nombre_regla NVARCHAR(120) NOT NULL,
            monto_minimo_anual DECIMAL(18,2) NOT NULL,
            meses_recurrencia_minima INT NOT NULL,
            cantidad_max_bonificada INT NOT NULL DEFAULT 1,
            badge_color VARCHAR(30) NOT NULL DEFAULT 'primary',
            descripcion NVARCHAR(255) NULL,
            estado CHAR(1) NOT NULL DEFAULT 'A',
            usuario_creacion_id INT NULL DEFAULT 1,
            fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id INT NULL,
            fecha_modifica DATETIME NULL
        );

        INSERT INTO dbo.entrega_catalogo_regla 
        (tier_codigo, nombre_regla, monto_minimo_anual, meses_recurrencia_minima, cantidad_max_bonificada, badge_color, descripcion)
        VALUES
        ('PLATINO', N'Cliente VIP Platino (Grandes Cuentas / Constructoras)', 50000.00, 6, 2, 'badge-purple text-white', N'Elegible a 2 Catálogos de lujo (Pelíkano Sentir Caja Completa o Vesto Forest) sin costo.'),
        ('ORO', N'Cliente Oro (Estudios de Arquitectura y Mueblistas Frecuentes)', 20000.00, 3, 1, 'badge-warning text-dark', N'Elegible a 1 Catálogo Pelíkano Sentir 2026 o Masisa Revestimiento sin costo.'),
        ('PLATA', N'Cliente Plata (Carpinteros y Fabricantes en Crecimiento)', 8000.00, 2, 1, 'badge-info', N'Elegible a 1 Colección Masisa o Muestrarios de Acabados / Llaveros sin costo.'),
        ('REGULAR', N'Cliente Regular / Nuevo Ingreso', 0.00, 0, 0, 'badge-secondary', N'Para catálogos premium corresponde Venta Directa o autorización especial como prospecto.');

        PRINT 'Tabla dbo.entrega_catalogo_regla creada y poblada.';
    END

    -- Cabecera de Entrega de Catálogos (dbo.entrega_catalogo)
    IF OBJECT_ID('dbo.entrega_catalogo', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo (
            entrega_catalogo_id         INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            codigo                      VARCHAR(30) NOT NULL UNIQUE,
            empresa_sede_id             INT NOT NULL,
            almacen_id                  INT NOT NULL,
            tipo_entrega_id             INT NOT NULL,
            estado_entrega_id           INT NOT NULL,
            fecha_entrega               DATETIME NOT NULL,
            cliente_proveedor_id        INT NULL,
            cliente_nombre              VARCHAR(250) NOT NULL,
            cliente_ruc_dni             VARCHAR(20) NULL,
            cliente_telefono            VARCHAR(50) NULL,
            cliente_correo              VARCHAR(150) NULL,
            vendedor_id                 INT NULL,
            vendedora_nombre            VARCHAR(150) NOT NULL,
            comprobante_tipo            VARCHAR(10) NULL,
            comprobante_serie_num       VARCHAR(30) NULL,
            mov_almacen_id              INT NULL,
            observaciones               VARCHAR(500) NULL,
            cargo_digital_url           VARCHAR(300) NULL,
            monto_compra_anual          DECIMAL(12,2) NULL,
            tier_cliente                VARCHAR(30) NULL,
            cumple_regla_fidelizacion   CHAR(1) NULL DEFAULT 'S',
            meses_recurrencia           INT NULL DEFAULT 0,
            estado                      CHAR(1) NOT NULL CONSTRAINT DF_entrega_cat_estado DEFAULT 'A',
            usuario_creacion_id         INT NOT NULL,
            fecha_creacion              DATETIME NOT NULL CONSTRAINT DF_entrega_cat_fecha DEFAULT GETDATE(),
            usuario_modifica_id         INT NULL,
            fecha_modifica              DATETIME NULL,
            CONSTRAINT FK_entrega_cat_tipo FOREIGN KEY (tipo_entrega_id) REFERENCES dbo.entrega_catalogo_tipo(tipo_entrega_id),
            CONSTRAINT FK_entrega_cat_estado FOREIGN KEY (estado_entrega_id) REFERENCES dbo.entrega_catalogo_estado(estado_entrega_id),
            CONSTRAINT FK_entrega_cat_almacen FOREIGN KEY (almacen_id) REFERENCES dbo.almacen(almacen_id),
            CONSTRAINT FK_entrega_cat_cliente FOREIGN KEY (cliente_proveedor_id) REFERENCES dbo.proveedor(proveedor_id),
            CONSTRAINT FK_entrega_cat_vendedor FOREIGN KEY (vendedor_id) REFERENCES dbo.vendedor(vendedor_id)
        );

        CREATE NONCLUSTERED INDEX IX_entrega_cat_fecha ON dbo.entrega_catalogo(fecha_entrega DESC);
        CREATE NONCLUSTERED INDEX IX_entrega_cat_estado ON dbo.entrega_catalogo(estado_entrega_id);
        CREATE NONCLUSTERED INDEX IX_entrega_cat_sede ON dbo.entrega_catalogo(empresa_sede_id, almacen_id);
        CREATE NONCLUSTERED INDEX IX_entrega_cat_cliente ON dbo.entrega_catalogo(cliente_proveedor_id);
        PRINT 'Tabla dbo.entrega_catalogo creada con índices.';
    END

    -- Detalle de Entrega de Catálogos (dbo.entrega_catalogo_detalle)
    IF OBJECT_ID('dbo.entrega_catalogo_detalle', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_detalle (
            entrega_catalogo_detalle_id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            entrega_catalogo_id         INT NOT NULL,
            producto_id                 INT NOT NULL,
            cantidad                    INT NOT NULL CONSTRAINT CK_entrega_cat_cant CHECK (cantidad > 0),
            precio_unitario             DECIMAL(12,2) NOT NULL DEFAULT 0.00,
            observacion                 VARCHAR(250) NULL,
            estado                      CHAR(1) NOT NULL CONSTRAINT DF_entrega_cat_det_estado DEFAULT 'A',
            CONSTRAINT FK_entrega_cat_det_cab FOREIGN KEY (entrega_catalogo_id) REFERENCES dbo.entrega_catalogo(entrega_catalogo_id) ON DELETE CASCADE,
            CONSTRAINT FK_entrega_cat_det_prod FOREIGN KEY (producto_id) REFERENCES dbo.producto(producto_id)
        );

        CREATE NONCLUSTERED INDEX IX_entrega_cat_det_cab ON dbo.entrega_catalogo_detalle(entrega_catalogo_id);
        PRINT 'Tabla dbo.entrega_catalogo_detalle creada con índices.';
    END

    -- Control Matricial de Uniformes y EPPs (dbo.entrega_uniforme_epp)
    IF OBJECT_ID('dbo.entrega_uniforme_epp', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_uniforme_epp (
            entrega_uniforme_id  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            codigo               VARCHAR(30) NOT NULL,
            empresa_sede_id      INT NOT NULL DEFAULT 1,
            personal_id          INT NULL,
            colaborador_nombre   VARCHAR(250) NOT NULL,
            colaborador_doc      VARCHAR(20) NULL,
            cargo                VARCHAR(150) NULL,
            tipo_articulo        VARCHAR(50) NOT NULL,
            descripcion_articulo VARCHAR(250) NOT NULL,
            talla                VARCHAR(20) NULL,
            cantidad             INT NOT NULL DEFAULT 1,
            fecha_entrega        DATETIME NOT NULL DEFAULT GETDATE(),
            fecha_renovacion     DATETIME NULL,
            estado_entrega_id    INT NOT NULL DEFAULT 1,
            observaciones        VARCHAR(500) NULL,
            usuario_creacion_id  INT NULL,
            fecha_creacion       DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id  INT NULL,
            fecha_modifica       DATETIME NULL
        );

        CREATE NONCLUSTERED INDEX IX_entrega_uniforme_sede_fecha ON dbo.entrega_uniforme_epp (empresa_sede_id, fecha_entrega);
        CREATE NONCLUSTERED INDEX IX_entrega_uniforme_personal ON dbo.entrega_uniforme_epp (personal_id, fecha_renovacion);
        PRINT 'Tabla dbo.entrega_uniforme_epp creada con índices.';
    END

    -- Índice de Alto Rendimiento en dbo.comprobante para Historial de Compras por Cliente
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comprobante_proveedor_fecha_estado' AND object_id = OBJECT_ID('dbo.comprobante'))
    BEGIN
        CREATE NONCLUSTERED INDEX IX_comprobante_proveedor_fecha_estado
        ON dbo.comprobante (proveedor_id, fecha, estado)
        INCLUDE (monto_total, estado_compro_id);
        PRINT 'Índice acelerador en dbo.comprobante creado.';
    END

    PRINT '====================================================================';
    PRINT '5. REGISTRO DE CATÁLOGOS Y MUESTRARIOS EN dbo.producto (44 ÍTEMS)';
    PRINT '====================================================================';

    DECLARE @famCatId INT;
    SELECT @famCatId = familia_producto_id FROM dbo.familia_producto WHERE nombre = 'CATALOGOS';
    IF @famCatId IS NULL SET @famCatId = 244;

    DECLARE @catList TABLE (
        cod VARCHAR(20),
        descrip VARCHAR(150),
        cod_ref VARCHAR(20)
    );

    INSERT INTO @catList (cod, descrip, cod_ref) VALUES
    ('INTMKT001001', 'CATÁLOGO PELIKANO', ''),
    ('INTMKT001002', 'CATÁLOGO PELIKANO SENTIR (2026) - COMPLETO / CAJA', 'C014-C026'),
    ('INTMKT001003', 'CATÁLOGO PELIKANO SENTIR 2026', 'C012-C003'),
    ('INTMKT001004', 'CATÁLOGO PELIKANO SENTIDO 2024 CAJA', 'C005-C002'),
    ('INTMKT001005', 'CAT. PELÍKANO ROBLE B/N', 'C001'),
    ('INTMKT001006', 'REVISTA PELIKANO SENTIR (2026)', 'C015-C014'),
    ('INTMKT001007', 'LLAVERO CANTO PELIKANO 2026', 'C027'),
    ('INTMKT001008', 'CATÁLOGO VESTO FOREST 2026', 'C013-C022'),
    ('INTMKT001009', 'CATÁLOGO VESTO BALANCE (2023-24)', 'C009-C001'),
    ('INTMKT001010', 'MUESTRA ENEBRO - VESTO FOREST', 'C023'),
    ('INTMKT001011', 'MUESTRA ARCILLA - VESTO FOREST', 'C024'),
    ('INTMKT001012', 'MUESTRA CORTEZA - VESTO FOREST', 'C025'),
    ('INTMKT001013', 'CATÁLOGO MASISA BEIGE 2024', 'C006-C004'),
    ('INTMKT001014', 'CAT. MASISA NEGRO 2022-2023', 'C002-C005'),
    ('INTMKT001015', 'CATÁLOGO MASISA REVESTIMIENTO 2024-25', 'C007-C006'),
    ('INTMKT001016', 'COLECCIÓN MASISA 2025 NUEVOS COLORES', 'C011'),
    ('INTMKT001017', 'CUBOS DE MELAMINA MASISA MUESTRAS 2025', 'C008-C007'),
    ('INTMKT001018', 'LLAVERO MUESTRARIO MASISA PANTONE', 'C015'),
    ('INTMKT001019', 'CATÁLOGO ALTO BRILLO', 'C004-C011'),
    ('INTMKT001020', 'JALADOR ALTO BRILLO', 'C018'),
    ('INTMKT001021', 'CATÁLOGO WALL PANEL', 'C012'),
    ('INTMKT001022', 'MUESTRARIO ARAUCO DUROLAC', 'C003-C013'),
    ('INTMKT001023', 'LLAVERO ARAUCO TRUPAN MDF', 'C017-C029'),
    ('INTMKT001024', 'ARAUCOPLY MASTER MUEBLERIA', 'C021'),
    ('INTMKT001025', 'CAT. T HISPANOS MDP 2025-26', 'C016-C019'),
    ('INTMKT001026', 'CATÁLOGO HISPANOS OCAMIÑO 2027-28', 'C028'),
    ('INTMKT001027', 'BOX MDF DIGITAL', 'C008'),
    ('INTMKT001028', 'BOX MDF 3D', 'C009'),
    ('INTMKT001029', 'BOX MDF ULTRAMATE', 'C010'),
    ('INTMKT001030', 'MUESTRA POLIBAMBU', 'C016'),
    ('INTMKT001031', 'MUESTRA TAPITAS ARCO', 'C020'),
    ('INTMKT001032', 'TAPACANTO PREENCOLADO (SUELTOS)', 'C017'),
    ('INTMKT001033', 'EXHIBIDOR TORNILLOS LECCO', 'C010'),
    ('INTMKT001034', 'PIEZA GOLDEN ONIX MUESTRA', 'C-VAR-01'),
    ('INTMKT001035', 'MUESTRARIO RENOVA / TRUPAN', 'C-VAR-02'),
    ('INTMKT001036', 'MUESTRA WALL PANEL ROBLE', 'WP-ROBLE'),
    ('INTMKT001037', 'MUESTRA WALL PANEL BLANCO', 'WP-BLANCO'),
    ('INTMKT001038', 'MUESTRA WALL PANEL CASTAÑO', 'WP-CAST'),
    ('INTMKT001039', 'MUESTRARIO TORNILLOS Y HERRAJES', 'HER-01'),
    ('INTMKT001040', 'CATÁLOGO GENERAL PRODUCTOS ARCO', 'CAT-ARCO-01'),
    ('INTMKT001041', 'REVISTA ARCO ARQUITECTURA Y DISEÑO', 'REV-ARCO-01'),
    ('INTMKT001042', 'CAJA PRESENTACIÓN MUESTRARIO ARCO', 'MER023'),
    ('INTMKT001043', 'BOLSA NOTEX ARCO INSTITUCIONAL', 'MER021'),
    ('INTMKT001044', 'BOLSA PLÁSTICO ARCO REFORZADA', 'MER020');

    DECLARE @cCod VARCHAR(20), @cDesc VARCHAR(150), @cRef VARCHAR(20);
    DECLARE curProd CURSOR LOCAL FAST_FORWARD FOR
        SELECT cod, descrip, cod_ref FROM @catList;
    OPEN curProd;
    FETCH NEXT FROM curProd INTO @cCod, @cDesc, @cRef;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.producto WHERE producto = @cCod OR descripcion = @cDesc)
        BEGIN
            INSERT INTO dbo.producto (
                producto_id, producto, descripcion, cod_referencial,
                familia_producto_id, unidad_medida_id, tipo_igv_id,
                peso_neto, peso_bruto, valor_repo, volumen,
                tiene_pres_vta, es_opera, es_perecible, detalle_req, master_pack,
                color_id, estado_producto_id, estado_com_prod_id, estado,
                fecha_alta, usuario_creacion_id, fecha_creacion
            )
            VALUES (
                NEXT VALUE FOR dbo.producto_seq, @cCod, @cDesc, @cRef,
                @famCatId, 4, 1,
                0.00, 0.00, 0.00, 0.00,
                'N', 'N', 'N', 'N', 0,
                NULL, 1, 1, 'A',
                GETDATE(), 1, GETDATE()
            );
        END
        FETCH NEXT FROM curProd INTO @cCod, @cDesc, @cRef;
    END
    CLOSE curProd;
    DEALLOCATE curProd;
    PRINT '44 Catálogos y Muestrarios insertados/verificados en dbo.producto.';

    PRINT '====================================================================';
    PRINT '6. CONFIGURACIÓN DE MENÚS Y PERMISOS POR ROL';
    PRINT '====================================================================';

    DECLARE @menuMkRootId INT;
    SELECT @menuMkRootId = menu_id FROM dbo.menu WHERE area = 'mk' AND menu_padre_id IS NULL;

    IF @menuMkRootId IS NOT NULL
    BEGIN
        -- 1. Carpeta Almacenes Internos (orden 2 bajo Marketing)
        DECLARE @menuAlmIntFolderId INT;
        SELECT @menuAlmIntFolderId = menu_id
        FROM dbo.menu
        WHERE area = 'mk' AND menu_padre_id = @menuMkRootId AND nombre = 'Almacenes Internos';

        IF @menuAlmIntFolderId IS NULL
        BEGIN
            SET @menuAlmIntFolderId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuAlmIntFolderId, 'Almacenes Internos', 'mk', '', 'fas fa-boxes', @menuMkRootId, 2, 'A');
        END

        -- 2. Movimientos Internos (ID 183 o nuevo)
        DECLARE @menuMovIntId INT;
        SELECT @menuMovIntId = menu_id FROM dbo.menu WHERE url = 'almacenInterno/index' AND area = 'mk';
        IF @menuMovIntId IS NULL
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 183)
            BEGIN
                UPDATE dbo.menu
                SET nombre = 'Movimientos Internos',
                    url = 'almacenInterno/index',
                    icono = 'fas fa-exchange-alt',
                    menu_padre_id = @menuAlmIntFolderId,
                    orden = 1,
                    estado = 'A'
                WHERE menu_id = 183;
                SET @menuMovIntId = 183;
            END
            ELSE
            BEGIN
                SET @menuMovIntId = NEXT VALUE FOR dbo.menu_seq;
                INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
                VALUES (@menuMovIntId, 'Movimientos Internos', 'mk', 'almacenInterno/index', 'fas fa-exchange-alt', @menuAlmIntFolderId, 1, 'A');
            END
        END

        -- 3. Saldos Internos
        DECLARE @menuSaldoIntId INT;
        SELECT @menuSaldoIntId = menu_id FROM dbo.menu WHERE url = 'saldoInterno/index' AND area = 'mk';
        IF @menuSaldoIntId IS NULL
        BEGIN
            SET @menuSaldoIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuSaldoIntId, 'Saldos Internos', 'mk', 'saldoInterno/index', 'fas fa-warehouse', @menuAlmIntFolderId, 2, 'A');
        END

        -- 4. Reporte de Entregas
        DECLARE @menuReporteIntId INT;
        SELECT @menuReporteIntId = menu_id FROM dbo.menu WHERE url = 'reporteInterno/index' AND area = 'mk';
        IF @menuReporteIntId IS NULL
        BEGIN
            SET @menuReporteIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuReporteIntId, 'Reporte de Entregas', 'mk', 'reporteInterno/index', 'fas fa-file-alt', @menuAlmIntFolderId, 5, 'A');
        END

        -- 5. Kardex de Unidades
        DECLARE @menuKardexIntId INT;
        SELECT @menuKardexIntId = menu_id FROM dbo.menu WHERE url = 'repoKardexInterno/index' AND area = 'mk';
        IF @menuKardexIntId IS NULL
        BEGIN
            SET @menuKardexIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuKardexIntId, 'Kardex de Unidades', 'mk', 'repoKardexInterno/index', 'fas fa-clipboard-list', @menuAlmIntFolderId, 3, 'A');
        END

        -- 6. Saldo Unidades
        DECLARE @menuSaldoUId INT;
        SELECT @menuSaldoUId = menu_id FROM dbo.menu WHERE url = 'repoSaldoInterno/index' AND area = 'mk';
        IF @menuSaldoUId IS NULL
        BEGIN
            SET @menuSaldoUId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuSaldoUId, 'Saldo Unidades', 'mk', 'repoSaldoInterno/index', 'fas fa-cubes', @menuAlmIntFolderId, 4, 'A');
        END

        -- 7. Almacen Merchandising (bajo Maestros 156)
        IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE url = 'merchandising/index')
        BEGIN
            DECLARE @menuMerchId INT = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuMerchId, 'Almacen Merchandising', 'mk', 'merchandising/index', '', 156, 4, 'A');
        END

        -- 8. Entrega de Catálogos
        DECLARE @menuEntregaCatId INT;
        SELECT @menuEntregaCatId = menu_id FROM dbo.menu WHERE url = 'entregaCatalogo/index' AND area = 'mk';
        IF @menuEntregaCatId IS NULL
        BEGIN
            SET @menuEntregaCatId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuEntregaCatId, N'Entrega de Catálogos', 'mk', 'entregaCatalogo/index', 'fas fa-book-reader', @menuAlmIntFolderId, 6, 'A');
        END
        ELSE
        BEGIN
            UPDATE dbo.menu
            SET nombre = N'Entrega de Catálogos',
                url = 'entregaCatalogo/index',
                icono = 'fas fa-book-reader',
                menu_padre_id = @menuAlmIntFolderId,
                orden = 6,
                estado = 'A'
            WHERE menu_id = @menuEntregaCatId;
        END

        -- Permisos en dbo.rol_menu para roles autorizados
        -- S0001 (Administradores), 00015 (Marketing), 00020 (TI), 00011 (Logística), 00007 (Almacén), 00018 (Insumos)
        INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
        SELECT NEXT VALUE FOR dbo.rol_menu_seq, r.rol_id, m.menu_id, 'S', 'S'
        FROM dbo.rol r
        CROSS JOIN (
            SELECT @menuMkRootId AS menu_id
            UNION ALL SELECT @menuAlmIntFolderId
            UNION ALL SELECT @menuMovIntId
            UNION ALL SELECT @menuSaldoIntId
            UNION ALL SELECT @menuKardexIntId
            UNION ALL SELECT @menuSaldoUId
            UNION ALL SELECT @menuReporteIntId
            UNION ALL SELECT @menuEntregaCatId
        ) m
        WHERE r.rol IN ('S0001', '00015', '00020', '00018', '00011', '00007')
          AND NOT EXISTS (
              SELECT 1 FROM dbo.rol_menu rm
              WHERE rm.rol_id = r.rol_id AND rm.menu_id = m.menu_id
          );
        PRINT 'Menús y permisos de rol configurados exitosamente.';
    END

    PRINT '====================================================================';
    PRINT '7. RESINCRONIZACIÓN DE SECUENCIAS DEL SISTEMA';
    PRINT '====================================================================';

    DECLARE @sqlSync NVARCHAR(500);
    DECLARE @maxVal BIGINT;

    -- almacen_seq
    SELECT @maxVal = ISNULL(MAX(almacen_id), 0) + 1 FROM dbo.almacen;
    SET @sqlSync = N'ALTER SEQUENCE dbo.almacen_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- grupo_producto_seq
    SELECT @maxVal = ISNULL(MAX(grupo_producto_id), 0) + 1 FROM dbo.grupo_producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.grupo_producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- clase_producto_seq
    SELECT @maxVal = ISNULL(MAX(clase_producto_id), 0) + 1 FROM dbo.clase_producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.clase_producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- familia_producto_seq
    SELECT @maxVal = ISNULL(MAX(familia_producto_id), 0) + 1 FROM dbo.familia_producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.familia_producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- producto_seq
    SELECT @maxVal = ISNULL(MAX(producto_id), 0) + 1 FROM dbo.producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- menu_seq
    SELECT @maxVal = ISNULL(MAX(menu_id), 0) + 1 FROM dbo.menu;
    SET @sqlSync = N'ALTER SEQUENCE dbo.menu_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- rol_menu_seq
    SELECT @maxVal = ISNULL(MAX(rol_menu_id), 0) + 1 FROM dbo.rol_menu;
    SET @sqlSync = N'ALTER SEQUENCE dbo.rol_menu_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- alm_transa_seq
    SELECT @maxVal = ISNULL(MAX(alm_transa_id), 0) + 1 FROM dbo.alm_transa;
    SET @sqlSync = N'ALTER SEQUENCE dbo.alm_transa_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- alm_trans_config_seq
    SELECT @maxVal = ISNULL(MAX(alm_trans_config_id), 0) + 1 FROM dbo.alm_trans_config;
    SET @sqlSync = N'ALTER SEQUENCE dbo.alm_trans_config_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    PRINT 'Secuencias del sistema sincronizadas correctamente.';

    COMMIT TRANSACTION;
    PRINT '====================================================================';
    PRINT 'MIGRACIÓN PARTE 2 COMPLETADA SATISFACTORIAMENTE.';
    PRINT '====================================================================';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();
    RAISERROR (@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;
GO

GO

PRINT '=========================================================================================';
PRINT '>>> INICIANDO SECCIÓN B: CAPITAL HUMANO, RELOJ BIOMÉTRICO, MENÚS Y VACACIONES <<<';
PRINT '=========================================================================================';
GO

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
GO

PRINT '=========================================================================================';
PRINT '>>> FIN DE LA MIGRACIÓN MAESTRA: TODOS LOS MÓDULOS FUERON ACTUALIZADOS EXITOSAMENTE <<<';
PRINT '=========================================================================================';
GO
